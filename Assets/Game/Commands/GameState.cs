using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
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
        readonly Dictionary<string, PortState> ports = new();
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
                new RoutePortCall[0],
                new Inventory(0))
        {
        }

        public GameState(
            GridMapState map,
            IEnumerable<BuildingPlacementDefinition> building_definitions,
            IEnumerable<RouteDefinition> routes,
            IEnumerable<VesselState> vessels,
            Inventory player_inventory)
            : this(
                map,
                building_definitions,
                routes,
                vessels,
                new RoutePortCall[0],
                player_inventory)
        {
        }

        public GameState(
            GridMapState map,
            IEnumerable<BuildingPlacementDefinition> building_definitions,
            IEnumerable<RouteDefinition> routes,
            IEnumerable<VesselState> vessels,
            IEnumerable<RoutePortCall> port_calls)
            : this(
                map,
                building_definitions,
                routes,
                vessels,
                port_calls,
                new Inventory(0))
        {
        }

        public GameState(
            GridMapState map,
            IEnumerable<BuildingPlacementDefinition> building_definitions,
            IEnumerable<RouteDefinition> routes,
            IEnumerable<VesselState> vessels,
            IEnumerable<RoutePortCall> port_calls,
            Inventory player_inventory)
        {
            Map = map;
            PlayerInventory = player_inventory;

            foreach (var definition in building_definitions)
                this.building_definitions.Add(definition.Id, definition);

            foreach (var route in routes)
                this.routes.Add(route.Id, route);

            foreach (var vessel in vessels)
                this.vessels.Add(vessel.InstanceId, vessel);

            foreach (var port_call in port_calls)
                AddPortCall(port_call);
        }

        public GridMapState Map { get; }
        public Inventory PlayerInventory { get; }
        public IReadOnlyCollection<BuildingPlacementDefinition> BuildingDefinitions =>
            building_definitions.Values;
        public IReadOnlyCollection<RouteDefinition> Routes => routes.Values;
        public IReadOnlyCollection<VesselState> Vessels => vessels.Values;
        public IReadOnlyCollection<PortState> Ports => ports.Values;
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
            return ports.TryGetValue(port_id, out port);
        }

        public void SetRoute(RouteDefinition route)
        {
            routes[route.Id] = route;
        }

        public void AddPortCall(RoutePortCall port_call)
        {
            if (!ports.ContainsKey(port_call.Port.InstanceId))
                ports.Add(port_call.Port.InstanceId, port_call.Port);

            port_calls.Add(port_call);
        }

        internal void AddPortCallInRouteOrder(RoutePortCall port_call)
        {
            if (!ports.ContainsKey(port_call.Port.InstanceId))
                ports.Add(port_call.Port.InstanceId, port_call.Port);

            var route_index = GetRouteTileIndex(
                port_call.Route,
                port_call.Port.DockingTile);
            var insert_index = port_calls.Count;

            for (var index = 0; index < port_calls.Count; index++)
            {
                var existing = port_calls[index];

                if (!existing.Route.Id.Equals(port_call.Route.Id))
                    continue;

                insert_index = index + 1;
                var existing_route_index = GetRouteTileIndex(
                    existing.Route,
                    existing.Port.DockingTile);

                if (existing_route_index > route_index)
                {
                    insert_index = index;
                    break;
                }
            }

            port_calls.Insert(insert_index, port_call);
        }

        public void AddBuilding(PlacedBuilding building)
        {
            buildings.Add(building);

            foreach (var port in building.Ports)
                ports.Add(port.InstanceId, port);
        }

        static int GetRouteTileIndex(
            RouteDefinition route,
            GridPosition tile)
        {
            for (var index = 0; index < route.Tiles.Count; index++)
            {
                if (route.Tiles[index].Equals(tile))
                    return index;
            }

            return int.MaxValue;
        }
    }
}
