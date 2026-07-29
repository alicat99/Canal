using System.Collections.Generic;
using Canel.Game.Production;
using Canel.Game.Routes;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class VesselPurchaseDefinition
    {
        readonly IReadOnlyList<ItemAmount> base_cost;
        readonly IReadOnlyList<ItemAmount> additional_cost;

        public VesselPurchaseDefinition(
            VesselDefinition vessel,
            IReadOnlyList<ItemAmount> base_cost,
            IReadOnlyList<ItemAmount> additional_cost,
            int destruction_cooldown_ticks)
        {
            Vessel = vessel;
            this.base_cost = base_cost;
            this.additional_cost = additional_cost;
            DestructionCooldownTicks = destruction_cooldown_ticks;
        }

        public VesselDefinition Vessel { get; }
        public int DestructionCooldownTicks { get; }

        public IReadOnlyList<ItemAmount> GetCost(int purchased_vessel_count)
        {
            var quantities = new Dictionary<DefinitionId, int>();
            var order = new List<DefinitionId>();

            AddCosts(quantities, order, base_cost, 1);
            AddCosts(
                quantities,
                order,
                additional_cost,
                purchased_vessel_count);

            var cost = new List<ItemAmount>(order.Count);

            foreach (var item_id in order)
                cost.Add(new ItemAmount(item_id, quantities[item_id]));

            return cost;
        }

        static void AddCosts(
            IDictionary<DefinitionId, int> quantities,
            ICollection<DefinitionId> order,
            IReadOnlyList<ItemAmount> costs,
            int multiplier)
        {
            foreach (var cost in costs)
            {
                if (!quantities.ContainsKey(cost.ItemId))
                {
                    quantities.Add(cost.ItemId, 0);
                    order.Add(cost.ItemId);
                }

                quantities[cost.ItemId] += cost.Amount * multiplier;
            }
        }
    }
}
