using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.Production
{
    [CreateAssetMenu(fileName = "Item", menuName = "Canel/Production/Item")]
    public sealed class ItemDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string display_name;

        public DefinitionId Id => new DefinitionId(id);

        public ItemDefinition ToDefinition()
        {
            return new ItemDefinition(id, display_name);
        }
    }
}
