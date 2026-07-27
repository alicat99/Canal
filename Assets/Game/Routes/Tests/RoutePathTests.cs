using Canel.Game.GridMap;
using NUnit.Framework;

namespace Canel.Game.Routes.Tests
{
    public sealed class RoutePathTests
    {
        [Test]
        public void RoundTrip_ReversesInteriorTiles()
        {
            var outbound = new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0),
                new GridPosition(2, 0),
                new GridPosition(3, 0)
            };

            var route = RoutePath.CreateRoundTrip(outbound);

            Assert.That(route, Is.EqualTo(new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0),
                new GridPosition(2, 0),
                new GridPosition(3, 0),
                new GridPosition(2, 0),
                new GridPosition(1, 0)
            }));
        }

        [Test]
        public void Route_KeepsRepeatedTileIndices()
        {
            var repeated = new GridPosition(1, 0);
            var route = new RouteDefinition(
                "repeated",
                "Repeated",
                new[]
                {
                    new GridPosition(0, 0),
                    repeated,
                    new GridPosition(2, 0),
                    repeated
                });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 10),
                route);

            vessel.Advance();
            vessel.Advance();
            vessel.Advance();

            Assert.That(vessel.RouteIndex, Is.EqualTo(3));
            Assert.That(vessel.Position, Is.EqualTo(repeated));

            vessel.Advance();

            Assert.That(vessel.RouteIndex, Is.Zero);
        }
    }
}
