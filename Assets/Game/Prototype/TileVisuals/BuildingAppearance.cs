using Canel.Game.Commands;
using Canel.Game.GridMap;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public static class BuildingAppearance
    {
        public const float PortMarkerSize = 0.28f;
        public const float PortMarkerEdgeOffset = 0.36f;

        const int MarkerResolution = 64;
        const int SamplesPerAxis = 4;

        static Sprite port_marker_sprite;

        public static Sprite PortMarkerSprite =>
            port_marker_sprite != null
                ? port_marker_sprite
                : port_marker_sprite = CreatePortMarkerSprite();

        public static float RotationAngle(BuildingRotation rotation)
        {
            return -(int)rotation * 90f;
        }

        public static float DirectionAngle(GridPosition direction)
        {
            return Mathf.Atan2(direction.Y, direction.X) * Mathf.Rad2Deg;
        }

        static Sprite CreatePortMarkerSprite()
        {
            var texture = new Texture2D(
                MarkerResolution,
                MarkerResolution,
                TextureFormat.RGBA32,
                false)
            {
                name = "Building Port Marker Texture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[
                MarkerResolution * MarkerResolution];

            for (var y = 0; y < MarkerResolution; y++)
            for (var x = 0; x < MarkerResolution; x++)
            {
                var coverage = SampleCoverage(x, y);
                pixels[y * MarkerResolution + x] =
                    new Color32(0, 0, 0, coverage);
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            var sprite = Sprite.Create(
                texture,
                new Rect(
                    0f,
                    0f,
                    MarkerResolution,
                    MarkerResolution),
                new Vector2(0.5f, 0.5f),
                MarkerResolution,
                0u,
                SpriteMeshType.FullRect);
            sprite.name = "Building Port Marker";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        static byte SampleCoverage(int pixel_x, int pixel_y)
        {
            var inside_samples = 0;

            for (var sample_y = 0;
                 sample_y < SamplesPerAxis;
                 sample_y++)
            for (var sample_x = 0;
                 sample_x < SamplesPerAxis;
                 sample_x++)
            {
                var x = (
                    pixel_x
                    + (sample_x + 0.5f) / SamplesPerAxis)
                    / MarkerResolution
                    - 0.5f;
                var y = (
                    pixel_y
                    + (sample_y + 0.5f) / SamplesPerAxis)
                    / MarkerResolution
                    - 0.5f;

                if (InsideTriangle(x, y))
                    inside_samples++;
            }

            return (byte)Mathf.RoundToInt(
                255f * inside_samples
                / (SamplesPerAxis * SamplesPerAxis));
        }

        static bool InsideTriangle(float x, float y)
        {
            const float base_x = -0.42f;
            const float tip_x = 0.48f;
            const float base_half_height = 0.38f;

            if (x < base_x || x > tip_x)
                return false;

            var half_height =
                base_half_height * (tip_x - x) / (tip_x - base_x);
            return Mathf.Abs(y) <= half_height;
        }
    }
}
