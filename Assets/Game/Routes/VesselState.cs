using Canel.Game.GridMap;
using Canel.Game.Production;

namespace Canel.Game.Routes
{
    public sealed class VesselState
    {
        float travel_progress;

        public VesselState(
            string instance_id,
            VesselDefinition definition,
            RouteDefinition route,
            int route_index = 0)
        {
            InstanceId = instance_id;
            Definition = definition;
            Cargo = new Inventory(definition.CargoCapacity);
            AssignRoute(route, route_index);
        }

        public string InstanceId { get; }
        public VesselDefinition Definition { get; }
        public Inventory Cargo { get; }
        public RouteDefinition Route { get; private set; }
        public int RouteIndex { get; private set; }
        public float TravelProgress => travel_progress;
        public GridPosition Position => Route.Tiles[RouteIndex];
        public GridPosition NextPosition => Route.Tiles[(RouteIndex + 1) % Route.Tiles.Count];

        public bool WillEnterNextTile(float speed_multiplier = 1f)
        {
            return travel_progress + Definition.TilesPerTick * speed_multiplier >= 1f;
        }

        public int Advance(float speed_multiplier = 1f)
        {
            travel_progress += Definition.TilesPerTick * speed_multiplier;
            var moved_tiles = 0;

            while (travel_progress >= 1f)
            {
                travel_progress -= 1f;
                RouteIndex = (RouteIndex + 1) % Route.Tiles.Count;
                moved_tiles++;
            }

            return moved_tiles;
        }

        public void AssignRoute(RouteDefinition route, int route_index)
        {
            Route = route;
            RouteIndex = route_index;
            travel_progress = 0f;
        }
    }
}
