using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Production;

namespace Canel.Game.Routes
{
    public sealed class VesselState
    {
        float travel_progress;
        IReadOnlyList<GridPosition> navigation_tiles;
        int navigation_index;
        int target_route_index;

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
        public bool HasRoute => Route != null;
        public int RouteIndex =>
            IsChangingRoute || IsRouteUnreachable
                ? target_route_index
                : navigation_index;
        public IReadOnlyList<GridPosition> NavigationTiles =>
            navigation_tiles;
        public int NavigationIndex => navigation_index;
        public int NavigationRevision { get; private set; }
        public bool IsChangingRoute { get; private set; }
        public bool IsRouteUnreachable { get; private set; }
        public bool IsFollowingRoute =>
            HasRoute && !IsChangingRoute && !IsRouteUnreachable;
        public bool IsNavigationClosed => !IsChangingRoute;
        public float TravelProgress => travel_progress;
        public float TotalTravelDistance { get; private set; }
        public GridPosition Position => navigation_tiles[navigation_index];
        public GridPosition NextPosition =>
            !HasRoute || IsRouteUnreachable
                ? Position
                : navigation_tiles[
                    (navigation_index + 1) % navigation_tiles.Count];

        public bool WillEnterNextTile(float speed_multiplier = 1f)
        {
            return HasRoute
                && travel_progress
                    + Definition.TilesPerTick * speed_multiplier >= 1f;
        }

        public int Advance(float speed_multiplier = 1f)
        {
            if (!HasRoute || IsRouteUnreachable)
                return 0;

            var travel_distance =
                Definition.TilesPerTick * speed_multiplier;
            travel_progress += travel_distance;
            TotalTravelDistance += travel_distance;
            var moved_tiles = 0;

            while (travel_progress >= 1f)
            {
                travel_progress -= 1f;
                navigation_index++;
                moved_tiles++;

                if (IsChangingRoute
                    && navigation_index == navigation_tiles.Count - 1)
                {
                    CompleteRouteChange();
                    continue;
                }

                navigation_index %= navigation_tiles.Count;
            }

            return moved_tiles;
        }

        public void AssignRoute(RouteDefinition route, int route_index)
        {
            Route = route;
            navigation_tiles = route.Tiles;
            navigation_index = route_index;
            target_route_index = route_index;
            IsChangingRoute = false;
            IsRouteUnreachable = false;
            travel_progress = 0f;
            TotalTravelDistance = 0f;
            NavigationRevision++;
        }

        public void BeginRouteChange(
            RouteDefinition route,
            int route_index,
            IReadOnlyList<GridPosition> path)
        {
            Route = route;
            target_route_index = route_index;
            IsRouteUnreachable = false;

            if (path.Count == 1)
            {
                navigation_tiles = route.Tiles;
                navigation_index = route_index;
                IsChangingRoute = false;
                travel_progress = 0f;
            }
            else
            {
                navigation_tiles = path;
                navigation_index = 0;
                IsChangingRoute = true;
            }

            NavigationRevision++;
        }

        public void SetRouteUnreachable(RouteDefinition route)
        {
            Route = route;
            target_route_index = 0;
            IsChangingRoute = false;
            IsRouteUnreachable = true;
            travel_progress = 0f;
        }

        public void DetachRoute()
        {
            var position = Position;
            Route = null;
            navigation_tiles = new[] { position };
            navigation_index = 0;
            target_route_index = 0;
            IsChangingRoute = false;
            IsRouteUnreachable = false;
            travel_progress = 0f;
            TotalTravelDistance = 0f;
            NavigationRevision++;
        }

        void CompleteRouteChange()
        {
            navigation_tiles = Route.Tiles;
            navigation_index = target_route_index;
            IsChangingRoute = false;
            NavigationRevision++;
        }
    }
}
