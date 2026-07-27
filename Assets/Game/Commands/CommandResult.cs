namespace Canel.Game.Commands
{
    public sealed class CommandResult
    {
        public CommandResult(bool succeeded, string message)
        {
            Succeeded = succeeded;
            Message = message;
        }

        public bool Succeeded { get; }
        public string Message { get; }
    }
}
