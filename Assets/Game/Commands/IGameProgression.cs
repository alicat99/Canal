using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public interface IGameProgression
    {
        int MaximumRouteLength { get; }
        bool IsBuildingUnlocked(DefinitionId id);
        bool IsVesselUnlocked(DefinitionId id);
    }

    public sealed class UnrestrictedGameProgression : IGameProgression
    {
        public static readonly UnrestrictedGameProgression Instance = new();

        UnrestrictedGameProgression()
        {
        }

        public int MaximumRouteLength => int.MaxValue;

        public bool IsBuildingUnlocked(DefinitionId id)
        {
            return true;
        }

        public bool IsVesselUnlocked(DefinitionId id)
        {
            return true;
        }
    }
}
