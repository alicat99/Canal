using System;
using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Prototype;
using Canel.Game.Routes;
using Canel.Game.Simulation;

namespace Canel.Game.PrototypeUI
{
    public sealed class PrototypeTutorialFlow : IDisposable
    {
        static readonly DefinitionId MineId = new DefinitionId("mine");
        static readonly DefinitionId ExportPortId =
            new DefinitionId("export_port");
        static readonly DefinitionId WarehouseId = new DefinitionId("warehouse");
        static readonly DefinitionId CopperId = new DefinitionId("copper_ore");
        static readonly DefinitionId CoalId = new DefinitionId("coal");

        readonly PrototypeWorld world;
        readonly PrototypeUiState state;
        readonly Dictionary<string, int> warehouse_visits = new();
        readonly List<GridPosition> copper_targets = new();
        readonly List<GridPosition> visible_copper_targets = new();
        readonly List<GridPosition> copper_route_guide_ports = new();

        bool welcome_acknowledged;
        bool camera_controls_acknowledged;
        bool camera_pan_used;
        bool camera_zoom_used;
        bool goal_card_introduction_acknowledged;
        bool warehouse_explanation_acknowledged;
        bool warehouse_research_screen_closed;
        bool final_research_screen_closed;
        bool condition_guidance_completed;
        bool export_introduction_acknowledged;
        bool first_export_round_advance_acknowledged;

        public PrototypeTutorialFlow(
            PrototypeWorld prototype_world,
            PrototypeUiState ui_state)
        {
            world = prototype_world;
            state = ui_state;
            FindCopperTargets();
            world.PortService.PortVisited += OnPortVisited;
            world.Research.Progress.Changed += Refresh;
            world.PlayerInventory.Changed += Refresh;
            state.ModeChanged += OnModeChanged;
            state.EditTabChanged += OnEditTabChanged;
            state.BuildingSelected += OnBuildingSelected;
            state.RoutesChanged += Refresh;
            state.VesselsChanged += Refresh;
            state.CargoRulesChanged += Refresh;
            Refresh();
        }

        public PrototypeTutorialStep Step { get; private set; }
        public IReadOnlyList<GridPosition> CopperTargets =>
            visible_copper_targets;
        public IReadOnlyList<GridPosition> CopperRouteGuidePorts =>
            copper_route_guide_ports;
        public RouteDefinition CopperRoute { get; private set; }
        public RoutePortCall TargetWarehousePort { get; private set; }
        public bool CanAcknowledgeCameraControls =>
            camera_pan_used && camera_zoom_used;

        public event Action<PrototypeTutorialStep> StepChanged;
        public event Action<string> GoalCelebrationRequested;

        public void Dispose()
        {
            world.PortService.PortVisited -= OnPortVisited;
            world.Research.Progress.Changed -= Refresh;
            world.PlayerInventory.Changed -= Refresh;
            state.ModeChanged -= OnModeChanged;
            state.EditTabChanged -= OnEditTabChanged;
            state.BuildingSelected -= OnBuildingSelected;
            state.RoutesChanged -= Refresh;
            state.VesselsChanged -= Refresh;
            state.CargoRulesChanged -= Refresh;
        }

        public void Refresh()
        {
            RefreshVisibleCopperTargets();

            if (!welcome_acknowledged)
            {
                SetStep(PrototypeTutorialStep.Welcome);
                return;
            }

            if (!camera_controls_acknowledged)
            {
                SetStep(PrototypeTutorialStep.CameraControls);
                return;
            }

            if (world.Campaign.Phase == PrototypeCampaignPhase.Exports)
            {
                if (!export_introduction_acknowledged)
                {
                    SetStep(PrototypeTutorialStep.FirstExportIntroduction);
                    return;
                }

                SetStep(
                    world.Exports.CompletedOrderCount > 0
                    && !first_export_round_advance_acknowledged
                        ? PrototypeTutorialStep.FirstExportRoundAdvance
                        : PrototypeTutorialStep.Finished);
                return;
            }

            if (Step == PrototypeTutorialStep.EditWarehousePort)
            {
                if (TargetWarehousePort != null
                    && HasUnloadRule(TargetWarehousePort, CoalId))
                {
                    condition_guidance_completed = true;
                    SetStep(PrototypeTutorialStep.Finished);
                }

                return;
            }

            if (!goal_card_introduction_acknowledged)
            {
                SetStep(PrototypeTutorialStep.GoalCardIntroduction);
                return;
            }

            if (world.Research.Progress.IsCompleted(
                    PrototypeCampaignProgression.WarehouseResearchId))
            {
                RefreshAfterWarehouseResearch();
                return;
            }

            if (world.Research.CanAfford(
                    PrototypeCampaignProgression.WarehouseResearchId))
            {
                SetStep(PrototypeTutorialStep.ResearchWarehouse);
                return;
            }

            var copper_mines = FindCopperMines();

            if (copper_mines.Count == 0)
            {
                RefreshMineConstructionGuide();
                return;
            }

            var can_advance_from_mines = copper_mines.Count >= 2
                || state.Mode == PrototypeUiMode.Edit
                && state.EditTab == PrototypeEditTab.Routes;

            if (!can_advance_from_mines)
            {
                RefreshMineConstructionGuide();
                return;
            }

            RefreshCopperRouteGuidePorts(copper_mines);
            CopperRoute = FindCopperRoute(copper_mines);

            if (CopperRoute == null)
            {
                SetStep(PrototypeTutorialStep.CreateCopperRoute);
                return;
            }

            if (!HasVessel(CopperRoute))
            {
                SetStep(PrototypeTutorialStep.AddVessel);
                return;
            }

            SetStep(PrototypeTutorialStep.GatherWarehouseResearch);
        }

