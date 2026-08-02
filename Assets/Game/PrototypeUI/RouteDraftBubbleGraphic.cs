using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteDraftBubbleGraphic : MaskableGraphic
    {
        const int CornerSections = 6;

        [SerializeField] Color border_color = new(0.48f, 0.5f, 0.48f);
        [SerializeField] Color fill_color = Color.white;
        [SerializeField] float border_width = 2f;
        [SerializeField] float corner_radius = 12f;
        [SerializeField] float tail_width = 22f;
        [SerializeField] float tail_height = 15f;

        public void SetColors(Color border, Color fill)
        {
            border_color = border;
            fill_color = fill;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertex_helper)
        {
            vertex_helper.Clear();
            var bounds = rectTransform.rect;
            var body = new Rect(
                bounds.xMin,
                bounds.yMin + tail_height,
                bounds.width,
                bounds.height - tail_height);

            AddRoundedRect(
                vertex_helper,
                body,
                corner_radius,
                border_color);
            AddTriangle(
                vertex_helper,
                new Vector2(-tail_width * 0.5f, body.yMin + 1f),
                new Vector2(tail_width * 0.5f, body.yMin + 1f),
                new Vector2(0f, bounds.yMin),
                border_color);

            var inner_body = new Rect(
                body.xMin + border_width,
                body.yMin + border_width,
                body.width - border_width * 2f,
                body.height - border_width * 2f);
            var inner_tail_half_width = tail_width * 0.5f - border_width;

            AddRoundedRect(
                vertex_helper,
                inner_body,
                Mathf.Max(0f, corner_radius - border_width),
                fill_color);
            AddQuad(
                vertex_helper,
                new Rect(
                    -inner_tail_half_width,
                    body.yMin,
                    inner_tail_half_width * 2f,
                    border_width + 1f),
                fill_color);
            AddTriangle(
                vertex_helper,
                new Vector2(
                    -inner_tail_half_width,
                    body.yMin + border_width + 1f),
                new Vector2(
                    inner_tail_half_width,
                    body.yMin + border_width + 1f),
                new Vector2(0f, bounds.yMin + border_width * 1.5f),
                fill_color);
        }

        static void AddRoundedRect(
            VertexHelper vertex_helper,
            Rect rect,
            float radius,
            Color color)
        {
            radius = Mathf.Min(
                radius,
                Mathf.Min(rect.width, rect.height) * 0.5f);
            var center_index = vertex_helper.currentVertCount;
            vertex_helper.AddVert(rect.center, color, Vector2.zero);
            var perimeter_start = vertex_helper.currentVertCount;

            AddCorner(
                vertex_helper,
                new Vector2(rect.xMin + radius, rect.yMin + radius),
                radius,
                180f,
                270f,
                color);
            AddCorner(
                vertex_helper,
                new Vector2(rect.xMax - radius, rect.yMin + radius),
                radius,
                270f,
                360f,
                color);
            AddCorner(
                vertex_helper,
                new Vector2(rect.xMax - radius, rect.yMax - radius),
                radius,
                0f,
                90f,
                color);
            AddCorner(
                vertex_helper,
                new Vector2(rect.xMin + radius, rect.yMax - radius),
                radius,
                90f,
                180f,
                color);

            var perimeter_count = vertex_helper.currentVertCount
                - perimeter_start;

            for (var index = 0; index < perimeter_count; index++)
            {
                vertex_helper.AddTriangle(
                    center_index,
                    perimeter_start + index,
                    perimeter_start + (index + 1) % perimeter_count);
            }
        }

        static void AddCorner(
            VertexHelper vertex_helper,
            Vector2 center,
            float radius,
            float start_angle,
            float end_angle,
            Color color)
        {
            for (var index = 0; index <= CornerSections; index++)
            {
                var angle = Mathf.Lerp(
                    start_angle,
                    end_angle,
                    index / (float)CornerSections) * Mathf.Deg2Rad;
                vertex_helper.AddVert(
                    center + new Vector2(
                        Mathf.Cos(angle),
                        Mathf.Sin(angle)) * radius,
                    color,
                    Vector2.zero);
            }
        }

        static void AddQuad(
            VertexHelper vertex_helper,
            Rect rect,
            Color color)
        {
            var start = vertex_helper.currentVertCount;
            vertex_helper.AddVert(
                new Vector2(rect.xMin, rect.yMin),
                color,
                Vector2.zero);
            vertex_helper.AddVert(
                new Vector2(rect.xMax, rect.yMin),
                color,
                Vector2.zero);
            vertex_helper.AddVert(
                new Vector2(rect.xMax, rect.yMax),
                color,
                Vector2.zero);
            vertex_helper.AddVert(
                new Vector2(rect.xMin, rect.yMax),
                color,
                Vector2.zero);
            vertex_helper.AddTriangle(start, start + 2, start + 1);
            vertex_helper.AddTriangle(start, start + 3, start + 2);
        }

        static void AddTriangle(
            VertexHelper vertex_helper,
            Vector2 left,
            Vector2 right,
            Vector2 tip,
            Color color)
        {
            var start = vertex_helper.currentVertCount;
            vertex_helper.AddVert(left, color, Vector2.zero);
            vertex_helper.AddVert(right, color, Vector2.zero);
            vertex_helper.AddVert(tip, color, Vector2.zero);
            vertex_helper.AddTriangle(start, start + 2, start + 1);
        }
    }
}
