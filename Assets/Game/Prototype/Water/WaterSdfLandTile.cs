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
            var sprite = tile_set == null
                ? null
                : tile_set.GetLandSprite(
                    WaterSdfTileUtility.CalculateNeighborMask(
                        position,
                        tilemap));
            WaterSdfTileUtility.Apply(sprite, ref tile_data);
        }
    }
}
