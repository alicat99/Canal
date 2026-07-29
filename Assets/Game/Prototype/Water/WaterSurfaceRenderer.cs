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
        const string LandTileResourcePath = "WaterSdfLandTile";
        const string MaterialResourcePath = "WaterSurfaceMaterial";
        public const string SimulationTimePropertyName = "_SimulationTime";

        static readonly int SimulationTimeProperty =
            Shader.PropertyToID(SimulationTimePropertyName);

        readonly HashSet<Vector3Int> open_sea_tiles = new();

        GridMapState map;
        WaterSdfTile water_tile;
        WaterSdfLandTile land_tile;
        Tilemap tilemap;
        TilemapRenderer tilemap_renderer;
        MaterialPropertyBlock material_properties;

        public Tilemap Tilemap => tilemap;
        public int WaterTileCount { get; private set; }
        public int LandTransitionTileCount { get; private set; }

        public void SetSimulationTime(float elapsed_seconds)
        {
            if (tilemap_renderer == null)
                return;

            material_properties ??= new MaterialPropertyBlock();
            tilemap_renderer.GetPropertyBlock(material_properties);
            material_properties.SetFloat(
                SimulationTimeProperty,
                elapsed_seconds);
            tilemap_renderer.SetPropertyBlock(material_properties);
        }

        public void Initialize(
            GridMapState grid_map,
            float cell_size,
            WaterSdfTile tile = null,
            Material material = null,
            WaterSdfLandTile transition_tile = null)
        {
            if (map != null)
                map.SurfaceChanged -= OnSurfaceChanged;

            map = grid_map;
            water_tile = tile != null
                ? tile
                : Resources.Load<WaterSdfTile>(TileResourcePath);
            land_tile = transition_tile != null
                ? transition_tile
                : Resources.Load<WaterSdfLandTile>(LandTileResourcePath);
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
            if (IsBoundary(position))
                RefreshOpenSeaExtension();

            for (var y = -1; y <= 1; y++)
            for (var x = -1; x <= 1; x++)
            {
                var candidate = new GridPosition(
                    position.X + x,
                    position.Y + y);

                if (IsInsideMap(candidate))
                    RefreshVisualTile(candidate);
            }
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

            tilemap_renderer = tilemap_object.GetComponent<TilemapRenderer>();
            tilemap_renderer.sharedMaterial = material;
            tilemap_renderer.sortingOrder = 1;
            tilemap_renderer.mode = TilemapRenderer.Mode.Chunk;
        }

        void Rebuild()
        {
            tilemap.ClearAllTiles();
            open_sea_tiles.Clear();
            WaterTileCount = 0;
            LandTransitionTileCount = 0;

            foreach (var position in map.Positions)
            {
                if (!IsWaterSurface(map.GetSurface(position)))
                    continue;

                tilemap.SetTile(ToCell(position), water_tile);
                WaterTileCount++;
            }

            RefreshOpenSeaExtension();

            foreach (var position in map.Positions)
            {
                if (!ShouldRenderLandTransition(position))
                    continue;

                tilemap.SetTile(ToCell(position), land_tile);
                LandTransitionTileCount++;
            }

            tilemap.RefreshAllTiles();
        }

        void RefreshVisualTile(GridPosition position)
        {
            var cell = ToCell(position);
            var previous = tilemap.GetTile(cell);
            var surface = map.GetSurface(position);
            TileBase next;

            if (IsWaterSurface(surface))
                next = water_tile;
            else if (ShouldRenderLandTransition(position))
                next = land_tile;
            else
                next = null;

            if (previous == next)
            {
                tilemap.RefreshTile(cell);
                return;
            }

            if (previous is WaterSdfTile)
                WaterTileCount--;
            else if (previous is WaterSdfLandTile)
                LandTransitionTileCount--;

            tilemap.SetTile(cell, next);

            if (next is WaterSdfTile)
                WaterTileCount++;
            else if (next is WaterSdfLandTile)
                LandTransitionTileCount++;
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

        bool ShouldRenderLandTransition(GridPosition position)
        {
            if (map.GetSurface(position) != SurfaceType.Land)
                return false;

            return WaterCornerRadiusPolicy.HasConcaveWaterCorner(
                false,
                BuildNeighborMask(position));
        }

        byte BuildNeighborMask(GridPosition origin)
        {
            byte mask = 0;

            for (var index = 0;
                 index < WaterCornerRadiusPolicy.NeighborCount;
                 index++)
            {
                var offset =
                    WaterCornerRadiusPolicy.GetNeighborOffset(index);
                var position = new GridPosition(
                    origin.X + offset.x,
                    origin.Y + offset.y);

                if (IsInsideMap(position)
                    && IsWaterSurface(map.GetSurface(position)))
                {
                    mask |= (byte)(1 << index);
                }
            }

            return mask;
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
