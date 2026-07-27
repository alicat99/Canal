using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Routes;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class GameState
    {
        readonly Dictionary<DefinitionId, BuildingPlacementDefinition> building_definitions =
            new();
        readonly Dictionary<DefinitionId, RouteDefinition> routes = new();
        readonly Dictionary<string, VesselState> vessels = new();
        readonly List<PlacedBuilding> buildings = new();

        public GameState(
            GridMapState map,
            IEnumerable<BuildingPlacementDefinition> building_definitions,
            IEnumerable<RouteDefinition> routes,
            IEnumerable<VesselState> vessels)
        {
            Map = map;

            foreach (var definition in building_definitions)
                this.building_definitions.Add(definition.Id, definition);

            foreach (var route in routes)
                this.routes.Add(route.Id, route);

            foreach (var vessel in vessels)
                this.vessels.Add(vessel.InstanceId, vessel);
        }

        public GridMapState Map { get; }
        public IReadOnlyCollection<RouteDefinition> Routes => routes.Values;
        public IReadOnlyCollection<VesselState> Vessels => vessels.Values;
        public IReadOnlyList<PlacedBuilding> Buildings => buildings;

        public bool TryGetBuildingDefinition(
            DefinitionId id,
            out BuildingPlacementDefinition definition)
        {
            return building_definitions.TryGetValue(id, out definition);
        }

        public bool TryGetRoute(DefinitionId id, out RouteDefinition route)
        {
            return routes.TryGetValue(id, out route);
        }

        public bool TryGetVessel(string id, out VesselState vessel)
        {
            return vessels.TryGetValue(id, out vessel);
        }

        public void SetRoute(RouteDefinition route)
        {
            routes[route.Id] = route;
        }

        public void AddBuilding(PlacedBuilding building)
        {
            buildings.Add(building);
        }
    }
}
