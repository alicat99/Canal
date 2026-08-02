using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Prototype;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class TutorialWorldHighlightView : MonoBehaviour
    {
        const float Thickness = 0.1f;
        const float TileCornerRadius = 0.16f;
        const int SegmentsPerCorner = 6;

        static readonly Color TileColor =
            new Color32(0x22, 0x9D, 0x8F, 0xF2);
        static readonly Color PortColor =
            new Color32(0x22, 0x9D, 0x8F, 0xF2);
        static readonly Color RouteGuidePortColor =
            new Color32(0xFF, 0xFF, 0xFF, 0xF2);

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
            mesh_renderer.sharedMaterial.color = TileColor;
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
                AddRoundedBorder(
                    vertices,
                    triangles,
                    center,
                    Vector2.one * 0.5f,
                    TileCornerRadius,
                    Thickness);
            }

            SetMesh(vertices, triangles, "Tutorial Tile Highlights", TileColor);
        }

        public void ShowCircle(GridPosition tile, float diameter = 0.78f)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var radius = diameter * 0.5f;
            AddRoundedBorder(
                vertices,
                triangles,
                world_view.GridToWorldPosition(tile),
                Vector2.one * radius,
                radius,
                Thickness);
            SetMesh(vertices, triangles, "Tutorial Port Highlight", PortColor);
        }

        public void ShowCircles(
            IReadOnlyList<GridPosition> tiles,
            float diameter = 0.78f)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var radius = diameter * 0.5f;

            foreach (var tile in tiles)
            {
                AddRoundedBorder(
                    vertices,
                    triangles,
                    world_view.GridToWorldPosition(tile),
                    Vector2.one * radius,
                    radius,
                    Thickness);
            }

            SetMesh(
                vertices,
                triangles,
                "Tutorial Route Port Highlights",
                RouteGuidePortColor);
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

        void SetMesh(
            List<Vector3> vertices,
            List<int> triangles,
            string mesh_name,
            Color color)
        {
            if (mesh_filter.sharedMesh != null)
                Destroy(mesh_filter.sharedMesh);

            var mesh = new Mesh { name = mesh_name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh_filter.sharedMesh = mesh;
            mesh_renderer.sharedMaterial.color = color;
            gameObject.SetActive(vertices.Count > 0);
        }

        static void AddRoundedBorder(
            List<Vector3> vertices,
            List<int> triangles,
            Vector3 center,
            Vector2 half_size,
            float radius,
            float thickness)
        {
            var inner_half = new Vector2(
                Mathf.Max(0f, half_size.x - thickness),
                Mathf.Max(0f, half_size.y - thickness));
            var outer = BuildPerimeter(half_size, radius);
            var inner = BuildPerimeter(
                inner_half,
                Mathf.Max(0f, radius - thickness));

            for (var index = 0; index < outer.Count; index++)
            {
                var next = (index + 1) % outer.Count;
                var first = vertices.Count;
                vertices.Add(center + (Vector3)outer[index]);
                vertices.Add(center + (Vector3)outer[next]);
                vertices.Add(center + (Vector3)inner[next]);
                vertices.Add(center + (Vector3)inner[index]);
                triangles.Add(first);
                triangles.Add(first + 1);
                triangles.Add(first + 2);
                triangles.Add(first);
                triangles.Add(first + 2);
                triangles.Add(first + 3);
            }
        }

        static List<Vector2> BuildPerimeter(
            Vector2 half_size,
            float radius)
        {
            radius = Mathf.Min(radius, Mathf.Min(half_size.x, half_size.y));
            var points = new List<Vector2>(4 * (SegmentsPerCorner + 1));
            var centers = new[]
            {
                new Vector2(half_size.x - radius, half_size.y - radius),
                new Vector2(-half_size.x + radius, half_size.y - radius),
                new Vector2(-half_size.x + radius, -half_size.y + radius),
                new Vector2(half_size.x - radius, -half_size.y + radius)
            };

            for (var corner = 0; corner < centers.Length; corner++)
            for (var segment = 0; segment <= SegmentsPerCorner; segment++)
            {
                var angle = (
                    corner * 90f
                    + segment * 90f / SegmentsPerCorner) * Mathf.Deg2Rad;
                points.Add(
                    centers[corner]
                    + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))
                    * radius);
            }

            return points;
        }
    }
}
