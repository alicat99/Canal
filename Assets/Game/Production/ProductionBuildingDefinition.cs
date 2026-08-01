using Canel.Game.Simulation;

namespace Canel.Game.Production
{
    public sealed class ProductionBuildingDefinition : IDefinition
    {
        public ProductionBuildingDefinition(
            string id,
            RecipeDefinition recipe)
        {
            Id = new DefinitionId(id);
            Recipe = recipe;
        }

        public DefinitionId Id { get; }
        public RecipeDefinition Recipe { get; }
    }
}
