namespace Canel.Game.Research
{
    public readonly struct ResearchNodePosition
    {
        public ResearchNodePosition(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }
    }
}
