using Canel.Game.Production;

namespace Canel.Game.Logistics
{
    public static class CargoTransfer
    {
        public static int Execute(Inventory port_inventory, Inventory vessel_cargo, CargoRule rule)
        {
            return rule.Operation == CargoOperation.Load
                ? Load(port_inventory, vessel_cargo, rule)
                : Unload(port_inventory, vessel_cargo, rule);
        }

        static int Load(Inventory port_inventory, Inventory vessel_cargo, CargoRule rule)
        {
            var target_gap = System.Math.Max(
                0,
                rule.MaximumOnVessel - vessel_cargo.GetQuantity(rule.ItemId));
            var available_capacity = vessel_cargo.Capacity - vessel_cargo.Total;
            var transferred = System.Math.Min(
                target_gap,
                System.Math.Min(
                    available_capacity,
                    port_inventory.GetQuantity(rule.ItemId)));

            port_inventory.Remove(rule.ItemId, transferred);
            vessel_cargo.Add(rule.ItemId, transferred);
            return transferred;
        }

        static int Unload(Inventory port_inventory, Inventory vessel_cargo, CargoRule rule)
        {
            var removable = System.Math.Max(
                0,
                vessel_cargo.GetQuantity(rule.ItemId) - rule.MinimumOnVessel);
            var available_capacity = port_inventory.Capacity - port_inventory.Total;
            var transferred = System.Math.Min(removable, available_capacity);

            vessel_cargo.Remove(rule.ItemId, transferred);
            port_inventory.Add(rule.ItemId, transferred);
            return transferred;
        }
    }
}
