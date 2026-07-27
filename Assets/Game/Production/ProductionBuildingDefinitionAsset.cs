using UnityEngine;

namespace Canel.Game.Production
{
    [CreateAssetMenu(
        fileName = "ProductionBuilding",
        menuName = "Canel/Production/Building")]
    public sealed class ProductionBuildingDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField, Min(1)] int inventory_capacity = 100;
        [SerializeField] RecipeDefinitionAsset recipe;

        public ProductionBuildingDefinition ToDefinition()
        {
            return new ProductionBuildingDefinition(
                id,
                inventory_capacity,
                recipe.ToDefinition());
        }
    }
}
