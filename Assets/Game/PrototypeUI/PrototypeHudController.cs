using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Prototype;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Canel.Game.PrototypeUI
{
    public sealed class PrototypeHudController : MonoBehaviour
    {
        public const float RouteCreationVesselAlpha = 0.5f;
        public const float VesselPlacementWorldAlpha = 0.5f;

        [SerializeField] ExportGoalCardView export_goal_card;
        [SerializeField] UiButtonView research_button;
        [SerializeField] ResearchScreenView research_screen;
        [SerializeField] ModeRailView mode_rail;
        [SerializeField] EditPanelView edit_panel;
        [SerializeField] RoutePanelView route_panel;
        [SerializeField] RouteOverlayView route_overlay;
        [SerializeField] RoutePortTooltipView route_port_tooltip;
        [SerializeField] WorldInventoryTooltipView world_inventory_tooltip;
        [SerializeField] CargoRuleModalView cargo_rule_modal;
        [SerializeField] BuildPanelView build_panel;
        [SerializeField] VesselPurchasePanelView vessel_purchase_panel;
        [SerializeField] VesselRouteModalView vessel_route_modal;
        [SerializeField] VesselDestroyConfirmationView
            vessel_destroy_confirmation;
        [SerializeField] WorldInventoryPopupView inventory_popup_prefab;

        PrototypeUiState state;
        PrototypeWorld world;
        PrototypeWorldView world_view;
        Camera world_camera;
        WorldInventoryPopupView inventory_popup;
        VesselPlacementGhostView vessel_placement_ghost;
        RouteDefinition vessel_placement_route;
        VesselPurchaseDefinition vessel_placement_purchase;
        PrototypeTutorialController tutorial_controller;
        PlacementShortcutHintView placement_shortcut_hint;
        GridPosition vessel_placement_tile;
        readonly VesselClickPriority vessel_click_priority = new();
        GridPosition route_drag_tile;
        bool route_drag_active;

        void Start()
        {
            var bootstrap = FindFirstObjectByType<PrototypeBootstrap>();
            var runner = bootstrap.GetComponent<SimulationRunner>();

            world = bootstrap.World;
            world_view = bootstrap.GetComponent<PrototypeWorldView>();
            world_camera = Camera.main;
            state = new PrototypeUiState();
            inventory_popup = Instantiate(inventory_popup_prefab);
            inventory_popup.name = "World Inventory Popup";
            inventory_popup.Initialize(world, world_view, world_camera);
            vessel_route_modal.Initialize(world, world_view, state);
            vessel_destroy_confirmation.Initialize();
            inventory_popup.RouteChangeRequested += OpenVesselRouteModal;
            inventory_popup.ClearCargoRequested += ClearVesselCargo;
            inventory_popup.DestroyRequested += DestroyVessel;
            inventory_popup.DestroyBuildingRequested += DestroyBuilding;
            vessel_route_modal.VesselAssigned += OnVesselAssigned;
            vessel_destroy_confirmation.Confirmed += ExecuteDestroyVessel;
            vessel_placement_ghost = new GameObject(
                    "Vessel Placement Ghost",
                    typeof(VesselPlacementGhostView))
                .GetComponent<VesselPlacementGhostView>();
            vessel_placement_ghost.transform.SetParent(
                world_view.transform,
                false);
            vessel_placement_ghost.Initialize(world_view);
            placement_shortcut_hint = PlacementShortcutHintView.Create(
                transform,
                export_goal_card.GetComponent<UnityEngine.UI.Image>().sprite);

            export_goal_card.Initialize(world, runner);
            research_screen.Initialize(world, runner);
            research_button.Button.onClick.AddListener(OpenResearchScreen);
            mode_rail.Initialize(state);
            route_panel.Initialize(world, state);
            route_overlay.Initialize(world, world_view, state);
            route_port_tooltip.Initialize();
            world_inventory_tooltip.Initialize();
            cargo_rule_modal.Initialize(world, state);
            build_panel.Initialize(world, world_view, state);
            edit_panel.Initialize(state);
            vessel_purchase_panel.Initialize(world);
            route_panel.CreationStarted += OnRouteCreationStarted;
            route_panel.CreationEnded += OnRouteCreationEnded;
            route_panel.DraftStarted += route_overlay.BeginDraft;
            route_panel.DraftChanged += route_overlay.SetDraft;
            route_panel.DraftError += route_overlay.ShowDraftError;
            route_panel.DraftEnded += route_overlay.EndDraft;
            state.ModeChanged += OnModeChanged;
            state.EditTabChanged += OnEditTabChanged;
            state.RouteSelected += OnRouteSelected;
            state.BuildingSelected += OnBuildingSelected;
            route_panel.AddVesselRequested += ToggleVesselPurchasePanel;
            route_panel.ResetRouteRequested += route_panel.BeginReset;
            vessel_purchase_panel.SelectionChanged +=
                OnVesselPurchaseSelected;
            PrototypeUiFont.ApplyTo(gameObject);
            tutorial_controller = gameObject.AddComponent<
                PrototypeTutorialController>();
            tutorial_controller.Initialize(
                world,
                state,
                world_view,
                world_camera,
                export_goal_card,
                research_button,
                research_screen,
                mode_rail,
                edit_panel,
                route_panel,
                build_panel,
                vessel_purchase_panel,
                cargo_rule_modal);
        }

        void OnDestroy()
        {
            if (route_panel != null && route_overlay != null)
            {
                route_panel.DraftStarted -= route_overlay.BeginDraft;
                route_panel.DraftChanged -= route_overlay.SetDraft;
                route_panel.DraftError -= route_overlay.ShowDraftError;
                route_panel.DraftEnded -= route_overlay.EndDraft;
                route_panel.CreationStarted -= OnRouteCreationStarted;
                route_panel.CreationEnded -= OnRouteCreationEnded;
            }

            if (research_button != null)
                research_button.Button.onClick.RemoveListener(OpenResearchScreen);

            if (state != null)
            {
                state.ModeChanged -= OnModeChanged;
                state.EditTabChanged -= OnEditTabChanged;
                state.RouteSelected -= OnRouteSelected;
                state.BuildingSelected -= OnBuildingSelected;
            }

            if (route_panel != null)
            {
                route_panel.AddVesselRequested -=
                    ToggleVesselPurchasePanel;
                route_panel.ResetRouteRequested -=
                    route_panel.BeginReset;
            }

            if (vessel_purchase_panel != null)
            {
                vessel_purchase_panel.SelectionChanged -=
                    OnVesselPurchaseSelected;
            }

            if (world_view != null)
                world_view.SetVesselAlpha(1f);

            if (inventory_popup != null)
            {
                inventory_popup.RouteChangeRequested -=
                    OpenVesselRouteModal;
                inventory_popup.ClearCargoRequested -= ClearVesselCargo;
                inventory_popup.DestroyRequested -= DestroyVessel;
                inventory_popup.DestroyBuildingRequested -= DestroyBuilding;
                Destroy(inventory_popup.gameObject);
            }

            if (vessel_route_modal != null)
                vessel_route_modal.VesselAssigned -= OnVesselAssigned;

            if (vessel_destroy_confirmation != null)
            {
                vessel_destroy_confirmation.Confirmed -=
                    ExecuteDestroyVessel;
            }

            if (vessel_placement_ghost != null)
                Destroy(vessel_placement_ghost.gameObject);
        }

        void Update()
        {
            var keyboard = Keyboard.current;

            if (research_screen.IsVisible)
            {
                if (keyboard != null
                    && keyboard.escapeKey.wasPressedThisFrame)
                {
                    research_screen.Close();
                }

                return;
            }

            if (vessel_destroy_confirmation.IsOpen)
            {
                if (keyboard != null
                    && keyboard.escapeKey.wasPressedThisFrame)
                {
                    vessel_destroy_confirmation.Close();
                }

                return;
            }

            if (keyboard != null
                && keyboard.spaceKey.wasPressedThisFrame
                && !HasFocusedTextInput())
            {
                export_goal_card.TogglePlayback();
            }

            if (vessel_purchase_panel.IsVisible
                && keyboard != null
                && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (vessel_purchase_panel.SelectedPurchase != null)
                    vessel_purchase_panel.ClearSelection();
                else
                    CancelVesselPlacement();
            }

            if (route_panel.IsCreating
                && keyboard != null
                && keyboard.zKey.wasPressedThisFrame)
            {
                route_panel.UndoDraftTile();
            }

            if (state.Mode == PrototypeUiMode.Edit
                && state.IsBuildingTab
                && keyboard != null
                && keyboard.escapeKey.wasPressedThisFrame)
            {
                build_panel.CancelSelection();
            }

            if (state.Mode == PrototypeUiMode.Edit
                && state.IsBuildingTab
                && keyboard != null
                && keyboard.rKey.wasPressedThisFrame)
            {
                build_panel.RotateClockwise();
            }

            var mouse = Mouse.current;

            if (mouse == null)
            {
                build_panel.HidePreview();
                HideVesselPlacementPreview();
                route_port_tooltip.Hide();
                world_inventory_tooltip.Hide();
                return;
            }

            var pointer = mouse.position.ReadValue();
            var pointer_over_ui =
                EventSystem.current != null
                && EventSystem.current.IsPointerOverGameObject();
            var tile = default(GridPosition);
            var has_tile = !pointer_over_ui
                && TryGetPointerTile(pointer, out tile);

            UpdatePortTooltip(pointer, has_tile, tile);
            UpdateWorldInventoryTooltip(
                pointer,
                pointer_over_ui,
                has_tile,
                tile);

            if (state.Mode == PrototypeUiMode.Edit
                && state.IsBuildingTab
                && has_tile)
                build_panel.ShowPreview(tile);
            else
                build_panel.HidePreview();

            if (vessel_placement_route != null
                && vessel_placement_purchase != null
                && !pointer_over_ui)
                ShowVesselPlacementPreview(pointer);
            else
                HideVesselPlacementPreview();

            if (route_panel.IsCreating)
            {
                UpdateRouteDraftDrag(
                    mouse,
                    pointer_over_ui,
                    has_tile,
                    tile);
                return;
            }

            if (!mouse.leftButton.wasPressedThisFrame)
                return;

            if (export_goal_card.IsExpanded
                && !export_goal_card.ContainsScreenPoint(pointer))
            {
                export_goal_card.Collapse();
            }

            if (vessel_placement_route != null)
            {
                if (!pointer_over_ui
                    && vessel_placement_ghost.IsVisible)
                {
                    PlaceVessel();
                }

                return;
            }

            if (state.Mode == PrototypeUiMode.Basic)
            {
                if (pointer_over_ui)
                    return;

                if (has_tile)
                    InspectWorld(pointer, tile);
                else
                    inventory_popup.Close();

                return;
            }

            if (pointer_over_ui || !has_tile)
                return;

            if (state.IsBuildingTab
                && build_panel.IsPlacementActive)
            {
                inventory_popup.Close();
                vessel_route_modal.Close();
                build_panel.PlaceAt(tile);
                return;
            }

            if (TryGetSelectedPortCall(tile, out var port_call))
            {
                inventory_popup.Close();
                route_port_tooltip.Hide();
                cargo_rule_modal.Open(port_call);
                return;
            }

            if (TryInspectWorld(
                    pointer,
                    tile,
                    true))
                return;

            inventory_popup.Close();

            var route = route_overlay.SelectAt(tile);

            if (route != null)
            {
                state.SetEditTab(PrototypeEditTab.Routes);
                state.SelectRoute(route);
            }
            else if (state.EditTab == PrototypeEditTab.Routes)
            {
                state.SelectRoute(null);
            }
        }

        void LateUpdate()
        {
            if (placement_shortcut_hint == null)
                return;

            if (build_panel.IsPlacementActive)
            {
                placement_shortcut_hint.ShowBuilding();
                return;
            }

            if (vessel_placement_route != null
                && vessel_placement_purchase != null)
            {
                placement_shortcut_hint.ShowVessel();
                return;
            }

            placement_shortcut_hint.Hide();
        }

        void UpdatePortTooltip(
            Vector2 pointer,
            bool has_tile,
            GridPosition tile)
        {
            var blocked = state.Mode != PrototypeUiMode.Edit
                || route_panel.IsCreating
                || build_panel.IsPlacementActive
                || vessel_placement_route != null;

            if (blocked
                || !has_tile
                || !TryGetSelectedPortCall(tile, out var port_call))
            {
                route_port_tooltip.Hide();
                return;
            }

            route_port_tooltip.Show(
                port_call,
                world.GameState.GetMaximumCargoCapacity(
                    port_call.Route.Id),
                pointer);
        }

        void UpdateWorldInventoryTooltip(
            Vector2 pointer,
            bool pointer_over_ui,
            bool has_tile,
            GridPosition tile)
        {
            var selected_port_has_priority =
                state.Mode == PrototypeUiMode.Edit
                && has_tile
                && TryGetSelectedPortCall(tile, out _);

            if (selected_port_has_priority
                || IsWorldHoverBlocked(pointer_over_ui)
                || !has_tile)
            {
                world_inventory_tooltip.Hide();
                return;
            }

            var world_position = world_camera.ScreenToWorldPoint(pointer);
            world_position.z = 0f;

            if (world_view.TryGetVesselAtWorld(
                    world_position,
                    out var vessel))
            {
                if (inventory_popup.IsShowingVessel(vessel.InstanceId))
                {
                    world_inventory_tooltip.Hide();
                    return;
                }

                world_inventory_tooltip.Show(
                    vessel.Cargo,
                    world.Items,
                    pointer);
                return;
            }

            var instance_id = world.Map.GetBuilding(tile);

            if (instance_id != null
                && world.GameState.TryGetBuilding(
                    instance_id,
                    out var building)
                && !inventory_popup.IsShowingBuilding(instance_id))
            {
                world_inventory_tooltip.Show(
                    building.Inventory,
                    world.Items,
                    pointer);
                return;
            }

            world_inventory_tooltip.Hide();
        }

        bool IsWorldHoverBlocked(bool pointer_over_ui)
        {
            return WorldHoverPolicy.IsBlocked(
                pointer_over_ui,
                route_panel.IsEditing,
                build_panel.IsPlacementActive,
                vessel_placement_route != null,
                vessel_purchase_panel.IsVisible,
                vessel_route_modal.IsVisible,
                cargo_rule_modal.IsVisible);
        }

        static bool HasFocusedTextInput()
        {
            var selected = EventSystem.current == null
                ? null
                : EventSystem.current.currentSelectedGameObject;
            var input = selected == null
                ? null
                : selected.GetComponentInParent<TMP_InputField>();
            return input != null
                && input.isActiveAndEnabled
                && input.isFocused;
        }

        bool TryGetSelectedPortCall(
            GridPosition tile,
            out Canel.Game.Logistics.RoutePortCall selected_call)
        {
            var route = state.SelectedRoute;

            if (route != null)
            {
                foreach (var port_call in world.PortCalls)
                {
                    if (port_call.Route.Id.Equals(route.Id)
                        && port_call.Port.DockingTile.Equals(tile))
                    {
                        selected_call = port_call;
                        return true;
                    }
                }
            }

            selected_call = null;
            return false;
        }

        bool TryInspectWorld(
            Vector2 pointer,
            GridPosition tile,
            bool use_vessel_click_priority)
        {
            var world_position =
                world_camera.ScreenToWorldPoint(pointer);
            world_position.z = 0f;

            if (world_view.TryGetVesselAtWorld(
                    world_position,
                    out var vessel))
            {
                if (!use_vessel_click_priority
                    || vessel_click_priority.ShouldOpenVessel(
                        vessel.InstanceId))
                {
                    if (inventory_popup.IsShowingVessel(vessel.InstanceId))
                    {
                        inventory_popup.Close();
                        vessel_click_priority.Reset();
                        return true;
                    }

                    inventory_popup.OpenVessel(vessel);
                    return true;
                }
            }
            else if (use_vessel_click_priority)
            {
                vessel_click_priority.ShouldOpenVessel(null);
            }

            var instance_id = world.Map.GetBuilding(tile);

            if (instance_id == null)
                return false;

            foreach (var building in world.GameState.Buildings)
            {
                if (building.InstanceId != instance_id)
                    continue;

                if (inventory_popup.IsShowingBuilding(instance_id))
                {
                    inventory_popup.Close();
                    return true;
                }

                inventory_popup.OpenBuilding(
                    building,
                    world_view.GetBuildingPopupAnchor(instance_id));
                return true;
            }

            return false;
        }

        bool TryGetPointerTile(
            Vector2 pointer,
            out GridPosition tile)
        {
            var world_position =
                world_camera.ScreenToWorldPoint(pointer);
            return world_view.TryWorldToGrid(
                world_position,
                out tile);
        }

        void UpdateRouteDraftDrag(
            Mouse mouse,
            bool pointer_over_ui,
            bool has_tile,
            GridPosition tile)
        {
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                route_drag_active = false;
                return;
            }

            if (!mouse.leftButton.isPressed
                || pointer_over_ui
                || !has_tile)
            {
                return;
            }

            if (!route_drag_active)
            {
                if (!mouse.leftButton.wasPressedThisFrame)
                    return;

                route_drag_active = true;
                route_drag_tile = tile;
                route_panel.AddDraftTile(tile);
                return;
            }

            if (route_drag_tile.Equals(tile))
                return;

            route_drag_tile = RouteDraftDrag.StepToward(
                route_drag_tile,
                tile);
            route_panel.AddDraftTile(route_drag_tile);
        }

        void InspectWorld(Vector2 pointer, GridPosition tile)
        {
            world_inventory_tooltip.Hide();

            if (!TryInspectWorld(pointer, tile, false))
                inventory_popup.Close();
        }

        void OnModeChanged(PrototypeUiMode _)
        {
            CancelVesselPlacement();
            vessel_click_priority.Reset();
            inventory_popup.Close();
            vessel_route_modal.Close();
            cargo_rule_modal.Close();
            route_port_tooltip.Hide();
            world_inventory_tooltip.Hide();
        }

        void OpenResearchScreen()
        {
            route_panel.CancelEditing();
            CancelVesselPlacement();
            build_panel.CancelSelection();
            vessel_click_priority.Reset();
            inventory_popup.Close();
            vessel_route_modal.Close();
            cargo_rule_modal.Close();
            route_port_tooltip.Hide();
            world_inventory_tooltip.Hide();
            research_screen.Open();
        }

        void OnEditTabChanged(PrototypeEditTab tab)
        {
            vessel_click_priority.Reset();
            cargo_rule_modal.Close();
            route_port_tooltip.Hide();
            world_inventory_tooltip.Hide();

            if (tab != PrototypeEditTab.Routes)
                CancelVesselPlacement();
        }

        void OnBuildingSelected(BuildingPlacementDefinition definition)
        {
            if (definition == null)
                return;

            inventory_popup.Close();
            vessel_route_modal.Close();
            cargo_rule_modal.Close();
            vessel_click_priority.Reset();
            world_inventory_tooltip.Hide();
        }

        void OnRouteSelected(RouteDefinition route)
        {
            if (vessel_placement_route == null
                && !vessel_purchase_panel.IsVisible)
            {
                return;
            }

            if (route != null
                && vessel_purchase_panel.Route != null
                && route.Id.Equals(vessel_purchase_panel.Route.Id))
            {
                return;
            }

            CancelVesselPlacement();
        }

        void ToggleVesselPurchasePanel(RouteDefinition route)
        {
            if (vessel_purchase_panel.IsVisible
                && vessel_purchase_panel.Route != null
                && vessel_purchase_panel.Route.Id.Equals(route.Id))
            {
                CancelVesselPlacement();
                return;
            }

            CancelVesselPlacement();
            inventory_popup.Close();
            cargo_rule_modal.Close();
            vessel_click_priority.Reset();
            world_inventory_tooltip.Hide();
            edit_panel.SetSuppressed(true);
            mode_rail.SetVisible(false);
            vessel_purchase_panel.Open(route);
        }

        void OnVesselPurchaseSelected(
            VesselPurchaseDefinition purchase)
        {
            vessel_placement_purchase = purchase;
            vessel_placement_route = purchase == null
                ? null
                : vessel_purchase_panel.Route;
            HideVesselPlacementPreview();
            world_view.SetVesselAlpha(
                purchase == null
                    ? 1f
                    : VesselPlacementWorldAlpha);

            if (purchase != null)
            {
                route_panel.SetStatus(
                    "선박을 배치할 위치를 클릭하세요. ESC: 선택 취소");
            }
        }

        void ShowVesselPlacementPreview(Vector2 pointer)
        {
            var world_position =
                world_camera.ScreenToWorldPoint(pointer);
            var grid_position = new Vector2(
                world_position.x / world_view.CellSize,
                world_position.y / world_view.CellSize);
            vessel_placement_tile = RouteTileSnap.FindNearest(
                vessel_placement_route,
                grid_position);
            var validation = AddVesselCommand.Validate(
                world.GameState,
                vessel_placement_route.Id,
                vessel_placement_purchase.Id,
                vessel_placement_tile);
            vessel_placement_ghost.Show(
                vessel_placement_tile,
                validation.Succeeded);
        }

        void HideVesselPlacementPreview()
        {
            if (vessel_placement_ghost != null)
                vessel_placement_ghost.Hide();
        }

        void PlaceVessel()
        {
            var result = world.Application.Execute(
                new AddVesselCommand(
                    vessel_placement_route.Id.Value,
                    vessel_placement_purchase.Id.Value,
                    vessel_placement_tile));
            route_panel.SetStatus(result.Message);

            if (!result.Succeeded)
                return;

            world_view.RefreshVessels();
            state.NotifyVesselsChanged();
            vessel_purchase_panel.RefreshAfterPurchase();
            world_view.SetVesselAlpha(VesselPlacementWorldAlpha);
        }

        void CancelVesselPlacement()
        {
            vessel_placement_route = null;
            vessel_placement_purchase = null;
            HideVesselPlacementPreview();
            world_view?.SetVesselAlpha(1f);

            if (vessel_purchase_panel != null)
                vessel_purchase_panel.Close();

            if (edit_panel != null)
                edit_panel.SetSuppressed(false);

            if (mode_rail != null)
                mode_rail.SetVisible(true);
        }

        void OpenVesselRouteModal(VesselState vessel)
        {
            inventory_popup.Close();
            vessel_route_modal.Open(vessel);
        }

        void OnVesselAssigned(VesselState vessel)
        {
            inventory_popup.OpenVessel(vessel);
        }

        void DestroyVessel(VesselState vessel)
        {
            if (!VesselDestroyWarningState.IsAcknowledged)
            {
                inventory_popup.Close();
                vessel_destroy_confirmation.Open(vessel);
                return;
            }

            ExecuteDestroyVessel(vessel);
        }

        void ClearVesselCargo(VesselState vessel)
        {
            var result = world.Application.Execute(
                new ClearVesselCargoCommand(vessel.InstanceId));
            route_panel.SetStatus(result.Message);

            if (result.Succeeded)
                inventory_popup.RefreshNow();
        }

        void ExecuteDestroyVessel(VesselState vessel)
        {
            var result = world.Application.Execute(
                new DestroyVesselCommand(vessel.InstanceId));
            route_panel.SetStatus(result.Message);

            if (!result.Succeeded)
                return;

            inventory_popup.Close();
            world_view.RefreshVessels();
            state.NotifyVesselsChanged();
        }

        void DestroyBuilding(PlacedBuilding building)
        {
            var result = world.Application.Execute(
                new DestroyBuildingCommand(building.InstanceId));

            if (!result.Succeeded)
            {
                inventory_popup.SetBuildingStatus(result.Message);
                return;
            }

            inventory_popup.Close();
            world_view.RefreshBuildings();
            state.NotifyRoutesChanged();
        }

        void OnRouteCreationStarted()
        {
            route_drag_active = false;
            CancelVesselPlacement();
            inventory_popup.Close();
            vessel_route_modal.Close();
            cargo_rule_modal.Close();
            vessel_destroy_confirmation.Close();
            world_inventory_tooltip.Hide();
            edit_panel.SetSuppressed(true);
            mode_rail.SetVisible(false);
            world_view.SetVesselAlpha(RouteCreationVesselAlpha);
            route_overlay.SetCreationGridVisible(true);
        }

        void OnRouteCreationEnded()
        {
            route_drag_active = false;
            edit_panel.SetSuppressed(false);
            mode_rail.SetVisible(true);
            world_view.SetVesselAlpha(1f);
            route_overlay.SetCreationGridVisible(false);
        }
    }
}
