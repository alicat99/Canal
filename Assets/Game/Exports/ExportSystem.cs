using Canel.Game.Production;
using Canel.Game.Simulation;

namespace Canel.Game.Exports
{
    public sealed class ExportSystem : ISimulationSystem
    {
        public const int RequiredSuccessStreak = 3;
        public const int ShipmentsPerMinute = 6;

        readonly ExportCampaignDefinition campaign;
        readonly Inventory export_inventory;

        public ExportSystem(
            ExportCampaignDefinition campaign,
            Inventory export_inventory)
        {
            this.campaign = campaign;
            this.export_inventory = export_inventory;
            RemainingTicks = CurrentOrder.ShipmentIntervalTicks;
        }

        public ExportCampaignStatus Status { get; private set; }
        public int CurrentOrderIndex { get; private set; }
        public int RemainingTicks { get; private set; }
        public int CompletedOrderCount { get; private set; }
        public int SuccessfulShipmentStreak { get; private set; }
        public int FailedShipmentCount { get; private set; }
        public int OrderCount => campaign.Orders.Count;
        public ExportOrderDefinition CurrentOrder => campaign.Orders[CurrentOrderIndex];
        public bool IsEnabled { get; private set; } = true;
        public bool IsNextShipmentFailureFatal =>
            Status == ExportCampaignStatus.Running
            && FailedShipmentCount + 1
                >= CurrentOrder.MaximumFailedShipments;

        public int GetQuantity(DefinitionId item_id)
        {
            return export_inventory.GetQuantity(item_id);
        }

        public void Tick(long tick)
        {
            if (!IsEnabled
                || Status != ExportCampaignStatus.Running)
                return;

            RemainingTicks--;

            if (RemainingTicks > 0)
                return;

            ProcessShipment();
        }

        public void SetEnabled(bool enabled)
        {
            IsEnabled = enabled;
        }

        public int GetShipmentRequirement(DefinitionId item_id)
        {
            foreach (var requirement in CurrentOrder.RequirementsPerMinute)
            {
                if (requirement.ItemId.Equals(item_id))
                    return PerShipment(requirement.Amount);
            }

            return 0;
        }

        void ProcessShipment()
        {
            var succeeded = true;

            foreach (var requirement in CurrentOrder.RequirementsPerMinute)
            {
                var requested = PerShipment(requirement.Amount);
                var exported = export_inventory.Remove(
                    requirement.ItemId,
                    requested);
                succeeded &= exported == requested;
            }

            if (succeeded)
            {
                SuccessfulShipmentStreak++;
            }
            else
            {
                SuccessfulShipmentStreak = 0;
                FailedShipmentCount++;
            }

            if (FailedShipmentCount
                >= CurrentOrder.MaximumFailedShipments)
            {
                Status = ExportCampaignStatus.Failed;
                return;
            }

            if (SuccessfulShipmentStreak < RequiredSuccessStreak)
            {
                RemainingTicks = CurrentOrder.ShipmentIntervalTicks;
                return;
            }

            CompletedOrderCount++;

            if (CompletedOrderCount == campaign.Orders.Count)
            {
                Status = ExportCampaignStatus.Succeeded;
                return;
            }

            CurrentOrderIndex++;
            SuccessfulShipmentStreak = 0;
            FailedShipmentCount = 0;
            RemainingTicks = CurrentOrder.ShipmentIntervalTicks;
        }

        static int PerShipment(int per_minute)
        {
            return System.Math.Max(
                1,
                (per_minute + ShipmentsPerMinute - 1)
                    / ShipmentsPerMinute);
        }
    }
}
