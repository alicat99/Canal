using System;
using System.Collections.Generic;
using Canel.Game.Production;
using Canel.Game.Simulation;

namespace Canel.Game.PrototypeUI
{
    public static class ExportRequirementOrdering
    {
        public static List<ItemAmount> ByCompletion(
            IReadOnlyList<ItemAmount> requirements,
            Func<DefinitionId, int> get_quantity)
        {
            var ordered = new List<ItemAmount>(requirements);
            ordered.Sort((left, right) =>
            {
                var left_ratio =
                    get_quantity(left.ItemId) / (float)left.Amount;
                var right_ratio =
                    get_quantity(right.ItemId) / (float)right.Amount;
                var ratio_order = left_ratio.CompareTo(right_ratio);

                return ratio_order != 0
                    ? ratio_order
                    : string.CompareOrdinal(
                        left.ItemId.Value,
                        right.ItemId.Value);
            });
            return ordered;
        }
    }
}
