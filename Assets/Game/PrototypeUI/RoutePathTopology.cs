using System;
using System.Collections.Generic;
using Canel.Game.GridMap;

namespace Canel.Game.PrototypeUI
{
    public sealed class RoutePathTopology
    {
        readonly Edge[] edges;
        readonly bool[] overlapping_segments;

        public RoutePathTopology(
            IReadOnlyList<GridPosition> tiles,
            bool closed = true)
        {
            var segment_count = closed
                ? tiles.Count
                : Math.Max(0, tiles.Count - 1);
            edges = new Edge[segment_count];
            overlapping_segments = new bool[segment_count];
            var visit_counts = new Dictionary<Edge, int>();

            for (var index = 0; index < segment_count; index++)
            {
                var edge = new Edge(
                    tiles[index],
                    closed
                        ? tiles[(index + 1) % tiles.Count]
                        : tiles[index + 1]);
                edges[index] = edge;
                visit_counts.TryGetValue(edge, out var count);
                visit_counts[edge] = count + 1;
            }

            for (var index = 0; index < segment_count; index++)
                overlapping_segments[index] = visit_counts[edges[index]] > 1;
        }

        public int SegmentCount => overlapping_segments.Length;

        public bool IsOverlapping(int segment_index)
        {
            return overlapping_segments[segment_index];
        }

        public bool SharesEdge(int first_segment, int second_segment)
        {
            return edges[first_segment].Equals(edges[second_segment]);
        }

        public bool IsOverlapVisible(
            int segment_index,
            int growing_overlap_segment = -1)
        {
            if (!IsOverlapping(segment_index))
                return false;

            if (growing_overlap_segment < 0
                || growing_overlap_segment >= SegmentCount
                || !IsOverlapping(growing_overlap_segment)
                || !SharesEdge(
                    segment_index,
                    growing_overlap_segment))
            {
                return true;
            }

            return segment_index == growing_overlap_segment;
        }

        readonly struct Edge : IEquatable<Edge>
        {
            public Edge(GridPosition first, GridPosition second)
            {
                if (Compare(first, second) <= 0)
                {
                    First = first;
                    Second = second;
                }
                else
                {
                    First = second;
                    Second = first;
                }
            }

            GridPosition First { get; }
            GridPosition Second { get; }

            public bool Equals(Edge other)
            {
                return First.Equals(other.First)
                    && Second.Equals(other.Second);
            }

            public override bool Equals(object obj)
            {
                return obj is Edge other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(First, Second);
            }

            static int Compare(GridPosition first, GridPosition second)
            {
                var x = first.X.CompareTo(second.X);
                return x != 0 ? x : first.Y.CompareTo(second.Y);
            }
        }
    }
}
