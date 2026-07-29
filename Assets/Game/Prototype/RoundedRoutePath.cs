using System.Collections.Generic;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public sealed class RoundedRoutePath
    {
        const float MinimumLength = 0.0001f;
        const float ReversalAccelerationRange = 0.35f;

        readonly RouteSegment[] segments;
        readonly float[] segment_start_distances;
        readonly float total_length;

        public IReadOnlyList<RouteSegment> Segments => segments;
        public float TotalLength => total_length;

        public RoundedRoutePath(
            IReadOnlyList<Vector3> points,
            float corner_radius,
            bool closed = true)
        {
            var corners = new Corner[points.Count];

            for (var index = 0; index < points.Count; index++)
            {
                corners[index] = CreateCorner(
                    points,
                    index,
                    corner_radius,
                    closed);
            }

            var segment_count = closed
                ? points.Count
                : Mathf.Max(0, points.Count - 1);
            segments = new RouteSegment[segment_count];
            segment_start_distances = new float[segment_count + 1];

            for (var index = 0; index < segment_count; index++)
            {
                var next_index = closed
                    ? (index + 1) % points.Count
                    : index + 1;
                segments[index] = new RouteSegment(
                    corners[index],
                    corners[next_index]);
                total_length += segments[index].Length;
                segment_start_distances[index + 1] = total_length;
            }
        }

        public RoutePose Sample(float route_distance)
        {
            var route_progress = Mathf.Repeat(
                route_distance,
                segments.Length);
            var path_distance =
                route_progress / segments.Length * total_length;
            var segment_index = FindSegment(path_distance);
            var progress =
                (path_distance - segment_start_distances[segment_index])
                / segments[segment_index].Length;

            return segments[segment_index].Sample(progress);
        }

        public float ToUniformDistance(float logical_route_distance)
        {
            var segment_number =
                Mathf.FloorToInt(logical_route_distance);
            var segment_index =
                ((segment_number % segments.Length) + segments.Length)
                % segments.Length;
            var progress =
                logical_route_distance - segment_number;
            var path_distance =
                segment_start_distances[segment_index]
                + progress * segments[segment_index].Length;

            return path_distance / total_length * segments.Length;
        }

        int FindSegment(float path_distance)
        {
            var lower = 0;
            var upper = segments.Length;

            while (lower + 1 < upper)
            {
                var middle = (lower + upper) / 2;

                if (segment_start_distances[middle] <= path_distance)
                    lower = middle;
                else
                    upper = middle;
            }

            return lower;
        }

        static Corner CreateCorner(
            IReadOnlyList<Vector3> points,
            int index,
            float requested_radius,
            bool closed)
        {
            if (!closed && (index == 0 || index == points.Count - 1))
                return Corner.Sharp(ToVector2(points[index]));

            var previous = ToVector2(
                points[(index - 1 + points.Count) % points.Count]);
            var current = ToVector2(points[index]);
            var next = ToVector2(points[(index + 1) % points.Count]);
            var incoming = current - previous;
            var outgoing = next - current;
            var incoming_length = incoming.magnitude;
            var outgoing_length = outgoing.magnitude;

            if (incoming_length <= MinimumLength
                || outgoing_length <= MinimumLength)
            {
                return Corner.Sharp(current);
            }

            var incoming_direction = incoming / incoming_length;
            var outgoing_direction = outgoing / outgoing_length;
            var dot = Vector2.Dot(
                incoming_direction,
                outgoing_direction);
            var cross = Cross(incoming_direction, outgoing_direction);

            if (dot < -0.999f)
                return Corner.Sharp(current, true);

            if (Mathf.Abs(dot) > 0.001f
                || Mathf.Abs(cross) < 0.999f)
            {
                return Corner.Sharp(current);
            }

            var radius = Mathf.Min(
                requested_radius,
                incoming_length * 0.45f,
                outgoing_length * 0.45f);
            var entry = current - incoming_direction * radius;
            var exit = current + outgoing_direction * radius;
            var center =
                current
                - incoming_direction * radius
                + outgoing_direction * radius;
            var start_angle = Mathf.Atan2(
                entry.y - center.y,
                entry.x - center.x) * Mathf.Rad2Deg;

            return new Corner(
                entry,
                exit,
                center,
                radius,
                start_angle,
                Mathf.Sign(cross) * 90f);
        }

        static Vector2 ToVector2(Vector3 point)
        {
            return new Vector2(point.x, point.y);
        }

        static float Cross(Vector2 first, Vector2 second)
        {
            return first.x * second.y - first.y * second.x;
        }

        public readonly struct RoutePose
        {
            public RoutePose(Vector2 position, Vector2 direction)
            {
                Position = new Vector3(position.x, position.y);
                Direction = new Vector3(direction.x, direction.y);
            }

            public Vector3 Position { get; }
            public Vector3 Direction { get; }
        }

        internal readonly struct Corner
        {
            public Corner(
                Vector2 entry,
                Vector2 exit,
                Vector2 center,
                float radius,
                float start_angle,
                float sweep_angle)
            {
                Entry = entry;
                Exit = exit;
                Center = center;
                Radius = radius;
                StartAngle = start_angle;
                SweepAngle = sweep_angle;
                IsRounded = true;
                IsReversal = false;
            }

            Corner(Vector2 position, bool is_reversal)
            {
                Entry = position;
                Exit = position;
                Center = position;
                Radius = 0f;
                StartAngle = 0f;
                SweepAngle = 0f;
                IsRounded = false;
                IsReversal = is_reversal;
            }

            public Vector2 Entry { get; }
            public Vector2 Exit { get; }
            public Vector2 Center { get; }
            public float Radius { get; }
            public float StartAngle { get; }
            public float SweepAngle { get; }
            public bool IsRounded { get; }
            public bool IsReversal { get; }

            public static Corner Sharp(
                Vector2 position,
                bool is_reversal = false)
            {
                return new Corner(position, is_reversal);
            }
        }

        public sealed class RouteSegment
        {
            readonly List<PathElement> elements = new(3);
            readonly float length;
            readonly bool starts_at_reversal;
            readonly bool ends_at_reversal;

            internal RouteSegment(Corner start, Corner end)
            {
                starts_at_reversal = start.IsReversal;
                ends_at_reversal = end.IsReversal;

                if (start.IsRounded)
                    elements.Add(PathElement.Arc(start, 0.5f, 1f));

                if ((end.Entry - start.Exit).sqrMagnitude
                    > MinimumLength * MinimumLength)
                {
                    elements.Add(PathElement.Line(start.Exit, end.Entry));
                }

                if (end.IsRounded)
                    elements.Add(PathElement.Arc(end, 0f, 0.5f));

                foreach (var element in elements)
                    length += element.Length;
            }

            public float Length => length;
            public IReadOnlyList<PathElement> Elements => elements;

            public RoutePose Sample(float progress)
            {
                var remaining = RemapProgress(progress) * length;

                foreach (var element in elements)
                {
                    if (remaining <= element.Length)
                        return element.Sample(remaining);

                    remaining -= element.Length;
                }

                var last = elements[elements.Count - 1];
                return last.Sample(last.Length);
            }

            float RemapProgress(float progress)
            {
                var remapped = Mathf.Clamp01(progress);

                if (starts_at_reversal
                    && remapped < ReversalAccelerationRange)
                {
                    var ratio =
                        remapped / ReversalAccelerationRange;
                    remapped = ReversalAccelerationRange
                        * (-ratio * ratio * ratio
                            + 2f * ratio * ratio);
                }

                if (ends_at_reversal
                    && remapped > 1f - ReversalAccelerationRange)
                {
                    var start = 1f - ReversalAccelerationRange;
                    var ratio =
                        (remapped - start)
                        / ReversalAccelerationRange;
                    remapped = start
                        + ReversalAccelerationRange
                        * (ratio
                            + ratio * ratio
                            - ratio * ratio * ratio);
                }

                return remapped;
            }
        }

        public readonly struct PathElement
        {
            PathElement(
                Vector2 start,
                Vector2 end,
                Vector2 center,
                float radius,
                float start_angle,
                float sweep_angle,
                bool is_arc)
            {
                Start = start;
                End = end;
                Center = center;
                Radius = radius;
                StartAngle = start_angle;
                SweepAngle = sweep_angle;
                IsArc = is_arc;
                Length = is_arc
                    ? Mathf.Abs(sweep_angle) * Mathf.Deg2Rad * radius
                    : Vector2.Distance(start, end);
            }

            public Vector2 Start { get; }
            public Vector2 End { get; }
            public Vector2 Center { get; }
            public float Radius { get; }
            public float StartAngle { get; }
            public float SweepAngle { get; }
            public bool IsArc { get; }
            public float Length { get; }

            internal static PathElement Line(Vector2 start, Vector2 end)
            {
                return new PathElement(
                    start,
                    end,
                    default,
                    0f,
                    0f,
                    0f,
                    false);
            }

            internal static PathElement Arc(
                Corner corner,
                float start_progress,
                float end_progress)
            {
                var start_angle =
                    corner.StartAngle
                    + corner.SweepAngle * start_progress;
                var sweep_angle =
                    corner.SweepAngle
                    * (end_progress - start_progress);

                return new PathElement(
                    default,
                    default,
                    corner.Center,
                    corner.Radius,
                    start_angle,
                    sweep_angle,
                    true);
            }

            public RoutePose Sample(float distance)
            {
                var progress = Length <= MinimumLength
                    ? 1f
                    : Mathf.Clamp01(distance / Length);

                if (!IsArc)
                {
                    var line_direction = (End - Start).normalized;
                    return new RoutePose(
                        Vector2.Lerp(Start, End, progress),
                        line_direction);
                }

                var angle =
                    (StartAngle + SweepAngle * progress)
                    * Mathf.Deg2Rad;
                var radial = new Vector2(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle));
                var arc_direction = new Vector2(-radial.y, radial.x)
                    * Mathf.Sign(SweepAngle);

                return new RoutePose(
                    Center + radial * Radius,
                    arc_direction);
            }
        }
    }
}
