using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class GameTimeSystem : ISimulationSystem
    {
        readonly GameState state;

        public GameTimeSystem(GameState state)
        {
            this.state = state;
        }

        public void Tick(long tick)
        {
            state.SetCurrentTick(tick);
        }
    }
}
