using Canel.Game.GridMap;
using Canel.Game.Routes;
using NUnit.Framework;

namespace Canel.Game.Commands.Tests
{
    public sealed class GameCommandTests
    {
        [Test]
        public void SetRoute_AllowsRepeatedTilesAndUpdatesAssignedVessel()
        {
            var map = WaterMap(3, 2);
            var old_route = Route(
                "route",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 10),
                old_route);
            var application = Application(map, new[] { old_route }, new[] { vessel });
            var updated_tiles = new[]
            {
                new GridPosition(1, 0),
                new GridPosition(0, 0),
                new GridPosition(1, 0),
                new GridPosition(1, 1),
                new GridPosition(2, 1),
                new GridPosition(2, 0)
            };

            var result = application.Execute(
                new SetRouteCommand("route", "Updated", updated_tiles));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(vessel.Route.DisplayName, Is.EqualTo("Updated"));
            Assert.That(vessel.Route.Tiles, Is.EqualTo(updated_tiles));
        }

        [Test]
        public void AssignVessel_UsesSameApplicationCommandPath()
        {
            var map = WaterMap(2, 2);
            var first = Route(
                "first",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var second = Route(
                "second",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(0, 1)
                });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 10),
                first);
            var application = Application(map, new[] { first, second }, new[] { vessel });

            var result = application.Execute(
                new AssignVesselCommand("vessel-1", "second"));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(vessel.Route, Is.SameAs(second));
        }

        [Test]
        public void BuildBuilding_UsesDefinitionFootprintAndSurface()
        {
            var map = new GridMapState(3, 2);
            var warehouse = new BuildingPlacementDefinition(
                "warehouse",
                2,
                1,
                SurfaceType.Land);
            var state = new GameState(
                map,
                new[] { warehouse },
                new RouteDefinition[0],
                new VesselState[0]);
            var application = new GameApplication(state);

            var result = application.Execute(
                new BuildBuildingCommand(
                    "warehouse-1",
                    "warehouse",
                    new GridPosition(1, 0)));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(map.GetBuilding(new GridPosition(1, 0)), Is.EqualTo("warehouse-1"));
            Assert.That(map.GetBuilding(new GridPosition(2, 0)), Is.EqualTo("warehouse-1"));
            Assert.That(state.Buildings.Count, Is.EqualTo(1));
        }

        [Test]
        public void SetRoute_RejectsLandTile()
        {
            var map = new GridMapState(2, 1);
            var application = Application(
                map,
                new RouteDefinition[0],
                new VesselState[0]);

            var result = application.Execute(
                new SetRouteCommand(
                    "invalid",
                    "Invalid",
                    new[]
                    {
                        new GridPosition(0, 0),
                        new GridPosition(1, 0)
                    }));

            Assert.That(result.Succeeded, Is.False);
        }

        static GameApplication Application(
            GridMapState map,
            RouteDefinition[] routes,
            VesselState[] vessels)
        {
            var state = new GameState(
                map,
                new BuildingPlacementDefinition[0],
                routes,
                vessels);
            return new GameApplication(state);
        }

        static RouteDefinition Route(string id, GridPosition[] tiles)
        {
            return new RouteDefinition(id, id, tiles);
        }

        static GridMapState WaterMap(int width, int height)
        {
            var map = new GridMapState(width, height);

            foreach (var position in map.Positions)
                map.SetSurface(position, SurfaceType.Water);

            return map;
        }
    }
}
