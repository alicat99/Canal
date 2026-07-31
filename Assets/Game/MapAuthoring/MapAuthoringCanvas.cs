using Canel.Game.GridMap;
using UnityEngine;

namespace Canel.Game.MapAuthoring
{
    [ExecuteAlways]
    public sealed class MapAuthoringCanvas : MonoBehaviour
    {
        [SerializeField] MapDefinitionAsset map;
        [SerializeField] MapAuthoringBrush brush = MapAuthoringBrush.Water;
        [SerializeField] MapDirection export_port_direction = MapDirection.North;
        [SerializeField, Min(0.1f)] float cell_size = 1f;

        public MapDefinitionAsset Map => map;
        public MapAuthoringBrush Brush => brush;
        public MapDirection ExportPortDirection => export_port_direction;
        public float CellSize => cell_size;

        public void Initialize(MapDefinitionAsset definition)
        {
            map = definition;
        }

        public void Paint(GridPosition position)
        {
            switch (brush)
            {
                case MapAuthoringBrush.Land:
                    map.SetSurface(position, SurfaceType.Land);
                    break;
                case MapAuthoringBrush.Water:
                    map.SetSurface(position, SurfaceType.Water);
                    break;
                case MapAuthoringBrush.Sea:
                    map.SetSurface(position, SurfaceType.Sea);
                    break;
                case MapAuthoringBrush.CopperOre:
                    map.SetResource(position, "copper_ore");
                    break;
                case MapAuthoringBrush.Coal:
                    map.SetResource(position, "coal");
                    break;
                case MapAuthoringBrush.Rock:
                    map.SetTerrain(position, "rock");
                    break;
                case MapAuthoringBrush.ExportPort:
                    map.SetExportPort(position, export_port_direction);
                    break;
                default:
                    map.ClearDetails(position);
                    break;
            }
        }

        void OnDrawGizmos()
        {
            if (map == null)
                return;

            Gizmos.matrix = transform.localToWorldMatrix;

            for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                var position = new GridPosition(x, y);
                var center = new Vector3(x * cell_size, y * cell_size, 0f);
                Gizmos.color = SurfaceColor(map.GetSurface(position));
                Gizmos.DrawCube(
                    center,
                    new Vector3(cell_size * 0.94f, cell_size * 0.94f, 0.02f));
                DrawDetails(position, center);
            }

            DrawExportPort();
        }

        void DrawDetails(GridPosition position, Vector3 center)
        {
            var resource_id = map.GetResourceId(position);

            if (!string.IsNullOrEmpty(resource_id))
            {
                Gizmos.color = resource_id == "coal"
                    ? new Color(0.18f, 0.2f, 0.23f)
                    : new Color(0.82f, 0.36f, 0.2f);
                Gizmos.DrawCube(
                    center,
                    Vector3.one * cell_size * 0.58f);
            }

            if (!string.IsNullOrEmpty(map.GetTerrainId(position)))
            {
                Gizmos.color = new Color(0.35f, 0.36f, 0.38f);
                Gizmos.DrawWireCube(
                    center,
                    Vector3.one * cell_size * 0.62f);
            }
        }

        void DrawExportPort()
        {
            var port = map.ExportPortPosition;
            var offset = MapDirections.ToOffset(map.ExportPortDirection);
            var center = new Vector3(port.X * cell_size, port.Y * cell_size, -0.03f);
            Gizmos.color = new Color(0.91f, 0.44f, 0.32f);
            Gizmos.DrawCube(center, Vector3.one * cell_size * 0.72f);
            Gizmos.color = Color.black;
            Gizmos.DrawSphere(
                center + new Vector3(offset.X, offset.Y) * cell_size * 0.34f,
                cell_size * 0.1f);
        }

        static Color SurfaceColor(SurfaceType surface)
        {
            switch (surface)
            {
                case SurfaceType.Water:
                    return new Color(0.35f, 0.68f, 0.9f);
                case SurfaceType.Sea:
                    return new Color(0.16f, 0.43f, 0.74f);
                default:
                    return new Color32(0x9C, 0xD7, 0x7E, 0xFF);
            }
        }
    }
}
