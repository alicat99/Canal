using System;
using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using Canel.Game.Traffic;

namespace Canel.Game.Logistics
{
    public sealed class PortServiceSystem : ISimulationSystem
    {
        readonly IReadOnlyList<VesselState> vessels;
        readonly IReadOnlyList<RoutePortCall> port_calls;
        readonly DockingRegistry docking;
        readonly Dictionary<string, ServicedVisit> serviced_visits = new();

        public PortServiceSystem(
            IReadOnlyList<VesselState> vessels,
            IReadOnlyList<RoutePortCall> port_calls,
            DockingRegistry docking)
        {
            this.vessels = vessels;
            this.port_calls = port_calls;
            this.docking = docking;
        }

        public event Action<VesselState, RoutePortCall> PortVisited;

        public void Tick(long tick)
        {
            var active_ids = new HashSet<string>();

            foreach (var vessel in vessels)
            {
                active_ids.Add(vessel.InstanceId);
                ServiceVessel(vessel);
            }

            docking.RemoveMissing(active_ids);
            RemoveMissingVisits(active_ids);
        }

        void ServiceVessel(VesselState vessel)
        {
            if (docking.IsDocked(vessel.InstanceId))
            {
                docking.Undock(vessel.InstanceId);
                return;
            }

            if (!vessel.IsFollowingRoute)
                return;

            if (serviced_visits.TryGetValue(
                    vessel.InstanceId,
                    out var serviced_visit))
            {
                if (serviced_visit.RouteId.Equals(vessel.Route.Id)
                    && serviced_visit.DockingTile.Equals(vessel.Position))
                {
                    return;
                }

                serviced_visits.Remove(vessel.InstanceId);
            }

            foreach (var port_call in port_calls)
            {
                if (!port_call.Route.Id.Equals(vessel.Route.Id)
                    || !port_call.Port.DockingTile.Equals(vessel.Position))
                    continue;

                docking.Dock(vessel.InstanceId, port_call.Port.DockingTile);
                serviced_visits[vessel.InstanceId] = new ServicedVisit(
                    vessel.Route.Id,
                    port_call.Port.DockingTile);

                ServiceRules(
                    port_call,
                    vessel,
                    CargoOperation.Unload);
                ServiceRules(
                    port_call,
                    vessel,
                    CargoOperation.Load);

                PortVisited?.Invoke(vessel, port_call);

                return;
            }
        }

        static void ServiceRules(
            RoutePortCall port_call,
            VesselState vessel,
            CargoOperation operation)
        {
            foreach (var cargo_rule in port_call.CargoRules)
            {
                if (cargo_rule.Operation != operation)
                    continue;

                if (cargo_rule.AppliesToAllItems)
                {
                    ServiceAllItems(
                        port_call.Port,
                        vessel,
                        cargo_rule);
                    continue;
                }

                ServiceItem(port_call.Port, vessel, cargo_rule);
            }
        }

        static void ServiceAllItems(
            PortState port,
            VesselState vessel,
            CargoRule rule)
        {
            foreach (var policy in port.CargoPolicies)
            {
                if (!policy.Allows(rule.Operation))
                    continue;

                ServiceItem(
                    port,
                    vessel,
                    new CargoRule(
                        policy.ItemId,
                        rule.Operation,
                        rule.MaximumTransfer));
            }
        }

        static void ServiceItem(
            PortState port,
            VesselState vessel,
            CargoRule rule)
        {
            CargoTransfer.Execute(
                port.Inventory,
                vessel.Cargo,
                rule,
                port.DiscardUnloadOverflow);
        }

        void RemoveMissingVisits(ISet<string> active_ids)
        {
            var missing = new List<string>();

            foreach (var vessel_id in serviced_visits.Keys)
            {
                if (!active_ids.Contains(vessel_id))
                    missing.Add(vessel_id);
            }

            foreach (var vessel_id in missing)
                serviced_visits.Remove(vessel_id);
        }

        readonly struct ServicedVisit
        {
            public ServicedVisit(
                DefinitionId route_id,
                GridPosition docking_tile)
            {
                RouteId = route_id;
                DockingTile = docking_tile;
            }

            public DefinitionId RouteId { get; }
            public GridPosition DockingTile { get; }
        }
    }
}
