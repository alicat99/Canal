using System;
using System.Collections.Generic;
using Canel.Game.Prototype;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public static class RoutePathMeshBuilder
    {
        public const float RouteWidthRatio = 0.3f;
        public const float OverlapLineWidthRatio = 0.1f;
        public const float TriangleWidthRatio = 0.2f;
        public const float TriangleSpacingRatio = 0.6f;
        public const float CornerRadiusRatio = 0.28f;

        const float ArcStepDegrees = 12f;
        const float KeyPrecision = 10000f;
        const int CapSections = 16;

        static readonly Color Paper = new Color32(0xFF, 0xFA, 0xF0, 0xFF);

        public static Mesh Build(
            IReadOnlyList<Vector3> points,
            RoutePathTopology topology,
            float canal_width,
            Color route_color,
            bool closed = true,
            int growing_overlap_segment = -1)
        {
            var data = new MeshData();

            if (points.Count == 0)
                return data.CreateMesh();

            if (!closed && points.Count == 1)
            {
                data.AddCircle(
                    points[0],
                    canal_width * RouteWidthRatio * 0.5f,
                    route_color);
                return data.CreateMesh();
            }

            var path = new RoundedRoutePath(
                points,
                canal_width * CornerRadiusRatio,
                closed);
            var route_elements = new HashSet<ElementKey>();

            foreach (var segment in path.Segments)
            foreach (var element in segment.Elements)
            {
                if (route_elements.Add(new ElementKey(element)))
                {
                    data.AddStroke(
                        element,
                        canal_width * RouteWidthRatio,
                        route_color);
                }
            }

            AddReversalCaps(
                data,
                points,
                canal_width * RouteWidthRatio,
                route_color,
                closed);
            AddOpenCaps(
                data,
                points,
                canal_width * RouteWidthRatio,
                route_color,
                closed);

            var overlap_elements = new HashSet<ElementKey>();

            for (var index = 0; index < path.Segments.Count; index++)
            {
                var segment = path.Segments[index];

                if (topology.IsOverlapVisible(
                        index,
                        growing_overlap_segment))
                {
                    foreach (var element in segment.Elements)
                    {
                        if (overlap_elements.Add(new ElementKey(element)))
                        {
                            data.AddStroke(
                                element,
                                canal_width * OverlapLineWidthRatio,
                                WithAlpha(Paper, route_color.a));
                        }
                    }
                }
                else
                {
                    data.AddTriangles(
                        segment,
                        canal_width,
                        WithAlpha(Paper, route_color.a));
                }
            }

            AddOverlapReversalCaps(
                data,
                points,
                topology,
                canal_width * OverlapLineWidthRatio,
                WithAlpha(Paper, route_color.a),
                closed,
                growing_overlap_segment);
            AddOpenOverlapCaps(
                data,
                points,
                topology,
                canal_width * OverlapLineWidthRatio,
                WithAlpha(Paper, route_color.a),
                closed,
                growing_overlap_segment);

            return data.CreateMesh();
        }

        static void AddOpenCaps(
            MeshData data,
            IReadOnlyList<Vector3> points,
            float width,
            Color color,
            bool closed)
        {
            if (closed)
                return;

            data.AddCircle(points[0], width * 0.5f, color);
            data.AddCircle(points[points.Count - 1], width * 0.5f, color);
        }

        static void AddOpenOverlapCaps(
            MeshData data,
            IReadOnlyList<Vector3> points,
            RoutePathTopology topology,
            float width,
            Color color,
            bool closed,
            int growing_overlap_segment)
        {
            if (closed || topology.SegmentCount == 0)
                return;

            if (topology.IsOverlapVisible(0, growing_overlap_segment))
                data.AddCircle(points[0], width * 0.5f, color);

            if (topology.IsOverlapVisible(
                    topology.SegmentCount - 1,
                    growing_overlap_segment))
            {
                data.AddCircle(points[points.Count - 1], width * 0.5f, color);
            }
        }

        static void AddReversalCaps(
            MeshData data,
            IReadOnlyList<Vector3> points,
            float width,
            Color color,
            bool closed)
        {
            for (var index = 0; index < points.Count; index++)
            {
                if (IsReversal(points, index, closed))
                    data.AddCircle(points[index], width * 0.5f, color);
            }
        }

        static void AddOverlapReversalCaps(
            MeshData data,
            IReadOnlyList<Vector3> points,
            RoutePathTopology topology,
            float width,
            Color color,
            bool closed,
            int growing_overlap_segment)
        {
            for (var index = 0; index < points.Count; index++)
            {
                if (!closed && (index == 0 || index == points.Count - 1))
                    continue;

                var previous_segment =
                    (index - 1 + topology.SegmentCount)
                    % topology.SegmentCount;

                if (IsReversal(points, index, closed)
                    && topology.IsOverlapVisible(
                        previous_segment,
                        growing_overlap_segment)
                    && topology.IsOverlapVisible(
                        index,
                        growing_overlap_segment))
                {
                    data.AddCircle(points[index], width * 0.5f, color);
                }
            }
        }

        static bool IsReversal(
            IReadOnlyList<Vector3> points,
            int index,
            bool closed)
        {
            if (!closed && (index == 0 || index == points.Count - 1))
                return false;

            var previous =
                points[(index - 1 + points.Count) % points.Count];
            var current = points[index];
            var next = points[(index + 1) % points.Count];
            var incoming = (Vector2)(current - previous);
            var outgoing = (Vector2)(next - current);

            return incoming.sqrMagnitude > 0.000001f
                && outgoing.sqrMagnitude > 0.000001f
                && Vector2.Dot(incoming.normalized, outgoing.normalized)
                    < -0.999f;
        }

        static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        readonly struct ElementKey : IEquatable<ElementKey>
        {
            public ElementKey(RoundedRoutePath.PathElement element)
            {
                var start = element.Sample(0f).Position;
                var end = element.Sample(element.Length).Position;
                var middle = element.Sample(element.Length * 0.5f).Position;

                if (Compare(start, end) > 0)
                    (start, end) = (end, start);

                StartX = Quantize(start.x);
                StartY = Quantize(start.y);
                EndX = Quantize(end.x);
                EndY = Quantize(end.y);
                MiddleX = Quantize(middle.x);
                MiddleY = Quantize(middle.y);
            }

            int StartX { get; }
            int StartY { get; }
            int EndX { get; }
            int EndY { get; }
            int MiddleX { get; }
            int MiddleY { get; }

            public bool Equals(ElementKey other)
            {
                return StartX == other.StartX
                    && StartY == other.StartY
                    && EndX == other.EndX
                    && EndY == other.EndY
                    && MiddleX == other.MiddleX
                    && MiddleY == other.MiddleY;
            }

            public override bool Equals(object obj)
            {
                return obj is ElementKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(
                    StartX,
                    StartY,
                    EndX,
                    EndY,
                    MiddleX,
                    MiddleY);
            }

            static int Quantize(float value)
            {
                return Mathf.RoundToInt(value * KeyPrecision);
            }

            static int Compare(Vector3 first, Vector3 second)
            {
                var x = first.x.CompareTo(second.x);
                return x != 0 ? x : first.y.CompareTo(second.y);
            }
        }

        sealed class MeshData
        {
            readonly List<Vector3> vertices = new();
            readonly List<Color32> colors = new();
            readonly List<int> triangles = new();

            public void AddStroke(
                RoundedRoutePath.PathElement element,
                float width,
                Color color)
            {
                var divisions = element.IsArc
                    ? Mathf.Max(
                        2,
                        Mathf.CeilToInt(
                            Mathf.Abs(element.SweepAngle)
                            / ArcStepDegrees))
                    : 1;
                var radius = width * 0.5f;
                var start = vertices.Count;

                for (var step = 0; step <= divisions; step++)
                {
                    var pose = element.Sample(
                        element.Length * step / divisions);
                    var direction = (Vector2)pose.Direction;
                    var normal = new Vector2(
                        -direction.y,
                        direction.x) * radius;
                    AddVertex((Vector2)pose.Position + normal, color);
                    AddVertex((Vector2)pose.Position - normal, color);

                    if (step == 0)
                        continue;

                    var previous_left = start + (step - 1) * 2;
                    var previous_right = previous_left + 1;
                    var current_left = start + step * 2;
                    var current_right = current_left + 1;
                    triangles.Add(previous_left);
                    triangles.Add(current_left);
                    triangles.Add(current_right);
                    triangles.Add(previous_left);
                    triangles.Add(current_right);
                    triangles.Add(previous_right);
                }
            }

            public void AddTriangles(
                RoundedRoutePath.RouteSegment segment,
                float canal_width,
                Color color)
            {
                var spacing = canal_width * TriangleSpacingRatio;
                var width = canal_width * TriangleWidthRatio;
                var height = width * Mathf.Sqrt(3f) * 0.5f;

                for (
                    var distance = spacing * 0.5f;
                    distance < segment.Length - spacing * 0.5f;
                    distance += spacing)
                {
                    var pose = SampleSegment(segment, distance);
                    var direction = (Vector2)pose.Direction;
                    var normal = new Vector2(-direction.y, direction.x);
                    var center = (Vector2)pose.Position;
                    var tip = center + direction * (height * 2f / 3f);
                    var base_center = center - direction * (height / 3f);
                    var left = base_center + normal * (width * 0.5f);
                    var right = base_center - normal * (width * 0.5f);
                    var start = vertices.Count;

                    AddVertex(tip, color);
                    AddVertex(left, color);
                    AddVertex(right, color);
                    triangles.Add(start);
                    triangles.Add(start + 1);
                    triangles.Add(start + 2);
                }
            }

            public void AddCircle(
                Vector2 center,
                float radius,
                Color color)
            {
                var start = vertices.Count;
                AddVertex(center, color);

                for (var index = 0; index <= CapSections; index++)
                {
                    var angle =
                        index / (float)CapSections * Mathf.PI * 2f;
                    AddVertex(
                        center + new Vector2(
                            Mathf.Cos(angle),
                            Mathf.Sin(angle)) * radius,
                        color);
                }

                for (var index = 0; index < CapSections; index++)
                {
                    triangles.Add(start);
                    triangles.Add(start + index + 1);
                    triangles.Add(start + index + 2);
                }
            }

            public Mesh CreateMesh()
            {
                var mesh = new Mesh
                {
                    name = "Route Path Mesh"
                };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }

            void AddVertex(Vector2 position, Color color)
            {
                vertices.Add(new Vector3(position.x, position.y));
                colors.Add(color);
            }

            static RoundedRoutePath.RoutePose SampleSegment(
                RoundedRoutePath.RouteSegment segment,
                float distance)
            {
                var remaining = distance;

                foreach (var element in segment.Elements)
                {
                    if (remaining <= element.Length)
                        return element.Sample(remaining);

                    remaining -= element.Length;
                }

                var last = segment.Elements[segment.Elements.Count - 1];
                return last.Sample(last.Length);
            }
        }
    }
}
