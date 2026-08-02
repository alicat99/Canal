using System;
using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class BuildingPortDefinition
    {
        public BuildingPortDefinition(
            GridPosition cell_offset,
            BuildingPortDirection direction)
            : this(
                cell_offset,
                direction,
                false,
                Array.Empty<PortCargoPolicy>())
        {
        }

        public BuildingPortDefinition(
            GridPosition cell_offset,
            BuildingPortDirection direction,
            bool use_production_recipe,
            IReadOnlyList<PortCargoPolicy> cargo_policies,
            bool discard_unload_overflow = false,
            bool uses_all_items_default_rule = false,
            CargoOperation all_items_default_operation =
                CargoOperation.Unload)
        {
            CellOffset = cell_offset;
            Direction = direction;
            UseProductionRecipe = use_production_recipe;
            CargoPolicies = cargo_policies;
            DiscardUnloadOverflow = discard_unload_overflow;
            UsesAllItemsDefaultRule = uses_all_items_default_rule;
            AllItemsDefaultOperation = all_items_default_operation;

            if (UseProductionRecipe && CargoPolicies.Count > 0)
            {
                throw new ArgumentException(
                    "조합법 화물 정책과 명시적 화물 정책을 함께 지정할 수 없습니다.",
                    nameof(cargo_policies));
            }

            var item_ids = new HashSet<DefinitionId>();

            foreach (var policy in CargoPolicies)
            {
                if (!item_ids.Add(policy.ItemId))
                {
                    throw new ArgumentException(
                        "항구에 같은 화물 아이템을 중복 지정할 수 없습니다.",
                        nameof(cargo_policies));
                }
            }
        }

        public GridPosition CellOffset { get; }
        public BuildingPortDirection Direction { get; }
        public bool UseProductionRecipe { get; }
        public IReadOnlyList<PortCargoPolicy> CargoPolicies { get; }
        public bool DiscardUnloadOverflow { get; }
        public bool UsesAllItemsDefaultRule { get; }
        public CargoOperation AllItemsDefaultOperation { get; }

        public IReadOnlyList<PortCargoPolicy> ResolveCargoPolicies(
            ProductionBuildingDefinition production)
        {
            if (!UseProductionRecipe)
                return CargoPolicies;

            if (production == null)
            {
                throw new InvalidOperationException(
                    "조합법 화물 정책을 사용하는 항구에는 생산 정의가 필요합니다.");
            }

            var item_order = new List<DefinitionId>();
            var availability =
                new Dictionary<DefinitionId, CargoOperationAvailability>();
            var defaults = new Dictionary<DefinitionId, CargoOperation>();

            AddRecipeItems(
                production.Recipe.Inputs,
                CargoOperation.Unload,
                item_order,
                availability,
                defaults);
            AddRecipeItems(
                production.Recipe.Outputs,
                CargoOperation.Load,
                item_order,
                availability,
                defaults);

            var policies = new PortCargoPolicy[item_order.Count];

            for (var index = 0; index < policies.Length; index++)
            {
                var item_id = item_order[index];
                policies[index] = new PortCargoPolicy(
                    item_id,
                    availability[item_id],
                    defaults[item_id]);
            }

            return policies;
        }

        static void AddRecipeItems(
            IReadOnlyList<ItemAmount> items,
            CargoOperation operation,
            ICollection<DefinitionId> item_order,
            IDictionary<DefinitionId, CargoOperationAvailability> availability,
            IDictionary<DefinitionId, CargoOperation> defaults)
        {
            var operation_availability = operation == CargoOperation.Load
                ? CargoOperationAvailability.Load
                : CargoOperationAvailability.Unload;

            foreach (var item in items)
            {
                if (!availability.ContainsKey(item.ItemId))
                {
                    item_order.Add(item.ItemId);
                    availability.Add(item.ItemId, operation_availability);
                    defaults.Add(item.ItemId, operation);
                    continue;
                }

                availability[item.ItemId] |= operation_availability;
            }
        }
    }
}
