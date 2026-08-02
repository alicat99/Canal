using System.Collections.Generic;
using Canel.Game.GridMap;

namespace Canel.Game.Routes
{
    public static class RouteLength
    {
        public static int Calculate(
            IReadOnlyList<GridPosition> tiles,
            bool is_closed)
        {
            if (tiles.Count == 0)
                return 0;

            return tiles.Count + (is_closed ? 1 : 0);
        }
    }
}
