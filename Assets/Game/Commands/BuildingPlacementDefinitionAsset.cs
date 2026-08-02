using System;
using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
using Canel.Game.Simulation;
using UnityEngine;
using UnityEngine.Serialization;

namespace Canel.Game.Commands
{
    [CreateAssetMenu(
        fileName = "BuildingPlacement",
        menuName = "Canel/Commands/Building Placement")]
    public sealed class BuildingPlacementDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string display_name;
        [SerializeField, TextArea] string description;
        [SerializeField] BuildingCategory category;
        [SerializeField, Min(1)] int width = 1;
        [SerializeField, Min(1)] int height = 1;
        [SerializeField] SurfaceType allowed_surface = SurfaceType.Land;
        [SerializeField] Port[] ports = Array.Empty<Port>();
        [SerializeField] Cost[] construction_cost = Array.Empty<Cost>();
        [SerializeField, Min(0)] int inventory_capacity;
        [SerializeField] InventoryCapacityMode inventory_capacity_mode;
        [SerializeField] ProductionVariant[] production_variants =
            Array.Empty<ProductionVariant>();

        public BuildingPlacementDefinition ToDefinition()
        {
            var port_definitions =
                new BuildingPortDefinition[ports.Length];

            for (var index = 0; index < ports.Length; index++)
                port_definitions[index] = ports[index].ToDefinition();

            var costs = new ItemAmount[construction_cost.Length];

            for (var index = 0; index < construction_cost.Length; index++)
                costs[index] = construction_cost[index].ToDefinition();

            var production =
                new BuildingProductionVariant[production_variants.Length];

            for (var index = 0; index < production_variants.Length; index++)
                production[index] = production_variants[index].ToDefinition();

            return new BuildingPlacementDefinition(
                id,
                display_name,
                description,
                category,
                width,
                height,
                allowed_surface,
                port_definitions,
                costs,
                inventory_capacity,
                production,
                inventory_capacity_mode);
        }

        [Serializable]
        sealed class Port
        {
            [SerializeField] int cell_x;
            [SerializeField] int cell_y;
            [SerializeField] BuildingPortDirection direction;
            [SerializeField] bool use_production_recipe;
            [SerializeField] bool discard_unload_overflow;
            [FormerlySerializedAs("supports_all_items_rule")]
            [SerializeField] bool uses_all_items_default_rule;
            [SerializeField] CargoOperation all_items_default_operation =
                CargoOperation.Unload;
            [SerializeField] CargoOption[] cargo_options =
                Array.Empty<CargoOption>();

            public BuildingPortDefinition ToDefinition()
            {
                return new BuildingPortDefinition(
                    new GridPosition(cell_x, cell_y),
                    direction,
                    use_production_recipe,
                    ToCargoPolicies(),
                    discard_unload_overflow,
                    uses_all_items_default_rule,
                    all_items_default_operation);
            }

            IReadOnlyList<PortCargoPolicy> ToCargoPolicies()
            {
                var policies = new PortCargoPolicy[cargo_options.Length];

                for (var index = 0; index < policies.Length; index++)
                    policies[index] = cargo_options[index].ToDefinition();

                return policies;
            }
        }

        [Serializable]
        sealed class CargoOption
        {
            [SerializeField] ItemDefinitionAsset item;
            [SerializeField] CargoOperationAvailability available_operations =
                CargoOperationAvailability.LoadAndUnload;
            [SerializeField] CargoOperation default_operation;

            public PortCargoPolicy ToDefinition()
            {
                return new PortCargoPolicy(
                    item.Id,
                    available_operations,
                    default_operation);
            }
        }

        [Serializable]
        sealed class Cost
        {
            [SerializeField] ItemDefinitionAsset item;
            [SerializeField, Min(1)] int amount = 1;

            public ItemAmount ToDefinition()
            {
                return new ItemAmount(item.Id, amount);
            }
        }

        [Serializable]
        sealed class ProductionVariant
        {
            [SerializeField] ItemDefinitionAsset required_resource;
            [SerializeField] ProductionBuildingDefinitionAsset production;

            public BuildingProductionVariant ToDefinition()
            {
                return new BuildingProductionVariant(
                    production.ToDefinition(),
                    required_resource == null
                        ? null
                        : required_resource.Id.Value);
            }
        }
    }
}
