using System;
using Canel.Game.GridMap;
using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.MapAuthoring
{
    [CreateAssetMenu(fileName = "MapDefinition", menuName = "Canel/Map/Definition")]
    public sealed class MapDefinitionAsset : ScriptableObject
    {
        public const string DefaultResourcePath = "PrototypeMapDefinition";

        [SerializeField, Min(1)] int width = 36;
        [SerializeField, Min(1)] int height = 24;
        [SerializeField] Vector2Int export_port_position = new(7, 2);
        [SerializeField] MapDirection export_port_direction = MapDirection.North;
        [SerializeField] bool override_initial_camera;
        [SerializeField] Vector2 initial_camera_position = new(17.5f, 11.5f);
        [SerializeField, Min(0.1f)] float initial_camera_orthographic_size = 7.5f;
        [SerializeField, HideInInspector] int tile_width = 36;
        [SerializeField, HideInInspector] int tile_height = 24;
        [SerializeField, HideInInspector] MapTileData[] tiles =
            Array.Empty<MapTileData>();

        public int Width => width;
        public int Height => height;
        public GridPosition ExportPortPosition => new(
            export_port_position.x,
            export_port_position.y);
        public MapDirection ExportPortDirection => export_port_direction;
        public bool OverridesInitialCamera => override_initial_camera;
        public Vector2 InitialCameraPosition => initial_camera_position;
        public float InitialCameraOrthographicSize =>
            initial_camera_orthographic_size;
        public GridPosition ExportPortDockingTile
        {
            get
            {
                var offset = MapDirections.ToOffset(export_port_direction);
                return new GridPosition(
                    export_port_position.x + offset.X,
                    export_port_position.y + offset.Y);
            }
        }

        public GridMapState CreateMapState()
        {
            EnsureTileCount();
            ValidateOrThrow();
            var map = new GridMapState(width, height);

            foreach (var position in map.Positions)
            {
                var tile = tiles[Index(position)];
                map.SetSurface(position, tile.Surface);

                if (!string.IsNullOrEmpty(tile.ResourceId))
                {
                    map.SetResource(
                        position,
                        new DefinitionId(tile.ResourceId));
                }

                if (!string.IsNullOrEmpty(tile.TerrainId))
                {
                    map.SetTerrain(
                        position,
                        new DefinitionId(tile.TerrainId));
                }
            }

            map.SetBuilding(ExportPortPosition, "export_port");
            return map;
        }

        public void Resize(int new_width, int new_height)
        {
            if (new_width < 1 || new_height < 1)
                throw new ArgumentOutOfRangeException(nameof(new_width));

            EnsureTileCount();
            var resized = new MapTileData[new_width * new_height];
            var copied_width = Math.Min(width, new_width);
            var copied_height = Math.Min(height, new_height);

            for (var y = 0; y < copied_height; y++)
            for (var x = 0; x < copied_width; x++)
                resized[y * new_width + x] = tiles[y * width + x];

            width = new_width;
            height = new_height;
            tile_width = new_width;
            tile_height = new_height;
            tiles = resized;
        }

        public SurfaceType GetSurface(GridPosition position)
        {
            return tiles[Index(position)].Surface;
        }

        public string GetResourceId(GridPosition position)
        {
            return tiles[Index(position)].ResourceId;
        }

        public string GetTerrainId(GridPosition position)
        {
            return tiles[Index(position)].TerrainId;
        }

        public void SetSurface(GridPosition position, SurfaceType surface)
        {
            var index = Index(position);
            var tile = tiles[index];
            tile.SetSurface(surface);
            tiles[index] = tile;
        }

        public void SetResource(GridPosition position, string resource_id)
        {
            var index = Index(position);
            var tile = tiles[index];
            tile.SetResource(resource_id);
            tiles[index] = tile;
        }

        public void SetTerrain(GridPosition position, string terrain_id)
        {
            var index = Index(position);
            var tile = tiles[index];
            tile.SetTerrain(terrain_id);
            tiles[index] = tile;
        }

        public void ClearDetails(GridPosition position)
        {
            var index = Index(position);
            var tile = tiles[index];
            tile.ClearDetails();
            tiles[index] = tile;
        }

        public void SetExportPort(
            GridPosition position,
            MapDirection direction)
        {
            if (!Contains(position))
                throw new ArgumentOutOfRangeException(nameof(position));

            export_port_position = new Vector2Int(position.X, position.Y);
            export_port_direction = direction;
            SetSurface(position, SurfaceType.Land);
            ClearDetails(position);
        }

        public void ConfigureInitialCamera(
            bool override_camera,
            Vector2 position,
            float orthographic_size)
        {
            if (orthographic_size <= 0f)
                throw new ArgumentOutOfRangeException(nameof(orthographic_size));

            override_initial_camera = override_camera;
            initial_camera_position = position;
            initial_camera_orthographic_size = orthographic_size;
        }

        public bool TryValidate(out string message)
        {
            EnsureTileCount();

            if (!Contains(ExportPortPosition))
            {
                message = "수출항이 맵 밖에 있습니다.";
                return false;
            }

            if (GetSurface(ExportPortPosition) != SurfaceType.Land)
            {
                message = "수출항 중심 타일은 육지여야 합니다.";
                return false;
            }

            var docking_tile = ExportPortDockingTile;

            if (!Contains(docking_tile)
                || GetSurface(docking_tile) != SurfaceType.Water)
            {
                message = "수출항 방향에는 맵 안의 수로 타일이 있어야 합니다.";
                return false;
            }

            var sea_count = 0;
            var touches_sea = false;

            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                if (tiles[y * width + x].Surface != SurfaceType.Sea)
                    continue;

                sea_count++;

                if (Math.Abs(x - export_port_position.x)
                    + Math.Abs(y - export_port_position.y) == 1)
                {
                    touches_sea = true;
                }
            }

            if (sea_count == 0 || !touches_sea)
            {
                message = "바다를 칠하고 수출항이 바다 경계에 닿게 해야 합니다.";
                return false;
            }

            message = string.Empty;
            return true;
        }

        public bool Contains(GridPosition position)
        {
            return position.X >= 0
                && position.X < width
                && position.Y >= 0
                && position.Y < height;
        }

        void OnEnable()
        {
            EnsureTileCount();
        }

        void OnValidate()
        {
            EnsureTileCount();
        }

        void ValidateOrThrow()
        {
            if (!TryValidate(out var message))
                throw new InvalidOperationException(message);
        }

        void EnsureTileCount()
        {
            if (tiles != null
                && tiles.Length == width * height
                && tile_width == width
                && tile_height == height)
            {
                return;
            }

            var previous = tiles ?? Array.Empty<MapTileData>();
            var resized = new MapTileData[width * height];
            var previous_width = Math.Max(1, tile_width);
            var previous_height = Math.Max(1, tile_height);
            var copied_width = Math.Min(previous_width, width);
            var copied_height = Math.Min(previous_height, height);

            for (var y = 0; y < copied_height; y++)
            for (var x = 0; x < copied_width; x++)
            {
                var previous_index = y * previous_width + x;

                if (previous_index >= previous.Length)
                    continue;

                resized[y * width + x] = previous[previous_index];
            }

            tile_width = width;
            tile_height = height;
            tiles = resized;
        }

        int Index(GridPosition position)
        {
            if (!Contains(position))
                throw new ArgumentOutOfRangeException(nameof(position));

            return position.Y * width + position.X;
        }

        [Serializable]
        struct MapTileData
        {
            [SerializeField] SurfaceType surface;
            [SerializeField] string resource_id;
            [SerializeField] string terrain_id;

            public SurfaceType Surface => surface;
            public string ResourceId => resource_id;
            public string TerrainId => terrain_id;

            public void SetSurface(SurfaceType value)
            {
                surface = value;

                if (surface == SurfaceType.Land)
                    return;

                resource_id = string.Empty;
                terrain_id = string.Empty;
            }

            public void SetResource(string value)
            {
                surface = SurfaceType.Land;
                resource_id = value;
                terrain_id = string.Empty;
            }

            public void SetTerrain(string value)
            {
                surface = SurfaceType.Land;
                terrain_id = value;
                resource_id = string.Empty;
            }

            public void ClearDetails()
            {
                resource_id = string.Empty;
                terrain_id = string.Empty;
            }
        }
    }
}
