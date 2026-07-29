using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Routes;

namespace Canel.Game.Commands
{
    static class VesselRoutePlanner
    {
        static readonly GridPosition[] Directions =
        {
            new GridPosition(1, 0),
            new GridPosition(0, 1),
            new GridPosition(-1, 0),
            new GridPosition(0, -1)
        };

        public static bool TryPlan(
            GameState state,
            VesselState vessel,
            RouteDefinition route,
            out IReadOnlyList<GridPosition> path,
            out int route_index)
        {
            var start = vessel.TravelProgress > 0f
                ? vessel.NextPosition
                : vessel.Position;
            var targets = GetAvailableTargets(state, vessel, route);
            var queue = new Queue<GridPosition>();
            var previous =
                new Dictionary<GridPosition, GridPosition?>();
            queue.Enqueue(start);
            previous.Add(start, null);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                if (targets.TryGetValue(current, out route_index))
                {
                    path = Reconstruct(previous, current);

                    if (!start.Equals(vessel.Position))
                    {
                        var continued_path =
                            new List<GridPosition>(path.Count + 1)
                            {
                                vessel.Position
                            };
                        continued_path.AddRange(path);
                        path = continued_path;
                    }

                    return true;
                }

                foreach (var direction in Directions)
                {
                    var next = new GridPosition(
                        current.X + direction.X,
                        current.Y + direction.Y);

                    if (!IsInside(state.Map, next)
                        || !state.Map.IsNavigable(next)
                        || previous.ContainsKey(next))
                    {
                        continue;
                    }

                    previous.Add(next, current);
                    queue.Enqueue(next);
                }
            }

            path = null;
            route_index = -1;
            return false;
        }

        static Dictionary<GridPosition, int> GetAvailableTargets(
            GameState state,
            VesselState vessel,
            RouteDefinition route)
        {
            var occupied = new HashSet<GridPosition>();

            foreach (var other in state.Vessels)
            {
                if (other != vessel)
                    occupied.Add(other.Position);
            }

            var targets = new Dictionary<GridPosition, int>();

            for (var index = 0; index < route.Tiles.Count; index++)
            {
                var tile = route.Tiles[index];

                if (!occupied.Contains(tile)
                    && !targets.ContainsKey(tile))
                {
                    targets.Add(tile, index);
                }
            }

            return targets;
        }

        static List<GridPosition> Reconstruct(
            IReadOnlyDictionary<GridPosition, GridPosition?> previous,
            GridPosition target)
        {
            var reversed = new List<GridPosition>();
            GridPosition? current = target;

            while (current.HasValue)
            {
                reversed.Add(current.Value);
                current = previous[current.Value];
            }

            reversed.Reverse();
            return reversed;
        }

        static bool IsInside(GridMapState map, GridPosition position)
        {
            return position.X >= 0
                && position.X < map.Width
                && position.Y >= 0
                && position.Y < map.Height;
        }
    }
}
