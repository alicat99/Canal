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
        public const float LineWidth = 6f;

        readonly List<ResearchConnectionSegment> segments = new();

        public IReadOnlyList<ResearchConnectionSegment> Segments => segments;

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
                AddLine(
                    vertex_helper,
                    segment.Start,
                    segment.End,
                    LineWidth,
                    segment.Color);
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
