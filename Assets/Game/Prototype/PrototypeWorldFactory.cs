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

        public static PrototypeWorld Create()
        {
            var map = PrototypeMapFactory.Create();
            AddBuildingOccupancy(map);

            var items = CreateItemDefinitions();
            var production_buildings =
                new List<ProductionBuilding>(CreateProductionBuildings());
            var warehouses = CreateWarehouses();
            var routes = new List<RouteDefinition>(CreateRoutes());
            var vessels = new List<VesselState>(CreateVessels(routes));
            var building_definitions = CreateBuildingDefinitions();
            var docking = new DockingRegistry();
            var export_inventory = new Inventory(2000);
            var initial_buildings = CreateInitialBuildingPlacements(
                production_buildings,
                warehouses,
                export_inventory,
                PrototypeMapFactory.ExportPortPosition,
                PrototypeMapFactory.ExportPortDirection);
            var game_state = new GameState(
                map,
                building_definitions,
                routes,
                vessels,
                System.Array.Empty<RoutePortCall>(),
                export_inventory,
                new[] { CreateVesselPurchaseDefinition() },
                production_buildings);
            var production = new ProductionSystem(
                game_state.ProductionBuildings);

            foreach (var building in initial_buildings)
                game_state.AddBuilding(building);

            foreach (var port_call in CreatePortCalls(
                         initial_buildings,
                         routes,
                         PrototypeMapFactory.ExportPortDockingTile))
            {
                game_state.AddPortCall(port_call);
            }

            var service = new PortServiceSystem(
                game_state.Vessels,
                game_state.PortCalls,
                docking);
            var traffic = new TrafficSystem(
                map,
                game_state.Vessels,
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
            return new PrototypeWorld(
                map,
                items,
                systems,
                traffic,
                exports,
                game_state,
                new GameApplication(game_state));
        }

        static VesselPurchaseDefinition CreateVesselPurchaseDefinition()
        {
            return new VesselPurchaseDefinition(
                "general_vessel",
                "일반 선박",
                "선택한 호선을 따라 화물을 운송하는 기본 선박입니다.",
                "general",
                "일반",
                new VesselDefinition("player_barge", 0.25f, 18),
                new[]
                {
                    new ItemAmount(Copper, 2),
                    new ItemAmount(Coal, 1)
                },
                new[] { new ItemAmount(Copper, 1) });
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
                    new GridPosition(3, 3)),
                CreateWarehouse(
                    "copper-warehouse-b",
                    "구리 창고 B",
                    new GridPosition(3, 7)),
                CreateWarehouse(
                    "coal-warehouse",
                    "석탄 창고",
                    new GridPosition(11, 6))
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
                    CentralLoopTiles()),
                new RouteDefinition(
                    "passing_demo",
                    "교행 실험선",
                    RoutePath.CreateRoundTrip(
                        HorizontalTiles(12, 18, 9))),
                new RouteDefinition(
                    "mixed_overlap_demo",
                    "중첩 혼합 검증선",
                    MixedOverlapDemoTiles())
            };
        }

        static IReadOnlyList<VesselState> CreateVessels(
            IReadOnlyList<RouteDefinition> routes)
        {
            var branch_type = new VesselDefinition("branch_barge", 0.25f, 12);
            var loop_type = new VesselDefinition("loop_barge", 0.25f, 18);
            var passing_type = new VesselDefinition("passing_barge", 0.25f, 0);

            return new[]
            {
                new VesselState("copper-a-1", branch_type, routes[0]),
                new VesselState("copper-b-1", branch_type, routes[1]),
                new VesselState("coal-1", branch_type, routes[2]),
                new VesselState("loop-1", loop_type, routes[3], 0),
                new VesselState("loop-2", loop_type, routes[3], 5),
                new VesselState("loop-3", loop_type, routes[3], 11),
                new VesselState("loop-4", loop_type, routes[3], 16),
                new VesselState("passing-east", passing_type, routes[4], 3),
                new VesselState("passing-west", passing_type, routes[4], 8)
            };
        }

        static IReadOnlyList<RoutePortCall> CreatePortCalls(
            IReadOnlyList<PlacedBuilding> buildings,
            IReadOnlyList<RouteDefinition> routes,
            GridPosition export_port_tile)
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
                    FindPort(
                        buildings,
                        "copper-mine-a",
                        new GridPosition(1, 4)),
                    branch_load),
                new RoutePortCall(
                    routes[0],
                    FindPort(
                        buildings,
                        "copper-warehouse-a",
                        new GridPosition(3, 4)),
                    branch_unload_copper),
                new RoutePortCall(
                    routes[1],
                    FindPort(
                        buildings,
                        "copper-mine-b",
                        new GridPosition(1, 6)),
                    branch_load),
                new RoutePortCall(
                    routes[1],
                    FindPort(
                        buildings,
                        "copper-warehouse-b",
                        new GridPosition(3, 6)),
                    branch_unload_copper),
                new RoutePortCall(
                    routes[2],
                    FindPort(
                        buildings,
                        "coal-mine",
                        new GridPosition(13, 5)),
                    coal_load),
                new RoutePortCall(
                    routes[2],
                    FindPort(
                        buildings,
                        "coal-warehouse",
                        new GridPosition(11, 5)),
                    branch_unload_coal),
                new RoutePortCall(
                    routes[3],
                    FindPort(
                        buildings,
                        "copper-warehouse-a",
                        new GridPosition(4, 3)),
                    loop_load_copper),
                new RoutePortCall(
                    routes[3],
                    FindPort(
                        buildings,
                        "copper-warehouse-b",
                        new GridPosition(4, 7)),
                    loop_load_copper),
                new RoutePortCall(
                    routes[3],
                    FindPort(
                        buildings,
                        "smelter",
                        new GridPosition(7, 7)),
                    new[]
                    {
                        new CargoRule(Copper, CargoOperation.Unload, 3, 6),
                        new CargoRule(Coal, CargoOperation.Unload, 0, 6),
                        new CargoRule(RefinedCopper, CargoOperation.Load, 0, 6)
                    }),
                new RoutePortCall(
                    routes[3],
                    FindPort(
                        buildings,
                        "coal-warehouse",
                        new GridPosition(10, 6)),
                    new[] { new CargoRule(Coal, CargoOperation.Load, 3, 6) }),
                new RoutePortCall(
                    routes[3],
                    FindPort(
                        buildings,
                        "export_port",
                        export_port_tile),
                    new[]
                    {
                        new CargoRule(Copper, CargoOperation.Unload, 0, 6),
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
                        "raw_copper",
                        "원료 구리",
                        300,
                        new[] { new ItemAmount(Copper, 8) }),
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
                new ItemDefinition("refined_copper", "제련 구리")
            };
        }

        static IReadOnlyList<BuildingPlacementDefinition> CreateBuildingDefinitions()
        {
            return new[]
            {
                new BuildingPlacementDefinition(
                    "mine",
                    "채굴장",
                    "인접 자원 지형에서 원료를 채굴해 항구 재고에 저장합니다.",
                    BuildingCategory.Resource,
                    1,
                    1,
                    SurfaceType.Land,
                    OnePort(
                        new GridPosition(0, 0),
                        BuildingPortDirection.East),
                    new[]
                    {
                        new ItemAmount(Copper, 2),
                        new ItemAmount(Coal, 1)
                    },
                    1000,
                    new[]
                    {
                        new BuildingProductionVariant(
                            CreateProducerDefinition(
                                "copper_mining_building",
                                "copper_mining",
                                Copper,
                                1,
                                2),
                            Copper.Value),
                        new BuildingProductionVariant(
                            CreateProducerDefinition(
                                "coal_mining_building",
                                "coal_mining",
                                Coal,
                                1,
                                3),
                            Coal.Value)
                    }),
                new BuildingPlacementDefinition(
                    "smelter",
                    "제련소",
                    "구리 원석과 석탄을 소비해 제련 구리를 생산합니다.",
                    BuildingCategory.Production,
                    1,
                    1,
                    SurfaceType.Land,
                    OnePort(
                        new GridPosition(0, 0),
                        BuildingPortDirection.South),
                    new[]
                    {
                        new ItemAmount(Copper, 4),
                        new ItemAmount(Coal, 2)
                    },
                    1000,
                    new[]
                    {
                        new BuildingProductionVariant(
                            CreateSmelterDefinition())
                    }),
                new BuildingPlacementDefinition(
                    "warehouse",
                    "창고",
                    "운송 화물을 보관해 호선 사이의 환적 거점을 구성합니다.",
                    BuildingCategory.Logistics,
                    1,
                    1,
                    SurfaceType.Land,
                    FourPorts(),
                    new[] { new ItemAmount(RefinedCopper, 2) },
                    1000)
            };
        }

        static IReadOnlyList<PlacedBuilding>
            CreateInitialBuildingPlacements(
                IReadOnlyList<ProductionBuilding> production,
                IReadOnlyList<WarehouseState> warehouses,
                Inventory export_inventory,
                GridPosition export_port_position,
                BuildingPortDirection export_port_direction)
        {
            var mine = new BuildingPlacementDefinition(
                "mine",
                "채굴장",
                BuildingCategory.Resource,
                1,
                1,
                SurfaceType.Land,
                OnePort(
                    new GridPosition(0, 0),
                    BuildingPortDirection.East));
            var smelter = new BuildingPlacementDefinition(
                "smelter",
                "제련소",
                BuildingCategory.Production,
                1,
                1,
                SurfaceType.Land,
                OnePort(
                    new GridPosition(0, 0),
                    BuildingPortDirection.South));
            var warehouse = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                FourPorts());
            var export_port = new BuildingPlacementDefinition(
                "export_port",
                "수출항",
                BuildingCategory.Logistics,
                1,
                1,
                SurfaceType.Land,
                OnePort(
                    new GridPosition(0, 0),
                    export_port_direction));

            return new[]
            {
                new PlacedBuilding(
                    "copper-mine-a",
                    "구리 광산 A",
                    mine,
                    new GridPosition(0, 4),
                    BuildingRotation.Degrees0,
                    production[0].Inventory),
                new PlacedBuilding(
                    "copper-mine-b",
                    "구리 광산 B",
                    mine,
                    new GridPosition(0, 6),
                    BuildingRotation.Degrees0,
                    production[1].Inventory),
                new PlacedBuilding(
                    "coal-mine",
                    "석탄 광산",
                    mine,
                    new GridPosition(14, 5),
                    BuildingRotation.Degrees180,
                    production[2].Inventory),
                new PlacedBuilding(
                    "smelter",
                    "구리 제련소",
                    smelter,
                    new GridPosition(7, 8),
                    BuildingRotation.Degrees0,
                    production[3].Inventory),
                new PlacedBuilding(
                    "copper-warehouse-a",
                    "구리 창고 A",
                    warehouse,
                    new GridPosition(3, 3),
                    BuildingRotation.Degrees0,
                    warehouses[0].Inventory),
                new PlacedBuilding(
                    "copper-warehouse-b",
                    "구리 창고 B",
                    warehouse,
                    new GridPosition(3, 7),
                    BuildingRotation.Degrees0,
                    warehouses[1].Inventory),
                new PlacedBuilding(
                    "coal-warehouse",
                    "석탄 창고",
                    warehouse,
                    new GridPosition(11, 6),
                    BuildingRotation.Clockwise90,
                    warehouses[2].Inventory),
                new PlacedBuilding(
                    "export_port",
                    "수출항",
                    export_port,
                    export_port_position,
                    BuildingRotation.Degrees0,
                    export_inventory)
            };
        }

        static IReadOnlyList<BuildingPortDefinition> OnePort(
            GridPosition cell_offset,
            BuildingPortDirection direction)
        {
            return new[]
            {
                new BuildingPortDefinition(cell_offset, direction)
            };
        }

        static IReadOnlyList<BuildingPortDefinition> FourPorts()
        {
            var cell = new GridPosition(0, 0);

            return new[]
            {
                new BuildingPortDefinition(cell, BuildingPortDirection.North),
                new BuildingPortDefinition(cell, BuildingPortDirection.East),
                new BuildingPortDefinition(cell, BuildingPortDirection.South),
                new BuildingPortDefinition(cell, BuildingPortDirection.West)
            };
        }

        static PortState FindPort(
            IReadOnlyList<PlacedBuilding> buildings,
            string building_id,
            GridPosition docking_tile)
        {
            foreach (var building in buildings)
            {
                if (building.InstanceId != building_id)
                    continue;

                foreach (var port in building.Ports)
                {
                    if (port.DockingTile.Equals(docking_tile))
                        return port;
                }
            }

            throw new KeyNotFoundException(
                $"건물 '{building_id}'의 항구 {docking_tile}을 찾을 수 없습니다.");
        }

        static ProductionBuilding CreateProducer(
            string instance_id,
            string recipe_id,
            DefinitionId output,
            int amount,
            int duration_ticks)
        {
            return new ProductionBuilding(
                instance_id,
                CreateProducerDefinition(
                    $"{recipe_id}_building",
                    recipe_id,
                    output,
                    amount,
                    duration_ticks));
        }

        static ProductionBuilding CreateSmelter()
        {
            return new ProductionBuilding(
                "smelter",
                CreateSmelterDefinition());
        }

        static ProductionBuildingDefinition CreateProducerDefinition(
            string building_id,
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
            return new ProductionBuildingDefinition(
                building_id,
                1000,
                recipe);
        }

        static ProductionBuildingDefinition CreateSmelterDefinition()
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
            return new ProductionBuildingDefinition(
                "smelter",
                1000,
                recipe);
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

        static IReadOnlyList<GridPosition> MixedOverlapDemoTiles()
        {
            return new[]
            {
                new GridPosition(11, 12),
                new GridPosition(12, 12),
                new GridPosition(13, 12),
                new GridPosition(14, 12),
                new GridPosition(14, 13),
                new GridPosition(14, 14),
                new GridPosition(14, 15),
                new GridPosition(14, 16),
                new GridPosition(15, 16),
                new GridPosition(16, 16),
                new GridPosition(17, 16),
                new GridPosition(18, 16),
                new GridPosition(19, 16),
                new GridPosition(19, 15),
                new GridPosition(19, 14),
                new GridPosition(19, 13),
                new GridPosition(19, 12),
                new GridPosition(18, 12),
                new GridPosition(17, 12),
                new GridPosition(16, 12),
                new GridPosition(15, 12),
                new GridPosition(14, 12),
                new GridPosition(13, 12),
                new GridPosition(12, 12)
            };
        }

        static void AddBuildingOccupancy(GridMapState map)
        {
            map.SetBuilding(new GridPosition(0, 4), "copper-mine-a");
            map.SetBuilding(new GridPosition(0, 6), "copper-mine-b");
            map.SetBuilding(new GridPosition(14, 5), "coal-mine");
            map.SetBuilding(new GridPosition(7, 8), "smelter");
            map.SetBuilding(new GridPosition(3, 3), "copper-warehouse-a");
            map.SetBuilding(new GridPosition(3, 7), "copper-warehouse-b");
            map.SetBuilding(new GridPosition(11, 6), "coal-warehouse");
        }
    }
}
