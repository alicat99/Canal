using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Routes;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteTileSelection
    {
        readonly List<RouteDefinition> matches = new();

        GridPosition last_tile;
        bool has_last_tile;
        int selected_index;

        public RouteDefinition SelectNext(
            IEnumerable<RouteDefinition> routes,
            GridPosition tile)
        {
            matches.Clear();

            foreach (var route in routes)
            {
                if (Contains(route, tile))
                    matches.Add(route);
            }

            if (matches.Count == 0)
            {
                has_last_tile = false;
                return null;
            }

            if (has_last_tile && last_tile.Equals(tile))
                selected_index = (selected_index + 1) % matches.Count;
            else
                selected_index = 0;

            last_tile = tile;
            has_last_tile = true;
            return matches[selected_index];
        }

        public void Reset()
        {
            matches.Clear();
            has_last_tile = false;
            selected_index = 0;
        }

        static bool Contains(RouteDefinition route, GridPosition tile)
        {
            foreach (var route_tile in route.Tiles)
            {
                if (route_tile.Equals(tile))
                    return true;
            }

            return false;
        }
    }
}
