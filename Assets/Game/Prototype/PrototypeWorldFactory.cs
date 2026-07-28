using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.Exports;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using Canel.Game.Traffic;

namespace Canel.Game.Prototype
{
    public static class PrototypeWorldFactory
    {
        static readonly DefinitionId Copper = new DefinitionId("copper_ore");
        static readonly DefinitionId Coal = new DefinitionId("coal");
        static readonly DefinitionId RefinedCopper = new DefinitionId("refined_copper");
        static readonly DefinitionId Timber = new DefinitionId("timber");
        static readonly DefinitionId Grain = new DefinitionId("grain");
        static readonly DefinitionId Salt = new DefinitionId("salt");
        static readonly DefinitionId Stone = new DefinitionId("stone");
        static readonly DefinitionId Tools = new DefinitionId("tools");
        static readonly DefinitionId Textiles = new DefinitionId("textiles");
        static readonly DefinitionId Pottery = new DefinitionId("pottery");

        static readonly ItemAmount[] ShowcaseRequirements =
        {
            new ItemAmount(Copper, 8),
            new ItemAmount(Coal, 6),
            new ItemAmount(RefinedCopper, 4),
            new ItemAmount(Timber, 5),
            new ItemAmount(Grain, 7),
            new ItemAmount(Salt, 3),
            new ItemAmount(Stone, 6),
            new ItemAmount(Tools, 4),
            new ItemAmount(Textiles, 8),
            new ItemAmount(Pottery, 2)
        };

        public static PrototypeWorld Create()
        {
            var map = PrototypeMapFactory.Create();
            AddBuildingOccupancy(map);

            var items = CreateItemDefinitions();
            var production_buildings = CreateProductionBuildings();
            var warehouses = CreateWarehouses();
            var routes = CreateRoutes();
            var vessels = CreateVessels(routes);
            var docking = new DockingRegistry();
            var export_inventory = new Inventory(2000);
            SeedShowcaseExportInventory(export_inventory);
            var port_calls = CreatePortCalls(
                production_buildings,
                warehouses,
                routes,
                export_inventory);
            var production = new ProductionSystem(production_buildings);
            var service = new PortServiceSystem(vessels, port_calls, docking);
            var traffic = new TrafficSystem(
                map,
                vessels,
                docking,
                new MergeRoundRobin());
            var exports = new ExportSystem(CreateCampaign(), export_inventory);
            var systems = new ISimulationSystem[]
            {
                production,
                service,
                traffic,
                exports
            };
            var game_state = new GameState(
                map,
                CreateBuildingDefinitions(),
                routes,
                vessels,
                port_calls);

            return new PrototypeWorld(
                map,
                routes,
                vessels,
                items,
                port_calls,
                systems,
                traffic,
                exports,
                game_state,
                new GameApplication(game_state));
        }

        static IReadOnlyList<ProductionBuilding> CreateProductionBuildings()
        {
            return new[]
            {
                CreateProducer("copper-mine-a", "copper_mining", Copper, 1, 2),
                CreateProducer("copper-mine-b", "copper_mining", Copper, 1, 2),
                CreateProducer("coal-mine", "coal_mining", Coal, 1, 3),
                CreateSmelter()
            };
        }

