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
            return TryGetExtendedLandDirection(
                center_is_water,
                neighbor_mask,
                corner,
                out _);
        }

        public static bool TryEvaluateExtendedCorner(
            bool center_is_water,
            byte neighbor_mask,
            WaterTileCorner corner,
            Vector2 point,
            out bool is_water)
        {
            if (!TryGetExtendedLandDirection(
                    center_is_water,
                    neighbor_mask,
                    corner,
                    out var land_direction))
            {
                is_water = false;
                return false;
            }

            var vertex = GetCornerVertex(corner);
            var from_vertex = point - vertex;
            var into_land = new Vector2(
                from_vertex.x * land_direction.x,
                from_vertex.y * land_direction.y);

            if (into_land.x < 0f
                || into_land.x > ExtendedRadius
                || into_land.y < 0f
                || into_land.y > ExtendedRadius)
            {
                is_water = false;
                return false;
            }

            var circle_offset = into_land
                - Vector2.one * ExtendedRadius;
            is_water = circle_offset.sqrMagnitude
                > ExtendedRadius * ExtendedRadius;
            return true;
        }

        static bool TryGetExtendedLandDirection(
            bool center_is_water,
            byte neighbor_mask,
            WaterTileCorner corner,
            out Vector2Int land_direction)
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

            if (water_count != 3)
            {
                land_direction = default;
                return false;
            }

            var vertex = GetCornerVertex(corner);

            if (!center_is_water)
            {
                land_direction = DirectionFromCell(
                    Vector2Int.zero,
                    vertex);
                return true;
            }

            if (!HasNeighbor(neighbor_mask, first_cardinal))
            {
                land_direction = DirectionFromCell(
                    NeighborOffsets[first_cardinal],
                    vertex);
                return true;
            }

            if (!HasNeighbor(neighbor_mask, diagonal))
            {
                land_direction = DirectionFromCell(
                    NeighborOffsets[diagonal],
                    vertex);
                return true;
            }

            land_direction = DirectionFromCell(
                NeighborOffsets[second_cardinal],
                vertex);
            return true;
        }

        static bool HasNeighbor(byte mask, int bit)
        {
            return (mask & (1 << bit)) != 0;
        }

        static Vector2 GetCornerVertex(WaterTileCorner corner)
        {
            switch (corner)
            {
                case WaterTileCorner.NorthEast:
                    return Vector2.one;
                case WaterTileCorner.SouthEast:
                    return Vector2.right;
                case WaterTileCorner.SouthWest:
                    return Vector2.zero;
                default:
                    return Vector2.up;
            }
        }

        static Vector2Int DirectionFromCell(
            Vector2Int cell_offset,
            Vector2 vertex)
        {
            return new Vector2Int(
                cell_offset.x + 0.5f < vertex.x ? -1 : 1,
                cell_offset.y + 0.5f < vertex.y ? -1 : 1);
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
