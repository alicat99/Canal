using System.Collections.Generic;
using Canel.Game.Production;
using Canel.Game.Routes;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class VesselPurchaseDefinition : IDefinition
    {
        readonly IReadOnlyList<ItemAmount> base_cost;
        readonly IReadOnlyList<ItemAmount> additional_cost;

        public VesselPurchaseDefinition(
            string id,
            string display_name,
            string description,
            string category_id,
            string category_name,
            VesselDefinition vessel,
            IReadOnlyList<ItemAmount> base_cost,
            IReadOnlyList<ItemAmount> additional_cost)
        {
            Id = new DefinitionId(id);
            DisplayName = display_name;
            Description = description;
            CategoryId = new DefinitionId(category_id);
            CategoryName = category_name;
            Vessel = vessel;
            this.base_cost = base_cost;
            this.additional_cost = additional_cost;
        }

        public DefinitionId Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public DefinitionId CategoryId { get; }
        public string CategoryName { get; }
        public VesselDefinition Vessel { get; }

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
