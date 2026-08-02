using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.Exports;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
using Canel.Game.Research;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using Canel.Game.Traffic;

namespace Canel.Game.Prototype
{
    public sealed class PrototypeWorld
    {
        public PrototypeWorld(
            GridMapState map,
            IReadOnlyList<ItemDefinition> items,
            IReadOnlyList<ISimulationSystem> systems,
            PortServiceSystem port_service,
            TrafficSystem traffic,
            ExportSystem exports,
            ResearchApplication research,
            PrototypeCampaignProgression campaign,
            GameState game_state,
            GameApplication application)
        {
            Map = map;
            Items = items;
            Systems = systems;
            PortService = port_service;
            Traffic = traffic;
            Exports = exports;
            Research = research;
            Campaign = campaign;
            GameState = game_state;
            Application = application;
        }

        public GridMapState Map { get; }
        public IReadOnlyList<RouteDefinition> Routes => GameState.Routes;
        public IReadOnlyList<VesselState> Vessels => GameState.Vessels;
        public IReadOnlyList<ItemDefinition> Items { get; }
        public Inventory PlayerInventory => GameState.PlayerInventory;
        public IReadOnlyList<RoutePortCall> PortCalls => GameState.PortCalls;
        public IReadOnlyList<ISimulationSystem> Systems { get; }
        public PortServiceSystem PortService { get; }
        public TrafficSystem Traffic { get; }
        public ExportSystem Exports { get; }
        public ResearchApplication Research { get; }
        public PrototypeCampaignProgression Campaign { get; }
        public GameState GameState { get; }
        public GameApplication Application { get; }
    }
}
