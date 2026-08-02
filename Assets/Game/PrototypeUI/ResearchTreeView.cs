using System;
using System.Collections.Generic;
using Canel.Game.Research;
using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class ResearchTreeView : MonoBehaviour
    {
        [SerializeField] RectTransform content;
        [SerializeField] ResearchConnectionGraphic connections;
        [SerializeField] ResearchNodeView node_prefab;
        [SerializeField] ResearchTreePanZoom pan_zoom;
        [SerializeField] ResearchNodeTooltipView tooltip;

        readonly Dictionary<DefinitionId, ResearchNodeView> nodes = new();
        readonly List<ResearchConnectionSegment> connection_segments = new();

        ResearchApplication application;
        ResearchCatalogAsset asset;

        public Rect GraphBounds { get; private set; }

        public event Action<string> StatusChanged;

        public void Initialize(
            ResearchApplication source,
            ResearchCatalogAsset catalog_asset)
        {
            application = source;
            asset = catalog_asset;
            tooltip.Initialize();
            application.Progress.Changed += OnProgressChanged;
            application.Inventory.Changed += OnInventoryChanged;
            BuildNodes();
            Refresh(false);
        }

        public void Frame()
        {
            pan_zoom.Frame(GraphBounds);
        }

        public void Refresh(bool animate_reveal)
        {
            foreach (var node in nodes.Values)
                node.Refresh(animate_reveal);

            BuildConnections();
        }

        void OnDestroy()
        {
            if (application == null)
                return;

            application.Progress.Changed -= OnProgressChanged;
            application.Inventory.Changed -= OnInventoryChanged;
        }

        void BuildNodes()
        {
            foreach (Transform child in content)
            {
                if (child != connections.transform)
                    Destroy(child.gameObject);
            }

            nodes.Clear();
            var first = true;
            var minimum = Vector2.zero;
            var maximum = Vector2.zero;

            foreach (var definition in application.Catalog.Definitions)
            {
                var node = Instantiate(node_prefab, content);
                var position = new Vector2(
                    definition.Position.X,
                    definition.Position.Y);
                var rect = (RectTransform)node.transform;
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = rect.anchorMin;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = position;
                node.gameObject.SetActive(true);
                PrototypeUiFont.ApplyTo(node.gameObject);
                node.Bind(
                    definition,
                    asset.GetIcon(definition.Id),
                    application,
                    ResearchNodeClicked);
                node.HoverEntered += ShowTooltip;
                node.HoverExited += tooltip.Hide;
                nodes.Add(definition.Id, node);

                if (first)
                {
                    minimum = position;
                    maximum = position;
                    first = false;
                }
                else
                {
                    minimum = Vector2.Min(minimum, position);
                    maximum = Vector2.Max(maximum, position);
                }
            }

            GraphBounds = Rect.MinMaxRect(
                minimum.x,
                minimum.y,
                maximum.x,
                maximum.y);
            connections.transform.SetAsFirstSibling();
        }

        void BuildConnections()
        {
            connection_segments.Clear();

            foreach (var definition in application.Catalog.Definitions)
            {
                var state = application.GetNodeState(definition.Id);

                if (state == ResearchNodeState.Hidden)
                    continue;

                foreach (var prerequisite_id in definition.PrerequisiteIds)
                {
                    if (application.GetNodeState(prerequisite_id)
                        == ResearchNodeState.Hidden)
                    {
                        continue;
                    }

                    var prerequisite = application.Catalog.Get(prerequisite_id);
                    var completed = application.Progress.IsCompleted(
                        prerequisite_id);
                    connection_segments.Add(new ResearchConnectionSegment(
                        new Vector2(
                            prerequisite.Position.X,
                            prerequisite.Position.Y),
                        new Vector2(
                            definition.Position.X,
                            definition.Position.Y),
                        completed
                            ? new Color(
                                PrototypeUiPalette.Teal.r,
                                PrototypeUiPalette.Teal.g,
                                PrototypeUiPalette.Teal.b,
                                0.9f)
                            : new Color(
                                PrototypeUiPalette.Gold.r,
                                PrototypeUiPalette.Gold.g,
                                PrototypeUiPalette.Gold.b,
                                0.46f)));
                }
            }

            connections.SetSegments(connection_segments);
        }

        void ResearchNodeClicked(ResearchDefinition definition)
        {
            var result = application.Research(definition.Id);
            StatusChanged?.Invoke(result.Message);

            if (!result.Succeeded)
                Refresh(false);
        }

        void OnProgressChanged()
        {
            Refresh(true);
            tooltip.Refresh();
        }

        void OnInventoryChanged()
        {
            Refresh(false);
            tooltip.Refresh();
        }

        public void HideTooltip()
        {
            tooltip.Hide();
        }

        void ShowTooltip(
            ResearchDefinition definition,
            Vector2 screen_position,
            Camera event_camera)
        {
            tooltip.Show(
                definition,
                application,
                screen_position,
                event_camera);
        }
    }
}
