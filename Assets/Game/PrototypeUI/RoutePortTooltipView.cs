using System.Collections.Generic;
using Canel.Game.Logistics;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class RoutePortTooltipView : MonoBehaviour
    {
        const float RowHeight = 26f;
        const float VerticalPadding = 8f;
        const float PointerOffset = 14f;

        [SerializeField] RectTransform panel;
        [SerializeField] RectTransform rows_root;
        [SerializeField] RoutePortTooltipRowView row_prefab;
        [SerializeField] GameObject empty_label;

        readonly List<RoutePortTooltipRowView> rows = new();

        public int VisibleRowCount { get; private set; }

        public void Initialize()
        {
            Hide();
        }

        public void Show(
            RoutePortCall port_call,
            int vessel_capacity,
            Vector2 screen_position)
        {
            var row_index = 0;

            foreach (var rule in port_call.CargoRules)
            {
                if (rule.AppliesToAllItems)
                {
                    BindAllItemsRow(
                        row_index++,
                        rule,
                        vessel_capacity);
                    continue;
                }

                BindRow(
                    row_index++,
                    rule.ItemId,
                    rule,
                    vessel_capacity);
            }

            for (var index = row_index; index < rows.Count; index++)
                rows[index].gameObject.SetActive(false);

            empty_label.SetActive(row_index == 0);
            VisibleRowCount = row_index;
            panel.sizeDelta = new Vector2(
                panel.sizeDelta.x,
                Mathf.Max(RowHeight, row_index * RowHeight)
                    + VerticalPadding * 2f);
            gameObject.SetActive(true);
            PositionAt(screen_position);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        void BindRow(
            int index,
            Canel.Game.Simulation.DefinitionId item_id,
            CargoRule rule,
            int vessel_capacity)
        {
            var target = GetRow(index);
            target.Bind(
                item_id,
                rule.Operation,
                rule.MaximumTransfer,
                vessel_capacity);
        }

        void BindAllItemsRow(
            int index,
            CargoRule rule,
            int vessel_capacity)
        {
            var target = GetRow(index);
            target.BindAllItems(
                rule.Operation,
                rule.MaximumTransfer,
                vessel_capacity);
        }

        RoutePortTooltipRowView GetRow(int index)
        {
            while (rows.Count <= index)
            {
                var row = Instantiate(row_prefab, rows_root);
                row.gameObject.SetActive(true);
                PrototypeUiFont.ApplyTo(row.gameObject);
                rows.Add(row);
            }

            var target = rows[index];
            var rect = (RectTransform)target.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -index * RowHeight);
            rect.sizeDelta = new Vector2(0f, RowHeight);
            target.gameObject.SetActive(true);
            return target;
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
