using Canel.Game.GridMap;

namespace Canel.Game.MapAuthoring
{
    public enum MapDirection
    {
        East,
        North,
        West,
        South
    }

    public static class MapDirections
    {
        public static GridPosition ToOffset(MapDirection direction)
        {
            switch (direction)
            {
                case MapDirection.North:
                    return new GridPosition(0, 1);
                case MapDirection.West:
                    return new GridPosition(-1, 0);
                case MapDirection.South:
                    return new GridPosition(0, -1);
                default:
                    return new GridPosition(1, 0);
            }
        }
    }
}
