using Canel.Game.Traffic;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public static class VesselAppearance
    {
        public const float OutlineThickness = 0.1f;
        public const float Width = 0.72f;
        public const float Height = Width * 0.75f;

        const float OuterRadius = 0.15f;
        const float PixelsPerUnit = 200f;
        const float FlashCyclesPerSecond = 3f;

        static readonly Color OpposingColor =
            new Color32(0xF2, 0x82, 0x3E, 0xFF);

        static Sprite outline_sprite;
        static Sprite fill_sprite;

        public static Sprite OutlineSprite =>
            outline_sprite != null
                ? outline_sprite
                : outline_sprite = CreateSprite(
                    "Vessel Outline",
                    Width,
                    Height,
                    OuterRadius);

        public static Sprite FillSprite =>
            fill_sprite != null
                ? fill_sprite
                : fill_sprite = CreateSprite(
                    "Vessel Fill",
                    Width - OutlineThickness * 2f,
                    Height - OutlineThickness * 2f,
                    OuterRadius - OutlineThickness);

        public static Color ResolveFillColor(
            Color route_color,
            TrafficStatus status,
            float unscaled_time)
        {
            if (status != TrafficStatus.OpposingTraffic)
                return route_color;

            var flash_phase = Mathf.FloorToInt(
                unscaled_time * FlashCyclesPerSecond * 2f);
            return flash_phase % 2 == 0
                ? OpposingColor
                : route_color;
        }

        static Sprite CreateSprite(
            string name,
            float width,
            float height,
            float radius)
        {
            var pixel_width = Mathf.RoundToInt(width * PixelsPerUnit);
            var pixel_height = Mathf.RoundToInt(height * PixelsPerUnit);
            var pixel_radius = radius * PixelsPerUnit;
            var texture = new Texture2D(
                pixel_width,
                pixel_height,
                TextureFormat.RGBA32,
                false)
            {
                name = $"{name} Texture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[pixel_width * pixel_height];
            var half_size = new Vector2(pixel_width, pixel_height) * 0.5f;
            var inner_half_size = half_size - Vector2.one * pixel_radius;

            for (var y = 0; y < pixel_height; y++)
            for (var x = 0; x < pixel_width; x++)
            {
                var point = new Vector2(
                    x + 0.5f - half_size.x,
                    y + 0.5f - half_size.y);
                var offset = new Vector2(
                    Mathf.Abs(point.x),
                    Mathf.Abs(point.y)) - inner_half_size;
                var outside = new Vector2(
                    Mathf.Max(offset.x, 0f),
                    Mathf.Max(offset.y, 0f));
                var signed_distance =
                    outside.magnitude
                    + Mathf.Min(Mathf.Max(offset.x, offset.y), 0f)
                    - pixel_radius;
                var alpha = (byte)Mathf.RoundToInt(
                    Mathf.Clamp01(0.5f - signed_distance) * 255f);
                pixels[y * pixel_width + x] =
                    new Color32(0xFF, 0xFF, 0xFF, alpha);
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, pixel_width, pixel_height),
                new Vector2(0.5f, 0.5f),
                PixelsPerUnit);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
