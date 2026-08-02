using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class SearchIconGraphic : MaskableGraphic
    {
        const int CircleSections = 24;
        const float StrokeWidth = 2.2f;

        protected override void OnPopulateMesh(VertexHelper vertex_helper)
        {
            vertex_helper.Clear();
            var bounds = rectTransform.rect;
            var radius = Mathf.Min(bounds.width, bounds.height) * 0.27f;
            var center = bounds.center + new Vector2(-1.5f, 1.5f);

            AddRing(vertex_helper, center, radius, StrokeWidth, color);
            var direction = new Vector2(1f, -1f).normalized;
            var start = center + direction * (radius - StrokeWidth * 0.3f);
            var end = center + direction * (radius + 5.5f);
            AddStroke(vertex_helper, start, end, StrokeWidth, color);
        }

        static void AddRing(
            VertexHelper vertex_helper,
            Vector2 center,
            float radius,
            float width,
            Color color)
        {
            var inner_radius = radius - width;

            for (var index = 0; index < CircleSections; index++)
            {
                var start_angle = index / (float)CircleSections
                    * Mathf.PI * 2f;
                var end_angle = (index + 1) / (float)CircleSections
                    * Mathf.PI * 2f;
                var start_direction = new Vector2(
                    Mathf.Cos(start_angle),
                    Mathf.Sin(start_angle));
                var end_direction = new Vector2(
                    Mathf.Cos(end_angle),
                    Mathf.Sin(end_angle));
                var vertex_start = vertex_helper.currentVertCount;

                vertex_helper.AddVert(
                    center + start_direction * inner_radius,
                    color,
                    Vector2.zero);
                vertex_helper.AddVert(
                    center + start_direction * radius,
                    color,
                    Vector2.zero);
                vertex_helper.AddVert(
                    center + end_direction * radius,
                    color,
                    Vector2.zero);
                vertex_helper.AddVert(
                    center + end_direction * inner_radius,
                    color,
                    Vector2.zero);
                vertex_helper.AddTriangle(
                    vertex_start,
                    vertex_start + 1,
                    vertex_start + 2);
                vertex_helper.AddTriangle(
                    vertex_start,
                    vertex_start + 2,
                    vertex_start + 3);
            }
        }

        static void AddStroke(
            VertexHelper vertex_helper,
            Vector2 start,
            Vector2 end,
            float width,
            Color color)
        {
            var normal = new Vector2(-(end - start).y, (end - start).x)
                .normalized * width * 0.5f;
            var vertex_start = vertex_helper.currentVertCount;

            vertex_helper.AddVert(start - normal, color, Vector2.zero);
            vertex_helper.AddVert(start + normal, color, Vector2.zero);
            vertex_helper.AddVert(end + normal, color, Vector2.zero);
            vertex_helper.AddVert(end - normal, color, Vector2.zero);
            vertex_helper.AddTriangle(
                vertex_start,
                vertex_start + 1,
                vertex_start + 2);
            vertex_helper.AddTriangle(
                vertex_start,
                vertex_start + 2,
                vertex_start + 3);
        }
    }
}
