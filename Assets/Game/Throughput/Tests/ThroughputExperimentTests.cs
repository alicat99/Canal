using NUnit.Framework;

namespace Canel.Game.Throughput.Tests
{
    public sealed class ThroughputExperimentTests
    {
        [Test]
        public void SplitOneWayLoop_IncreasesFinalThroughput()
        {
            var experiment = new ThroughputExperiment();

            var long_round_trip = experiment.Run(
                ThroughputScenario.LongRoundTrip,
                500);
            var split_loop = experiment.Run(
                ThroughputScenario.SplitOneWayLoop,
                500);

            Assert.That(split_loop.ExportedItems,
                Is.GreaterThan(long_round_trip.ExportedItems * 1.25f));
            Assert.That(split_loop.ItemsPerTick,
                Is.GreaterThan(long_round_trip.ItemsPerTick));
            Assert.That(split_loop.DelayRatio,
                Is.LessThan(long_round_trip.DelayRatio));
        }

        [Test]
        public void Comparison_IsDeterministic()
        {
            var experiment = new ThroughputExperiment();

            var first = experiment.Run(ThroughputScenario.SplitOneWayLoop, 300);
            var second = experiment.Run(ThroughputScenario.SplitOneWayLoop, 300);

            Assert.That(second.ExportedItems, Is.EqualTo(first.ExportedItems));
            Assert.That(second.DelayedVesselTicks, Is.EqualTo(first.DelayedVesselTicks));
        }
    }
}
