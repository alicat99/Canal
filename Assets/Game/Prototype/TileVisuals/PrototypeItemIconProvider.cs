using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public static class PrototypeItemIconProvider
    {
        static PrototypeTileVisualCatalog catalog;

        public static Sprite Get(DefinitionId item_id)
        {
            return Get(item_id.Value);
        }

        public static Sprite Get(string item_id)
        {
            catalog ??= Resources.Load<PrototypeTileVisualCatalog>(
                PrototypeTileVisualCatalog.ResourcePath);
            return catalog.GetItem(item_id);
        }
    }
}
