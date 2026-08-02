using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
using Canel.Game.Routes;
using Canel.Game.Simulation;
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
        public void SetRoute_DoesNotMoveVesselsOntoSameNearestTile()
        {
            var map = WaterMap(4, 3);
            var old_route = Route(
                "route",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var first = new VesselState(
                "first",
                new VesselDefinition("barge", 1f, 10),
                old_route);
            var second = new VesselState(
                "second",
                new VesselDefinition("barge", 1f, 10),
                old_route,
                1);
            var application = Application(
                map,
                new[] { old_route },
                new[] { first, second });
            var updated_tiles = new[]
            {
                new GridPosition(2, 1),
                new GridPosition(3, 1),
                new GridPosition(3, 2),
                new GridPosition(2, 2)
            };

            var result = application.Execute(
                new SetRouteCommand("route", "Updated", updated_tiles));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(first.Position, Is.EqualTo(new GridPosition(0, 0)));
            Assert.That(second.Position, Is.EqualTo(new GridPosition(1, 0)));
            Assert.That(first.Position, Is.Not.EqualTo(second.Position));
            Assert.That(first.IsChangingRoute, Is.True);
            Assert.That(second.IsChangingRoute, Is.True);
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
        public void AssignVessel_ToCurrentRouteDoesNotResetTravel()
        {
            var map = WaterMap(2, 1);
            var route = Route(
                "route",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 0.5f, 10),
                route);
            vessel.Advance();
            var application = Application(
                map,
                new[] { route },
                new[] { vessel });

            var result = application.Execute(
                new AssignVesselCommand("vessel-1", "route"));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(vessel.TravelProgress, Is.EqualTo(0.5f));
            Assert.That(vessel.TotalTravelDistance, Is.EqualTo(0.5f));
        }

        [Test]
        public void AssignVessel_UsesConnectedShortestCanalPath()
        {
            var map = new GridMapState(5, 3);
            var expected_path = new[]
            {
                new GridPosition(0, 1),
                new GridPosition(1, 1),
                new GridPosition(1, 0),
                new GridPosition(2, 0),
                new GridPosition(3, 0),
                new GridPosition(4, 0)
            };

            foreach (var tile in expected_path)
                map.SetSurface(tile, SurfaceType.Water);

            map.SetSurface(new GridPosition(0, 2), SurfaceType.Water);
            map.SetSurface(new GridPosition(4, 1), SurfaceType.Water);
            var original = Route(
                "original",
                new[]
                {
                    new GridPosition(0, 1),
                    new GridPosition(0, 2)
                });
            var target = Route(
                "target",
                new[]
                {
                    new GridPosition(4, 0),
                    new GridPosition(4, 1)
                });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 10),
                original);
            var application = Application(
                map,
                new[] { original, target },
                new[] { vessel });

            var result = application.Execute(
                new AssignVesselCommand("vessel-1", "target"));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(vessel.Route, Is.SameAs(target));
            Assert.That(vessel.Position, Is.EqualTo(new GridPosition(0, 1)));
            Assert.That(vessel.IsChangingRoute, Is.True);
            Assert.That(vessel.NavigationTiles, Is.EqualTo(expected_path));
            Assert.That(vessel.RouteIndex, Is.Zero);
        }

        [Test]
        public void AssignVessel_FinishesCurrentEdgeBeforeShortestPath()
        {
            var map = WaterMap(3, 2);
            var original = Route(
                "original",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var target = Route(
                "target",
                new[]
                {
                    new GridPosition(2, 0),
                    new GridPosition(2, 1)
                });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 0.5f, 10),
                original);
            vessel.Advance();
            var application = Application(
                map,
                new[] { original, target },
                new[] { vessel });

            var result = application.Execute(
                new AssignVesselCommand("vessel-1", "target"));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(vessel.TravelProgress, Is.EqualTo(0.5f));
            Assert.That(
                vessel.NavigationTiles,
                Is.EqualTo(new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0),
                    new GridPosition(2, 0)
                }));
        }

        [Test]
        public void AssignVessel_UnreachableRouteStopsWithoutTeleporting()
        {
            var map = new GridMapState(4, 1);
            map.SetSurface(new GridPosition(0, 0), SurfaceType.Water);
            map.SetSurface(new GridPosition(1, 0), SurfaceType.Water);
            map.SetSurface(new GridPosition(3, 0), SurfaceType.Water);
            var original = Route(
                "original",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var target = Route(
                "target",
                new[]
                {
                    new GridPosition(3, 0),
                    new GridPosition(3, 0)
                });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 10),
                original);
            map.SetVessel(vessel.Position, vessel.InstanceId);
            var application = Application(
                map,
                new[] { original, target },
                new[] { vessel });

            var result = application.Execute(
                new AssignVesselCommand("vessel-1", "target"));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(result.Message, Does.Contain("정지"));
            Assert.That(vessel.Route, Is.SameAs(target));
            Assert.That(vessel.IsRouteUnreachable, Is.True);
            Assert.That(vessel.Position, Is.EqualTo(new GridPosition(0, 0)));
            Assert.That(
                map.GetVessel(new GridPosition(0, 0)),
                Is.EqualTo(vessel.InstanceId));
        }

        [Test]
        public void BuildBuilding_UsesDefinitionFootprintAndSurface()
        {
            var map = new GridMapState(3, 2);
            var warehouse = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                BuildingCategory.Logistics,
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
        public void BuildBuilding_ConsumesDataDrivenCostFromPlayerInventory()
        {
            var copper = new DefinitionId("copper_ore");
            var coal = new DefinitionId("coal");
            var player_inventory = new Inventory(20);
            player_inventory.Add(copper, 5);
            player_inventory.Add(coal, 3);
            var map = new GridMapState(2, 2);
            var warehouse = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new BuildingPortDefinition[0],
                new[]
                {
                    new ItemAmount(copper, 4),
                    new ItemAmount(coal, 2)
                });
            var state = new GameState(
                map,
                new[] { warehouse },
                new RouteDefinition[0],
                new VesselState[0],
                player_inventory);

            var result = new GameApplication(state).Execute(
                new BuildBuildingCommand(
                    "warehouse-1",
                    "warehouse",
                    new GridPosition(0, 0)));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(player_inventory.GetQuantity(copper), Is.EqualTo(1));
            Assert.That(player_inventory.GetQuantity(coal), Is.EqualTo(1));
            Assert.That(state.Buildings, Has.Count.EqualTo(1));
        }

        [Test]
        public void PlacedBuilding_UsesInventoryCapacityPerItem()
        {
            var copper = new DefinitionId("copper_ore");
            var coal = new DefinitionId("coal");
            var definition = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                string.Empty,
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new BuildingPortDefinition[0],
                new ItemAmount[0],
                2);
            var building = new PlacedBuilding(
                "warehouse-1",
                definition,
                new GridPosition(0, 0));

            building.Inventory.Add(copper, 3);
            building.Inventory.Add(coal, 3);

            Assert.That(building.Inventory.HasTotalCapacity, Is.False);
            Assert.That(building.Inventory.GetQuantity(copper), Is.EqualTo(2));
            Assert.That(building.Inventory.GetQuantity(coal), Is.EqualTo(2));
            Assert.That(building.Inventory.Total, Is.EqualTo(4));
        }

        [Test]
        public void PlacedBuilding_UsesTotalInventoryCapacityWhenConfigured()
        {
            var copper = new DefinitionId("copper_ore");
            var coal = new DefinitionId("coal");
            var definition = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                string.Empty,
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new BuildingPortDefinition[0],
                new ItemAmount[0],
                3,
                inventory_capacity_mode: InventoryCapacityMode.Total);
            var building = new PlacedBuilding(
                "warehouse-1",
                definition,
                new GridPosition(0, 0));

            building.Inventory.Add(copper, 2);
            building.Inventory.Add(coal, 2);

            Assert.That(building.Inventory.HasTotalCapacity, Is.True);
            Assert.That(building.Inventory.GetQuantity(copper), Is.EqualTo(2));
            Assert.That(building.Inventory.GetQuantity(coal), Is.EqualTo(1));
            Assert.That(building.Inventory.Total, Is.EqualTo(3));
        }

        [Test]
        public void DestroyBuilding_RefundsFullCostAndRemovesRuntimeState()
        {
            var copper = new DefinitionId("copper_ore");
            var coal = new DefinitionId("coal");
            var player_inventory = new Inventory(20);
            player_inventory.Add(copper, 5);
            player_inventory.Add(coal, 3);
            var map = new GridMapState(2, 2);
            map.SetSurface(new GridPosition(0, 0), SurfaceType.Water);
            map.SetSurface(new GridPosition(1, 0), SurfaceType.Water);
            var route = Route(
                "route",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var production = new ProductionBuildingDefinition(
                "warehouse_process",
                new RecipeDefinition(
                    "idle_process",
                    1,
                    new ItemAmount[0],
                    new ItemAmount[0]));
            var definition = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                string.Empty,
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new[]
                {
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.South)
                },
                new[]
                {
                    new ItemAmount(copper, 4),
                    new ItemAmount(coal, 2)
                },
                10,
                new[] { new BuildingProductionVariant(production) });
            var state = new GameState(
                map,
                new[] { definition },
                new[] { route },
                new VesselState[0],
                player_inventory);
            var application = new GameApplication(state);
            var build_result = application.Execute(
                new BuildBuildingCommand(
                    "warehouse-1",
                    "warehouse",
                    new GridPosition(0, 1)));

            var destroy_result = application.Execute(
                new DestroyBuildingCommand("warehouse-1"));

            Assert.That(build_result.Succeeded, Is.True, build_result.Message);
            Assert.That(
                destroy_result.Succeeded,
                Is.True,
                destroy_result.Message);
            Assert.That(player_inventory.GetQuantity(copper), Is.EqualTo(5));
            Assert.That(player_inventory.GetQuantity(coal), Is.EqualTo(3));
            Assert.That(state.Buildings, Is.Empty);
            Assert.That(state.ProductionBuildings, Is.Empty);
            Assert.That(state.Ports, Is.Empty);
            Assert.That(state.PortCalls, Is.Empty);
            Assert.That(
                map.GetBuilding(new GridPosition(0, 1)),
                Is.Null);
        }

        [Test]
        public void DestroyBuilding_DiscardsRefundThatDoesNotFit()
        {
            var copper = new DefinitionId("copper_ore");
            var coal = new DefinitionId("coal");
            var player_inventory = new Inventory(10);
            player_inventory.Add(copper, 4);
            player_inventory.Add(coal, 6);
            var definition = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new BuildingPortDefinition[0],
                new[] { new ItemAmount(copper, 4) });
            var map = new GridMapState(1, 1);
            var state = new GameState(
                map,
                new[] { definition },
                new RouteDefinition[0],
                new VesselState[0],
                player_inventory);
            var application = new GameApplication(state);
            application.Execute(
                new BuildBuildingCommand(
                    "warehouse-1",
                    "warehouse",
                    new GridPosition(0, 0)));
            player_inventory.Add(coal, 4);

            var result = application.Execute(
                new DestroyBuildingCommand("warehouse-1"));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(result.Message, Does.Contain("버렸습니다"));
            Assert.That(state.Buildings, Is.Empty);
            Assert.That(
                map.GetBuilding(new GridPosition(0, 0)),
                Is.Null);
            Assert.That(player_inventory.GetQuantity(copper), Is.Zero);
            Assert.That(player_inventory.GetQuantity(coal), Is.EqualTo(10));
        }

        [Test]
        public void BuildBuilding_RegistersResourceProductionWithLiveSystem()
        {
            var copper = new DefinitionId("copper_ore");
            var recipe = new RecipeDefinition(
                "copper_mining",
                2,
                new ItemAmount[0],
                new[] { new ItemAmount(copper, 1) });
            var definition = new BuildingPlacementDefinition(
                "mine",
                "채굴장",
                string.Empty,
                BuildingCategory.Resource,
                1,
                1,
                SurfaceType.Land,
                new BuildingPortDefinition[0],
                new ItemAmount[0],
                20,
                new[]
                {
                    new BuildingProductionVariant(
                        new ProductionBuildingDefinition(
                            "copper_mine",
                            recipe),
                        copper.Value)
                });
            var map = new GridMapState(1, 1);
            map.SetResource(new GridPosition(0, 0), copper);
            var state = new GameState(
                map,
                new[] { definition },
                new RouteDefinition[0],
                new VesselState[0]);
            var production = new ProductionSystem(state.ProductionBuildings);

            var result = new GameApplication(state).Execute(
                new BuildBuildingCommand(
                    "mine-1",
                    "mine",
                    new GridPosition(0, 0)));
            production.Tick(1);
            production.Tick(2);

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(state.ProductionBuildings, Has.Count.EqualTo(1));
            Assert.That(
                state.Buildings[0].Inventory,
                Is.SameAs(state.ProductionBuildings[0].Inventory));
            Assert.That(
                state.ProductionBuildings[0].Inventory.PerItemCapacity,
                Is.EqualTo(definition.InventoryCapacity));
            Assert.That(
                state.Buildings[0].Inventory.GetQuantity(copper),
                Is.EqualTo(1));
        }

        [Test]
        public void BuildBuilding_RegistersInputRecipeProduction()
        {
            var copper = new DefinitionId("copper_ore");
            var coal = new DefinitionId("coal");
            var refined = new DefinitionId("refined_copper");
            var recipe = new RecipeDefinition(
                "smelting",
                3,
                new[]
                {
                    new ItemAmount(copper, 1),
                    new ItemAmount(coal, 1)
                },
                new[] { new ItemAmount(refined, 1) });
            var definition = new BuildingPlacementDefinition(
                "smelter",
                "제련소",
                string.Empty,
                BuildingCategory.Production,
                1,
                1,
                SurfaceType.Land,
                new BuildingPortDefinition[0],
                new ItemAmount[0],
                20,
                new[]
                {
                    new BuildingProductionVariant(
                        new ProductionBuildingDefinition(
                            "smelter",
                            recipe))
                });
            var state = new GameState(
                new GridMapState(1, 1),
                new[] { definition },
                new RouteDefinition[0],
                new VesselState[0]);
            var production = new ProductionSystem(state.ProductionBuildings);

            var result = new GameApplication(state).Execute(
                new BuildBuildingCommand(
                    "smelter-1",
                    "smelter",
                    new GridPosition(0, 0)));
            state.Buildings[0].Inventory.Add(copper, 1);
            state.Buildings[0].Inventory.Add(coal, 1);

            for (var tick = 1; tick <= 3; tick++)
                production.Tick(tick);

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(
                state.Buildings[0].Inventory.GetQuantity(refined),
                Is.EqualTo(1));
        }

        [Test]
        public void BuildBuilding_RejectsResourceProducerWithoutMatchingResource()
        {
            var copper = new DefinitionId("copper_ore");
            var recipe = new RecipeDefinition(
                "copper_mining",
                1,
                new ItemAmount[0],
                new[] { new ItemAmount(copper, 1) });
            var definition = new BuildingPlacementDefinition(
                "mine",
                "채굴장",
                string.Empty,
                BuildingCategory.Resource,
                1,
                1,
                SurfaceType.Land,
                new BuildingPortDefinition[0],
                new ItemAmount[0],
                20,
                new[]
                {
                    new BuildingProductionVariant(
                        new ProductionBuildingDefinition(
                            "copper_mine",
                            recipe),
                        copper.Value)
                });
            var state = new GameState(
                new GridMapState(1, 1),
                new[] { definition },
                new RouteDefinition[0],
                new VesselState[0]);

            var result = new GameApplication(state).Execute(
                new BuildBuildingCommand(
                    "mine-1",
                    "mine",
                    new GridPosition(0, 0)));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(state.Buildings, Is.Empty);
            Assert.That(state.ProductionBuildings, Is.Empty);
        }

        [Test]
        public void BuildBuilding_RejectsInsufficientCostWithoutMutation()
        {
            var copper = new DefinitionId("copper_ore");
            var coal = new DefinitionId("coal");
            var player_inventory = new Inventory(20);
            player_inventory.Add(copper, 5);
            player_inventory.Add(coal, 1);
            var map = new GridMapState(2, 2);
            var warehouse = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new BuildingPortDefinition[0],
                new[]
                {
                    new ItemAmount(copper, 4),
                    new ItemAmount(coal, 2)
                });
            var state = new GameState(
                map,
                new[] { warehouse },
                new RouteDefinition[0],
                new VesselState[0],
                player_inventory);

            var result = new GameApplication(state).Execute(
                new BuildBuildingCommand(
                    "warehouse-1",
                    "warehouse",
                    new GridPosition(0, 0)));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(player_inventory.GetQuantity(copper), Is.EqualTo(5));
            Assert.That(player_inventory.GetQuantity(coal), Is.EqualTo(1));
            Assert.That(state.Buildings, Is.Empty);
            Assert.That(map.GetBuilding(new GridPosition(0, 0)), Is.Null);
        }

        [Test]
        public void BuildBuilding_RotatesFootprintAndFixedPort()
        {
            var map = new GridMapState(3, 3);
            map.SetSurface(new GridPosition(0, 1), SurfaceType.Water);
            var warehouse = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                BuildingCategory.Logistics,
                2,
                1,
                SurfaceType.Land,
                new[]
                {
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.South)
                });
            var state = new GameState(
                map,
                new[] { warehouse },
                new RouteDefinition[0],
                new VesselState[0]);

            var result = new GameApplication(state).Execute(
                new BuildBuildingCommand(
                    "warehouse-1",
                    "warehouse",
                    new GridPosition(1, 0),
                    BuildingRotation.Clockwise90));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(
                map.GetBuilding(new GridPosition(1, 0)),
                Is.EqualTo("warehouse-1"));
            Assert.That(
                map.GetBuilding(new GridPosition(1, 1)),
                Is.EqualTo("warehouse-1"));
            Assert.That(
                warehouse.GetPortTile(
                    new GridPosition(1, 0),
                    warehouse.Ports[0],
                    BuildingRotation.Clockwise90),
                Is.EqualTo(new GridPosition(0, 1)));
            Assert.That(
                state.Buildings[0].Rotation,
                Is.EqualTo(BuildingRotation.Clockwise90));
            Assert.That(
                state.Buildings[0].Ports[0].DockingTile,
                Is.EqualTo(new GridPosition(0, 1)));
            Assert.That(
                state.TryGetPort(
                    "warehouse-1-port-0",
                    out var placed_port),
                Is.True);
            Assert.That(
                placed_port,
                Is.SameAs(state.Buildings[0].Ports[0]));
        }

        [Test]
        public void BuildBuilding_RegistersPortOnExistingRouteInRouteOrder()
        {
            var map = new GridMapState(3, 3);
            var route_tiles = new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0),
                new GridPosition(2, 0),
                new GridPosition(2, 1),
                new GridPosition(1, 1),
                new GridPosition(0, 1)
            };

            foreach (var tile in route_tiles)
                map.SetSurface(tile, SurfaceType.Water);

            var route = Route("loop", route_tiles);
            var first_port = new PortState(
                "first-port",
                new GridPosition(0, 0),
                new Inventory(10));
            var warehouse = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new[]
                {
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.South)
                });
            var state = new GameState(
                map,
                new[] { warehouse },
                new[] { route },
                new VesselState[0],
                new[]
                {
                    new RoutePortCall(
                        route,
                        first_port,
                        new CargoRule[0])
                });

            var result = new GameApplication(state).Execute(
                new BuildBuildingCommand(
                    "warehouse-1",
                    "warehouse",
                    new GridPosition(1, 2)));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(state.PortCalls, Has.Count.EqualTo(2));
            Assert.That(
                state.PortCalls[0].Port,
                Is.SameAs(first_port));
            Assert.That(
                state.PortCalls[1].Port.DockingTile,
                Is.EqualTo(new GridPosition(1, 1)));
            Assert.That(
                state.PortCalls[1].Port.InstanceId,
                Is.EqualTo("warehouse-1-port-0"));
            Assert.That(
                state.PortCalls[1].CargoRules,
                Is.Empty);
        }

        [Test]
        public void BuildingPlacement_RejectsPortFacingLand()
        {
            var map = new GridMapState(2, 2);
            var mine = new BuildingPlacementDefinition(
                "mine",
                "채굴장",
                BuildingCategory.Resource,
                1,
                1,
                SurfaceType.Land,
                new[]
                {
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.East)
                });

            var result = BuildingPlacementValidator.Validate(
                map,
                mine,
                new GridPosition(0, 0),
                BuildingRotation.Degrees0);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("수역"));
        }

        [Test]
        public void BuildingPlacement_RejectsPortFacingSea()
        {
            var map = new GridMapState(2, 1);
            map.SetSurface(new GridPosition(1, 0), SurfaceType.Sea);
            var export_building = new BuildingPlacementDefinition(
                "export",
                "수출항",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new[]
                {
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.East)
                });

            var result = BuildingPlacementValidator.Validate(
                map,
                export_building,
                new GridPosition(0, 0),
                BuildingRotation.Degrees0);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("수역"));
        }

        [Test]
        public void BuildBuilding_AllowsUnconnectedPortsWhenOneFacesWater()
        {
            var map = new GridMapState(3, 3);
            map.SetSurface(new GridPosition(2, 1), SurfaceType.Water);
            map.SetSurface(new GridPosition(2, 2), SurfaceType.Water);
            var route = Route(
                "east-route",
                new[]
                {
                    new GridPosition(2, 1),
                    new GridPosition(2, 2)
                });
            var origin = new GridPosition(1, 1);
            var warehouse = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new[]
                {
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.North),
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.East),
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.South),
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.West)
                });
            var state = new GameState(
                map,
                new[] { warehouse },
                new[] { route },
                new VesselState[0]);

            var result = new GameApplication(state).Execute(
                new BuildBuildingCommand(
                    "warehouse-1",
                    "warehouse",
                    origin));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(state.Buildings, Has.Count.EqualTo(1));
            Assert.That(state.Ports, Has.Count.EqualTo(1));
            Assert.That(state.Buildings[0].Ports, Has.Count.EqualTo(1));
            Assert.That(
                state.Buildings[0].Ports[0].InstanceId,
                Is.EqualTo("warehouse-1-port-1"));
            Assert.That(state.PortCalls, Has.Count.EqualTo(1));
            Assert.That(
                state.PortCalls[0].Port.DockingTile,
                Is.EqualTo(new GridPosition(2, 1)));
        }

        [Test]
        public void BuildBuilding_RejectsPlacementWhenEveryPortIsAlreadyOwned()
        {
            var map = new GridMapState(3, 3);
            map.SetSurface(new GridPosition(1, 1), SurfaceType.Water);
            var existing_definition = new BuildingPlacementDefinition(
                "east_port",
                "동쪽 항구",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new[]
                {
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.East)
                });
            var candidate_definition = new BuildingPlacementDefinition(
                "west_port",
                "서쪽 항구",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new[]
                {
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.West)
                });
            var state = new GameState(
                map,
                new[] { existing_definition, candidate_definition },
                new RouteDefinition[0],
                new VesselState[0]);
            state.AddBuilding(
                new PlacedBuilding(
                    "existing",
                    existing_definition,
                    new GridPosition(0, 1)));

            var result = new GameApplication(state).Execute(
                new BuildBuildingCommand(
                    "candidate",
                    "west_port",
                    new GridPosition(2, 1)));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("비어 있는 수역"));
            Assert.That(state.Buildings, Has.Count.EqualTo(1));
            Assert.That(state.Ports, Has.Count.EqualTo(1));
            Assert.That(
                state.TryGetPort("existing-port-0", out var owner),
                Is.True);
            Assert.That(owner.DockingTile, Is.EqualTo(new GridPosition(1, 1)));
            Assert.That(
                state.TryGetPort("candidate-port-0", out _),
                Is.False);
            Assert.That(
                map.GetBuilding(new GridPosition(2, 1)),
                Is.Null);
        }

        [Test]
        public void DestroyBuilding_RestoresSuppressedPortToNextBuilding()
        {
            var map = new GridMapState(5, 4);
            map.SetSurface(new GridPosition(2, 1), SurfaceType.Water);
            map.SetSurface(new GridPosition(2, 2), SurfaceType.Water);
            map.SetSurface(new GridPosition(3, 2), SurfaceType.Water);
            var route = Route(
                "route",
                new[]
                {
                    new GridPosition(2, 1),
                    new GridPosition(2, 2),
                    new GridPosition(3, 2)
                });
            var owner_definition = new BuildingPlacementDefinition(
                "owner",
                "선점 건물",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new[]
                {
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.East)
                });
            var candidate_definition = new BuildingPlacementDefinition(
                "candidate",
                "후순위 건물",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                new[]
                {
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.West),
                    new BuildingPortDefinition(
                        new GridPosition(0, 0),
                        BuildingPortDirection.North)
                });
            var state = new GameState(
                map,
                new[] { owner_definition, candidate_definition },
                new[] { route },
                new VesselState[0]);
            var application = new GameApplication(state);

            var owner_result = application.Execute(
                new BuildBuildingCommand(
                    "owner-1",
                    "owner",
                    new GridPosition(1, 1)));
            var candidate_result = application.Execute(
                new BuildBuildingCommand(
                    "candidate-1",
                    "candidate",
                    new GridPosition(3, 1)));

            Assert.That(owner_result.Succeeded, Is.True, owner_result.Message);
            Assert.That(candidate_result.Succeeded, Is.True, candidate_result.Message);
            Assert.That(state.Buildings[1].Ports, Has.Count.EqualTo(1));
            Assert.That(
                state.Buildings[1].Ports[0].InstanceId,
                Is.EqualTo("candidate-1-port-1"));

            var destroy_result = application.Execute(
                new DestroyBuildingCommand("owner-1"));

            Assert.That(destroy_result.Succeeded, Is.True, destroy_result.Message);
            Assert.That(state.Buildings, Has.Count.EqualTo(1));
            Assert.That(state.Buildings[0].Ports, Has.Count.EqualTo(2));
            Assert.That(
                state.TryGetPort("candidate-1-port-0", out var restored),
                Is.True);
            Assert.That(restored.DockingTile, Is.EqualTo(new GridPosition(2, 1)));
            Assert.That(state.PortCalls, Has.Count.EqualTo(2));
            Assert.That(
                state.TryGetPortCall(route.Id, restored.InstanceId, out _),
                Is.True);
        }

        [Test]
        public void GameState_ExposesBuildingCatalogMetadata()
        {
            var mine = new BuildingPlacementDefinition(
                "mine",
                "채굴장",
                "인접 자원 지형에서 원료를 채굴합니다.",
                BuildingCategory.Resource,
                1,
                1,
                SurfaceType.Land,
                new BuildingPortDefinition[0],
                new ItemAmount[0]);
            var state = new GameState(
                new GridMapState(1, 1),
                new[] { mine },
                new RouteDefinition[0],
                new VesselState[0]);

            Assert.That(state.BuildingDefinitions, Has.Count.EqualTo(1));
            Assert.That(mine.DisplayName, Is.EqualTo("채굴장"));
            Assert.That(
                mine.Description,
                Is.EqualTo("인접 자원 지형에서 원료를 채굴합니다."));
            Assert.That(mine.Category, Is.EqualTo(BuildingCategory.Resource));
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

        [Test]
        public void CreateRoute_RegistersEncounteredPortsInRequestedOrder()
        {
            var map = WaterMap(3, 1);
            var existing_route = Route(
                "existing",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var first_port = new PortState(
                "first-port",
                new GridPosition(1, 0),
                new Inventory(100));
            var second_port = new PortState(
                "second-port",
                new GridPosition(2, 0),
                new Inventory(100));
            var state = new GameState(
                map,
                new BuildingPlacementDefinition[0],
                new[] { existing_route },
                new VesselState[0],
                new[]
                {
                    new RoutePortCall(
                        existing_route,
                        first_port,
                        new CargoRule[0]),
                    new RoutePortCall(
                        existing_route,
                        second_port,
                        new CargoRule[0])
                });
            var application = new GameApplication(state);

            var result = application.Execute(
                new CreateRouteCommand(
                    "created",
                    "새 호선",
                    new[]
                    {
                        new GridPosition(0, 0),
                        new GridPosition(1, 0),
                        new GridPosition(2, 0),
                        new GridPosition(1, 0)
                    },
                    new[] { "second-port", "first-port" }));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(
                state.TryGetRoute(
                    new DefinitionId("created"),
                    out var created),
                Is.True);
            Assert.That(created.DisplayName, Is.EqualTo("새 호선"));
            Assert.That(state.PortCalls, Has.Count.EqualTo(4));
            Assert.That(
                state.PortCalls[2].Port.InstanceId,
                Is.EqualTo("second-port"));
            Assert.That(
                state.PortCalls[3].Port.InstanceId,
                Is.EqualTo("first-port"));
            Assert.That(state.PortCalls[2].Route, Is.SameAs(created));
        }

        [Test]
        public void CreateRoute_RejectsPortOutsidePath()
        {
            var map = WaterMap(3, 1);
            var existing_route = Route(
                "existing",
                new[]
                {
                    new GridPosition(1, 0),
                    new GridPosition(2, 0)
                });
            var outside_port = new PortState(
                "outside",
                new GridPosition(2, 0),
                new Inventory(100));
            var state = new GameState(
                map,
                new BuildingPlacementDefinition[0],
                new[] { existing_route },
                new VesselState[0],
                new[]
                {
                    new RoutePortCall(
                        existing_route,
                        outside_port,
                        new CargoRule[0])
                });
            var application = new GameApplication(state);

            var result = application.Execute(
                new CreateRouteCommand(
                    "created",
                    "새 호선",
                    new[]
                    {
                        new GridPosition(0, 0),
                        new GridPosition(1, 0)
                    },
                    new[] { "outside" }));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(
                state.TryGetRoute(
                    new DefinitionId("created"),
                    out _),
                Is.False);
            Assert.That(state.PortCalls, Has.Count.EqualTo(1));
        }

        [Test]
        public void ResetRoute_PreservesRetainedPortRulesAndReplacesOthers()
        {
            var copper = new DefinitionId("copper");
            var map = WaterMap(4, 2);
            var original = Route(
                "route",
                new[]
                {
                    new GridPosition(3, 0),
                    new GridPosition(2, 0)
                });
            var registry_route = Route(
                "registry",
                new[]
                {
                    new GridPosition(2, 0),
                    new GridPosition(2, 1)
                });
            var retained_port = new PortState(
                "retained",
                new GridPosition(0, 0),
                new Inventory(100));
            var removed_port = new PortState(
                "removed",
                new GridPosition(3, 0),
                new Inventory(100));
            var added_port = new PortState(
                "added",
                new GridPosition(2, 0),
                new Inventory(100));
            var retained_rules = new[]
            {
                new CargoRule(
                    copper,
                    CargoOperation.Load,
                    6)
            };
            var vessel = new VesselState(
                "vessel",
                new VesselDefinition("barge", 1f, 10),
                original);
            var state = new GameState(
                map,
                new BuildingPlacementDefinition[0],
                new[] { original, registry_route },
                new[] { vessel },
                new[]
                {
                    new RoutePortCall(
                        original,
                        retained_port,
                        retained_rules),
                    new RoutePortCall(
                        original,
                        removed_port,
                        new CargoRule[0]),
                    new RoutePortCall(
                        registry_route,
                        added_port,
                        new CargoRule[0])
                });
            var replacement_tiles = new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0),
                new GridPosition(2, 0),
                new GridPosition(2, 1),
                new GridPosition(1, 1),
                new GridPosition(0, 1)
            };

            var result = new GameApplication(state).Execute(
                new ResetRouteCommand(
                    original.Id.Value,
                    original.DisplayName,
                    replacement_tiles,
                    new[] { retained_port.InstanceId, added_port.InstanceId }));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(
                state.TryGetRoute(original.Id, out var replacement),
                Is.True);
            Assert.That(replacement.Tiles, Is.EqualTo(replacement_tiles));
            Assert.That(state.PortCalls, Has.Count.EqualTo(3));
            Assert.That(
                state.TryGetPortCall(
                    original.Id,
                    retained_port.InstanceId,
                    out var retained_call),
                Is.True);
            Assert.That(
                retained_call.CargoRules,
                Is.SameAs(retained_rules));
            Assert.That(
                state.TryGetPortCall(
                    original.Id,
                    added_port.InstanceId,
                    out var added_call),
                Is.True);
            Assert.That(added_call.CargoRules, Is.Empty);
            Assert.That(
                state.TryGetPortCall(
                    original.Id,
                    removed_port.InstanceId,
                    out _),
                Is.False);
            Assert.That(vessel.Position, Is.EqualTo(new GridPosition(3, 0)));
            Assert.That(vessel.Route, Is.SameAs(replacement));
            Assert.That(vessel.IsChangingRoute, Is.True);
        }

        [Test]
        public void SetCargoRules_UsesRegisteredPortCall()
        {
            var copper = new DefinitionId("copper");
            var map = WaterMap(2, 1);
            var route = Route(
                "route",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var call = new RoutePortCall(
                route,
                new PortState(
                    "port",
                    new GridPosition(0, 0),
                    new Inventory(100),
                    new[]
                    {
                        new PortCargoPolicy(
                            copper,
                            CargoOperationAvailability.LoadAndUnload,
                            CargoOperation.Load)
                    }),
                new CargoRule[0]);
            var state = new GameState(
                map,
                new BuildingPlacementDefinition[0],
                new[] { route },
                new[]
                {
                    new VesselState(
                        "vessel",
                        new VesselDefinition("barge", 1f, 10),
                        route)
                },
                new[] { call });
            var application = new GameApplication(state);
            var rules = new[]
            {
                new CargoRule(copper, CargoOperation.Load, 8)
            };

            var result = application.Execute(
                new SetCargoRulesCommand(route.Id, call.Port.InstanceId, rules));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(call.CargoRules, Is.SameAs(rules));
        }

        [Test]
        public void SetCargoRules_RejectsNegativeTransferAndDuplicateItem()
        {
            var copper = new DefinitionId("copper");
            var map = WaterMap(2, 1);
            var route = Route(
                "route",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var initial_rules = new[]
            {
                new CargoRule(copper, CargoOperation.Load, 5)
            };
            var call = new RoutePortCall(
                route,
                new PortState(
                    "port",
                    new GridPosition(0, 0),
                    new Inventory(100),
                    new[]
                    {
                        new PortCargoPolicy(
                            copper,
                            CargoOperationAvailability.LoadAndUnload,
                            CargoOperation.Load)
                    }),
                initial_rules);
            var state = new GameState(
                map,
                new BuildingPlacementDefinition[0],
                new[] { route },
                new[]
                {
                    new VesselState(
                        "vessel",
                        new VesselDefinition("barge", 1f, 10),
                        route)
                },
                new[] { call });
            var application = new GameApplication(state);

            var negative_transfer = application.Execute(
                new SetCargoRulesCommand(
                    route.Id,
                    call.Port.InstanceId,
                    new[] { new CargoRule(copper, CargoOperation.Load, -1) }));
            var duplicate = application.Execute(
                new SetCargoRulesCommand(
                    route.Id,
                    call.Port.InstanceId,
                    new[]
                    {
                        new CargoRule(copper, CargoOperation.Load, 3),
                        new CargoRule(copper, CargoOperation.Unload, 3)
                    }));

            Assert.That(negative_transfer.Succeeded, Is.False);
            Assert.That(duplicate.Succeeded, Is.False);
            Assert.That(call.CargoRules, Is.SameAs(initial_rules));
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
