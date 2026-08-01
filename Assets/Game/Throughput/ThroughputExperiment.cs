using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using Canel.Game.Traffic;

namespace Canel.Game.Throughput
{
    public sealed class ThroughputExperiment
    {
        const int MapWidth = 20;
        const int MapHeight = 5;
        const int CargoCapacity = 8;

        static readonly DefinitionId Copper = new DefinitionId("copper_ore");

        public ThroughputResult Run(ThroughputScenario scenario, int tick_count)
        {
            var world = scenario == ThroughputScenario.LongRoundTrip
                ? CreateLongRoundTripWorld()
                : CreateSplitLoopWorld();
            var clock = new SimulationClock(1f, world.Systems);

            for (var tick = 0; tick < tick_count; tick++)
                clock.Advance(1f);

            return new ThroughputResult(
                scenario,
                tick_count,
                world.VesselCount,
                world.Metrics.ExportedItems,
                world.Metrics.DelayedVesselTicks);
        }

        public IReadOnlyList<ThroughputResult> RunComparison(int tick_count)
        {
            return new[]
            {
                Run(ThroughputScenario.LongRoundTrip, tick_count),
                Run(ThroughputScenario.SplitOneWayLoop, tick_count)
            };
        }

        static ExperimentWorld CreateLongRoundTripWorld()
        {
            var map = CreateWaterMap();
            var mine = CreateMine();
            var export_inventory = new Inventory(100000);
            var route = new RouteDefinition(
                "long_round_trip",
                "장거리 왕복",
                RoutePath.CreateRoundTrip(HorizontalTiles(0, 19, 2)));
            var vessels = new List<VesselState>
            {
                CreateVessel("long-1", route, 0),
                CreateVessel("long-2", route, 19)
            };
            var docking = new DockingRegistry();
            var calls = new[]
            {
                LoadCall(route, new PortState("mine-port", new GridPosition(0, 2), mine.Inventory)),
                UnloadCall(
                    route,
                    new PortState("export-port", new GridPosition(19, 2), export_inventory))
            };

            return CreateWorld(map, mine, export_inventory, vessels, docking, calls);
        }

        static ExperimentWorld CreateSplitLoopWorld()
        {
            var map = CreateWaterMap();
            var mine = CreateMine();
            var export_inventory = new Inventory(100000);
            var warehouse = new WarehouseState(
                "warehouse",
                new GridPosition(2, 2),
                new WarehouseDefinition(
                    "warehouse",
                    100000,
                    new[]
                    {
                        new GridPosition(0, 0),
                        new GridPosition(1, 0)
                    }));
            var branch_route = new RouteDefinition(
                "branch",
                "구리 지선",
                RoutePath.CreateRoundTrip(HorizontalTiles(0, 2, 2)));
            var loop_route = new RouteDefinition(
                "one_way_loop",
                "중앙 단방향 순환",
                CentralLoopTiles());
            var vessels = new List<VesselState>
            {
                CreateVessel("branch-1", branch_route, 0),
                CreateVessel("loop-1", loop_route, 0),
                CreateVessel("loop-2", loop_route, 5),
                CreateVessel("loop-3", loop_route, 11),
                CreateVessel("loop-4", loop_route, 16)
            };
            var docking = new DockingRegistry();
            var calls = new[]
            {
                LoadCall(
                    branch_route,
                    new PortState("mine-port", new GridPosition(0, 2), mine.Inventory)),
                UnloadCall(branch_route, warehouse.Ports[0]),
                LoadCall(loop_route, warehouse.Ports[1]),
                UnloadCall(
                    loop_route,
                    new PortState("export-port", new GridPosition(12, 2), export_inventory))
            };

            return CreateWorld(map, mine, export_inventory, vessels, docking, calls);
        }

        static ExperimentWorld CreateWorld(
            GridMapState map,
            ProductionBuilding mine,
            Inventory export_inventory,
            IReadOnlyList<VesselState> vessels,
            DockingRegistry docking,
            IReadOnlyList<RoutePortCall> calls)
        {
            var production = new ProductionSystem(new[] { mine });
            var service = new PortServiceSystem(vessels, calls, docking);
            var traffic = new TrafficSystem(
                map,
                vessels,
                docking,
                new MergeRoundRobin());
            var metrics = new ThroughputMetricsSystem(
                export_inventory,
                Copper,
                vessels,
                traffic);

            return new ExperimentWorld(
                new ISimulationSystem[] { production, service, traffic, metrics },
                metrics,
                vessels.Count);
        }

        static ProductionBuilding CreateMine()
        {
            var recipe = new RecipeDefinition(
                "copper_mining",
                1,
                new ItemAmount[0],
                new[] { new ItemAmount(Copper, 1) });
            var definition = new ProductionBuildingDefinition(
                "copper_mine",
                recipe);
            return new ProductionBuilding(
                "mine",
                definition,
                Inventory.CreatePerItemCapacity(100000));
        }

        static VesselState CreateVessel(
            string id,
            RouteDefinition route,
            int route_index)
        {
            return new VesselState(
                id,
                new VesselDefinition("barge", 1f, CargoCapacity),
                route,
                route_index);
        }

        static RoutePortCall LoadCall(RouteDefinition route, PortState port)
        {
            return new RoutePortCall(
                route,
                port,
                new[]
                {
                    new CargoRule(Copper, CargoOperation.Load, CargoCapacity, CargoCapacity)
                });
        }

        static RoutePortCall UnloadCall(RouteDefinition route, PortState port)
        {
            return new RoutePortCall(
                route,
                port,
                new[]
                {
                    new CargoRule(Copper, CargoOperation.Unload, 0, CargoCapacity)
                });
        }

        static GridMapState CreateWaterMap()
        {
            var map = new GridMapState(MapWidth, MapHeight);

            foreach (var position in map.Positions)
                map.SetSurface(position, SurfaceType.Water);

            return map;
        }

        static IReadOnlyList<GridPosition> HorizontalTiles(
            int first_x,
            int last_x,
            int y)
        {
            var tiles = new List<GridPosition>();

            for (var x = first_x; x <= last_x; x++)
                tiles.Add(new GridPosition(x, y));

            return tiles;
        }

        static IReadOnlyList<GridPosition> CentralLoopTiles()
        {
            var tiles = new List<GridPosition>();

            for (var x = 3; x <= 12; x++)
                tiles.Add(new GridPosition(x, 1));

            tiles.Add(new GridPosition(12, 2));

            for (var x = 12; x >= 3; x--)
                tiles.Add(new GridPosition(x, 3));

            tiles.Add(new GridPosition(3, 2));
            return tiles;
        }

        sealed class ExperimentWorld
        {
            public ExperimentWorld(
                IReadOnlyList<ISimulationSystem> systems,
                ThroughputMetricsSystem metrics,
                int vessel_count)
            {
                Systems = systems;
                Metrics = metrics;
                VesselCount = vessel_count;
            }

            public IReadOnlyList<ISimulationSystem> Systems { get; }
            public ThroughputMetricsSystem Metrics { get; }
            public int VesselCount { get; }
        }
    }
}
