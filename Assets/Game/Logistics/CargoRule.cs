using Canel.Game.Simulation;

namespace Canel.Game.Logistics
{
    public sealed class CargoRule
    {
        public CargoRule(
            DefinitionId item_id,
            CargoOperation operation,
            int minimum_on_vessel,
            int maximum_on_vessel)
        {
            ItemId = item_id;
            Operation = operation;
            MinimumOnVessel = minimum_on_vessel;
            MaximumOnVessel = maximum_on_vessel;
        }

        public DefinitionId ItemId { get; }
        public CargoOperation Operation { get; }
        public int MinimumOnVessel { get; }
        public int MaximumOnVessel { get; }
    }
}
