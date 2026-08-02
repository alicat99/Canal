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
        public void AddVessel_UsesSelectedCatalogDefinition()
        {
            var route = Route();
            var inventory = new Inventory(100);
            inventory.Add(Copper, 20);
            var general = Purchase(
                "general",
                "일반 선박",
                new VesselDefinition("general_barge", 0.25f, 10),
                3);
            var cargo = Purchase(
                "cargo",
                "대형 화물선",
                new VesselDefinition("cargo_barge", 0.15f, 30),
                7);
            var state = new GameState(
                WaterMap(),
                new BuildingPlacementDefinition[0],
                new[] { route },
                new VesselState[0],
                new Canel.Game.Logistics.RoutePortCall[0],
                inventory,
                new[] { general, cargo });
            var application = new GameApplication(state);

            var result = application.Execute(
                new AddVesselCommand(
                    route.Id.Value,
                    cargo.Id.Value,
                    route.Tiles[0]));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(state.Vessels[0].Definition, Is.SameAs(cargo.Vessel));
            Assert.That(inventory.GetQuantity(Copper), Is.EqualTo(13));
        }

        [Test]
        public void DestroyVessel_DoesNotRefundAndAllowsImmediateReplacement()
        {
            var route = Route();
            var inventory = new Inventory(100);
            inventory.Add(Copper, 20);
            var state = State(route, inventory);
            var application = new GameApplication(state);
            application.Execute(
                new AddVesselCommand(route.Id.Value, route.Tiles[0]));

            var destroyed = application.Execute(
                new DestroyVesselCommand("player-vessel-1"));
            var quantity_after_destruction = inventory.GetQuantity(Copper);
            var rebuild = application.Execute(
                new AddVesselCommand(route.Id.Value, route.Tiles[1]));

            Assert.That(destroyed.Succeeded, Is.True);
            Assert.That(quantity_after_destruction, Is.EqualTo(17));
            Assert.That(rebuild.Succeeded, Is.True, rebuild.Message);
            Assert.That(state.Vessels, Has.Count.EqualTo(1));
            Assert.That(state.Vessels[0].InstanceId, Is.EqualTo("player-vessel-2"));
            Assert.That(inventory.GetQuantity(Copper), Is.EqualTo(13));
        }

        [Test]
        public void ClearVesselCargo_RemovesEveryItemWithoutRemovingVessel()
        {
            var route = Route();
            var vessel = new VesselState(
                    "vessel",
                    new VesselDefinition("barge", 1f, 10),
                    route);
            var state = new GameState(
                WaterMap(),
                new BuildingPlacementDefinition[0],
                new[] { route },
                new[] { vessel });
            vessel.Cargo.Add(Copper, 4);
            vessel.Cargo.Add(new DefinitionId("coal"), 3);

            var result = new GameApplication(state).Execute(
                new ClearVesselCargoCommand(vessel.InstanceId));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(vessel.Cargo.Total, Is.Zero);
            Assert.That(state.Vessels, Has.Count.EqualTo(1));
        }

        [Test]
        public void DeleteRoute_DetachesAssignedVesselsAndRemovesRoute()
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

            var vessel = state.Vessels[0];
            var position = vessel.Position;
            var assigned = application.Execute(
                new DeleteRouteCommand(first.Id.Value));
            var empty = application.Execute(
                new DeleteRouteCommand(second.Id.Value));

            Assert.That(assigned.Succeeded, Is.True, assigned.Message);
            Assert.That(empty.Succeeded, Is.True);
            Assert.That(state.Routes, Is.Empty);
            Assert.That(vessel.HasRoute, Is.False);
            Assert.That(vessel.Route, Is.Null);
            Assert.That(vessel.Position, Is.EqualTo(position));
            Assert.That(vessel.Advance(), Is.Zero);
            Assert.That(state.TryGetRoute(second.Id, out _), Is.False);
        }

        [Test]
        public void AssignVessel_ReassignsDetachedVesselFromCurrentTile()
        {
            var first = Route();
            var second = new RouteDefinition(
                "second",
                "새 호선",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var vessel = new VesselState(
                "vessel",
                new VesselDefinition("barge", 1f, 10),
                first);
            var state = new GameState(
                WaterMap(),
                new BuildingPlacementDefinition[0],
                new[] { first, second },
                new[] { vessel });
            var application = new GameApplication(state);
            application.Execute(new DeleteRouteCommand(first.Id.Value));

            var result = application.Execute(
                new AssignVesselCommand(
                    vessel.InstanceId,
                    second.Id.Value));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(vessel.Route, Is.SameAs(second));
            Assert.That(vessel.IsFollowingRoute, Is.True);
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
                new[]
                {
                    Purchase(
                        "general",
                        "일반 선박",
                        new VesselDefinition("barge", 0.25f, 10),
                        3)
                });
        }

        static VesselPurchaseDefinition Purchase(
            string id,
            string display_name,
            VesselDefinition vessel,
            int cost)
        {
            return new VesselPurchaseDefinition(
                id,
                display_name,
                "테스트 선박",
                "general",
                "일반",
                vessel,
                new[] { new ItemAmount(Copper, cost) },
                new[] { new ItemAmount(Copper, 1) });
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
