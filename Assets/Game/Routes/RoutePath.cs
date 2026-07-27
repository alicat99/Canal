using System.Collections.Generic;
using Canel.Game.GridMap;

namespace Canel.Game.Routes
{
    public static class RoutePath
    {
        public static IReadOnlyList<GridPosition> CreateRoundTrip(
            IReadOnlyList<GridPosition> outbound_tiles)
        {
            var tiles = new List<GridPosition>(outbound_tiles);

            for (var i = outbound_tiles.Count - 2; i > 0; i--)
                tiles.Add(outbound_tiles[i]);

            return tiles;
        }
    }
}
