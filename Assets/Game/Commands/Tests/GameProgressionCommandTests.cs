using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.Commands.Tests
{
    public sealed class GameProgressionCommandTests
    {
        [Test]
        public void BuildBuilding_RejectsLockedDefinition()
        {
            var definition = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land);
            var state = new GameState(
                new GridMapState(1, 1),
                new[] { definition },
                System.Array.Empty<RouteDefinition>(),
                System.Array.Empty<VesselState>(),
                System.Array.Empty<RoutePortCall>(),
                new Inventory(0),
                progression: new LockedProgression());

            var result = new BuildBuildingCommand(
                "warehouse-1",
                "warehouse",
                new GridPosition(0, 0)).Execute(state);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("연구"));
            Assert.That(state.Buildings, Is.Empty);
        }

        [Test]
        public void AddVessel_RejectsLockedPurchaseDefinition()
        {
            var purchase = new VesselPurchaseDefinition(
                "general_vessel",
                "일반 선박",
                string.Empty,
                "general",
                "일반",
                new VesselDefinition("vessel", 1f, 10),
                System.Array.Empty<ItemAmount>(),
                System.Array.Empty<ItemAmount>());
            var state = new GameState(
                new GridMapState(1, 1),
                System.Array.Empty<BuildingPlacementDefinition>(),
                System.Array.Empty<RouteDefinition>(),
                System.Array.Empty<VesselState>(),
                System.Array.Empty<RoutePortCall>(),
                new Inventory(0),
                new[] { purchase },
                progression: new LockedProgression());

            var result = new AddVesselCommand(
                "route",
                purchase.Id.Value,
                new GridPosition(0, 0)).Execute(state);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("연구"));
            Assert.That(state.Vessels, Is.Empty);
        }

        [Test]
        public void CreateRoute_RejectsTravelLengthAboveProgressionLimit()
        {
            var map = new GridMapState(3, 2);

            foreach (var position in map.Positions)
                map.SetSurface(position, SurfaceType.Water);

            var state = new GameState(
                map,
                System.Array.Empty<BuildingPlacementDefinition>(),
                System.Array.Empty<RouteDefinition>(),
                System.Array.Empty<VesselState>(),
                System.Array.Empty<RoutePortCall>(),
                new Inventory(0),
                progression: new LockedProgression(5));
            var result = new CreateRouteCommand(
                "route",
                "긴 호선",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0),
                    new GridPosition(2, 0),
                    new GridPosition(2, 1),
                    new GridPosition(1, 1),
                    new GridPosition(0, 1)
                },
                System.Array.Empty<string>()).Execute(state);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("최대 5칸"));
            Assert.That(state.Routes, Is.Empty);
        }

        sealed class LockedProgression : IGameProgression
        {
            readonly int maximum_route_length;

            public LockedProgression(int maximum_route_length = 9)
            {
                this.maximum_route_length = maximum_route_length;
            }

            public int MaximumRouteLength => maximum_route_length;

            public bool IsBuildingUnlocked(DefinitionId id)
            {
                return false;
            }

            public bool IsVesselUnlocked(DefinitionId id)
            {
                return false;
            }
        }
    }
}
