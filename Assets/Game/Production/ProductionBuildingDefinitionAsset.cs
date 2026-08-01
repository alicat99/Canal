using UnityEngine;

namespace Canel.Game.Production
{
    [CreateAssetMenu(
        fileName = "ProductionBuilding",
        menuName = "Canel/Production/Building")]
    public sealed class ProductionBuildingDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] RecipeDefinitionAsset recipe;

        public ProductionBuildingDefinition ToDefinition()
        {
            return new ProductionBuildingDefinition(
                id,
                recipe.ToDefinition());
        }
    }
}
