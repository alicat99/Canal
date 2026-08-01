using Canel.Game.Production;

namespace Canel.Game.Logistics
{
    public static class CargoTransfer
    {
        public static int Execute(
            Inventory port_inventory,
            Inventory vessel_cargo,
            CargoRule rule,
            bool discard_unload_overflow = false)
        {
            return rule.Operation == CargoOperation.Load
                ? Load(port_inventory, vessel_cargo, rule)
                : Unload(
                    port_inventory,
                    vessel_cargo,
                    rule,
                    discard_unload_overflow);
        }

        static int Load(Inventory port_inventory, Inventory vessel_cargo, CargoRule rule)
        {
            var target_gap = System.Math.Max(
                0,
                rule.MaximumOnVessel - vessel_cargo.GetQuantity(rule.ItemId));
            var available_capacity =
                vessel_cargo.GetAvailableCapacity(rule.ItemId);
            var transferred = System.Math.Min(
                target_gap,
                System.Math.Min(
                    available_capacity,
                    port_inventory.GetQuantity(rule.ItemId)));

            port_inventory.Remove(rule.ItemId, transferred);
            vessel_cargo.Add(rule.ItemId, transferred);
            return transferred;
        }

        static int Unload(
            Inventory port_inventory,
            Inventory vessel_cargo,
            CargoRule rule,
            bool discard_overflow)
        {
            var removable = System.Math.Max(
                0,
                vessel_cargo.GetQuantity(rule.ItemId) - rule.MinimumOnVessel);
            var available_capacity =
                port_inventory.GetAvailableCapacity(rule.ItemId);
            var unloaded = discard_overflow
                ? removable
                : System.Math.Min(removable, available_capacity);

            vessel_cargo.Remove(rule.ItemId, unloaded);
            port_inventory.Add(rule.ItemId, unloaded);
            return unloaded;
        }
    }
}
