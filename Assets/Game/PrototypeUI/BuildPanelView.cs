using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Prototype;
using Canel.Game.Simulation;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class BuildPanelView : MonoBehaviour
    {
        [SerializeField] RectTransform building_grid;
        [SerializeField] BuildingCardView building_card_prefab;
        [SerializeField] BuildingDetailPanelView detail_panel;
        [SerializeField] TMP_Text status;

        readonly List<BuildingCardView> cards = new();

        PrototypeWorld world;
        PrototypeWorldView world_view;
        PrototypeUiState state;
        BuildingGhostView ghost;
        GridPosition preview_tile;
        BuildingCategory category;
        bool has_preview;

        public BuildingRotation Rotation { get; private set; }
        public bool IsPlacementActive => state.SelectedBuilding != null;

        public RectTransform FindBuildingCard(DefinitionId definition_id)
        {
            foreach (var card in cards)
            {
                if (card.Definition.Id.Equals(definition_id))
                    return (RectTransform)card.transform;
            }

            return null;
        }

        public void Initialize(
            PrototypeWorld prototype_world,
            PrototypeWorldView prototype_world_view,
            PrototypeUiState ui_state)
        {
            world = prototype_world;
            world_view = prototype_world_view;
            state = ui_state;
            ghost = new GameObject(
                    "Building Placement Ghost",
                    typeof(BuildingGhostView))
                .GetComponent<BuildingGhostView>();
            ghost.transform.SetParent(world_view.transform, false);
            ghost.Initialize(world_view);
            detail_panel.Initialize(world, world_view);

            state.BuildingSelected += OnBuildingSelected;
            world.Research.Progress.Changed += RebuildGrid;

            SetCategory(BuildingCategory.Resource);
        }

        public void ShowPreview(GridPosition tile)
        {
            var definition = state.SelectedBuilding;

            if (state.Mode != PrototypeUiMode.Edit
                || !state.IsBuildingTab
                || definition == null)
            {
                HidePreview();
                return;
            }

            preview_tile = tile;
            has_preview = true;
            var validation = BuildingPlacementValidator.Validate(
                world.Map,
                definition,
                tile,
                Rotation,
                world.GameState.Ports);
            var active_ports = BuildingPlacementValidator.ResolveActivePorts(
                world.Map,
                definition,
                tile,
                Rotation,
                world.GameState.Ports);
            ghost.Show(
                definition,
                tile,
                Rotation,
                validation.Succeeded,
                active_ports);
        }

        public void HidePreview()
        {
            has_preview = false;

            if (ghost != null)
                ghost.Hide();
        }

        public void RotateClockwise()
        {
            if (state.SelectedBuilding == null)
                return;

            Rotation = (BuildingRotation)(
                ((int)Rotation + 1) % 4);
            UpdateStatus();

            if (has_preview)
                ShowPreview(preview_tile);
        }

        public void CancelSelection()
        {
            if (state.SelectedBuilding != null)
            {
                state.SelectBuilding(null);
            }
        }

        public void PlaceAt(GridPosition tile)
        {
            var definition = state.SelectedBuilding;

            if (definition == null)
            {
                status.text = "먼저 건물을 선택하세요.";
                return;
            }

            var instance_id = CreateBuildingInstanceId(definition);
            var result = world.Application.Execute(
                new BuildBuildingCommand(
                    instance_id,
                    definition.Id.Value,
                    tile,
                    Rotation));
            status.text = result.Message;

            if (result.Succeeded)
            {
                world_view.RefreshBuildings();
                state.NotifyRoutesChanged();
                detail_panel.Refresh();
                ShowPreview(tile);
            }
        }

        void OnDestroy()
        {
            if (state == null)
                return;

            state.BuildingSelected -= OnBuildingSelected;
            world.Research.Progress.Changed -= RebuildGrid;

            if (ghost != null)
            {
                if (Application.isPlaying)
                    Destroy(ghost.gameObject);
                else
                    DestroyImmediate(ghost.gameObject);
            }
        }

        void OnBuildingSelected(BuildingPlacementDefinition definition)
        {
            Rotation = BuildingRotation.Degrees0;
            HidePreview();
            UpdateStatus();

            if (definition == null)
                detail_panel.Hide();
            else
                detail_panel.Show(definition);

            RebuildGrid();
        }

        void UpdateStatus()
        {
            var definition = state.SelectedBuilding;
            status.text = definition == null
                ? "건물을 선택하세요."
                : $"{definition.DisplayName} 선택 / R: 회전 / 맵 타일을 클릭해 배치";
        }

        public void SetCategory(BuildingCategory selected_category)
        {
            category = selected_category;

            if (state.SelectedBuilding != null
                && state.SelectedBuilding.Category != category)
            {
                state.SelectBuilding(null);
                return;
            }

            RebuildGrid();
        }

        void RebuildGrid()
        {
            foreach (var card in cards)
            {
                if (Application.isPlaying)
                    Destroy(card.gameObject);
                else
                    DestroyImmediate(card.gameObject);
            }

            cards.Clear();
            var index = 0;

            foreach (var definition in world.GameState.BuildingDefinitions)
            {
                if (definition.Category != category
                    || !world.GameState.Progression.IsBuildingUnlocked(
                        definition.Id))
                    continue;

                var card = Instantiate(building_card_prefab, building_grid);
                var rect = (RectTransform)card.transform;
                var column = index % 2;
                var row = index / 2;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(column * 152f, -row * 106f);
                card.gameObject.SetActive(true);
                PrototypeUiFont.ApplyTo(card.gameObject);
                card.Bind(
                    definition,
                    CategoryColor(definition.Category),
                    state.SelectedBuilding != null
                        && state.SelectedBuilding.Id.Equals(definition.Id),
                    ToggleBuildingSelection);
                cards.Add(card);
                index++;
            }
        }

        void ToggleBuildingSelection(
            BuildingPlacementDefinition definition)
        {
            state.SelectBuilding(
                object.ReferenceEquals(state.SelectedBuilding, definition)
                    ? null
                    : definition);
        }

        string CreateBuildingInstanceId(
            BuildingPlacementDefinition definition)
        {
            var sequence = world.GameState.Buildings.Count + 1;
            var instance_id = $"{definition.Id.Value}-{sequence}";

            while (world.GameState.TryGetBuilding(instance_id, out _))
            {
                sequence++;
                instance_id = $"{definition.Id.Value}-{sequence}";
            }

            return instance_id;
        }

        static Color CategoryColor(BuildingCategory building_category)
        {
            switch (building_category)
            {
                case BuildingCategory.Production:
                    return PrototypeUiPalette.Coral;
                case BuildingCategory.Logistics:
                    return PrototypeUiPalette.Teal;
                default:
                    return PrototypeUiPalette.Gold;
            }
        }
    }
}
