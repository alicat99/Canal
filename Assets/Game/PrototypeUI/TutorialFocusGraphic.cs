using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class TutorialFocusGraphic : MaskableGraphic
    {
        const int SegmentsPerCorner = 6;

        [SerializeField, Min(0f)] float corner_radius = 12f;
        [SerializeField, Min(1f)] float thickness = 4f;

        public float CornerRadius
        {
            get => corner_radius;
            set
            {
                corner_radius = Mathf.Max(0f, value);
                SetVerticesDirty();
            }
        }

        public float Thickness
        {
            get => thickness;
            set
            {
                thickness = Mathf.Max(1f, value);
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vertex_helper)
        {
            vertex_helper.Clear();
            var size = rectTransform.rect.size;

            if (size.x <= 0f || size.y <= 0f)
                return;

            var outer_half = size * 0.5f;
            var border = Mathf.Min(
                thickness,
                Mathf.Min(outer_half.x, outer_half.y));
            var inner_half = new Vector2(
                Mathf.Max(0f, outer_half.x - border),
                Mathf.Max(0f, outer_half.y - border));
            var outer_radius = Mathf.Min(
                corner_radius,
                Mathf.Min(outer_half.x, outer_half.y));
            var inner_radius = Mathf.Min(
                Mathf.Max(0f, outer_radius - border),
                Mathf.Min(inner_half.x, inner_half.y));
            var outer = BuildPerimeter(outer_half, outer_radius);
            var inner = BuildPerimeter(inner_half, inner_radius);

            for (var index = 0; index < outer.Count; index++)
            {
                var next = (index + 1) % outer.Count;
                var first = vertex_helper.currentVertCount;
                vertex_helper.AddVert(outer[index], color, Vector2.zero);
                vertex_helper.AddVert(outer[next], color, Vector2.zero);
                vertex_helper.AddVert(inner[next], color, Vector2.zero);
                vertex_helper.AddVert(inner[index], color, Vector2.zero);
                vertex_helper.AddTriangle(first, first + 1, first + 2);
                vertex_helper.AddTriangle(first, first + 2, first + 3);
            }
        }

        static List<Vector2> BuildPerimeter(
            Vector2 half_size,
            float radius)
        {
            var points = new List<Vector2>(4 * (SegmentsPerCorner + 1));
            var centers = new[]
            {
                new Vector2(half_size.x - radius, half_size.y - radius),
                new Vector2(-half_size.x + radius, half_size.y - radius),
                new Vector2(-half_size.x + radius, -half_size.y + radius),
                new Vector2(half_size.x - radius, -half_size.y + radius)
            };

            for (var corner = 0; corner < centers.Length; corner++)
            {
                var start_angle = corner * 90f;

                for (var segment = 0; segment <= SegmentsPerCorner; segment++)
                {
                    var angle = (
                        start_angle
                        + segment * 90f / SegmentsPerCorner) * Mathf.Deg2Rad;
                    points.Add(
                        centers[corner]
                        + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))
                        * radius);
                }
            }

            return points;
        }
    }
}
