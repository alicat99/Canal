using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Prototype;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class BuildPanelView : MonoBehaviour
    {
        [SerializeField] UiButtonView resource_tab;
        [SerializeField] UiButtonView production_tab;
        [SerializeField] UiButtonView logistics_tab;
        [SerializeField] UiAnimatedVisibility visibility;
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
        bool initialized;

        public BuildingRotation Rotation { get; private set; }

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

            resource_tab.Button.onClick.AddListener(
                () => SetCategory(BuildingCategory.Resource));
            production_tab.Button.onClick.AddListener(
                () => SetCategory(BuildingCategory.Production));
            logistics_tab.Button.onClick.AddListener(
                () => SetCategory(BuildingCategory.Logistics));
            state.ModeChanged += OnModeChanged;
            state.BuildingSelected += OnBuildingSelected;

            SetCategory(BuildingCategory.Resource);
            OnModeChanged(state.Mode);
        }

        public void ShowPreview(GridPosition tile)
        {
            var definition = state.SelectedBuilding;

            if (state.Mode != PrototypeUiMode.Build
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
                Rotation);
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
            if (state.Mode == PrototypeUiMode.Build
                && state.SelectedBuilding != null)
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

            state.ModeChanged -= OnModeChanged;
            state.BuildingSelected -= OnBuildingSelected;

            if (ghost != null)
            {
                if (Application.isPlaying)
                    Destroy(ghost.gameObject);
                else
                    DestroyImmediate(ghost.gameObject);
            }
        }

        void OnModeChanged(PrototypeUiMode mode)
        {
            visibility.SetVisible(mode == PrototypeUiMode.Build, !initialized);

            if (mode != PrototypeUiMode.Build)
                HidePreview();

            initialized = true;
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

        void SetCategory(BuildingCategory selected_category)
        {
            category = selected_category;
            resource_tab.SetSelected(category == BuildingCategory.Resource);
            production_tab.SetSelected(category == BuildingCategory.Production);
            logistics_tab.SetSelected(category == BuildingCategory.Logistics);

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
                if (definition.Category != category)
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
