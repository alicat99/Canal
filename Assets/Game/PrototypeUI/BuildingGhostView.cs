using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Prototype;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class BuildingGhostView : MonoBehaviour
    {
        public const int CellSortingOrder = 40;
        public const int PortSortingOrder = 41;

        static readonly Color ValidColor =
            new Color(1f, 1f, 1f, 0.68f);
        static readonly Color InvalidColor =
            new Color(1f, 0.16f, 0.14f, 0.78f);

        PrototypeWorldView world_view;
        BuildingPlacementDefinition definition;
        BuildingRotation rotation;
        Transform visual_root;
        SpriteRenderer[] cell_renderers;
        SpriteRenderer[] port_renderers;
        bool is_valid;

        public bool IsVisible => gameObject.activeSelf;
        public bool IsValid => is_valid;
        public int CellCount =>
            cell_renderers == null ? 0 : cell_renderers.Length;
        public int PortCount =>
            port_renderers == null ? 0 : port_renderers.Length;
        public int VisiblePortCount
        {
            get
            {
                if (port_renderers == null)
                    return 0;

                var count = 0;

                foreach (var renderer in port_renderers)
                {
                    if (renderer.gameObject.activeSelf)
                        count++;
                }

                return count;
            }
        }

        public void Initialize(PrototypeWorldView prototype_world_view)
        {
            world_view = prototype_world_view;
            gameObject.SetActive(false);
        }

        public void Show(
            BuildingPlacementDefinition building_definition,
            GridPosition origin,
            BuildingRotation building_rotation,
            bool valid,
            IReadOnlyList<BuildingPortDefinition> active_ports = null)
        {
            var rebuild =
                !ReferenceEquals(definition, building_definition)
                || rotation != building_rotation
                || visual_root == null;

            definition = building_definition;
            rotation = building_rotation;

            if (rebuild)
                Rebuild();

            SetPortVisibility(active_ports ?? definition.Ports);
            transform.position = world_view.GridToWorldPosition(origin);
            SetValidity(valid);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        void Rebuild()
        {
            Clear();
            visual_root = new GameObject("Visuals").transform;
            visual_root.SetParent(transform, false);
            var width = definition.GetWidth(rotation);
            var height = definition.GetHeight(rotation);
            cell_renderers = new SpriteRenderer[width * height];
            var sprite = world_view.GetBuildingSprite(
                definition.Id.Value);
            var cell_index = 0;

            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var cell = CreateSprite(
                    $"Cell {x} {y}",
                    new Vector3(
                        x * world_view.CellSize,
                        y * world_view.CellSize),
                    Vector3.one * world_view.CellSize,
                    sprite,
                    CellSortingOrder);
                cell.transform.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    BuildingAppearance.RotationAngle(rotation));
                cell_renderers[cell_index++] = cell;
            }

            port_renderers =
                new SpriteRenderer[definition.Ports.Count];

            for (var index = 0;
                 index < definition.Ports.Count;
                 index++)
            {
                var port = definition.Ports[index];
                var cell = definition.RotateCellOffset(
                    port.CellOffset,
                    rotation);
                var direction = definition.RotateDirection(
                    port.Direction,
                    rotation);
                var marker = CreateSprite(
                    $"Port {index + 1}",
                    new Vector3(cell.X, cell.Y)
                    * world_view.CellSize
                    + new Vector3(direction.X, direction.Y)
                    * world_view.CellSize
                    * BuildingAppearance.PortMarkerEdgeOffset,
                    Vector3.one
                    * world_view.CellSize
                    * BuildingAppearance.PortMarkerSize,
                    BuildingAppearance.PortMarkerSprite,
                    PortSortingOrder);
                marker.transform.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    BuildingAppearance.DirectionAngle(direction));
                port_renderers[index] = marker;
            }
        }

        void SetValidity(bool valid)
        {
            is_valid = valid;
            var color = valid ? ValidColor : InvalidColor;

            foreach (var renderer in cell_renderers)
                renderer.color = color;

            var port_color = new Color(0f, 0f, 0f, color.a);

            foreach (var renderer in port_renderers)
                renderer.color = port_color;
        }

        void SetPortVisibility(
            IReadOnlyList<BuildingPortDefinition> active_ports)
        {
            for (var index = 0; index < definition.Ports.Count; index++)
            {
                port_renderers[index].gameObject.SetActive(
                    Contains(active_ports, definition.Ports[index]));
            }
        }

        static bool Contains(
            IReadOnlyList<BuildingPortDefinition> ports,
            BuildingPortDefinition candidate)
        {
            foreach (var port in ports)
            {
                if (object.ReferenceEquals(port, candidate))
                    return true;
            }

            return false;
        }

        SpriteRenderer CreateSprite(
            string name,
            Vector3 local_position,
            Vector3 local_scale,
            Sprite sprite,
            int sorting_order)
        {
            var visual = new GameObject(name, typeof(SpriteRenderer));
            visual.transform.SetParent(visual_root, false);
            visual.transform.localPosition = local_position;
            visual.transform.localScale = local_scale;
            var renderer = visual.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sorting_order;
            return renderer;
        }

        void Clear()
        {
            if (visual_root == null)
                return;

            visual_root.gameObject.SetActive(false);

            if (Application.isPlaying)
                Destroy(visual_root.gameObject);
            else
                DestroyImmediate(visual_root.gameObject);

            visual_root = null;
        }
    }
}
