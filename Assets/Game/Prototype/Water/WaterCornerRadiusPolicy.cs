using UnityEngine;

namespace Canel.Game.Prototype.Water
{
    public enum WaterTileCorner
    {
        NorthEast,
        SouthEast,
        SouthWest,
        NorthWest
    }

    public static class WaterCornerRadiusPolicy
    {
        public const int NeighborCount = 8;
        public const float BaseRadius = 0.5f;
        public const float ExtendedRadius = 0.8f;

        static readonly Vector2Int[] NeighborOffsets =
        {
            new(0, 1),
            new(1, 1),
            new(1, 0),
            new(1, -1),
            new(0, -1),
            new(-1, -1),
            new(-1, 0),
            new(-1, 1)
        };

        public static Vector2Int GetNeighborOffset(int index)
        {
            return NeighborOffsets[index];
        }

        public static bool HasExtendedCorner(
            bool center_is_water,
            byte neighbor_mask)
        {
            return CanUseExtendedRadius(
                    center_is_water,
                    neighbor_mask,
                    WaterTileCorner.NorthEast)
                || CanUseExtendedRadius(
                    center_is_water,
                    neighbor_mask,
                    WaterTileCorner.SouthEast)
                || CanUseExtendedRadius(
                    center_is_water,
                    neighbor_mask,
                    WaterTileCorner.SouthWest)
                || CanUseExtendedRadius(
                    center_is_water,
                    neighbor_mask,
                    WaterTileCorner.NorthWest);
        }

        public static bool CanUseExtendedRadius(
            bool center_is_water,
            byte neighbor_mask,
            WaterTileCorner corner)
        {
            GetCornerBits(
                corner,
                out var first_cardinal,
                out var diagonal,
                out var second_cardinal);
            var water_count = center_is_water ? 1 : 0;

            if (HasNeighbor(neighbor_mask, first_cardinal))
                water_count++;

            if (HasNeighbor(neighbor_mask, diagonal))
                water_count++;

            if (HasNeighbor(neighbor_mask, second_cardinal))
                water_count++;

            return water_count == 3;
        }

        static bool HasNeighbor(byte mask, int bit)
        {
            return (mask & (1 << bit)) != 0;
        }

        static void GetCornerBits(
            WaterTileCorner corner,
            out int first_cardinal,
            out int diagonal,
            out int second_cardinal)
        {
            switch (corner)
            {
                case WaterTileCorner.NorthEast:
                    first_cardinal = 0;
                    diagonal = 1;
                    second_cardinal = 2;
                    return;
                case WaterTileCorner.SouthEast:
                    first_cardinal = 2;
                    diagonal = 3;
                    second_cardinal = 4;
                    return;
                case WaterTileCorner.SouthWest:
                    first_cardinal = 4;
                    diagonal = 5;
                    second_cardinal = 6;
                    return;
                default:
                    first_cardinal = 6;
                    diagonal = 7;
                    second_cardinal = 0;
                    return;
            }
        }
    }
}
