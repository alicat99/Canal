using Canel.Game.GridMap;

namespace Canel.Game.Commands
{
    public sealed class BuildingPortDefinition
    {
        public BuildingPortDefinition(
            GridPosition cell_offset,
            BuildingPortDirection direction)
        {
            CellOffset = cell_offset;
            Direction = direction;
        }

        public GridPosition CellOffset { get; }
        public BuildingPortDirection Direction { get; }
    }
}
