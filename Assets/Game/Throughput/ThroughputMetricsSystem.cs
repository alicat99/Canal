using System.Collections.Generic;
using Canel.Game.Production;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using Canel.Game.Traffic;

namespace Canel.Game.Throughput
{
    public sealed class ThroughputMetricsSystem : ISimulationSystem
    {
        readonly Inventory export_inventory;
        readonly DefinitionId export_item;
        readonly IReadOnlyList<VesselState> vessels;
        readonly TrafficSystem traffic;

        public ThroughputMetricsSystem(
            Inventory export_inventory,
            DefinitionId export_item,
            IReadOnlyList<VesselState> vessels,
            TrafficSystem traffic)
        {
            this.export_inventory = export_inventory;
            this.export_item = export_item;
            this.vessels = vessels;
            this.traffic = traffic;
        }

        public int ExportedItems => export_inventory.GetQuantity(export_item);
        public int DelayedVesselTicks { get; private set; }

        public void Tick(long tick)
        {
            foreach (var vessel in vessels)
            {
                if (traffic.GetStatus(vessel.InstanceId) != TrafficStatus.Moving)
                    DelayedVesselTicks++;
            }
        }
    }
}
