namespace Canel.Game.Commands
{
    public interface IGameCommand
    {
        CommandResult Execute(GameState state);
    }
}
