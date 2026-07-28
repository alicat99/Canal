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

        public void Tick(long tick)
        {
            foreach (var vessel in vessels)
                ServiceVessel(vessel);
        }

        void ServiceVessel(VesselState vessel)
        {
            if (docking.IsDocked(vessel.InstanceId))
            {
                docking.Undock(vessel.InstanceId);
                return;
            }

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

                foreach (var cargo_rule in port_call.CargoRules)
                {
                    CargoTransfer.Execute(
                        port_call.Port.Inventory,
                        vessel.Cargo,
                        cargo_rule);
                }

                return;
            }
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
