using System;
using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Production;
using Canel.Game.Simulation;

namespace Canel.Game.Logistics
{
    public sealed class PortState
    {
        public PortState(
            string instance_id,
            GridPosition docking_tile,
            Inventory inventory)
            : this(instance_id, instance_id, docking_tile, inventory)
        {
        }

        public PortState(
            string instance_id,
            GridPosition docking_tile,
            Inventory inventory,
            IReadOnlyList<PortCargoPolicy> cargo_policies)
            : this(
                instance_id,
                instance_id,
                docking_tile,
                inventory,
                cargo_policies)
        {
        }

        public PortState(
            string instance_id,
            string display_name,
            GridPosition docking_tile,
            Inventory inventory)
            : this(
                instance_id,
                display_name,
                docking_tile,
                inventory,
                Array.Empty<PortCargoPolicy>())
        {
        }

        public PortState(
            string instance_id,
            string display_name,
            GridPosition docking_tile,
            Inventory inventory,
            IReadOnlyList<PortCargoPolicy> cargo_policies,
            bool discard_unload_overflow = false,
            bool uses_all_items_default_rule = false,
            CargoOperation all_items_default_operation =
                CargoOperation.Unload)
        {
            InstanceId = instance_id;
            DisplayName = display_name;
            DockingTile = docking_tile;
            Inventory = inventory;
            CargoPolicies = cargo_policies;
            DiscardUnloadOverflow = discard_unload_overflow;
            UsesAllItemsDefaultRule = uses_all_items_default_rule;
            AllItemsDefaultOperation = all_items_default_operation;
        }

        public string InstanceId { get; }
        public string DisplayName { get; }
        public GridPosition DockingTile { get; }
        public Inventory Inventory { get; }
        public IReadOnlyList<PortCargoPolicy> CargoPolicies { get; }
        public bool DiscardUnloadOverflow { get; }
        public bool UsesAllItemsDefaultRule { get; }
        public CargoOperation AllItemsDefaultOperation { get; }

        public bool TryGetCargoPolicy(
            DefinitionId item_id,
            out PortCargoPolicy policy)
        {
            foreach (var candidate in CargoPolicies)
            {
                if (candidate.ItemId.Equals(item_id))
                {
                    policy = candidate;
                    return true;
                }
            }

            policy = null;
            return false;
        }

        public IReadOnlyList<CargoRule> CreateDefaultCargoRules(
            int vessel_capacity)
        {
            if (UsesAllItemsDefaultRule)
            {
                return new[]
                {
                    CargoRule.AllItems(
                        AllItemsDefaultOperation,
                        vessel_capacity)
                };
            }

            var rules = new CargoRule[CargoPolicies.Count];

            for (var index = 0; index < rules.Length; index++)
            {
                rules[index] =
                    CargoPolicies[index].CreateDefaultRule(vessel_capacity);
            }

            return rules;
        }
    }
}