        static IReadOnlyList<WarehouseState> CreateWarehouses()
        {
            return new[]
            {
                CreateWarehouse(
                    "copper-warehouse-a",
                    "구리 창고 A",
                    new GridPosition(3, 4),
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)),
                CreateWarehouse(
                    "copper-warehouse-b",
                    "구리 창고 B",
                    new GridPosition(3, 6),
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)),
                CreateWarehouse(
                    "coal-warehouse",
                    "석탄 창고",
                    new GridPosition(11, 5),
                    new GridPosition(0, 0),
                    new GridPosition(-1, 0))
            };
        }

        static IReadOnlyList<RouteDefinition> CreateRoutes()
        {
            return new[]
            {
                new RouteDefinition(
                    "copper_branch_a",
                    "구리 지선 A",
                    RoutePath.CreateRoundTrip(HorizontalTiles(1, 3, 4))),
                new RouteDefinition(
                    "copper_branch_b",
                    "구리 지선 B",
                    RoutePath.CreateRoundTrip(HorizontalTiles(1, 3, 6))),
                new RouteDefinition(
                    "coal_branch",
                    "석탄 지선",
                    RoutePath.CreateRoundTrip(HorizontalTiles(11, 13, 5, reverse: true))),
                new RouteDefinition(
                    "central_loop",
                    "중앙 단방향 순환",
                    CentralLoopTiles())
            };
        }

        static IReadOnlyList<VesselState> CreateVessels(
            IReadOnlyList<RouteDefinition> routes)
        {
            var branch_type = new VesselDefinition("branch_barge", 0.5f, 12);
            var loop_type = new VesselDefinition("loop_barge", 0.5f, 18);

            return new[]
            {
                new VesselState("copper-a-1", branch_type, routes[0]),
                new VesselState("copper-b-1", branch_type, routes[1]),
                new VesselState("coal-1", branch_type, routes[2]),
                new VesselState("loop-1", loop_type, routes[3], 0),
                new VesselState("loop-2", loop_type, routes[3], 5),
                new VesselState("loop-3", loop_type, routes[3], 11),
                new VesselState("loop-4", loop_type, routes[3], 16)
            };
        }

        static IReadOnlyList<RoutePortCall> CreatePortCalls(
            IReadOnlyList<ProductionBuilding> production,
            IReadOnlyList<WarehouseState> warehouses,
            IReadOnlyList<RouteDefinition> routes,
            Inventory export_inventory)
        {
            var branch_load = new[]
            {
                new CargoRule(Copper, CargoOperation.Load, 6, 12)
            };
            var coal_load = new[]
            {
                new CargoRule(Coal, CargoOperation.Load, 6, 12)
            };
            var branch_unload_copper = new[]
            {
                new CargoRule(Copper, CargoOperation.Unload, 0, 12)
            };
            var branch_unload_coal = new[]
            {
                new CargoRule(Coal, CargoOperation.Unload, 0, 12)
            };
            var loop_load_copper = new[]
            {
                new CargoRule(Copper, CargoOperation.Load, 3, 6)
            };

            return new[]
            {
                new RoutePortCall(
                    routes[0],
                    new PortState(
                        "copper-mine-a-port",
                        "구리 광산 A",
                        new GridPosition(1, 4),
                        production[0].Inventory),
                    branch_load),
                new RoutePortCall(routes[0], warehouses[0].Ports[0], branch_unload_copper),
                new RoutePortCall(
                    routes[1],
                    new PortState(
                        "copper-mine-b-port",
                        "구리 광산 B",
                        new GridPosition(1, 6),
                        production[1].Inventory),
                    branch_load),
                new RoutePortCall(routes[1], warehouses[1].Ports[0], branch_unload_copper),
                new RoutePortCall(
                    routes[2],
                    new PortState(
                        "coal-mine-port",
                        "석탄 광산",
                        new GridPosition(13, 5),
                        production[2].Inventory),
                    coal_load),
                new RoutePortCall(routes[2], warehouses[2].Ports[0], branch_unload_coal),
                new RoutePortCall(routes[3], warehouses[0].Ports[1], loop_load_copper),
                new RoutePortCall(routes[3], warehouses[1].Ports[1], loop_load_copper),
                new RoutePortCall(
                    routes[3],
                    warehouses[2].Ports[1],
                    new[] { new CargoRule(Coal, CargoOperation.Load, 3, 6) }),
                new RoutePortCall(
                    routes[3],
                    new PortState(
                        "smelter-port",
                        "구리 제련소",
                        new GridPosition(7, 7),
                        production[3].Inventory),
                    new[]
                    {
                        new CargoRule(Copper, CargoOperation.Unload, 3, 6),
                        new CargoRule(Coal, CargoOperation.Unload, 0, 6),
                        new CargoRule(RefinedCopper, CargoOperation.Load, 0, 6)
                    }),
                new RoutePortCall(
                    routes[3],
                    new PortState(
                        "export-port",
                        "수출항",
                        new GridPosition(7, 3),
                        export_inventory),
                    new[]
                    {
                        new CargoRule(Copper, CargoOperation.Unload, 0, 6),
                        new CargoRule(Coal, CargoOperation.Unload, 3, 6),
                        new CargoRule(RefinedCopper, CargoOperation.Unload, 0, 6)
                    })
            };
        }

        static ExportCampaignDefinition CreateCampaign()
        {
            return new ExportCampaignDefinition(
                "prototype_campaign",
                new[]
                {
                    new ExportOrderDefinition(
                        "showcase_export",
                        "복합 수출 목표",
                        600,
                        ShowcaseRequirements),
                    new ExportOrderDefinition(
                        "first_refined",
                        "첫 제련 구리",
                        500,
                        new[]
                        {
                            new ItemAmount(Copper, 10),
                            new ItemAmount(RefinedCopper, 4)
                        }),
                    new ExportOrderDefinition(
                        "scaled_refined",
                        "확대 제련 구리",
                        700,
                        new[]
                        {
                            new ItemAmount(Copper, 16),
                            new ItemAmount(RefinedCopper, 10)
                        })
                });
        }

        static IReadOnlyList<ItemDefinition> CreateItemDefinitions()
        {
            return new[]
            {
                new ItemDefinition("copper_ore", "구리 원석"),
                new ItemDefinition("coal", "석탄"),
                new ItemDefinition("refined_copper", "제련 구리"),
                new ItemDefinition("timber", "목재"),
                new ItemDefinition("grain", "곡물"),
                new ItemDefinition("salt", "소금"),
                new ItemDefinition("stone", "석재"),
                new ItemDefinition("tools", "공구"),
                new ItemDefinition("textiles", "직물"),
                new ItemDefinition("pottery", "도자기")
            };
        }

        static void SeedShowcaseExportInventory(Inventory export_inventory)
        {
            for (var i = 3; i < ShowcaseRequirements.Length; i++)
            {
                var requirement = ShowcaseRequirements[i];
                export_inventory.Add(requirement.ItemId, requirement.Amount);
            }
        }

        static IReadOnlyList<BuildingPlacementDefinition> CreateBuildingDefinitions()
        {
            return new[]
            {
                new BuildingPlacementDefinition(
                    "mine",
                    "채굴장",
                    BuildingCategory.Resource,
                    1,
                    1,
                    SurfaceType.Land),
                new BuildingPlacementDefinition(
                    "smelter",
                    "제련소",
                    BuildingCategory.Production,
                    2,
                    1,
                    SurfaceType.Land),
                new BuildingPlacementDefinition(
                    "warehouse",
                    "창고",
                    BuildingCategory.Logistics,
                    2,
                    1,
                    SurfaceType.Land)
            };
        }

        static ProductionBuilding CreateProducer(
            string instance_id,
            string recipe_id,
            DefinitionId output,
            int amount,
            int duration_ticks)
        {
            var recipe = new RecipeDefinition(
                recipe_id,
                duration_ticks,
                new ItemAmount[0],
                new[] { new ItemAmount(output, amount) });
            var definition = new ProductionBuildingDefinition(
                $"{recipe_id}_building",
                1000,
                recipe);
            return new ProductionBuilding(instance_id, definition);
        }

        static ProductionBuilding CreateSmelter()
        {
            var recipe = new RecipeDefinition(
                "copper_smelting",
                3,
                new[]
                {
                    new ItemAmount(Copper, 1),
                    new ItemAmount(Coal, 1)
                },
                new[] { new ItemAmount(RefinedCopper, 1) });
            return new ProductionBuilding(
                "smelter",
                new ProductionBuildingDefinition("smelter", 1000, recipe));
        }

        static WarehouseState CreateWarehouse(
            string id,
            string display_name,
            GridPosition origin,
            params GridPosition[] offsets)
        {
            return new WarehouseState(
                id,
                display_name,
                origin,
                new WarehouseDefinition("warehouse", 1000, offsets));
        }

        static IReadOnlyList<GridPosition> HorizontalTiles(
            int first_x,
            int last_x,
            int y,
            bool reverse = false)
        {
            var tiles = new List<GridPosition>();

            if (reverse)
            {
                for (var x = last_x; x >= first_x; x--)
                    tiles.Add(new GridPosition(x, y));
            }
            else
            {
                for (var x = first_x; x <= last_x; x++)
                    tiles.Add(new GridPosition(x, y));
            }

            return tiles;
        }

        static IReadOnlyList<GridPosition> CentralLoopTiles()
        {
            var tiles = new List<GridPosition>();

            for (var y = 3; y <= 7; y++)
                tiles.Add(new GridPosition(4, y));

            for (var x = 5; x <= 10; x++)
                tiles.Add(new GridPosition(x, 7));

            for (var y = 6; y >= 3; y--)
                tiles.Add(new GridPosition(10, y));

            for (var x = 9; x >= 5; x--)
                tiles.Add(new GridPosition(x, 3));

            return tiles;
        }

        static void AddBuildingOccupancy(GridMapState map)
        {
            map.SetBuilding(new GridPosition(0, 4), "copper-mine-a");
            map.SetBuilding(new GridPosition(0, 6), "copper-mine-b");
            map.SetBuilding(new GridPosition(14, 5), "coal-mine");
            map.SetBuilding(new GridPosition(7, 8), "smelter");
            map.SetBuilding(new GridPosition(8, 8), "smelter");
            map.SetBuilding(new GridPosition(3, 5), "copper-warehouse-a");
            map.SetBuilding(new GridPosition(3, 7), "copper-warehouse-b");
            map.SetBuilding(new GridPosition(11, 6), "coal-warehouse");
        }
    }
}
