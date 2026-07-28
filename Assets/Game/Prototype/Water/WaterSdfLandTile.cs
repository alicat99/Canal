using UnityEngine;
using UnityEngine.Tilemaps;

namespace Canel.Game.Prototype.Water
{
    [CreateAssetMenu(
        fileName = "WaterSdfLandTile",
        menuName = "Canel/Prototype/Water SDF Land Tile")]
    public sealed class WaterSdfLandTile : TileBase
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
                sprite =
                    WaterSdfTileUtility.TryGetElbowInnerLandCorner(
                        position,
                        tilemap,
                        out var corner)
                        ? tile_set.GetLandConcaveSprite(mask, corner)
                        : tile_set.GetLandSprite(mask);
            }

            WaterSdfTileUtility.Apply(sprite, ref tile_data);
        }
    }
}
