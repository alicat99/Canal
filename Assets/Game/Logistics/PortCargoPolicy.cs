using System;
using Canel.Game.Simulation;

namespace Canel.Game.Logistics
{
    public sealed class PortCargoPolicy
    {
        public PortCargoPolicy(
            DefinitionId item_id,
            CargoOperationAvailability available_operations,
            CargoOperation default_operation)
        {
            ItemId = item_id;
            AvailableOperations = available_operations;
            DefaultOperation = default_operation;

            if (!Allows(default_operation))
            {
                throw new ArgumentException(
                    "기본 화물 작업은 항구에서 허용된 작업이어야 합니다.",
                    nameof(default_operation));
            }
        }

        public DefinitionId ItemId { get; }
        public CargoOperationAvailability AvailableOperations { get; }
        public CargoOperation DefaultOperation { get; }
        public bool CanChangeOperation =>
            AvailableOperations == CargoOperationAvailability.LoadAndUnload;

        public bool Allows(CargoOperation operation)
        {
            var availability = operation == CargoOperation.Load
                ? CargoOperationAvailability.Load
                : CargoOperationAvailability.Unload;
            return (AvailableOperations & availability) != 0;
        }

        public CargoRule CreateDefaultRule(int vessel_capacity)
        {
            return DefaultOperation == CargoOperation.Load
                ? new CargoRule(ItemId, DefaultOperation, 0, vessel_capacity)
                : new CargoRule(ItemId, DefaultOperation, 0, 0);
        }
    }
}
