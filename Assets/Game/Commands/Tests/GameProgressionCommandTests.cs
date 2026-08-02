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

        sealed class LockedProgression : IGameProgression
        {
            public int MaximumRouteLength => 9;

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
