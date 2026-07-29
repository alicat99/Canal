using Canel.Game.GridMap;
using Canel.Game.Prototype;
using Canel.Game.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Canel.Game.PrototypeUI
{
    public sealed class PrototypeHudController : MonoBehaviour
    {
        public const float RouteCreationVesselAlpha = 0.5f;

        [SerializeField] ExportGoalCardView export_goal_card;
        [SerializeField] ModeRailView mode_rail;
        [SerializeField] RoutePanelView route_panel;
        [SerializeField] RouteOverlayView route_overlay;
        [SerializeField] RouteStopPanelView route_stop_panel;
        [SerializeField] CargoRuleModalView cargo_rule_modal;
        [SerializeField] BuildPanelView build_panel;
        [SerializeField] WorldInventoryPopupView inventory_popup_prefab;

        PrototypeUiState state;
        PrototypeWorld world;
        PrototypeWorldView world_view;
        Camera world_camera;
        WorldInventoryPopupView inventory_popup;
        readonly VesselClickPriority vessel_click_priority = new();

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

            export_goal_card.Initialize(world, runner);
            mode_rail.Initialize(state);
            route_panel.Initialize(world, state);
            route_overlay.Initialize(world, world_view, state);
            cargo_rule_modal.Initialize(world, state);
            route_stop_panel.Initialize(world, state);
            build_panel.Initialize(world, world_view, state);
            route_panel.CreationStarted += OnRouteCreationStarted;
            route_panel.CreationEnded += OnRouteCreationEnded;
            route_panel.DraftStarted += route_overlay.BeginDraft;
            route_panel.DraftChanged += route_overlay.SetDraft;
            route_panel.DraftEnded += route_overlay.EndDraft;
            state.ModeChanged += OnModeChanged;
            PrototypeUiFont.ApplyTo(gameObject);
        }

        void OnDestroy()
        {
            if (route_panel != null && route_overlay != null)
            {
                route_panel.DraftStarted -= route_overlay.BeginDraft;
                route_panel.DraftChanged -= route_overlay.SetDraft;
                route_panel.DraftEnded -= route_overlay.EndDraft;
                route_panel.CreationStarted -= OnRouteCreationStarted;
                route_panel.CreationEnded -= OnRouteCreationEnded;
            }

            if (state != null)
                state.ModeChanged -= OnModeChanged;

            if (world_view != null)
                world_view.SetVesselAlpha(1f);

            if (inventory_popup != null)
                Destroy(inventory_popup.gameObject);
        }

        void Update()
        {
            var keyboard = Keyboard.current;

            if (route_panel.IsCreating
                && keyboard != null
                && keyboard.zKey.wasPressedThisFrame)
            {
                route_panel.UndoDraftTile();
            }

            if (state.Mode == PrototypeUiMode.Build
                && keyboard != null
                && keyboard.escapeKey.wasPressedThisFrame)
            {
                build_panel.CancelSelection();
            }

            if (state.Mode == PrototypeUiMode.Build
                && keyboard != null
                && keyboard.rKey.wasPressedThisFrame)
            {
                build_panel.RotateClockwise();
            }

            var mouse = Mouse.current;

            if (mouse == null)
            {
                build_panel.HidePreview();
                return;
            }

            var pointer = mouse.position.ReadValue();
            var pointer_over_ui =
                EventSystem.current != null
                && EventSystem.current.IsPointerOverGameObject();
            var tile = default(GridPosition);
            var has_tile = !pointer_over_ui
                && TryGetPointerTile(pointer, out tile);

            if (state.Mode == PrototypeUiMode.Build && has_tile)
                build_panel.ShowPreview(tile);
            else
                build_panel.HidePreview();

            if (!mouse.leftButton.wasPressedThisFrame)
                return;

            if (export_goal_card.IsExpanded
                && !export_goal_card.ContainsScreenPoint(pointer))
            {
                export_goal_card.Collapse();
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

            if (state.Mode == PrototypeUiMode.Routes)
            {
                if (route_panel.IsCreating)
                {
                    route_panel.AddDraftTile(tile);
                    return;
                }

                var world_position =
                    world_camera.ScreenToWorldPoint(pointer);
                world_position.z = 0f;
                var vessel_id = world_view.TryGetVesselAtWorld(
                    world_position,
                    out var vessel)
                    ? vessel.InstanceId
                    : null;

                if (vessel_click_priority.ShouldOpenVessel(vessel_id))
                {
                    inventory_popup.OpenVessel(vessel);
                    return;
                }

                inventory_popup.Close();
                route_overlay.SelectAt(tile);
                return;
            }

            build_panel.PlaceAt(tile);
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

        void InspectWorld(Vector2 pointer, GridPosition tile)
        {
            var world_position =
                world_camera.ScreenToWorldPoint(pointer);
            world_position.z = 0f;

            if (world_view.TryGetVesselAtWorld(
                    world_position,
                    out var vessel))
            {
                inventory_popup.OpenVessel(vessel);
                return;
            }

            var instance_id = world.Map.GetBuilding(tile);

            if (instance_id != null)
            {
                foreach (var building in world.GameState.Buildings)
                {
                    if (building.InstanceId != instance_id)
                        continue;

                    inventory_popup.OpenBuilding(
                        building,
                        world_view.GetBuildingPopupAnchor(instance_id));
                    return;
                }
            }

            inventory_popup.Close();
        }

        void OnModeChanged(PrototypeUiMode _)
        {
            vessel_click_priority.Reset();
            inventory_popup.Close();
        }

        void OnRouteCreationStarted()
        {
            world_view.SetVesselAlpha(RouteCreationVesselAlpha);
            route_overlay.SetCreationGridVisible(true);
        }

        void OnRouteCreationEnded()
        {
            world_view.SetVesselAlpha(1f);
            route_overlay.SetCreationGridVisible(false);
        }
    }
}
