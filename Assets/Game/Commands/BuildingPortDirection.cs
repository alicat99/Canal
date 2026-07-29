using Canel.Game.GridMap;

namespace Canel.Game.Commands
{
    public enum BuildingPortDirection
    {
        East,
        North,
        West,
        South
    }

    public static class BuildingPortDirections
    {
        public static GridPosition ToOffset(
            BuildingPortDirection direction)
        {
            switch (direction)
            {
                case BuildingPortDirection.North:
                    return new GridPosition(0, 1);
                case BuildingPortDirection.West:
                    return new GridPosition(-1, 0);
                case BuildingPortDirection.South:
                    return new GridPosition(0, -1);
                default:
                    return new GridPosition(1, 0);
            }
        }
    }
}
