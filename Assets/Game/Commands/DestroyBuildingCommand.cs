using System;
using Canel.Game.Production;

namespace Canel.Game.Commands
{
    public sealed class DestroyBuildingCommand : IGameCommand
    {
        readonly string building_id;

        public DestroyBuildingCommand(string building_id)
        {
            this.building_id = building_id;
        }

        public CommandResult Execute(GameState state)
        {
            if (!state.TryGetBuilding(building_id, out var building))
            {
                return new CommandResult(
                    false,
                    $"건물 '{building_id}'을 찾을 수 없습니다.");
            }

            if (!state.TryGetBuildingDefinition(
                    building.Definition.Id,
                    out var definition))
            {
                return new CommandResult(
                    false,
                    "플레이어가 건설한 건물만 파괴할 수 있습니다.");
            }

            if (!state.PlayerInventory.CanApply(
                    Array.Empty<ItemAmount>(),
                    definition.ConstructionCost))
            {
                return new CommandResult(
                    false,
                    "건설 자원을 모두 환불할 인벤토리 공간이 부족합니다.");
            }

            state.RemoveBuilding(building);

            foreach (var cost in definition.ConstructionCost)
                state.PlayerInventory.Add(cost.ItemId, cost.Amount);

            return new CommandResult(
                true,
                $"건물 '{building.DisplayName}'을 파괴하고 건설 자원을 모두 환불했습니다.");
        }
    }
}
