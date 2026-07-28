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
            Sprite sprite = null;

            if (tile_set != null)
            {
                var mask =
                    WaterSdfTileUtility.CalculateNeighborMask(
                        position,
                        tilemap);

                if (WaterCornerRadiusPolicy.TryGetSimpleElbow(
                        mask,
                        out var orientation))
                {
                    sprite = tile_set.GetElbowWaterSprite(orientation);
                }
                else
                {
                    sprite = tile_set.GetWaterSprite(mask);
                }
            }

            WaterSdfTileUtility.Apply(sprite, ref tile_data);
        }
    }

    static class WaterSdfTileUtility
    {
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

            for (var index = 0;
                 index < WaterCornerRadiusPolicy.NeighborCount;
                 index++)
            {
                var offset =
                    WaterCornerRadiusPolicy.GetNeighborOffset(index);
                var neighbor = position
                    + new Vector3Int(offset.x, offset.y, 0);

                if (tilemap.GetTile(neighbor)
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
