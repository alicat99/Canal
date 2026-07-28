using Canel.Game.GridMap;
using NUnit.Framework;

namespace Canel.Game.Routes.Tests
{
    public sealed class VesselMovementTests
    {
        [Test]
        public void FractionalSpeed_AccumulatesAcrossTicks()
        {
            var route = new RouteDefinition(
                "loop",
                "Loop",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("slow_barge", 0.5f, 12),
                route);

            Assert.That(vessel.Advance(), Is.Zero);
            Assert.That(vessel.Position, Is.EqualTo(new GridPosition(0, 0)));
            Assert.That(vessel.TotalTravelDistance, Is.EqualTo(0.5f));
            Assert.That(vessel.Advance(), Is.EqualTo(1));
            Assert.That(vessel.Position, Is.EqualTo(new GridPosition(1, 0)));
            Assert.That(vessel.TotalTravelDistance, Is.EqualTo(1f));
            Assert.That(vessel.Cargo.Capacity, Is.EqualTo(12));
        }

        [Test]
        public void ClosedRoute_WrapsToFirstTile()
        {
            var route = new RouteDefinition(
                "loop",
                "Loop",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0),
                    new GridPosition(1, 1)
                });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 10),
                route,
                route_index: 2);

            vessel.Advance();

            Assert.That(vessel.RouteIndex, Is.Zero);
            Assert.That(vessel.Position, Is.EqualTo(new GridPosition(0, 0)));
        }

        [Test]
        public void AssignRoute_ResetsContinuousTravelDistance()
        {
            var first = new RouteDefinition(
                "first",
                "First",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var second = new RouteDefinition(
                "second",
                "Second",
                new[]
                {
                    new GridPosition(2, 0),
                    new GridPosition(3, 0)
                });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 0.5f, 10),
                first);

            vessel.Advance();
            vessel.AssignRoute(second, 1);

            Assert.That(vessel.TotalTravelDistance, Is.Zero);
            Assert.That(vessel.TravelProgress, Is.Zero);
            Assert.That(vessel.Position, Is.EqualTo(new GridPosition(3, 0)));
        }
    }
}
