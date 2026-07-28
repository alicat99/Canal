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
    public sealed class PrototypeWorld
    {
        public PrototypeWorld(
            GridMapState map,
            IReadOnlyList<RouteDefinition> routes,
            IReadOnlyList<VesselState> vessels,
            IReadOnlyList<ItemDefinition> items,
            IReadOnlyList<RoutePortCall> port_calls,
            IReadOnlyList<ISimulationSystem> systems,
            TrafficSystem traffic,
            ExportSystem exports,
            GameState game_state,
            GameApplication application)
        {
            Map = map;
            Routes = routes;
            Vessels = vessels;
            Items = items;
            PortCalls = port_calls;
            Systems = systems;
            Traffic = traffic;
            Exports = exports;
            GameState = game_state;
            Application = application;
        }

        public GridMapState Map { get; }
        public IReadOnlyList<RouteDefinition> Routes { get; }
        public IReadOnlyList<VesselState> Vessels { get; }
        public IReadOnlyList<ItemDefinition> Items { get; }
        public IReadOnlyList<RoutePortCall> PortCalls { get; }
        public IReadOnlyList<ISimulationSystem> Systems { get; }
        public TrafficSystem Traffic { get; }
        public ExportSystem Exports { get; }
        public GameState GameState { get; }
        public GameApplication Application { get; }
    }
}
