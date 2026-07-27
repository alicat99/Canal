using Canel.Game.GridMap;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class BuildBuildingCommand : IGameCommand
    {
        readonly string instance_id;
        readonly DefinitionId definition_id;
        readonly GridPosition origin;

        public BuildBuildingCommand(
            string instance_id,
            string definition_id,
            GridPosition origin)
        {
            this.instance_id = instance_id;
            this.definition_id = new DefinitionId(definition_id);
            this.origin = origin;
        }

        public CommandResult Execute(GameState state)
        {
            if (!state.TryGetBuildingDefinition(definition_id, out var definition))
                return new CommandResult(false, $"건물 정의 '{definition_id}'을 찾을 수 없습니다.");

            var validation = Validate(state.Map, definition);

            if (!validation.Succeeded)
                return validation;

            for (var y = 0; y < definition.Height; y++)
            for (var x = 0; x < definition.Width; x++)
            {
                state.Map.SetBuilding(
                    new GridPosition(origin.X + x, origin.Y + y),
                    instance_id);
            }

            state.AddBuilding(new PlacedBuilding(instance_id, definition, origin));
            return new CommandResult(true, $"건물 '{instance_id}'을 건설했습니다.");
        }

        CommandResult Validate(
            GridMapState map,
            BuildingPlacementDefinition definition)
        {
            for (var y = 0; y < definition.Height; y++)
            for (var x = 0; x < definition.Width; x++)
            {
                var tile = new GridPosition(origin.X + x, origin.Y + y);

                if (tile.X < 0 || tile.X >= map.Width
                    || tile.Y < 0 || tile.Y >= map.Height)
                    return new CommandResult(false, "건물 영역이 맵을 벗어납니다.");

                if (map.GetSurface(tile) != definition.AllowedSurface)
                    return new CommandResult(false, $"{tile}의 표면에 건설할 수 없습니다.");

                if (map.GetTerrain(tile).HasValue || map.GetBuilding(tile) != null)
                    return new CommandResult(false, $"{tile}이 이미 점유되어 있습니다.");
            }

            return new CommandResult(true, string.Empty);
        }
    }
}
