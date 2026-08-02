using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public readonly struct ResearchConnectionSegment
    {
        public ResearchConnectionSegment(
            Vector2 start,
            Vector2 end,
            Color color)
        {
            Start = start;
            End = end;
            Color = color;
        }

        public Vector2 Start { get; }
        public Vector2 End { get; }
        public Color Color { get; }
    }

    public sealed class ResearchConnectionGraphic : MaskableGraphic
    {
        const int CurveSteps = 16;
        const float LineWidth = 3f;

        readonly List<ResearchConnectionSegment> segments = new();

        public void SetSegments(
            IReadOnlyList<ResearchConnectionSegment> value)
        {
            segments.Clear();

            foreach (var segment in value)
                segments.Add(segment);

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertex_helper)
        {
            vertex_helper.Clear();

            foreach (var segment in segments)
                AddCurve(vertex_helper, segment);
        }

        static void AddCurve(
            VertexHelper vertex_helper,
            ResearchConnectionSegment segment)
        {
            var vertical_distance = Mathf.Abs(segment.End.y - segment.Start.y);
            var tangent = Mathf.Max(52f, vertical_distance * 0.42f);
            var first_control = segment.Start + Vector2.up * tangent;
            var second_control = segment.End + Vector2.down * tangent;
            var previous = segment.Start;

            for (var step = 1; step <= CurveSteps; step++)
            {
                var progress = step / (float)CurveSteps;
                var current = CubicBezier(
                    segment.Start,
                    first_control,
                    second_control,
                    segment.End,
                    progress);
                AddLine(
                    vertex_helper,
                    previous,
                    current,
                    LineWidth,
                    segment.Color);
                previous = current;
            }
        }

        static Vector2 CubicBezier(
            Vector2 start,
            Vector2 first_control,
            Vector2 second_control,
            Vector2 end,
            float progress)
        {
            var inverse = 1f - progress;
            return inverse * inverse * inverse * start
                + 3f * inverse * inverse * progress * first_control
                + 3f * inverse * progress * progress * second_control
                + progress * progress * progress * end;
        }

        static void AddLine(
            VertexHelper vertex_helper,
            Vector2 start,
            Vector2 end,
            float width,
            Color color)
        {
            var direction = (end - start).normalized;
            var normal = new Vector2(-direction.y, direction.x) * width * 0.5f;
            var index = vertex_helper.currentVertCount;
            AddVertex(vertex_helper, start - normal, color);
            AddVertex(vertex_helper, start + normal, color);
            AddVertex(vertex_helper, end + normal, color);
            AddVertex(vertex_helper, end - normal, color);
            vertex_helper.AddTriangle(index, index + 1, index + 2);
            vertex_helper.AddTriangle(index, index + 2, index + 3);
        }

        static void AddVertex(
            VertexHelper vertex_helper,
            Vector2 position,
            Color color)
        {
            var vertex = UIVertex.simpleVert;
            vertex.position = position;
            vertex.color = color;
            vertex_helper.AddVert(vertex);
        }
    }
}
