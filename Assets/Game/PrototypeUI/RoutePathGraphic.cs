using System.Collections.Generic;
using Canel.Game.Prototype;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class RoutePathGraphic : Graphic
    {
        public const float RouteWidthRatio = 0.7f;
        public const float RouteCoreWidthRatio = 0.52f;
        public const float OverlapLineWidthRatio = 0.1f;
        public const float TriangleWidthRatio = 0.3f;
        public const float TriangleSpacingRatio = 0.6f;
        public const float CornerRadiusRatio = 0.28f;

        const int CircleSections = 10;
        const float ArcStepDegrees = 12f;

        static readonly Color Paper = new Color32(0xFF, 0xFA, 0xF0, 0xFF);

        readonly List<Vector3> route_points = new();
        readonly List<Vector2> sampled_points = new();
        readonly List<Vector2> sampled_segment_points = new();

        RoutePathTopology topology;
        Color route_color;
        float canal_width;

        public void SetPath(
            IReadOnlyList<Vector2> points,
            RoutePathTopology path_topology,
            float width,
            Color color)
        {
            if (Matches(points, path_topology, width, color))
                return;

            route_points.Clear();

            foreach (var point in points)
                route_points.Add(point);

            topology = path_topology;
            canal_width = width;
            route_color = color;
            SetVerticesDirty();
        }

        bool Matches(
            IReadOnlyList<Vector2> points,
            RoutePathTopology path_topology,
            float width,
            Color color)
        {
            if (!ReferenceEquals(topology, path_topology)
                || route_points.Count != points.Count
                || !Mathf.Approximately(canal_width, width)
                || !route_color.Equals(color))
            {
                return false;
            }

            for (var index = 0; index < points.Count; index++)
            {
                if (((Vector2)route_points[index] - points[index]).sqrMagnitude
                    > 0.000001f)
                {
                    return false;
                }
            }

            return true;
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();

            if (route_points.Count < 2)
                return;

            var path = new RoundedRoutePath(
                route_points,
                canal_width * CornerRadiusRatio);

            SamplePath(path, sampled_points, sampled_segment_points);
            AddStroke(
                vertices,
                sampled_points,
                canal_width * RouteWidthRatio,
                WithOpacity(Paper, route_color.a));
            AddStroke(
                vertices,
                sampled_points,
                canal_width * RouteCoreWidthRatio,
                route_color);

            for (var index = 0; index < path.Segments.Count; index++)
            {
                var segment = path.Segments[index];

                if (topology.IsOverlapping(index))
                {
                    SampleSegment(segment, sampled_points);
                    AddStroke(
                        vertices,
                        sampled_points,
                        canal_width * OverlapLineWidthRatio,
                        WithOpacity(Paper, route_color.a));
                }
                else
                {
                    AddTriangles(vertices, segment);
                }
            }
        }

        void AddTriangles(
            VertexHelper vertices,
            RoundedRoutePath.RouteSegment segment)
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

                AddTriangle(
                    vertices,
                    tip,
                    left,
                    right,
                    WithOpacity(Paper, route_color.a));
            }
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

        static void SamplePath(
            RoundedRoutePath path,
            List<Vector2> points,
            List<Vector2> segment_points)
        {
            points.Clear();

            foreach (var segment in path.Segments)
            {
                SampleSegment(segment, segment_points);

                for (var index = 0; index < segment_points.Count; index++)
                {
                    if (points.Count > 0 && index == 0)
                        continue;

                    points.Add(segment_points[index]);
                }
            }
        }

        static void SampleSegment(
            RoundedRoutePath.RouteSegment segment,
            List<Vector2> points)
        {
            points.Clear();

            foreach (var element in segment.Elements)
            {
                var divisions = element.IsArc
                    ? Mathf.Max(
                        2,
                        Mathf.CeilToInt(
                            Mathf.Abs(element.SweepAngle)
                            / ArcStepDegrees))
                    : 1;

                for (var step = 0; step <= divisions; step++)
                {
                    if (points.Count > 0 && step == 0)
                        continue;

                    points.Add(
                        element.Sample(
                            element.Length * step / divisions).Position);
                }
            }
        }

        static void AddStroke(
            VertexHelper vertices,
            IReadOnlyList<Vector2> points,
            float width,
            Color color)
        {
            var radius = width * 0.5f;

            for (var index = 0; index < points.Count - 1; index++)
            {
                var direction = points[index + 1] - points[index];

                if (direction.sqrMagnitude < 0.000001f)
                    continue;

                direction.Normalize();
                var normal = new Vector2(-direction.y, direction.x) * radius;
                AddQuad(
                    vertices,
                    points[index] + normal,
                    points[index + 1] + normal,
                    points[index + 1] - normal,
                    points[index] - normal,
                    color);
            }

            foreach (var point in points)
                AddCircle(vertices, point, radius, color);
        }

        static void AddQuad(
            VertexHelper vertices,
            Vector2 first,
            Vector2 second,
            Vector2 third,
            Vector2 fourth,
            Color color)
        {
            var start = vertices.currentVertCount;
            AddVertex(vertices, first, color);
            AddVertex(vertices, second, color);
            AddVertex(vertices, third, color);
            AddVertex(vertices, fourth, color);
            vertices.AddTriangle(start, start + 1, start + 2);
            vertices.AddTriangle(start, start + 2, start + 3);
        }

        static void AddCircle(
            VertexHelper vertices,
            Vector2 center,
            float radius,
            Color color)
        {
            var start = vertices.currentVertCount;
            AddVertex(vertices, center, color);

            for (var index = 0; index <= CircleSections; index++)
            {
                var angle = index / (float)CircleSections
                    * Mathf.PI * 2f;
                AddVertex(
                    vertices,
                    center + new Vector2(
                        Mathf.Cos(angle),
                        Mathf.Sin(angle)) * radius,
                    color);
            }

            for (var index = 0; index < CircleSections; index++)
                vertices.AddTriangle(start, start + index + 1, start + index + 2);
        }

        static void AddTriangle(
            VertexHelper vertices,
            Vector2 first,
            Vector2 second,
            Vector2 third,
            Color color)
        {
            var start = vertices.currentVertCount;
            AddVertex(vertices, first, color);
            AddVertex(vertices, second, color);
            AddVertex(vertices, third, color);
            vertices.AddTriangle(start, start + 1, start + 2);
        }

        static void AddVertex(
            VertexHelper vertices,
            Vector2 position,
            Color color)
        {
            var vertex = UIVertex.simpleVert;
            vertex.position = position;
            vertex.color = color;
            vertices.AddVert(vertex);
        }

        static Color WithOpacity(Color color, float opacity)
        {
            color.a *= opacity;
            return color;
        }
    }
}
