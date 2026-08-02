using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteDraftBubbleTailGraphic : MaskableGraphic
    {
        [SerializeField] Color border_color = new(0.48f, 0.5f, 0.48f);
        [SerializeField] Color fill_color = Color.white;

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
            var outer_start = vertex_helper.currentVertCount;
            AddTriangle(
                vertex_helper,
                new Vector2(bounds.xMin, bounds.yMax),
                new Vector2(bounds.xMax, bounds.yMax),
                new Vector2(0f, bounds.yMin),
                border_color);
            vertex_helper.AddTriangle(
                outer_start,
                outer_start + 1,
                outer_start + 2);

            var inset = Mathf.Min(2f, bounds.width * 0.12f);
            var inner_start = vertex_helper.currentVertCount;
            AddTriangle(
                vertex_helper,
                new Vector2(bounds.xMin + inset, bounds.yMax - inset),
                new Vector2(bounds.xMax - inset, bounds.yMax - inset),
                new Vector2(0f, bounds.yMin + inset * 1.5f),
                fill_color);
            vertex_helper.AddTriangle(
                inner_start,
                inner_start + 1,
                inner_start + 2);
        }

        static void AddTriangle(
            VertexHelper vertex_helper,
            Vector2 left,
            Vector2 right,
            Vector2 tip,
            Color color)
        {
            vertex_helper.AddVert(left, color, Vector2.zero);
            vertex_helper.AddVert(right, color, Vector2.zero);
            vertex_helper.AddVert(tip, color, Vector2.zero);
        }
    }
}
