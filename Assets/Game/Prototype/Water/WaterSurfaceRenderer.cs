using System.Collections.Generic;
using Canel.Game.GridMap;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Canel.Game.Prototype.Water
{
    [RequireComponent(typeof(Grid))]
    public sealed class WaterSurfaceRenderer : MonoBehaviour
    {
        const string TileResourcePath = "WaterSdfTile";
        const string MaterialResourcePath = "WaterSurfaceMaterial";

        readonly HashSet<Vector3Int> open_sea_tiles = new();

        GridMapState map;
        WaterSdfTile water_tile;
        Tilemap tilemap;

        public Tilemap Tilemap => tilemap;
        public int WaterTileCount { get; private set; }

        public void Initialize(
            GridMapState grid_map,
            float cell_size,
            WaterSdfTile tile = null,
            Material material = null)
        {
            if (map != null)
                map.SurfaceChanged -= OnSurfaceChanged;

            map = grid_map;
            water_tile = tile != null
                ? tile
                : Resources.Load<WaterSdfTile>(TileResourcePath);
            material = material != null
                ? material
                : Resources.Load<Material>(MaterialResourcePath);

            var grid = GetComponent<Grid>();
            grid.cellSize = new Vector3(cell_size, cell_size, 1f);
            transform.localPosition = new Vector3(
                -cell_size * 0.5f,
                -cell_size * 0.5f,
                0f);

            CreateTilemap(material);
            Rebuild();
            map.SurfaceChanged += OnSurfaceChanged;
        }

        void OnDestroy()
        {
            if (map != null)
                map.SurfaceChanged -= OnSurfaceChanged;
        }

        public void RefreshSurface(GridPosition position)
        {
            var cell = ToCell(position);
            var had_tile = tilemap.HasTile(cell);
            var has_tile = IsWaterSurface(map.GetSurface(position));

            tilemap.SetTile(cell, has_tile ? water_tile : null);

            if (had_tile != has_tile)
                WaterTileCount += has_tile ? 1 : -1;

            if (IsBoundary(position))
                RefreshOpenSeaExtension();
        }

        void OnSurfaceChanged(
            GridPosition position,
            SurfaceType surface)
        {
            RefreshSurface(position);
        }

        void CreateTilemap(Material material)
        {
            if (tilemap != null)
            {
                if (Application.isPlaying)
                    Destroy(tilemap.gameObject);
                else
                    DestroyImmediate(tilemap.gameObject);
            }

            var tilemap_object = new GameObject(
                "Water Tiles",
                typeof(Tilemap),
                typeof(TilemapRenderer));
            tilemap_object.transform.SetParent(transform, false);
            tilemap = tilemap_object.GetComponent<Tilemap>();
            tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);

            var tilemap_renderer =
                tilemap_object.GetComponent<TilemapRenderer>();
            tilemap_renderer.sharedMaterial = material;
            tilemap_renderer.sortingOrder = 1;
            tilemap_renderer.mode = TilemapRenderer.Mode.Chunk;
        }

        void Rebuild()
        {
            tilemap.ClearAllTiles();
            open_sea_tiles.Clear();
            WaterTileCount = 0;

            foreach (var position in map.Positions)
            {
                if (!IsWaterSurface(map.GetSurface(position)))
                    continue;

                tilemap.SetTile(ToCell(position), water_tile);
                WaterTileCount++;
            }

            RefreshOpenSeaExtension();
            tilemap.RefreshAllTiles();
        }

        void RefreshOpenSeaExtension()
        {
            foreach (var cell in open_sea_tiles)
                tilemap.SetTile(cell, null);

            open_sea_tiles.Clear();

            foreach (var position in map.Positions)
            {
                if (map.GetSurface(position) != SurfaceType.Sea
                    || !IsBoundary(position))
                {
                    continue;
                }

                for (var y = -1; y <= 1; y++)
                for (var x = -1; x <= 1; x++)
                {
                    var outside = new GridPosition(
                        position.X + x,
                        position.Y + y);

                    if (IsInsideMap(outside))
                        continue;

                    open_sea_tiles.Add(ToCell(outside));
                }
            }

            foreach (var cell in open_sea_tiles)
                tilemap.SetTile(cell, water_tile);
        }

        bool IsBoundary(GridPosition position)
        {
            return position.X == 0
                || position.X == map.Width - 1
                || position.Y == 0
                || position.Y == map.Height - 1;
        }

        bool IsInsideMap(GridPosition position)
        {
            return position.X >= 0
                && position.X < map.Width
                && position.Y >= 0
                && position.Y < map.Height;
        }

        static bool IsWaterSurface(SurfaceType surface)
        {
            return surface == SurfaceType.Water
                || surface == SurfaceType.Sea;
        }

        static Vector3Int ToCell(GridPosition position)
        {
            return new Vector3Int(position.X, position.Y, 0);
        }
    }
}
