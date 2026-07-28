using UnityEngine;

namespace Canel.Game.Prototype.Water
{
    [CreateAssetMenu(
        fileName = "WaterSdfTileSet",
        menuName = "Canel/Prototype/Water SDF Tile Set")]
    public sealed class WaterSdfTileSet : ScriptableObject
    {
        const int NeighborMaskCount = 256;
        const int BaseSpriteCount = NeighborMaskCount * 2;
        const int ElbowStart = BaseSpriteCount;
        public const int SpriteCount =
            ElbowStart + WaterCornerRadiusPolicy.ElbowOrientationCount;

        [SerializeField] Texture2D atlas;
        [SerializeField, Min(1)] int tile_resolution = 128;
        [SerializeField, Min(0)] int padding = 8;
        [SerializeField, Min(1)] int columns = 16;
        [SerializeField, Min(0.01f)] float sdf_range = 0.5f;
        [SerializeField, Range(0f, 0.5f)] float corner_radius = 0.5f;
        [SerializeField, Range(0.5f, 1f)]
        float extended_corner_radius = 0.8f;

        Sprite[] sprites;

        public Texture2D Atlas => atlas;
        public int TileResolution => tile_resolution;
        public int Padding => padding;
        public int Columns => columns;
        public float SdfRange => sdf_range;
        public float CornerRadius => corner_radius;
        public float ExtendedCornerRadius => extended_corner_radius;

        public Sprite GetSprite(byte neighbor_mask)
        {
            return GetWaterSprite(neighbor_mask);
        }

        public Sprite GetWaterSprite(byte neighbor_mask)
        {
            return GetSpriteAt(neighbor_mask);
        }

        public Sprite GetLandSprite(byte neighbor_mask)
        {
            return GetSpriteAt(NeighborMaskCount + neighbor_mask);
        }

        public Sprite GetElbowWaterSprite(
            WaterElbowOrientation orientation)
        {
            return GetSpriteAt(GetElbowWaterSpriteIndex(orientation));
        }

        public static int GetElbowWaterSpriteIndex(
            WaterElbowOrientation orientation)
        {
            return ElbowStart + (int)orientation;
        }

        public void Configure(
            Texture2D texture,
            int resolution,
            int sprite_padding,
            int atlas_columns,
            float distance_range,
            float tile_corner_radius,
            float extended_tile_corner_radius)
        {
            atlas = texture;
            tile_resolution = resolution;
            padding = sprite_padding;
            columns = atlas_columns;
            sdf_range = distance_range;
            corner_radius = tile_corner_radius;
            extended_corner_radius = extended_tile_corner_radius;
            ReleaseSprites();
        }

        void OnDisable()
        {
            ReleaseSprites();
        }

        Sprite GetSpriteAt(int index)
        {
            if (sprites == null || sprites.Length != SpriteCount)
                CreateSprites();

            return sprites[index];
        }

        void CreateSprites()
        {
            ReleaseSprites();

            if (atlas == null)
                return;

            var slot_size = tile_resolution + padding * 2;
            sprites = new Sprite[SpriteCount];

            for (var index = 0; index < SpriteCount; index++)
            {
                var column = index % columns;
                var row = index / columns;
                var rect = new Rect(
                    column * slot_size + padding,
                    row * slot_size + padding,
                    tile_resolution,
                    tile_resolution);
                var sprite = Sprite.Create(
                    atlas,
                    rect,
                    new Vector2(0.5f, 0.5f),
                    tile_resolution,
                    0,
                    SpriteMeshType.FullRect,
                    Vector4.zero,
                    false);
                sprite.name = GetSpriteName(index);
                sprite.hideFlags = HideFlags.HideAndDontSave;
                sprites[index] = sprite;
            }
        }

        static string GetSpriteName(int index)
        {
            if (index < NeighborMaskCount)
                return $"Water SDF {index:D3}";

            if (index < BaseSpriteCount)
                return $"Land SDF {index - NeighborMaskCount:D3}";

            return $"Elbow SDF {index - ElbowStart:D3}";
        }

        void ReleaseSprites()
        {
            if (sprites == null)
                return;

            foreach (var sprite in sprites)
            {
                if (sprite == null)
                    continue;

                if (Application.isPlaying)
                    Destroy(sprite);
                else
                    DestroyImmediate(sprite);
            }

            sprites = null;
        }
    }
}
