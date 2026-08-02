namespace Canel.Game.Commands
{
    public sealed class ClearVesselCargoCommand : IGameCommand
    {
        readonly string vessel_id;

        public ClearVesselCargoCommand(string vessel_id)
        {
            this.vessel_id = vessel_id;
        }

        public CommandResult Execute(GameState state)
        {
            if (!state.TryGetVessel(vessel_id, out var vessel))
            {
                return new CommandResult(
                    false,
                    $"선박 '{vessel_id}'을 찾을 수 없습니다.");
            }

            vessel.Cargo.Clear();
            return new CommandResult(true, "선박의 모든 화물을 버렸습니다.");
        }
    }
}
