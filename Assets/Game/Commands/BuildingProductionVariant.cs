using System;
using Canel.Game.Production;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class BuildingProductionVariant
    {
        public BuildingProductionVariant(
            ProductionBuildingDefinition production,
            string required_resource_id = null)
        {
            Production = production;
            RequiredResourceId = string.IsNullOrEmpty(required_resource_id)
                ? null
                : new DefinitionId(required_resource_id);
        }

        public ProductionBuildingDefinition Production { get; }
        public DefinitionId? RequiredResourceId { get; }

        public bool Matches(DefinitionId? resource_id)
        {
            return !RequiredResourceId.HasValue
                || resource_id.HasValue
                && RequiredResourceId.Value.Equals(resource_id.Value);
        }
    }
}
