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

    public enum WaterElbowOrientation
    {
        NorthEast,
        SouthEast,
        SouthWest,
        NorthWest
    }

    public static class WaterCornerRadiusPolicy
    {
        public const int NeighborCount = 8;
        public const int ElbowOrientationCount = 4;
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

        public static bool TryGetSimpleElbow(
            byte neighbor_mask,
            out WaterElbowOrientation orientation)
        {
            switch (neighbor_mask)
            {
                case (1 << 0) | (1 << 2):
                    orientation = WaterElbowOrientation.NorthEast;
                    return true;
                case (1 << 2) | (1 << 4):
                    orientation = WaterElbowOrientation.SouthEast;
                    return true;
                case (1 << 4) | (1 << 6):
                    orientation = WaterElbowOrientation.SouthWest;
                    return true;
                case (1 << 6) | (1 << 0):
                    orientation = WaterElbowOrientation.NorthWest;
                    return true;
                default:
                    orientation = default;
                    return false;
            }
        }

        public static byte GetSimpleElbowMask(
            WaterElbowOrientation orientation)
        {
            switch (orientation)
            {
                case WaterElbowOrientation.NorthEast:
                    return (1 << 0) | (1 << 2);
                case WaterElbowOrientation.SouthEast:
                    return (1 << 2) | (1 << 4);
                case WaterElbowOrientation.SouthWest:
                    return (1 << 4) | (1 << 6);
                default:
                    return (1 << 6) | (1 << 0);
            }
        }

        public static byte GetInnerLandNeighborMask(
            WaterElbowOrientation orientation)
        {
            switch (orientation)
            {
                case WaterElbowOrientation.NorthEast:
                    return (1 << 4) | (1 << 5) | (1 << 6);
                case WaterElbowOrientation.SouthEast:
                    return (1 << 6) | (1 << 7) | (1 << 0);
                case WaterElbowOrientation.SouthWest:
                    return (1 << 0) | (1 << 1) | (1 << 2);
                default:
                    return (1 << 2) | (1 << 3) | (1 << 4);
            }
        }

        public static Vector2Int GetElbowArmOffset(
            WaterElbowOrientation orientation,
            int arm_index)
        {
            switch (orientation)
            {
                case WaterElbowOrientation.NorthEast:
                    return arm_index == 0
                        ? Vector2Int.up
                        : Vector2Int.right;
                case WaterElbowOrientation.SouthEast:
                    return arm_index == 0
                        ? Vector2Int.right
                        : Vector2Int.down;
                case WaterElbowOrientation.SouthWest:
                    return arm_index == 0
                        ? Vector2Int.down
                        : Vector2Int.left;
                default:
                    return arm_index == 0
                        ? Vector2Int.left
                        : Vector2Int.up;
            }
        }

        public static Vector2Int GetElbowInnerLandOffset(
            WaterElbowOrientation orientation)
        {
            switch (orientation)
            {
                case WaterElbowOrientation.NorthEast:
                    return Vector2Int.one;
                case WaterElbowOrientation.SouthEast:
                    return new Vector2Int(1, -1);
                case WaterElbowOrientation.SouthWest:
                    return -Vector2Int.one;
                default:
                    return new Vector2Int(-1, 1);
            }
        }

        public static WaterTileCorner GetElbowInnerCorner(
            WaterElbowOrientation orientation)
        {
            return (WaterTileCorner)orientation;
        }

        public static WaterTileCorner GetElbowOuterCorner(
            WaterElbowOrientation orientation)
        {
            switch (orientation)
            {
                case WaterElbowOrientation.NorthEast:
                    return WaterTileCorner.SouthWest;
                case WaterElbowOrientation.SouthEast:
                    return WaterTileCorner.NorthWest;
                case WaterElbowOrientation.SouthWest:
                    return WaterTileCorner.NorthEast;
                default:
                    return WaterTileCorner.SouthEast;
            }
        }

        public static WaterTileCorner GetParticipantInnerCorner(
            WaterElbowOrientation orientation,
            Vector2Int participant_offset)
        {
            var vertex = GetCornerVertex(
                GetElbowInnerCorner(orientation));
            var local_vertex = new Vector2Int(
                Mathf.RoundToInt(vertex.x) - participant_offset.x,
                Mathf.RoundToInt(vertex.y) - participant_offset.y);

            if (local_vertex == Vector2Int.one)
                return WaterTileCorner.NorthEast;

            if (local_vertex == Vector2Int.right)
                return WaterTileCorner.SouthEast;

            if (local_vertex == Vector2Int.zero)
                return WaterTileCorner.SouthWest;

            return WaterTileCorner.NorthWest;
        }

        public static bool HasConcaveWaterCorner(
            bool center_is_water,
            byte neighbor_mask)
        {
            return IsConcaveWaterCorner(
                    center_is_water,
                    neighbor_mask,
                    WaterTileCorner.NorthEast)
                || IsConcaveWaterCorner(
                    center_is_water,
                    neighbor_mask,
                    WaterTileCorner.SouthEast)
                || IsConcaveWaterCorner(
                    center_is_water,
                    neighbor_mask,
                    WaterTileCorner.SouthWest)
                || IsConcaveWaterCorner(
                    center_is_water,
                    neighbor_mask,
                    WaterTileCorner.NorthWest);
        }

        public static bool IsConcaveWaterCorner(
            bool center_is_water,
            byte neighbor_mask,
            WaterTileCorner corner)
        {
            return GetWaterCount(
                center_is_water,
                neighbor_mask,
                corner) == 3;
        }

        public static bool TryEvaluateRoundedCorner(
            bool center_is_water,
            byte neighbor_mask,
            WaterTileCorner corner,
            Vector2 point,
            float radius,
            out bool is_water)
        {
            if (!TryGetMinorityDirection(
                    center_is_water,
                    neighbor_mask,
                    corner,
                    out var minority_direction,
                    out var minority_is_water))
            {
                is_water = false;
                return false;
            }

            var vertex = GetCornerVertex(corner);
            var from_vertex = point - vertex;
            var into_minority = new Vector2(
                from_vertex.x * minority_direction.x,
                from_vertex.y * minority_direction.y);

            if (into_minority.x < 0f
                || into_minority.x > radius
                || into_minority.y < 0f
                || into_minority.y > radius)
            {
                is_water = false;
                return false;
            }

            var circle_offset = into_minority - Vector2.one * radius;
            var inside_circle =
                circle_offset.sqrMagnitude <= radius * radius;
            is_water = minority_is_water
                ? inside_circle
                : !inside_circle;
            return true;
        }

        static bool TryGetMinorityDirection(
            bool center_is_water,
            byte neighbor_mask,
            WaterTileCorner corner,
            out Vector2Int minority_direction,
            out bool minority_is_water)
        {
            GetCornerBits(
                corner,
                out var first_cardinal,
                out var diagonal,
                out var second_cardinal);
            var water_count = GetWaterCount(
                center_is_water,
                neighbor_mask,
                corner);

            if (water_count != 1 && water_count != 3)
            {
                minority_direction = default;
                minority_is_water = false;
                return false;
            }

            minority_is_water = water_count == 1;
            var vertex = GetCornerVertex(corner);

            if (center_is_water == minority_is_water)
            {
                minority_direction = DirectionFromCell(
                    Vector2Int.zero,
                    vertex);
                return true;
            }

            if (HasNeighbor(
                    neighbor_mask,
                    first_cardinal) == minority_is_water)
            {
                minority_direction = DirectionFromCell(
                    NeighborOffsets[first_cardinal],
                    vertex);
                return true;
            }

            if (HasNeighbor(
                    neighbor_mask,
                    diagonal) == minority_is_water)
            {
                minority_direction = DirectionFromCell(
                    NeighborOffsets[diagonal],
                    vertex);
                return true;
            }

            minority_direction = DirectionFromCell(
                NeighborOffsets[second_cardinal],
                vertex);
            return true;
        }

        static int GetWaterCount(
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

            return water_count;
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
