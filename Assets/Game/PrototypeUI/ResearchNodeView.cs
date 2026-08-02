using System;
using System.Collections;
using System.Collections.Generic;
using Canel.Game.Research;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class ResearchNodeView : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler
    {
        [SerializeField] Button button;
        [SerializeField] Image background;
        [SerializeField] Outline outline;
        [SerializeField] Image icon;
        [SerializeField] TMP_Text research_name;
        [SerializeField] TMP_Text state_label;
        [SerializeField] RectTransform costs_root;
        [SerializeField] ResearchCostView cost_prefab;
        [SerializeField] CanvasGroup canvas_group;

        readonly List<ResearchCostView> cost_views = new();

        ResearchDefinition definition;
        ResearchApplication application;
        Action<ResearchDefinition> clicked;
        Coroutine reveal;
        bool revealed;

        public ResearchDefinition Definition => definition;
        public Button Button => button;

        public event Action<ResearchDefinition, Vector2, Camera> HoverEntered;
        public event Action HoverExited;

        public void Bind(
            ResearchDefinition value,
            Sprite sprite,
            ResearchApplication source,
            Action<ResearchDefinition> on_clicked)
        {
            definition = value;
            application = source;
            clicked = on_clicked;
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            research_name.text = definition.DisplayName;
            button.onClick.RemoveListener(OnClicked);
            button.onClick.AddListener(OnClicked);
            BuildCosts();
            Refresh(false);
        }

        public void Refresh(bool animate_reveal)
        {
            var node_state = application.GetNodeState(definition.Id);
            var visible = node_state != ResearchNodeState.Hidden;

            if (!visible)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            ApplyState(node_state);

            foreach (var cost_view in cost_views)
                cost_view.Refresh();

            if (!revealed && animate_reveal)
            {
                if (reveal != null)
                    StopCoroutine(reveal);

                reveal = StartCoroutine(Reveal());
            }
            else
            {
                canvas_group.alpha = 1f;
                transform.localScale = Vector3.one;
            }

            revealed = true;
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
            var root_rect = (RectTransform)transform;
            root_rect.sizeDelta = new Vector2(
                root_rect.sizeDelta.x,
                102f + cost_count * 24f);

            for (var index = 0; index < definition.Costs.Count; index++)
            {
                var cost_view = Instantiate(cost_prefab, costs_root);
                var rect = (RectTransform)cost_view.transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = rect.anchorMin;
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(6f, -index * 24f);
                cost_view.gameObject.SetActive(true);
                cost_view.Bind(definition.Costs[index], application.Inventory);
                cost_views.Add(cost_view);
            }
        }

        void ApplyState(ResearchNodeState node_state)
        {
            costs_root.gameObject.SetActive(
                node_state != ResearchNodeState.Completed);

            switch (node_state)
            {
                case ResearchNodeState.Completed:
                    background.color = PrototypeUiPalette.Teal;
                    outline.effectColor = PrototypeUiPalette.TealLight;
                    research_name.color = Color.white;
                    state_label.text = "완료";
                    state_label.color = Color.white;
                    button.interactable = false;
                    break;
                case ResearchNodeState.Locked:
                    background.color = new Color(0.16f, 0.2f, 0.19f, 0.94f);
                    outline.effectColor = new Color(1f, 1f, 1f, 0.18f);
                    research_name.color = new Color(1f, 1f, 1f, 0.55f);
                    state_label.text = "선행 필요";
                    state_label.color = new Color(1f, 1f, 1f, 0.46f);
                    button.interactable = false;
                    break;
                default:
                    background.color = PrototypeUiPalette.Surface;
                    outline.effectColor = application.CanAfford(definition.Id)
                        ? PrototypeUiPalette.Gold
                        : PrototypeUiPalette.Coral;
                    research_name.color = PrototypeUiPalette.Ink;
                    state_label.text = application.CanAfford(definition.Id)
                        ? "연구 가능"
                        : "자원 부족";
                    state_label.color = application.CanAfford(definition.Id)
                        ? PrototypeUiPalette.TealInk
                        : PrototypeUiPalette.Coral;
                    button.interactable = true;
                    break;
            }
        }

        IEnumerator Reveal()
        {
            var elapsed = 0f;
            const float duration = 0.24f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = Mathf.Clamp01(elapsed / duration);
                var eased = 1f - Mathf.Pow(1f - progress, 3f);
                canvas_group.alpha = eased;
                transform.localScale = Vector3.one * Mathf.Lerp(0.72f, 1f, eased);
                yield return null;
            }

            canvas_group.alpha = 1f;
            transform.localScale = Vector3.one;
            reveal = null;
        }

        void OnClicked()
        {
            clicked?.Invoke(definition);
        }

        public void OnPointerEnter(PointerEventData event_data)
        {
            HoverEntered?.Invoke(
                definition,
                event_data.position,
                event_data.enterEventCamera);
        }

        public void OnPointerExit(PointerEventData event_data)
        {
            HoverExited?.Invoke();
        }
    }
}
