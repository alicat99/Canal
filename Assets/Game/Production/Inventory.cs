using System.Collections.Generic;
using Canel.Game.Simulation;

namespace Canel.Game.Production
{
    public sealed class Inventory
    {
        readonly Dictionary<DefinitionId, int> quantities = new();

        public Inventory(int capacity)
        {
            Capacity = capacity;
        }

        public int Capacity { get; }
        public int Total { get; private set; }

        public event System.Action Changed;

        public int GetQuantity(DefinitionId item_id)
        {
            return quantities.TryGetValue(item_id, out var quantity) ? quantity : 0;
        }

        public int Add(DefinitionId item_id, int requested_amount)
        {
            var added_amount = System.Math.Min(requested_amount, Capacity - Total);
            quantities[item_id] = GetQuantity(item_id) + added_amount;
            Total += added_amount;

            if (added_amount > 0)
                Changed?.Invoke();

            return added_amount;
        }

        public int Remove(DefinitionId item_id, int requested_amount)
        {
            var removed_amount = System.Math.Min(requested_amount, GetQuantity(item_id));
            quantities[item_id] = GetQuantity(item_id) - removed_amount;
            Total -= removed_amount;

            if (removed_amount > 0)
                Changed?.Invoke();

            return removed_amount;
        }

        public bool CanApply(
            IReadOnlyList<ItemAmount> removals,
            IReadOnlyList<ItemAmount> additions)
        {
            var projected_total = Total;

            foreach (var removal in removals)
            {
                if (GetQuantity(removal.ItemId) < removal.Amount)
                    return false;

                projected_total -= removal.Amount;
            }

            foreach (var addition in additions)
                projected_total += addition.Amount;

            return projected_total <= Capacity;
        }
    }
}
