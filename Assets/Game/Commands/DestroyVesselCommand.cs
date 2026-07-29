namespace Canel.Game.Commands
{
    public sealed class DestroyVesselCommand : IGameCommand
    {
        readonly string vessel_id;

        public DestroyVesselCommand(string vessel_id)
        {
            this.vessel_id = vessel_id;
        }

        public CommandResult Execute(GameState state)
        {
            if (!state.TryGetVessel(vessel_id, out var vessel))
                return new CommandResult(false, $"선박 '{vessel_id}'을 찾을 수 없습니다.");

            if (state.Map.GetVessel(vessel.Position) == vessel.InstanceId)
                state.Map.SetVessel(vessel.Position, null);

            var cooldown = state.VesselPurchase == null
                ? 0
                : state.VesselPurchase.DestructionCooldownTicks;
            state.RemoveVessel(vessel, state.CurrentTick + cooldown);

            return new CommandResult(true, $"선박 '{vessel_id}'을 파괴했습니다.");
        }
    }
}
