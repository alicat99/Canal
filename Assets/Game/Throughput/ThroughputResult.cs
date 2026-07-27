namespace Canel.Game.Throughput
{
    public sealed class ThroughputResult
    {
        public ThroughputResult(
            ThroughputScenario scenario,
            int simulated_ticks,
            int vessel_count,
            int exported_items,
            int delayed_vessel_ticks)
        {
            Scenario = scenario;
            SimulatedTicks = simulated_ticks;
            VesselCount = vessel_count;
            ExportedItems = exported_items;
            DelayedVesselTicks = delayed_vessel_ticks;
        }

        public ThroughputScenario Scenario { get; }
        public int SimulatedTicks { get; }
        public int VesselCount { get; }
        public int ExportedItems { get; }
        public int DelayedVesselTicks { get; }
        public float ItemsPerTick => (float)ExportedItems / SimulatedTicks;
        public float DelayRatio =>
            (float)DelayedVesselTicks / (SimulatedTicks * VesselCount);
    }
}
