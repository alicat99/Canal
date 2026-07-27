using Canel.Game.Simulation;

namespace Canel.Game.Routes
{
    public sealed class VesselDefinition : IDefinition
    {
        public VesselDefinition(string id, float tiles_per_tick, int cargo_capacity)
        {
            Id = new DefinitionId(id);
            TilesPerTick = tiles_per_tick;
            CargoCapacity = cargo_capacity;
        }

        public DefinitionId Id { get; }
        public float TilesPerTick { get; }
        public int CargoCapacity { get; }
    }
}
