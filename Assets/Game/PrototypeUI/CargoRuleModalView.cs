using System;
using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.Logistics;
using Canel.Game.Prototype;
using Canel.Game.Production;
using Canel.Game.Simulation;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class CargoRuleModalView : MonoBehaviour
    {
        const float RowHeight = 62f;
        const float ChoiceSize = 48f;
        const float ChoiceGap = 8f;
        const float ChoicePadding = 8f;
        const int MaximumChoiceColumns = 5;
        const float MinimumPanelWidth = 548f;
        const float ChoicePanelTop = 390f;
        const string AllItemsConflictMessage =
            "'모든 아이템' 조건과 개별 아이템 조건은 함께 사용할 수 없습니다.";

        [SerializeField] RectTransform modal_panel;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text status;
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] RectTransform rules_viewport;
        [SerializeField] RectTransform rules_root;
        [SerializeField] CargoRuleEditorRowView rule_row_prefab;
        [SerializeField] RectTransform choices_panel;
        [SerializeField] RectTransform choices_root;
        [SerializeField] CargoRuleChoiceView choice_prefab;
        [SerializeField] UiButtonView save_button;
        [SerializeField] UiButtonView cancel_button;

        readonly List<CargoRuleEditorRowView> rows = new();
        readonly List<CargoRuleChoiceView> choice_buttons = new();

        PrototypeWorld world;
        PrototypeUiState state;
        RoutePortCall port_call;
        int maximum_capacity;

        public int VisibleRuleCount => rows.Count;
        public int VisibleChoiceCount => choice_buttons.Count;
        public bool IsVisible => visibility.IsVisible;

        public event Action<RoutePortCall> Opened;

        public void Initialize(
            PrototypeWorld prototype_world,
            PrototypeUiState ui_state)
        {
            world = prototype_world;
            state = ui_state;
            save_button.Button.onClick.AddListener(Save);
            cancel_button.Button.onClick.AddListener(Close);
            visibility.SetVisible(false, true);
        }

        public void Open(RoutePortCall selected_port_call)
        {
            port_call = selected_port_call;
            maximum_capacity = world.GameState.GetMaximumCargoCapacity(
                port_call.Route.Id);
            title.text = $"{port_call.Port.DisplayName} / 선하적 조건";
            status.text = string.Empty;
            RebuildRows();
            transform.SetAsLastSibling();
            visibility.SetVisible(true);
            Opened?.Invoke(port_call);
        }

        void RebuildRows()
        {
            foreach (var row in rows)
                DestroyObject(row.gameObject);

            rows.Clear();

            foreach (var rule in port_call.CargoRules)
                AddRow(rule);

            PositionRows();
            RebuildChoices();
        }

        void AddRow(CargoRule rule)
        {
            var row = Instantiate(rule_row_prefab, rules_root);
            row.gameObject.SetActive(true);
            PrototypeUiFont.ApplyTo(row.gameObject);

            if (rule.AppliesToAllItems)
            {
                row.BindAllItems(
                    rule,
                    maximum_capacity,
                    CanChangeAllItemsOperation());
            }
            else
            {
                row.BindItem(
                    FindItem(rule.ItemId),
                    FindPolicy(rule.ItemId),
                    rule,
                    maximum_capacity);
            }

            row.RemoveRequested += RemoveRow;
            rows.Add(row);
        }

        void RemoveRow(CargoRuleEditorRowView row)
        {
            row.RemoveRequested -= RemoveRow;
            rows.Remove(row);
            DestroyObject(row.gameObject);
            status.text = string.Empty;
            PositionRows();
            RebuildChoices();
        }

        void PositionRows()
        {
            for (var index = 0; index < rows.Count; index++)
            {
                var rect = (RectTransform)rows[index].transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -index * RowHeight);
                rect.sizeDelta = new Vector2(0f, 54f);
            }

            rules_root.sizeDelta = new Vector2(
                rules_root.sizeDelta.x,
                rows.Count * RowHeight);
        }

        void RebuildChoices()
        {
            foreach (var button in choice_buttons)
                DestroyObject(button.gameObject);

            choice_buttons.Clear();
            AddAllItemsChoice();

            foreach (var policy in port_call.Port.CargoPolicies)
            {
                var selected_policy = policy;
                AddItemChoice(
                    selected_policy,
                    () => AddItemRule(selected_policy));
            }

            PositionChoices();
        }

        void AddAllItemsChoice()
        {
            var choice = Instantiate(choice_prefab, choices_root);
            choice.gameObject.SetActive(true);
            choice.BindAll(!HasAllItemsRule(), AddAllItemsRule);
            PrototypeUiFont.ApplyTo(choice.gameObject);
            choice_buttons.Add(choice);
        }

        void AddItemChoice(
            PortCargoPolicy policy,
            UnityEngine.Events.UnityAction action)
        {
            var choice = Instantiate(choice_prefab, choices_root);
            choice.gameObject.SetActive(true);
            choice.BindItem(
                policy.ItemId,
                !HasItemRule(policy.ItemId),
                action);
            PrototypeUiFont.ApplyTo(choice.gameObject);
            choice_buttons.Add(choice);
        }

        void PositionChoices()
        {
            var count = choice_buttons.Count;
            var columns = Mathf.Min(MaximumChoiceColumns, Mathf.Max(1, count));
            var row_count = Mathf.CeilToInt(count / (float)columns);
            var grid_width = columns * ChoiceSize
                + Mathf.Max(0, columns - 1) * ChoiceGap;
            var grid_height = row_count * ChoiceSize
                + Mathf.Max(0, row_count - 1) * ChoiceGap;

            for (var index = 0; index < count; index++)
            {
                var rect = (RectTransform)choice_buttons[index].transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(
                    ChoiceSize * 0.5f
                        + index % columns * (ChoiceSize + ChoiceGap),
                    -ChoiceSize * 0.5f
                        - index / columns * (ChoiceSize + ChoiceGap));
                rect.sizeDelta = Vector2.one * ChoiceSize;
            }

            choices_root.sizeDelta = new Vector2(grid_width, grid_height);
            choices_panel.sizeDelta = new Vector2(
                grid_width + ChoicePadding * 2f,
                grid_height + ChoicePadding * 2f);
            ResizeModal(choices_panel.sizeDelta);
        }

        void ResizeModal(Vector2 choice_panel_size)
        {
            var panel_width = Mathf.Max(
                MinimumPanelWidth,
                choice_panel_size.x + 68f);
            var button_y =
                -ChoicePanelTop - choice_panel_size.y - 16f;
            modal_panel.sizeDelta = new Vector2(
                panel_width,
                -button_y + 56f);
            rules_viewport.sizeDelta = new Vector2(
                panel_width - 68f,
                rules_viewport.sizeDelta.y);
            status.rectTransform.sizeDelta = new Vector2(
                panel_width - 172f,
                status.rectTransform.sizeDelta.y);
            ((RectTransform)save_button.transform).anchoredPosition =
                new Vector2(panel_width - 244f, button_y);
            ((RectTransform)cancel_button.transform).anchoredPosition =
                new Vector2(panel_width - 134f, button_y);
        }

        void AddAllItemsRule()
        {
            if (rows.Count > 0)
            {
                status.text = AllItemsConflictMessage;
                return;
            }

            AddRow(CargoRule.AllItems(
                GetAllItemsDefaultOperation(),
                maximum_capacity));
            PositionRows();
            RebuildChoices();
            status.text = string.Empty;
        }

        void AddItemRule(PortCargoPolicy policy)
        {
            if (HasAllItemsRule())
            {
                status.text = AllItemsConflictMessage;
                return;
            }

            AddRow(policy.CreateDefaultRule(maximum_capacity));
            PositionRows();
            RebuildChoices();
            status.text = string.Empty;
        }

        bool HasAllItemsRule()
        {
            foreach (var row in rows)
            {
                if (row.AppliesToAllItems)
                    return true;
            }

            return false;
        }

        bool HasItemRule(DefinitionId item_id)
        {
            foreach (var row in rows)
            {
                if (!row.AppliesToAllItems
                    && row.ItemId.Equals(item_id))
                {
                    return true;
                }
            }

            return false;
        }

        bool CanChangeAllItemsOperation()
        {
            var allows_load = false;
            var allows_unload = false;

            foreach (var policy in port_call.Port.CargoPolicies)
            {
                allows_load |= policy.Allows(CargoOperation.Load);
                allows_unload |= policy.Allows(CargoOperation.Unload);
            }

            return allows_load && allows_unload;
        }

        CargoOperation GetAllItemsDefaultOperation()
        {
            if (port_call.Port.UsesAllItemsDefaultRule)
                return port_call.Port.AllItemsDefaultOperation;

            return port_call.Port.CargoPolicies.Count == 0
                ? CargoOperation.Unload
                : port_call.Port.CargoPolicies[0].DefaultOperation;
        }

        ItemDefinition FindItem(DefinitionId item_id)
        {
            foreach (var item in world.Items)
            {
                if (item.Id.Equals(item_id))
                    return item;
            }

            throw new InvalidOperationException(
                $"항구 화물 아이템 '{item_id}' 정의를 찾을 수 없습니다.");
        }

        PortCargoPolicy FindPolicy(DefinitionId item_id)
        {
            port_call.Port.TryGetCargoPolicy(item_id, out var policy);
            return policy;
        }

        void Save()
        {
            var rules = new List<CargoRule>();

            foreach (var row in rows)
                rules.Add(row.BuildRule());

            var result = world.Application.Execute(
                new SetCargoRulesCommand(
                    port_call.Route.Id,
                    port_call.Port.InstanceId,
                    rules));

            if (!result.Succeeded)
            {
                status.text = result.Message;
                return;
            }

            state.NotifyCargoRulesChanged();
            Close();
        }

        public void Close()
        {
            visibility.SetVisible(false);
        }

        static void DestroyObject(GameObject target)
        {
            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }
}
