using Canel.Game.GridMap;
using Canel.Game.Production;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using NUnit.Framework;

namespace Canel.Game.Commands.Tests
{
    public sealed class VesselPurchaseCommandTests
    {
        static readonly DefinitionId Copper = new("copper");

        [Test]
        public void AddVessel_ConsumesEscalatingCostAndUsesClickedRouteTile()
        {
            var route = Route();
            var inventory = new Inventory(100);
            inventory.Add(Copper, 20);
            var state = State(route, inventory);
            var application = new GameApplication(state);

            var first = application.Execute(
                new AddVesselCommand(
                    route.Id.Value,
                    new GridPosition(1, 0)));
            var second = application.Execute(
                new AddVesselCommand(
                    route.Id.Value,
                    new GridPosition(2, 0)));

            Assert.That(first.Succeeded, Is.True, first.Message);
            Assert.That(second.Succeeded, Is.True, second.Message);
            Assert.That(state.Vessels, Has.Count.EqualTo(2));
            Assert.That(state.Vessels[0].InstanceId, Is.EqualTo("player-vessel-1"));
            Assert.That(state.Vessels[0].Position, Is.EqualTo(new GridPosition(1, 0)));
            Assert.That(state.Vessels[1].Position, Is.EqualTo(new GridPosition(2, 0)));
            Assert.That(inventory.GetQuantity(Copper), Is.EqualTo(13));
            Assert.That(state.PurchasedVesselCount, Is.EqualTo(2));
        }

        [Test]
        public void AddVessel_RejectsOccupiedTileAndInsufficientInventory()
        {
            var route = Route();
            var inventory = new Inventory(100);
            inventory.Add(Copper, 3);
            var state = State(route, inventory);
            var application = new GameApplication(state);

            var first = application.Execute(
                new AddVesselCommand(route.Id.Value, route.Tiles[0]));
            var occupied = application.Execute(
                new AddVesselCommand(route.Id.Value, route.Tiles[0]));
            var insufficient = application.Execute(
                new AddVesselCommand(route.Id.Value, route.Tiles[1]));

            Assert.That(first.Succeeded, Is.True);
            Assert.That(occupied.Succeeded, Is.False);
            Assert.That(insufficient.Succeeded, Is.False);
            Assert.That(state.Vessels, Has.Count.EqualTo(1));
            Assert.That(inventory.GetQuantity(Copper), Is.Zero);
        }

        [Test]
        public void GameTimeSystem_TracksSimulationTickForLifecycleCommands()
        {
            var state = State(Route(), new Inventory(100));
            var time = new GameTimeSystem(state);

            time.Tick(42);

            Assert.That(state.CurrentTick, Is.EqualTo(42));
        }

        [Test]
        public void DestroyVessel_RemovesVesselAndStartsRebuildCooldown()
        {
            var route = Route();
            var inventory = new Inventory(100);
            inventory.Add(Copper, 20);
            var state = State(route, inventory);
            var application = new GameApplication(state);
            application.Execute(
                new AddVesselCommand(route.Id.Value, route.Tiles[0]));
            new GameTimeSystem(state).Tick(25);

            var destroyed = application.Execute(
                new DestroyVesselCommand("player-vessel-1"));
            var rebuild = application.Execute(
                new AddVesselCommand(route.Id.Value, route.Tiles[1]));

            Assert.That(destroyed.Succeeded, Is.True);
            Assert.That(rebuild.Succeeded, Is.False);
            Assert.That(state.Vessels, Is.Empty);
            Assert.That(state.VesselPurchaseAvailableTick, Is.EqualTo(625));

            new GameTimeSystem(state).Tick(625);
            Assert.That(
                application.Execute(
                    new AddVesselCommand(route.Id.Value, route.Tiles[1]))
                    .Succeeded,
                Is.True);
        }

        [Test]
        public void DeleteRoute_RejectsAssignedVesselsAndRemovesEmptyRoute()
        {
            var first = Route();
            var second = new RouteDefinition(
                "second",
                "빈 호선",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var state = new GameState(
                WaterMap(),
                new BuildingPlacementDefinition[0],
                new[] { first, second },
                new[]
                {
                    new VesselState(
                        "vessel",
                        new VesselDefinition("barge", 1f, 10),
                        first)
                });
            var application = new GameApplication(state);

            var assigned = application.Execute(
                new DeleteRouteCommand(first.Id.Value));
            var empty = application.Execute(
                new DeleteRouteCommand(second.Id.Value));

            Assert.That(assigned.Succeeded, Is.False);
            Assert.That(empty.Succeeded, Is.True);
            Assert.That(state.Routes, Has.Count.EqualTo(1));
            Assert.That(state.TryGetRoute(second.Id, out _), Is.False);
        }

        static GameState State(
            RouteDefinition route,
            Inventory inventory)
        {
            return new GameState(
                WaterMap(),
                new BuildingPlacementDefinition[0],
                new[] { route },
                new VesselState[0],
                new Canel.Game.Logistics.RoutePortCall[0],
                inventory,
                new VesselPurchaseDefinition(
                    new VesselDefinition("barge", 0.25f, 10),
                    new[] { new ItemAmount(Copper, 3) },
                    new[] { new ItemAmount(Copper, 1) },
                    600));
        }

        static RouteDefinition Route()
        {
            return new RouteDefinition(
                "route",
                "호선",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0),
                    new GridPosition(2, 0)
                });
        }

        static GridMapState WaterMap()
        {
            var map = new GridMapState(3, 1);

            foreach (var position in map.Positions)
                map.SetSurface(position, SurfaceType.Water);

            return map;
        }
    }
}
