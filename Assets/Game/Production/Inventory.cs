using System.Collections.Generic;
using Canel.Game.Simulation;

namespace Canel.Game.Production
{
    public sealed class Inventory
    {
        readonly Dictionary<DefinitionId, int> quantities = new();

        public Inventory(int capacity)
            : this(capacity, capacity, true)
        {
        }

        public Inventory(int capacity, int per_item_capacity)
            : this(capacity, per_item_capacity, true)
        {
        }

        Inventory(
            int capacity,
            int per_item_capacity,
            bool has_total_capacity)
        {
            Capacity = capacity;
            PerItemCapacity = per_item_capacity;
            HasTotalCapacity = has_total_capacity;
        }

        public int Capacity { get; }
        public int PerItemCapacity { get; }
        public bool HasTotalCapacity { get; }
        public int Total { get; private set; }

        public event System.Action Changed;

        public static Inventory CreatePerItemCapacity(int per_item_capacity)
        {
            return new Inventory(
                int.MaxValue,
                per_item_capacity,
                false);
        }

        public int GetQuantity(DefinitionId item_id)
        {
            return quantities.TryGetValue(item_id, out var quantity) ? quantity : 0;
        }

        public int Add(DefinitionId item_id, int requested_amount)
        {
            var added_amount = System.Math.Min(
                requested_amount,
                GetAvailableCapacity(item_id));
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

        public void Clear()
        {
            if (Total == 0)
                return;

            quantities.Clear();
            Total = 0;
            Changed?.Invoke();
        }

        public int GetAvailableCapacity(DefinitionId item_id)
        {
            var total_capacity = HasTotalCapacity
                ? Capacity - Total
                : int.MaxValue;

            return System.Math.Min(
                total_capacity,
                PerItemCapacity - GetQuantity(item_id));
        }

        public bool CanApply(
            IReadOnlyList<ItemAmount> removals,
            IReadOnlyList<ItemAmount> additions)
        {
            var projected_total = Total;
            var projected_quantities = new Dictionary<DefinitionId, int>();

            foreach (var removal in removals)
            {
                var quantity = projected_quantities.TryGetValue(
                    removal.ItemId,
                    out var projected_quantity)
                    ? projected_quantity
                    : GetQuantity(removal.ItemId);

                if (quantity < removal.Amount)
                    return false;

                projected_quantities[removal.ItemId] =
                    quantity - removal.Amount;
                projected_total -= removal.Amount;
            }

            foreach (var addition in additions)
            {
                var quantity = projected_quantities.TryGetValue(
                    addition.ItemId,
                    out var projected_quantity)
                    ? projected_quantity
                    : GetQuantity(addition.ItemId);
                quantity += addition.Amount;

                if (quantity > PerItemCapacity)
                    return false;

                projected_quantities[addition.ItemId] = quantity;
                projected_total += addition.Amount;
            }

            return !HasTotalCapacity || projected_total <= Capacity;
        }
    }
}
