namespace Canel.Game.Commands
{
    public sealed class GameApplication
    {
        readonly GameState state;

        public GameApplication(GameState state)
        {
            this.state = state;
        }

        public CommandResult Execute(IGameCommand command)
        {
            return command.Execute(state);
        }
    }
}
