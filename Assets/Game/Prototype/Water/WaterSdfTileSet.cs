using UnityEngine;

namespace Canel.Game.Prototype.Water
{
    [CreateAssetMenu(
        fileName = "WaterSdfTileSet",
        menuName = "Canel/Prototype/Water SDF Tile Set")]
    public sealed class WaterSdfTileSet : ScriptableObject
    {
        const int MaskCount = 256;

        [SerializeField] Texture2D atlas;
        [SerializeField, Min(1)] int tile_resolution = 64;
        [SerializeField, Min(0)] int padding = 4;
        [SerializeField, Min(1)] int columns = 16;
        [SerializeField, Min(0.01f)] float sdf_range = 0.5f;

        Sprite[] sprites;

        public Texture2D Atlas => atlas;
        public int TileResolution => tile_resolution;
        public int Padding => padding;
        public int Columns => columns;
        public float SdfRange => sdf_range;

        public Sprite GetSprite(byte neighbor_mask)
        {
            if (sprites == null || sprites.Length != MaskCount)
                CreateSprites();

            return sprites[neighbor_mask];
        }

        public void Configure(
            Texture2D texture,
            int resolution,
            int sprite_padding,
            int atlas_columns,
            float distance_range)
        {
            atlas = texture;
            tile_resolution = resolution;
            padding = sprite_padding;
            columns = atlas_columns;
            sdf_range = distance_range;
            ReleaseSprites();
        }

        void OnDisable()
        {
            ReleaseSprites();
        }

        void CreateSprites()
        {
            ReleaseSprites();

            if (atlas == null)
                return;

            var slot_size = tile_resolution + padding * 2;
            sprites = new Sprite[MaskCount];

            for (var mask = 0; mask < MaskCount; mask++)
            {
                var column = mask % columns;
                var row = mask / columns;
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
                sprite.name = $"Water SDF {mask:D3}";
                sprite.hideFlags = HideFlags.HideAndDontSave;
                sprites[mask] = sprite;
            }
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
