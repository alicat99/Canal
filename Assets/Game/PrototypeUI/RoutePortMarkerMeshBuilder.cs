using System.Collections.Generic;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public static class RoutePortMarkerMeshBuilder
    {
        public const float DiameterRatio = 0.5f;
        public const float OutlineThicknessRatio = 0.1f;

        const int CircleSections = 24;

        static readonly Color Paper = new Color32(0xFF, 0xFA, 0xF0, 0xFF);

        public static Mesh Build(float cell_size, Color route_color)
        {
            var outer_radius = cell_size * DiameterRatio * 0.5f;
            var inner_radius =
                outer_radius - cell_size * OutlineThicknessRatio;
            var vertices = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();

            AddRing(
                vertices,
                colors,
                triangles,
                inner_radius,
                outer_radius,
                route_color);
            AddDisk(
                vertices,
                colors,
                triangles,
                inner_radius,
                Paper);

            var mesh = new Mesh
            {
                name = "Route Port Marker Mesh"
            };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddRing(
            List<Vector3> vertices,
            List<Color32> colors,
            List<int> triangles,
            float inner_radius,
            float outer_radius,
            Color color)
        {
            var start = vertices.Count;

            for (var index = 0; index <= CircleSections; index++)
            {
                var direction = Direction(index);
                AddVertex(
                    vertices,
                    colors,
                    direction * outer_radius,
                    color);
                AddVertex(
                    vertices,
                    colors,
                    direction * inner_radius,
                    color);
            }

            for (var index = 0; index < CircleSections; index++)
            {
                var outer = start + index * 2;
                var inner = outer + 1;
                var next_outer = outer + 2;
                var next_inner = outer + 3;
                triangles.Add(outer);
                triangles.Add(next_outer);
                triangles.Add(next_inner);
                triangles.Add(outer);
                triangles.Add(next_inner);
                triangles.Add(inner);
            }
        }

        static void AddDisk(
            List<Vector3> vertices,
            List<Color32> colors,
            List<int> triangles,
            float radius,
            Color color)
        {
            var start = vertices.Count;
            AddVertex(vertices, colors, Vector2.zero, color);

            for (var index = 0; index <= CircleSections; index++)
            {
                AddVertex(
                    vertices,
                    colors,
                    Direction(index) * radius,
                    color);
            }

            for (var index = 0; index < CircleSections; index++)
            {
                triangles.Add(start);
                triangles.Add(start + index + 1);
                triangles.Add(start + index + 2);
            }
        }

        static Vector2 Direction(int index)
        {
            var angle =
                index / (float)CircleSections * Mathf.PI * 2f;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        static void AddVertex(
            List<Vector3> vertices,
            List<Color32> colors,
            Vector2 position,
            Color color)
        {
            vertices.Add(position);
            colors.Add(color);
        }
    }
}
