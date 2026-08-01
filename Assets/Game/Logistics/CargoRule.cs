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

        CargoRule(
            CargoOperation operation,
            int maximum_transfer)
        {
            AppliesToAllItems = true;
            Operation = operation;
            MaximumTransfer = maximum_transfer;
        }

        public DefinitionId ItemId { get; }
        public bool AppliesToAllItems { get; }
        public CargoOperation Operation { get; }
        public int MaximumTransfer { get; }

        public static CargoRule AllItems(
            CargoOperation operation,
            int maximum_transfer)
        {
            return new CargoRule(operation, maximum_transfer);
        }
    }
}
