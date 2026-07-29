using System.Collections.Generic;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public static class RouteCreationGridMeshBuilder
    {
        public const float LineWidthRatio = 0.02f;

        public static readonly Color32 LineColor =
            new(0x68, 0x70, 0x70, 0x59);

        public static Mesh Build(
            int width,
            int height,
            float cell_size)
        {
            var line_count = width + height + 2;
            var vertices = new List<Vector3>(line_count * 4);
            var colors = new List<Color32>(line_count * 4);
            var triangles = new List<int>(line_count * 6);
            var minimum_x = cell_size * -0.5f;
            var minimum_y = cell_size * -0.5f;
            var maximum_x = minimum_x + width * cell_size;
            var maximum_y = minimum_y + height * cell_size;
            var half_width = cell_size * LineWidthRatio * 0.5f;

            for (var x = 0; x <= width; x++)
            {
                var center = minimum_x + x * cell_size;
                AddQuad(
                    vertices,
                    colors,
                    triangles,
                    Mathf.Max(minimum_x, center - half_width),
                    minimum_y,
                    Mathf.Min(maximum_x, center + half_width),
                    maximum_y);
            }

            for (var y = 0; y <= height; y++)
            {
                var center = minimum_y + y * cell_size;
                AddQuad(
                    vertices,
                    colors,
                    triangles,
                    minimum_x,
                    Mathf.Max(minimum_y, center - half_width),
                    maximum_x,
                    Mathf.Min(maximum_y, center + half_width));
            }

            var mesh = new Mesh
            {
                name = "Route Creation Grid Mesh"
            };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddQuad(
            List<Vector3> vertices,
            List<Color32> colors,
            List<int> triangles,
            float minimum_x,
            float minimum_y,
            float maximum_x,
            float maximum_y)
        {
            var start = vertices.Count;
            vertices.Add(new Vector3(minimum_x, minimum_y));
            vertices.Add(new Vector3(minimum_x, maximum_y));
            vertices.Add(new Vector3(maximum_x, maximum_y));
            vertices.Add(new Vector3(maximum_x, minimum_y));

            for (var index = 0; index < 4; index++)
                colors.Add(LineColor);

            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }
    }
}
