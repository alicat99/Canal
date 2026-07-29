using System.Collections.Generic;
using Canel.Game.Production;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public sealed class VesselCargoIconView : MonoBehaviour
    {
        const float IconSize = 0.16f;
        const float IconSpacing = 0.18f;
        const float IconDepth = -0.05f;

        readonly List<IconEntry> entries = new();

        Inventory cargo;
        float cell_size;

        public int VisibleIconCount { get; private set; }

        public void Initialize(
            Inventory vessel_cargo,
            IReadOnlyList<ItemDefinition> items,
            float world_cell_size)
        {
            cargo = vessel_cargo;
            cell_size = world_cell_size;

            foreach (var item in items)
            {
                var icon_object = new GameObject(
                    $"Cargo {item.Id.Value}",
                    typeof(SpriteRenderer));
                icon_object.transform.SetParent(transform, false);
                icon_object.transform.localScale =
                    Vector3.one * IconSize * cell_size;
                var renderer = icon_object.GetComponent<SpriteRenderer>();
                renderer.sprite = PrototypeItemIconProvider.Get(item.Id);
                renderer.sortingOrder =
                    PrototypeWorldView.VesselFillSortingOrder;
                entries.Add(new IconEntry(item, renderer));
            }

            Refresh();
        }

        public void Refresh()
        {
            VisibleIconCount = 0;

            foreach (var entry in entries)
            {
                var visible = cargo.GetQuantity(entry.Item.Id) > 0;
                entry.Renderer.gameObject.SetActive(visible);

                if (visible)
                    VisibleIconCount++;
            }

            var visible_index = 0;

            foreach (var entry in entries)
            {
                if (!entry.Renderer.gameObject.activeSelf)
                    continue;

                var x =
                    (visible_index - (VisibleIconCount - 1) * 0.5f)
                    * IconSpacing
                    * cell_size;
                entry.Renderer.transform.localPosition =
                    new Vector3(x, 0f, IconDepth);
                visible_index++;
            }
        }

        public void FaceCamera()
        {
            transform.rotation = Quaternion.identity;
        }

        public void SetAlpha(float alpha)
        {
            foreach (var entry in entries)
            {
                var color = entry.Renderer.color;
                color.a = alpha;
                entry.Renderer.color = color;
            }
        }

        sealed class IconEntry
        {
            public IconEntry(
                ItemDefinition item,
                SpriteRenderer renderer)
            {
                Item = item;
                Renderer = renderer;
            }

            public ItemDefinition Item { get; }
            public SpriteRenderer Renderer { get; }
        }
    }
}
