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
        readonly Dictionary<DefinitionId, VesselPurchaseDefinition> vessel_purchases_by_id =
            new();
        readonly Dictionary<DefinitionId, RouteDefinition> routes_by_id = new();
        readonly Dictionary<string, VesselState> vessels_by_id = new();
        readonly Dictionary<string, PortState> ports = new();
        readonly List<RouteDefinition> routes = new();
        readonly List<VesselState> vessels = new();
        readonly List<VesselPurchaseDefinition> vessel_purchases = new();
        readonly List<PlacedBuilding> buildings = new();
        readonly List<ProductionBuilding> production_buildings = new();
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
            Inventory player_inventory,
            IEnumerable<VesselPurchaseDefinition> vessel_purchases = null,
            IEnumerable<ProductionBuilding> production_buildings = null,
            IGameProgression progression = null)
        {
            Map = map;
            PlayerInventory = player_inventory;
            Progression = progression ?? UnrestrictedGameProgression.Instance;

            foreach (var definition in building_definitions)
                this.building_definitions.Add(definition.Id, definition);

            foreach (var route in routes)
            {
                routes_by_id.Add(route.Id, route);
                this.routes.Add(route);
            }

            foreach (var vessel in vessels)
            {
                vessels_by_id.Add(vessel.InstanceId, vessel);
                this.vessels.Add(vessel);
            }

            if (vessel_purchases != null)
            {
                foreach (var purchase in vessel_purchases)
                {
                    vessel_purchases_by_id.Add(purchase.Id, purchase);
                    this.vessel_purchases.Add(purchase);
                }
            }

            if (production_buildings != null)
            {
                foreach (var building in production_buildings)
                    this.production_buildings.Add(building);
            }

            foreach (var port_call in port_calls)
                AddPortCall(port_call);
        }

        public GridMapState Map { get; }
        public Inventory PlayerInventory { get; }
        public IGameProgression Progression { get; }
        public int PurchasedVesselCount { get; private set; }
        public IReadOnlyCollection<BuildingPlacementDefinition> BuildingDefinitions =>
            building_definitions.Values;
        public IReadOnlyList<RouteDefinition> Routes => routes;
        public IReadOnlyList<VesselState> Vessels => vessels;
        public IReadOnlyList<VesselPurchaseDefinition> VesselPurchases =>
            vessel_purchases;
        public IReadOnlyCollection<PortState> Ports => ports.Values;
        public IReadOnlyList<PlacedBuilding> Buildings => buildings;
        public IReadOnlyList<ProductionBuilding> ProductionBuildings =>
            production_buildings;
        public IReadOnlyList<RoutePortCall> PortCalls => port_calls;

        public bool TryGetBuildingDefinition(
            DefinitionId id,
            out BuildingPlacementDefinition definition)
        {
            return building_definitions.TryGetValue(id, out definition);
        }

        public bool TryGetRoute(DefinitionId id, out RouteDefinition route)
        {
            return routes_by_id.TryGetValue(id, out route);
        }

        public bool TryGetVesselPurchase(
            DefinitionId id,
            out VesselPurchaseDefinition purchase)
        {
            return vessel_purchases_by_id.TryGetValue(id, out purchase);
        }

        public bool TryGetVessel(string id, out VesselState vessel)
        {
            return vessels_by_id.TryGetValue(id, out vessel);
        }

        public bool TryGetBuilding(string id, out PlacedBuilding building)
        {
            foreach (var candidate in buildings)
            {
                if (candidate.InstanceId != id)
                    continue;

                building = candidate;
                return true;
            }

            building = null;
            return false;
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

        public int GetMaximumCargoCapacity(DefinitionId route_id)
        {
            var maximum_capacity = 0;

            foreach (var vessel in vessels)
            {
                if (vessel.HasRoute
                    && vessel.Route.Id.Equals(route_id))
                {
                    maximum_capacity = System.Math.Max(
                        maximum_capacity,
                        vessel.Definition.CargoCapacity);
                }
            }

            if (maximum_capacity > 0)
                return maximum_capacity;

            foreach (var purchase in vessel_purchases)
            {
                maximum_capacity = System.Math.Max(
                    maximum_capacity,
                    purchase.Vessel.CargoCapacity);
            }

            return maximum_capacity;
        }

        public void SetRoute(RouteDefinition route)
        {
            if (!routes_by_id.TryGetValue(route.Id, out var existing))
            {
                routes_by_id.Add(route.Id, route);
                routes.Add(route);
                return;
            }

            routes_by_id[route.Id] = route;
            routes[routes.IndexOf(existing)] = route;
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

        internal void ReplaceRoutePortCalls(
            DefinitionId route_id,
            IEnumerable<RoutePortCall> replacements)
        {
            port_calls.RemoveAll(
                call => call.Route.Id.Equals(route_id));

            foreach (var replacement in replacements)
                AddPortCall(replacement);
        }

        public void AddBuilding(PlacedBuilding building)
        {
            buildings.Add(building);

            foreach (var port in building.Ports)
                ports.Add(port.InstanceId, port);
        }

        internal void AddProductionBuilding(ProductionBuilding building)
        {
            production_buildings.Add(building);
        }

        internal void AddPurchasedVessel(VesselState vessel)
        {
            vessels_by_id.Add(vessel.InstanceId, vessel);
            vessels.Add(vessel);
            PurchasedVesselCount++;
        }

        internal void RemoveVessel(VesselState vessel)
        {
            vessels_by_id.Remove(vessel.InstanceId);
            vessels.Remove(vessel);
        }

        internal void RemoveBuilding(PlacedBuilding building)
        {
            for (var y = 0; y < building.Definition.GetHeight(building.Rotation); y++)
            for (var x = 0; x < building.Definition.GetWidth(building.Rotation); x++)
            {
                var tile = new GridPosition(
                    building.Origin.X + x,
                    building.Origin.Y + y);

                if (Map.GetBuilding(tile) == building.InstanceId)
                    Map.SetBuilding(tile, null);
            }

            var removed_port_ids = new HashSet<string>();

            foreach (var port in building.Ports)
            {
                removed_port_ids.Add(port.InstanceId);
                ports.Remove(port.InstanceId);
            }

            port_calls.RemoveAll(
                port_call => removed_port_ids.Contains(
                    port_call.Port.InstanceId));
            production_buildings.RemoveAll(
                production => production.InstanceId == building.InstanceId);
            buildings.Remove(building);
            RestoreAvailableBuildingPorts();
        }

        void RestoreAvailableBuildingPorts()
        {
            var occupied_tiles = new HashSet<GridPosition>();

            foreach (var port in ports.Values)
                occupied_tiles.Add(port.DockingTile);

            foreach (var building in buildings)
            {
                var available = new List<BuildingPortDefinition>();

                foreach (var definition in building.Definition.Ports)
                {
                    var tile = building.Definition.GetPortTile(
                        building.Origin,
                        definition,
                        building.Rotation);

                    if (!IsWater(tile) || !occupied_tiles.Add(tile))
                        continue;

                    available.Add(definition);
                }

                foreach (var port in building.ActivatePorts(available))
                {
                    ports.Add(port.InstanceId, port);
                    RegisterRouteCalls(port);
                }
            }
        }

        void RegisterRouteCalls(PortState port)
        {
            foreach (var route in routes)
            {
                if (GetRouteTileIndex(route, port.DockingTile) == int.MaxValue)
                    continue;

                AddPortCallInRouteOrder(
                    new RoutePortCall(
                        route,
                        port,
                        port.CreateDefaultCargoRules(
                            GetMaximumCargoCapacity(route.Id))));
            }
        }

        bool IsWater(GridPosition tile)
        {
            if (tile.X < 0 || tile.X >= Map.Width
                || tile.Y < 0 || tile.Y >= Map.Height)
            {
                return false;
            }

            return Map.GetSurface(tile) == SurfaceType.Water;
        }

        internal void RemoveRoute(RouteDefinition route)
        {
            routes_by_id.Remove(route.Id);
            routes.Remove(route);
            port_calls.RemoveAll(
                port_call => port_call.Route.Id.Equals(route.Id));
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
