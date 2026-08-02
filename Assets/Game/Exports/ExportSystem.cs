using Canel.Game.Production;
using Canel.Game.Simulation;

namespace Canel.Game.Exports
{
    public sealed class ExportSystem : ISimulationSystem
    {
        readonly ExportCampaignDefinition campaign;
        readonly Inventory export_inventory;

        public ExportSystem(
            ExportCampaignDefinition campaign,
            Inventory export_inventory)
        {
            this.campaign = campaign;
            this.export_inventory = export_inventory;
            RemainingTicks = CurrentOrder.TimeLimitTicks;
        }

        public ExportCampaignStatus Status { get; private set; }
        public int CurrentOrderIndex { get; private set; }
        public int RemainingTicks { get; private set; }
        public int CompletedOrderCount { get; private set; }
        public int OrderCount => campaign.Orders.Count;
        public ExportOrderDefinition CurrentOrder => campaign.Orders[CurrentOrderIndex];
        public bool IsEnabled { get; private set; } = true;
        public bool CanExportCurrentOrder =>
            IsEnabled
            && Status == ExportCampaignStatus.Running
            && HasCurrentOrderRequirements();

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

            if (CanExportCurrentOrder)
            {
                FulfillCurrentOrder();
                return;
            }

            Status = ExportCampaignStatus.Failed;
        }

        public bool TryExportCurrentOrder()
        {
            if (!CanExportCurrentOrder)
                return false;

            FulfillCurrentOrder();
            return true;
        }

        public void SetEnabled(bool enabled)
        {
            IsEnabled = enabled;
        }

        bool HasCurrentOrderRequirements()
        {
            foreach (var requirement in CurrentOrder.Requirements)
            {
                if (export_inventory.GetQuantity(requirement.ItemId) < requirement.Amount)
                    return false;
            }

            return true;
        }

        void FulfillCurrentOrder()
        {
            foreach (var requirement in CurrentOrder.Requirements)
                export_inventory.Remove(requirement.ItemId, requirement.Amount);

            CompletedOrderCount++;

            if (CompletedOrderCount == campaign.Orders.Count)
            {
                Status = ExportCampaignStatus.Succeeded;
                return;
            }

            CurrentOrderIndex++;
            RemainingTicks = CurrentOrder.TimeLimitTicks;
        }
    }
}
