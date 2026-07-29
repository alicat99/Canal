using System;
using UnityEngine;

namespace Canel.Game.Prototype
{
    [CreateAssetMenu(
        fileName = "PrototypeTileVisualCatalog",
        menuName = "Canel/Prototype/Tile Visual Catalog")]
    public sealed class PrototypeTileVisualCatalog : ScriptableObject
    {
        public const string ResourcePath = "PrototypeTileVisualCatalog";

        [Serializable]
        sealed class Entry
        {
            [SerializeField] string id;
            [SerializeField] Sprite sprite;

            public string Id => id;
            public Sprite Sprite => sprite;
        }

        [SerializeField] Entry[] resources = Array.Empty<Entry>();
        [SerializeField] Entry[] buildings = Array.Empty<Entry>();
        [SerializeField] Entry[] items = Array.Empty<Entry>();

        public Sprite GetResource(string id)
        {
            return Find(resources, id);
        }

        public Sprite GetBuilding(string id)
        {
            return Find(buildings, id);
        }

        public Sprite GetItem(string id)
        {
            return Find(items, id);
        }

        static Sprite Find(Entry[] entries, string id)
        {
            foreach (var entry in entries)
            {
                if (entry.Id == id)
                    return entry.Sprite;
            }

            return null;
        }
    }
}
