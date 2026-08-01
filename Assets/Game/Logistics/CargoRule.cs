using Canel.Game.Simulation;

namespace Canel.Game.Logistics
{
    public sealed class CargoRule
    {
        public CargoRule(
            DefinitionId item_id,
            CargoOperation operation,
            int maximum_transfer)
        {
            ItemId = item_id;
            Operation = operation;
            MaximumTransfer = maximum_transfer;
        }

        public DefinitionId ItemId { get; }
        public CargoOperation Operation { get; }
        public int MaximumTransfer { get; }
    }
}
