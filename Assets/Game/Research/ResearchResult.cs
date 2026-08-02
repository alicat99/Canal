namespace Canel.Game.Research
{
    public sealed class ResearchResult
    {
        public ResearchResult(bool succeeded, string message)
        {
            Succeeded = succeeded;
            Message = message;
        }

        public bool Succeeded { get; }
        public string Message { get; }
    }
}
