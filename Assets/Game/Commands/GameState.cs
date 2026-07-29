using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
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
        readonly List<RoutePortCall> port_calls = new();

        public GameState(
            GridMapState map,
            IEnumerable<BuildingPlacementDefinition> building_definitions,
            IEnumerable<RouteDefinition> routes,
            IEnumerable<VesselState> vessels)
            : this(
                map,
                building_definitions,
                routes,
                vessels,
                new RoutePortCall[0])
        {
        }

        public GameState(
            GridMapState map,
            IEnumerable<BuildingPlacementDefinition> building_definitions,
            IEnumerable<RouteDefinition> routes,
            IEnumerable<VesselState> vessels,
            IEnumerable<RoutePortCall> port_calls)
        {
            Map = map;

            foreach (var definition in building_definitions)
                this.building_definitions.Add(definition.Id, definition);

            foreach (var route in routes)
                this.routes.Add(route.Id, route);

            foreach (var vessel in vessels)
                this.vessels.Add(vessel.InstanceId, vessel);

            this.port_calls.AddRange(port_calls);
        }

        public GridMapState Map { get; }
        public IReadOnlyCollection<BuildingPlacementDefinition> BuildingDefinitions =>
            building_definitions.Values;
        public IReadOnlyCollection<RouteDefinition> Routes => routes.Values;
        public IReadOnlyCollection<VesselState> Vessels => vessels.Values;
        public IReadOnlyList<PlacedBuilding> Buildings => buildings;
        public IReadOnlyList<RoutePortCall> PortCalls => port_calls;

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

        public bool TryGetPortCall(
            DefinitionId route_id,
            string port_id,
            out RoutePortCall port_call)
        {
            foreach (var candidate in port_calls)
            {
                if (candidate.Route.Id.Equals(route_id)
                    && candidate.Port.InstanceId == port_id)
                {
                    port_call = candidate;
                    return true;
                }
            }

            port_call = null;
            return false;
        }

        public bool TryGetPort(string port_id, out PortState port)
        {
            foreach (var port_call in port_calls)
            {
                if (port_call.Port.InstanceId != port_id)
                    continue;

                port = port_call.Port;
                return true;
            }

            port = null;
            return false;
        }

        public void SetRoute(RouteDefinition route)
        {
            routes[route.Id] = route;
        }

        public void AddPortCall(RoutePortCall port_call)
        {
            port_calls.Add(port_call);
        }

        public void AddBuilding(PlacedBuilding building)
        {
            buildings.Add(building);
        }
    }
}
