using System;

namespace Canel.Game.Traffic
{
    public sealed class TrafficSettings
    {
        public static TrafficSettings Default { get; } = new(
            0.1f,
            0.025f,
            0.92f,
            1.08f);

        public TrafficSettings(
            float opposing_speed_multiplier,
            float spacing_response_per_tile,
            float minimum_spacing_speed_multiplier,
            float maximum_spacing_speed_multiplier,
            bool enable_route_spacing = true)
        {
            if (opposing_speed_multiplier <= 0f
                || opposing_speed_multiplier > 1f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(opposing_speed_multiplier));
            }

            if (spacing_response_per_tile < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(spacing_response_per_tile));
            }

            if (minimum_spacing_speed_multiplier <= 0f
                || minimum_spacing_speed_multiplier > 1f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(minimum_spacing_speed_multiplier));
            }

            if (maximum_spacing_speed_multiplier < 1f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maximum_spacing_speed_multiplier));
            }

            OpposingSpeedMultiplier = opposing_speed_multiplier;
            SpacingResponsePerTile = spacing_response_per_tile;
            MinimumSpacingSpeedMultiplier = minimum_spacing_speed_multiplier;
            MaximumSpacingSpeedMultiplier = maximum_spacing_speed_multiplier;
            EnableRouteSpacing = enable_route_spacing;
        }

        public bool EnableRouteSpacing { get; }
        public float OpposingSpeedMultiplier { get; }
        public float SpacingResponsePerTile { get; }
        public float MinimumSpacingSpeedMultiplier { get; }
        public float MaximumSpacingSpeedMultiplier { get; }
    }
}
