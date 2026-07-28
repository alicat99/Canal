using Canel.Game.GridMap;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public sealed class GridMapGizmo : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float cell_size = 1f;

        void OnDrawGizmos()
        {
            var map = PrototypeMapFactory.Create();

            foreach (var position in map.Positions)
                DrawTile(map, position);
        }

        void DrawTile(GridMapState map, GridPosition position)
        {
            var center = transform.TransformPoint(
                new Vector3(position.X * cell_size, position.Y * cell_size, 0f));
            var size = new Vector3(cell_size * 0.92f, cell_size * 0.92f, 0.05f);

            Gizmos.color = SurfaceColor(map.GetSurface(position));
            Gizmos.DrawCube(center, size);

            if (map.GetResource(position).HasValue)
            {
                Gizmos.color = new Color(0.85f, 0.45f, 0.15f);
                Gizmos.DrawSphere(center, cell_size * 0.22f);
            }

            if (map.GetTerrain(position).HasValue)
            {
                Gizmos.color = Color.gray;
                Gizmos.DrawWireCube(center, size * 0.65f);
            }

            if (map.GetBuilding(position) != null)
            {
                Gizmos.color = Color.white;
                Gizmos.DrawWireCube(center, size * 0.8f);
            }
        }

        static Color SurfaceColor(SurfaceType surface)
        {
            switch (surface)
            {
                case SurfaceType.Water:
                    return new Color(0.15f, 0.55f, 0.9f);
                case SurfaceType.Sea:
                    return new Color(0.05f, 0.25f, 0.65f);
                default:
                    return new Color(0.25f, 0.55f, 0.2f);
            }
        }
    }
}