        public void Acknowledge()
        {
            if (Step == PrototypeTutorialStep.Welcome)
            {
                welcome_acknowledged = true;
                Refresh();
                return;
            }

            if (Step == PrototypeTutorialStep.GoalCardIntroduction)
            {
                goal_card_introduction_acknowledged = true;
                Refresh();
                return;
            }

            if (Step == PrototypeTutorialStep.FirstExportIntroduction)
            {
                export_introduction_acknowledged = true;
                Refresh();
                return;
            }

            if (Step == PrototypeTutorialStep.FirstExportRoundAdvance)
            {
                first_export_round_advance_acknowledged = true;
                Refresh();
                return;
            }

            if (Step != PrototypeTutorialStep.WarehouseExplanation)
                return;

            warehouse_explanation_acknowledged = true;
            Refresh();
        }

        public void NotifyCameraNavigationUsed(bool panned, bool zoomed)
        {
            if (Step != PrototypeTutorialStep.CameraControls)
                return;

            camera_pan_used |= panned;
            camera_zoom_used |= zoomed;

            if (CanAcknowledgeCameraControls)
                camera_controls_acknowledged = true;

            Refresh();
        }

        public void AcknowledgeCameraControlsAfterTimeout()
        {
            if (Step != PrototypeTutorialStep.CameraControls)
                return;

            camera_controls_acknowledged = true;
            Refresh();
        }

        public void NotifyResearchScreenClosed()
        {
            if (world.Campaign.Phase == PrototypeCampaignPhase.Exports)
            {
                if (final_research_screen_closed)
                    return;

                final_research_screen_closed = true;
                Refresh();
                GoalCelebrationRequested?.Invoke("연구 완료");
                return;
            }

            if (!warehouse_explanation_acknowledged
                || world.Campaign.Phase
                    != PrototypeCampaignPhase.SmelterResearch)
            {
                return;
            }

            if (warehouse_research_screen_closed)
                return;

            warehouse_research_screen_closed = true;
            Refresh();
            GoalCelebrationRequested?.Invoke("연구 완료");
        }

        void RefreshAfterWarehouseResearch()
        {
            if (!warehouse_explanation_acknowledged)
            {
                SetStep(PrototypeTutorialStep.WarehouseExplanation);
                return;
            }

            if (!warehouse_research_screen_closed)
            {
                SetStep(PrototypeTutorialStep.WaitingForResearchClose);
                return;
            }

            if (condition_guidance_completed)
            {
                SetStep(PrototypeTutorialStep.Finished);
                return;
            }

            SetStep(PrototypeTutorialStep.SmelterGoal);
        }

        void RefreshMineConstructionGuide()
        {
            if (state.Mode != PrototypeUiMode.Edit)
            {
                SetStep(PrototypeTutorialStep.OpenEditMode);
                return;
            }

            if (state.EditTab != PrototypeEditTab.Resource)
            {
                SetStep(PrototypeTutorialStep.SelectResourceTab);
                return;
            }

            if (state.SelectedBuilding == null
                || !state.SelectedBuilding.Id.Equals(MineId))
            {
                SetStep(PrototypeTutorialStep.SelectMine);
                return;
            }

            SetStep(PrototypeTutorialStep.BuildCopperMine);
        }

        void OnPortVisited(VesselState vessel, RoutePortCall port_call)
        {
            if (Step != PrototypeTutorialStep.SmelterGoal
                || vessel.Cargo.GetQuantity(CoalId) == 0
                || HasUnloadRule(port_call, CoalId)
                || FindBuilding(port_call.Port, WarehouseId) == null
                || !RouteHasMineForResource(port_call.Route, CoalId))
            {
                return;
            }

            warehouse_visits.TryGetValue(
                port_call.Port.InstanceId,
                out var visit_count);
            visit_count++;
            warehouse_visits[port_call.Port.InstanceId] = visit_count;

            if (visit_count < 2)
                return;

            TargetWarehousePort = port_call;
            SetStep(PrototypeTutorialStep.EditWarehousePort);
        }

