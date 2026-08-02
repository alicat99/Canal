using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Canel.Game.Commands.Tests
{
    public sealed class PortCargoPolicyCommandTests
    {
        const string WarehouseDefinitionPath =
            "Assets/Game/Commands/Definitions/Buildings/Warehouse.asset";

        static readonly DefinitionId Copper = new("copper");
        static readonly DefinitionId Coal = new("coal");
        static readonly DefinitionId RefinedCopper = new("refined_copper");

        [Test]
        public void RecipePort_DerivesUnloadInputsAndLoadOutputs()
        {
            var recipe = new RecipeDefinition(
                "smelting",
                10,
                new[]
                {
                    new ItemAmount(Copper, 2),
                    new ItemAmount(Coal, 1)
                },
                new[] { new ItemAmount(RefinedCopper, 1) });
            var port = new BuildingPortDefinition(
                new GridPosition(0, 0),
                BuildingPortDirection.East,
                true,
                new PortCargoPolicy[0]);

            var policies = port.ResolveCargoPolicies(
                new ProductionBuildingDefinition("smelter", recipe));

            Assert.That(policies.Count, Is.EqualTo(3));
            Assert.That(policies[0].ItemId, Is.EqualTo(Copper));
            Assert.That(
                policies[0].DefaultOperation,
                Is.EqualTo(CargoOperation.Unload));
            Assert.That(policies[1].ItemId, Is.EqualTo(Coal));
            Assert.That(policies[2].ItemId, Is.EqualTo(RefinedCopper));
            Assert.That(
                policies[2].DefaultOperation,
                Is.EqualTo(CargoOperation.Load));
        }

        [Test]
        public void CreateRoute_AppliesPortDefaultsAtAvailableVesselCapacity()
        {
            var route = Route("registry");
            var port = new PortState(
                "mine-port",
                new GridPosition(1, 0),
                new Inventory(100),
                new[]
                {
                    new PortCargoPolicy(
                        Copper,
                        CargoOperationAvailability.Load,
                        CargoOperation.Load)
                });
            var state = new GameState(
                WaterMap(),
                new BuildingPlacementDefinition[0],
                new[] { route },
                new VesselState[0],
                new[]
                {
                    new RoutePortCall(route, port, new CargoRule[0])
                },
                new Inventory(0),
                new[] { Purchase(18) });

            var result = new CreateRouteCommand(
                "created",
                "새 호선",
                route.Tiles,
                new[] { port.InstanceId }).Execute(state);

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(
                state.TryGetPortCall(
                    new DefinitionId("created"),
                    port.InstanceId,
                    out var call),
                Is.True);
            Assert.That(call.CargoRules.Count, Is.EqualTo(1));
            Assert.That(call.CargoRules[0].MaximumTransfer, Is.EqualTo(18));
        }

        [Test]
        public void AllItemsPort_DefaultsToUnloadAllAndRejectsMixedRules()
        {
            var route = Route("warehouse-route");
            var port = new PortState(
                "warehouse-port",
                "창고",
                new GridPosition(1, 0),
                new Inventory(100),
                new[]
                {
                    new PortCargoPolicy(
                        Copper,
                        CargoOperationAvailability.LoadAndUnload,
                        CargoOperation.Unload),
                    new PortCargoPolicy(
                        Coal,
                        CargoOperationAvailability.LoadAndUnload,
                        CargoOperation.Unload)
                },
                false,
                true);
            var defaults = port.CreateDefaultCargoRules(18);
            var call = new RoutePortCall(route, port, defaults);
            var state = new GameState(
                WaterMap(),
                new BuildingPlacementDefinition[0],
                new[] { route },
                new VesselState[0],
                new[] { call },
                new Inventory(0),
                new[] { Purchase(18) });

            var result = new SetCargoRulesCommand(
                route.Id,
                port.InstanceId,
                new[]
                {
                    CargoRule.AllItems(CargoOperation.Unload, 18),
                    new CargoRule(Copper, CargoOperation.Load, 8)
                }).Execute(state);

            Assert.That(defaults.Count, Is.EqualTo(1));
            Assert.That(defaults[0].AppliesToAllItems, Is.True);
            Assert.That(defaults[0].Operation, Is.EqualTo(CargoOperation.Unload));
            Assert.That(defaults[0].MaximumTransfer, Is.EqualTo(18));
            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("함께 사용할 수 없습니다"));
            Assert.That(call.CargoRules, Is.SameAs(defaults));
        }

        [Test]
        public void WarehouseDefinition_DefaultsEveryPortToLoad()
        {
            var asset = AssetDatabase.LoadAssetAtPath<
                BuildingPlacementDefinitionAsset>(WarehouseDefinitionPath);
            Assert.That(asset, Is.Not.Null);
            var definition = asset.ToDefinition();
            Assert.That(definition.Ports, Is.Not.Empty);

            foreach (var port in definition.Ports)
            {
                Assert.That(port.UsesAllItemsDefaultRule, Is.True);
                Assert.That(
                    port.AllItemsDefaultOperation,
                    Is.EqualTo(CargoOperation.Load));

                foreach (var policy in port.CargoPolicies)
                {
                    Assert.That(
                        policy.DefaultOperation,
                        Is.EqualTo(CargoOperation.Load));
                }
            }
        }

        [Test]
        public void SetCargoRules_RejectsUnavailableItemAndOperation()
        {
            var route = Route("route");
            var port = new PortState(
                "mine-port",
                new GridPosition(1, 0),
                new Inventory(100),
                new[]
                {
                    new PortCargoPolicy(
                        Copper,
                        CargoOperationAvailability.Load,
                        CargoOperation.Load)
                });
            var initial = port.CreateDefaultCargoRules(18);
            var call = new RoutePortCall(route, port, initial);
            var state = new GameState(
                WaterMap(),
                new BuildingPlacementDefinition[0],
                new[] { route },
                new VesselState[0],
                new[] { call });

            var unavailable_item = new SetCargoRulesCommand(
                route.Id,
                port.InstanceId,
                new[]
                {
                    new CargoRule(Coal, CargoOperation.Load, 10)
                }).Execute(state);
            var unavailable_operation = new SetCargoRulesCommand(
                route.Id,
                port.InstanceId,
                new[]
                {
                    new CargoRule(Copper, CargoOperation.Unload, 0)
                }).Execute(state);

            Assert.That(unavailable_item.Succeeded, Is.False);
            Assert.That(unavailable_operation.Succeeded, Is.False);
            Assert.That(call.CargoRules, Is.SameAs(initial));
        }

        [Test]
        public void SetCargoRules_AllItemsUsesMatchingPoliciesWithoutOptIn()
        {
            var route = Route("mixed-route");
            var port = new PortState(
                "mixed-port",
                new GridPosition(1, 0),
                new Inventory(100),
                new[]
                {
                    new PortCargoPolicy(
                        Copper,
                        CargoOperationAvailability.Unload,
                        CargoOperation.Unload),
                    new PortCargoPolicy(
                        RefinedCopper,
                        CargoOperationAvailability.Load,
                        CargoOperation.Load)
                });
            var call = new RoutePortCall(
                route,
                port,
                new CargoRule[0]);
            var state = new GameState(
                WaterMap(),
                new BuildingPlacementDefinition[0],
                new[] { route },
                new VesselState[0],
                new[] { call },
                new Inventory(0),
                new[] { Purchase(18) });

            var result = new SetCargoRulesCommand(
                route.Id,
                port.InstanceId,
                new[]
                {
                    CargoRule.AllItems(CargoOperation.Unload, 18)
                }).Execute(state);

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(call.CargoRules.Count, Is.EqualTo(1));
            Assert.That(call.CargoRules[0].AppliesToAllItems, Is.True);
        }

        [Test]
        public void SetCargoRules_RejectsAmountAboveAssignedVesselCapacity()
        {
            var route = Route("route");
            var port = new PortState(
                "mine-port",
                new GridPosition(1, 0),
                new Inventory(100),
                new[]
                {
                    new PortCargoPolicy(
                        Copper,
                        CargoOperationAvailability.Load,
                        CargoOperation.Load)
                });
            var initial = port.CreateDefaultCargoRules(8);
            var call = new RoutePortCall(route, port, initial);
            var state = new GameState(
                WaterMap(),
                new BuildingPlacementDefinition[0],
                new[] { route },
                new[]
                {
                    new VesselState(
                        "vessel",
                        new VesselDefinition("small", 1f, 8),
                        route)
                },
                new[] { call });

            var result = new SetCargoRulesCommand(
                route.Id,
                port.InstanceId,
                new[]
                {
                    new CargoRule(Copper, CargoOperation.Load, 9)
                }).Execute(state);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(call.CargoRules, Is.SameAs(initial));
        }

        [Test]
        public void GameState_UsesAssignedVesselsThenPurchaseFallbackForCapacity()
        {
            var assigned_route = Route("assigned");
            var empty_route = Route("empty");
            var state = new GameState(
                WaterMap(),
                new BuildingPlacementDefinition[0],
                new[] { assigned_route, empty_route },
                new[]
                {
                    new VesselState(
                        "small",
                        new VesselDefinition("small", 1f, 8),
                        assigned_route),
                    new VesselState(
                        "large",
                        new VesselDefinition("large", 1f, 12),
                        assigned_route)
                },
                new RoutePortCall[0],
                new Inventory(0),
                new[] { Purchase(18) });

            Assert.That(
                state.GetMaximumCargoCapacity(assigned_route.Id),
                Is.EqualTo(12));
            Assert.That(
                state.GetMaximumCargoCapacity(empty_route.Id),
                Is.EqualTo(18));
        }

        static VesselPurchaseDefinition Purchase(int cargo_capacity)
        {
            return new VesselPurchaseDefinition(
                "general",
                "일반 선박",
                "테스트 선박",
                "general",
                "일반",
                new VesselDefinition("barge", 1f, cargo_capacity),
                new ItemAmount[0],
                new ItemAmount[0]);
        }

        static RouteDefinition Route(string id)
        {
            return new RouteDefinition(
                id,
                id,
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0),
                    new GridPosition(2, 0),
                    new GridPosition(1, 0)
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
