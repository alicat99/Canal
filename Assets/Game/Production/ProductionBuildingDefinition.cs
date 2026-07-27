using Canel.Game.Simulation;

namespace Canel.Game.Production
{
    public sealed class ProductionBuildingDefinition : IDefinition
    {
        public ProductionBuildingDefinition(
            string id,
            int inventory_capacity,
            RecipeDefinition recipe)
        {
            Id = new DefinitionId(id);
            InventoryCapacity = inventory_capacity;
            Recipe = recipe;
        }

        public DefinitionId Id { get; }
        public int InventoryCapacity { get; }
        public RecipeDefinition Recipe { get; }
    }
}
