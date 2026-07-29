using Canel.Game.GridMap;
using Canel.Game.Routes;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public static class RouteTileSnap
    {
        public static GridPosition FindNearest(
            RouteDefinition route,
            Vector2 grid_position)
        {
            var nearest = route.Tiles[0];
            var nearest_distance = float.MaxValue;

            foreach (var tile in route.Tiles)
            {
                var offset = grid_position - new Vector2(tile.X, tile.Y);
                var distance = offset.sqrMagnitude;

                if (distance >= nearest_distance)
                    continue;

                nearest = tile;
                nearest_distance = distance;
            }

            return nearest;
        }
    }
}