        List<PlacedBuilding> FindCopperMines()
        {
            var mines = new List<PlacedBuilding>();

            foreach (var building in world.GameState.Buildings)
            {
                if (building.Definition.Id.Equals(MineId)
                    && world.Map.GetResource(building.Origin).HasValue
                    && world.Map.GetResource(building.Origin).Value.Equals(CopperId))
                {
                    mines.Add(building);
                }
            }

            var export_origin = FindBuilding(ExportPortId).Origin;
            mines.Sort((left, right) =>
                DistanceSquared(left.Origin, export_origin).CompareTo(
                    DistanceSquared(right.Origin, export_origin)));
            return mines;
        }

        void RefreshCopperRouteGuidePorts(
            IReadOnlyList<PlacedBuilding> copper_mines)
        {
            copper_route_guide_ports.Clear();
            AddFirstPort(FindBuilding(ExportPortId));

            var mine_count = Math.Min(2, copper_mines.Count);

            for (var index = 0; index < mine_count; index++)
                AddFirstPort(copper_mines[index]);
        }

        void AddFirstPort(PlacedBuilding building)
        {
            if (building.Ports.Count > 0)
                copper_route_guide_ports.Add(building.Ports[0].DockingTile);
        }

        PlacedBuilding FindBuilding(DefinitionId definition_id)
        {
            foreach (var building in world.GameState.Buildings)
            {
                if (building.Definition.Id.Equals(definition_id))
                    return building;
            }

            return null;
        }

        RouteDefinition FindCopperRoute(
            IReadOnlyList<PlacedBuilding> copper_mines)
        {
            foreach (var route in world.Routes)
            {
                if (!RouteContainsBuilding(
                        route,
                        world.GameState.Buildings[0]))
                {
                    continue;
                }

                foreach (var copper_mine in copper_mines)
                {
                    if (RouteContainsBuilding(route, copper_mine))
                        return route;
                }
            }

            return null;
        }

        bool RouteHasMineForResource(
            RouteDefinition route,
            DefinitionId resource_id)
        {
            foreach (var port_call in world.PortCalls)
            {
                if (!port_call.Route.Id.Equals(route.Id))
                    continue;

                var building = FindBuilding(port_call.Port, MineId);

                if (building != null
                    && world.Map.GetResource(building.Origin).HasValue
                    && world.Map.GetResource(building.Origin).Value.Equals(
                        resource_id))
                {
                    return true;
                }
            }

            return false;
        }

        bool RouteContainsBuilding(
            RouteDefinition route,
            PlacedBuilding building)
        {
            foreach (var port_call in world.PortCalls)
            {
                if (!port_call.Route.Id.Equals(route.Id))
                    continue;

                foreach (var port in building.Ports)
                {
                    if (port.InstanceId == port_call.Port.InstanceId)
                        return true;
                }
            }

            return false;
        }

        PlacedBuilding FindBuilding(
            PortState port,
            DefinitionId definition_id)
        {
            foreach (var building in world.GameState.Buildings)
            {
                if (!building.Definition.Id.Equals(definition_id))
                    continue;

                foreach (var building_port in building.Ports)
                {
                    if (building_port.InstanceId == port.InstanceId)
                        return building;
                }
            }

            return null;
        }

        static bool HasUnloadRule(
            RoutePortCall port_call,
            DefinitionId item_id)
        {
            foreach (var rule in port_call.CargoRules)
            {
                if (rule.Operation == CargoOperation.Unload
                    && (rule.AppliesToAllItems
                        || rule.ItemId.Equals(item_id)))
                {
                    return true;
                }
            }

            return false;
        }

        bool HasVessel(RouteDefinition route)
        {
            foreach (var vessel in world.Vessels)
            {
                if (vessel.HasRoute
                    && vessel.Route.Id.Equals(route.Id))
                    return true;
            }

            return false;
        }

        void FindCopperTargets()
        {
            var export_origin = world.GameState.Buildings[0].Origin;

            foreach (var position in world.Map.Positions)
            {
                var resource = world.Map.GetResource(position);

                if (resource.HasValue && resource.Value.Equals(CopperId))
                    copper_targets.Add(position);
            }

            copper_targets.Sort((left, right) =>
                DistanceSquared(left, export_origin).CompareTo(
                    DistanceSquared(right, export_origin)));

            if (copper_targets.Count > 2)
                copper_targets.RemoveRange(2, copper_targets.Count - 2);

            RefreshVisibleCopperTargets();
        }

        void RefreshVisibleCopperTargets()
        {
            visible_copper_targets.Clear();

            foreach (var target in copper_targets)
            {
                if (world.Map.GetBuilding(target) == null)
                    visible_copper_targets.Add(target);
            }
        }

        void SetStep(PrototypeTutorialStep step)
        {
            if (Step == step)
                return;

            Step = step;
            StepChanged?.Invoke(step);
        }

        void OnModeChanged(PrototypeUiMode mode)
        {
            Refresh();
        }

        void OnEditTabChanged(PrototypeEditTab tab)
        {
            Refresh();
        }

        void OnBuildingSelected(BuildingPlacementDefinition definition)
        {
            Refresh();
        }

        static int DistanceSquared(GridPosition left, GridPosition right)
        {
            var x = left.X - right.X;
            var y = left.Y - right.Y;
            return x * x + y * y;
        }
    }
}
