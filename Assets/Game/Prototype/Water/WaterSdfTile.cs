using UnityEngine;
using UnityEngine.Tilemaps;

namespace Canel.Game.Prototype.Water
{
    [CreateAssetMenu(
        fileName = "WaterSdfTile",
        menuName = "Canel/Prototype/Water SDF Tile")]
    public sealed class WaterSdfTile : TileBase
    {
        [SerializeField] WaterSdfTileSet tile_set;

        public WaterSdfTileSet TileSet => tile_set;

        public void Configure(WaterSdfTileSet value)
        {
            tile_set = value;
        }

        public override void RefreshTile(Vector3Int position, ITilemap tilemap)
        {
            WaterSdfTileUtility.RefreshNeighbors(position, tilemap);
        }

        public override void GetTileData(
            Vector3Int position,
            ITilemap tilemap,
            ref TileData tile_data)
        {
            var sprite = tile_set == null
                ? null
                : tile_set.GetWaterSprite(
                    WaterSdfTileUtility.CalculateNeighborMask(
                        position,
                        tilemap));
            WaterSdfTileUtility.Apply(sprite, ref tile_data);
        }
    }

    static class WaterSdfTileUtility
    {
        static readonly Vector3Int[] NeighborOffsets =
        {
            new(0, 1, 0),
            new(1, 1, 0),
            new(1, 0, 0),
            new(1, -1, 0),
            new(0, -1, 0),
            new(-1, -1, 0),
            new(-1, 0, 0),
            new(-1, 1, 0)
        };

        public static void RefreshNeighbors(
            Vector3Int position,
            ITilemap tilemap)
        {
            for (var y = -1; y <= 1; y++)
            for (var x = -1; x <= 1; x++)
                tilemap.RefreshTile(position + new Vector3Int(x, y, 0));
        }

        public static byte CalculateNeighborMask(
            Vector3Int position,
            ITilemap tilemap)
        {
            byte mask = 0;

            for (var index = 0; index < NeighborOffsets.Length; index++)
            {
                if (tilemap.GetTile(position + NeighborOffsets[index])
                    is WaterSdfTile)
                {
                    mask |= (byte)(1 << index);
                }
            }

            return mask;
        }

        public static void Apply(Sprite sprite, ref TileData tile_data)
        {
            tile_data.sprite = sprite;
            tile_data.color = Color.white;
            tile_data.transform = Matrix4x4.identity;
            tile_data.gameObject = null;
            tile_data.flags = TileFlags.LockAll;
            tile_data.colliderType = Tile.ColliderType.None;
        }
    }
}
