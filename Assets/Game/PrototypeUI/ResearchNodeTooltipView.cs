using System.Collections.Generic;
using Canel.Game.Research;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class ResearchNodeTooltipView : MonoBehaviour
    {
        const float PointerOffset = 18f;

        [SerializeField] RectTransform panel;
        [SerializeField] TMP_Text research_name;
        [SerializeField] Image state_background;
        [SerializeField] TMP_Text state_label;
        [SerializeField] TMP_Text description;
        [SerializeField] RectTransform costs_root;
        [SerializeField] ResearchCostView cost_prefab;

        readonly List<ResearchCostView> cost_views = new();

        ResearchDefinition definition;
        ResearchApplication application;

        public bool IsVisible => gameObject.activeSelf;
        public ResearchDefinition Definition => definition;

        public void Initialize()
        {
            Hide();
        }

        public void Show(
            ResearchDefinition value,
            ResearchApplication source,
            Vector2 screen_position,
            Camera event_camera)
        {
            var definition_changed = definition != value;
            definition = value;
            application = source;

            if (definition_changed)
                BuildCosts();

            research_name.text = definition.DisplayName;
            description.text = definition.Description;
            gameObject.SetActive(true);
            Refresh();
            transform.SetAsLastSibling();
            PositionAt(screen_position, event_camera);
        }

        public void Refresh()
        {
            if (!IsVisible)
                return;

            ApplyState();

            foreach (var cost_view in cost_views)
                cost_view.Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        void BuildCosts()
        {
            foreach (var cost_view in cost_views)
                Destroy(cost_view.gameObject);

            cost_views.Clear();
            var cost_count = Mathf.Max(1, definition.Costs.Count);
            costs_root.sizeDelta = new Vector2(
                costs_root.sizeDelta.x,
                cost_count * 24f);
            panel.sizeDelta = new Vector2(
                panel.sizeDelta.x,
                168f + cost_count * 24f);

            for (var index = 0; index < definition.Costs.Count; index++)
            {
                var cost_view = Instantiate(cost_prefab, costs_root);
                cost_view.gameObject.SetActive(true);
                cost_view.Bind(definition.Costs[index], application.Inventory);
                PrototypeUiFont.ApplyTo(cost_view.gameObject);
                cost_views.Add(cost_view);
            }
        }

        void ApplyState()
        {
            switch (application.GetNodeState(definition.Id))
            {
                case ResearchNodeState.Completed:
                    state_label.text = "완료";
                    state_background.color = PrototypeUiPalette.Teal;
                    state_label.color = Color.white;
                    break;
                case ResearchNodeState.Locked:
                    state_label.text = "선행 필요";
                    state_background.color = new Color(0.2f, 0.24f, 0.23f);
                    state_label.color = new Color(1f, 1f, 1f, 0.72f);
                    break;
                default:
                    var affordable = application.CanAfford(definition.Id);
                    state_label.text = affordable ? "연구 가능" : "자원 부족";
                    state_background.color = affordable
                        ? PrototypeUiPalette.Gold
                        : PrototypeUiPalette.Coral;
                    state_label.color = affordable
                        ? PrototypeUiPalette.Ink
                        : Color.white;
                    break;
            }
        }

        void PositionAt(Vector2 screen_position, Camera event_camera)
        {
            var parent = (RectTransform)panel.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parent,
                screen_position,
                event_camera,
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
