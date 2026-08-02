using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Prototype;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class TutorialWorldHighlightView : MonoBehaviour
    {
        const float Thickness = 0.1f;

        MeshFilter mesh_filter;
        MeshRenderer mesh_renderer;
        PrototypeWorldView world_view;

        public void Initialize(PrototypeWorldView view)
        {
            world_view = view;
            mesh_filter = gameObject.AddComponent<MeshFilter>();
            mesh_renderer = gameObject.AddComponent<MeshRenderer>();
            mesh_renderer.sharedMaterial = new Material(
                Shader.Find("Sprites/Default"));
            mesh_renderer.sharedMaterial.color = new Color(1f, 1f, 1f, 0.72f);
            mesh_renderer.sortingOrder = 30000;
            gameObject.SetActive(false);
        }

        public void Show(IReadOnlyList<GridPosition> tiles)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();

            foreach (var tile in tiles)
            {
                var center = world_view.GridToWorldPosition(tile);
                AddBorder(vertices, triangles, center);
            }

            var mesh = new Mesh { name = "Tutorial Tile Highlights" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh_filter.sharedMesh = mesh;
            gameObject.SetActive(tiles.Count > 0);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (mesh_filter != null && mesh_filter.sharedMesh != null)
                Destroy(mesh_filter.sharedMesh);

            if (mesh_renderer != null && mesh_renderer.sharedMaterial != null)
                Destroy(mesh_renderer.sharedMaterial);
        }

        static void AddBorder(
            List<Vector3> vertices,
            List<int> triangles,
            Vector3 center)
        {
            const float half = 0.5f;
            AddQuad(vertices, triangles, center, -half, half - Thickness, half, half);
            AddQuad(vertices, triangles, center, -half, -half, half, -half + Thickness);
            AddQuad(vertices, triangles, center, -half, -half + Thickness, -half + Thickness, half - Thickness);
            AddQuad(vertices, triangles, center, half - Thickness, -half + Thickness, half, half - Thickness);
        }

        static void AddQuad(
            List<Vector3> vertices,
            List<int> triangles,
            Vector3 center,
            float left,
            float bottom,
            float right,
            float top)
        {
            var first = vertices.Count;
            vertices.Add(center + new Vector3(left, bottom));
            vertices.Add(center + new Vector3(left, top));
            vertices.Add(center + new Vector3(right, top));
            vertices.Add(center + new Vector3(right, bottom));
            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
        }
    }
}
