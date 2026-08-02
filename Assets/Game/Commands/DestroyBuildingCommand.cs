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

            state.RemoveBuilding(building);
            var discarded_amount = 0;

            foreach (var cost in definition.ConstructionCost)
            {
                discarded_amount += cost.Amount
                    - state.PlayerInventory.Add(
                        cost.ItemId,
                        cost.Amount);
            }

            return new CommandResult(
                true,
                discarded_amount > 0
                    ? $"건물 '{building.DisplayName}'을 파괴했습니다. 인벤토리 초과 환불 자원 {discarded_amount}개를 버렸습니다."
                    : $"건물 '{building.DisplayName}'을 파괴하고 건설 자원을 모두 환불했습니다.");
        }
    }
}
