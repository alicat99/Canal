using System.Collections.Generic;
using Canel.Game.Production;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class WorldInventoryTooltipView : MonoBehaviour
    {
        const int ColumnCount = 3;
        const float CellWidth = 58f;
        const float CellHeight = 24f;
        const float CellGap = 4f;
        const float HorizontalPadding = 8f;
        const float VerticalPadding = 8f;
        const float PointerOffset = 14f;

        [SerializeField] RectTransform panel;
        [SerializeField] RectTransform items_root;
        [SerializeField] InventoryTooltipItemView item_prefab;
        [SerializeField] GameObject empty_label;

        readonly List<InventoryTooltipItemView> items = new();

        public int VisibleItemCount { get; private set; }

        public void Initialize()
        {
            Hide();
        }

        public void Show(
            Inventory inventory,
            IReadOnlyList<ItemDefinition> definitions,
            Vector2 screen_position)
        {
            var item_index = 0;

            foreach (var definition in definitions)
            {
                var amount = inventory.GetQuantity(definition.Id);

                if (amount <= 0)
                    continue;

                BindItem(item_index++, definition, amount);
            }

            for (var index = item_index; index < items.Count; index++)
                items[index].gameObject.SetActive(false);

            VisibleItemCount = item_index;
            empty_label.SetActive(item_index == 0);
            var row_count = Mathf.Max(
                1,
                Mathf.CeilToInt(item_index / (float)ColumnCount));
            panel.sizeDelta = new Vector2(
                HorizontalPadding * 2f
                    + ColumnCount * CellWidth
                    + (ColumnCount - 1) * CellGap,
                VerticalPadding * 2f
                    + row_count * CellHeight
                    + (row_count - 1) * CellGap);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            PositionAt(screen_position);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        void BindItem(
            int index,
            ItemDefinition definition,
            int amount)
        {
            while (items.Count <= index)
            {
                var item = Instantiate(item_prefab, items_root);
                item.gameObject.SetActive(true);
                PrototypeUiFont.ApplyTo(item.gameObject);
                items.Add(item);
            }

            var target = items[index];
            var rect = (RectTransform)target.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(
                index % ColumnCount * (CellWidth + CellGap),
                -index / ColumnCount * (CellHeight + CellGap));
            rect.sizeDelta = new Vector2(CellWidth, CellHeight);
            target.gameObject.SetActive(true);
            target.Bind(definition, amount);
        }

        void PositionAt(Vector2 screen_position)
        {
            var parent = (RectTransform)panel.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parent,
                screen_position,
                null,
                out var local_position);
            var parent_rect = parent.rect;
            var size = panel.rect.size;
            var x = Mathf.Clamp(
                local_position.x - parent_rect.xMin + PointerOffset,
                0f,
                parent_rect.width - size.x);
            var y = Mathf.Clamp(
                local_position.y - parent_rect.yMin - PointerOffset,
                size.y,
                parent_rect.height);
            panel.anchoredPosition = new Vector2(x, y);
        }
    }
}
