using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Routes;

namespace Canel.Game.Traffic
{
    public sealed class MergeRoundRobin
    {
        readonly Dictionary<GridPosition, GridPosition> last_directions = new();

        public VesselState Select(
            GridPosition target,
            IReadOnlyList<VesselState> candidates)
        {
            var ordered = new List<VesselState>(candidates);
            ordered.Sort(CompareCandidates);

            var selected_index = 0;

            if (last_directions.TryGetValue(target, out var last_direction))
            {
                for (var i = 0; i < ordered.Count; i++)
                {
                    if (ordered[i].Position.Equals(last_direction))
                    {
                        selected_index = (i + 1) % ordered.Count;
                        break;
                    }
                }
            }

            var selected = ordered[selected_index];
            last_directions[target] = selected.Position;
            return selected;
        }

        static int CompareCandidates(VesselState first, VesselState second)
        {
            var x_comparison = first.Position.X.CompareTo(second.Position.X);

            if (x_comparison != 0)
                return x_comparison;

            var y_comparison = first.Position.Y.CompareTo(second.Position.Y);

            return y_comparison != 0
                ? y_comparison
                : string.CompareOrdinal(first.InstanceId, second.InstanceId);
        }
    }
}
