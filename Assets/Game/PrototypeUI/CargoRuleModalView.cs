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
        const string AllItemsConflictMessage =
            "'모든 아이템' 조건과 개별 아이템 조건은 함께 사용할 수 없습니다.";

        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text status;
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] RectTransform rules_root;
        [SerializeField] CargoRuleEditorRowView rule_row_prefab;
        [SerializeField] UiButtonView add_button;
        [SerializeField] GameObject choices_panel;
        [SerializeField] RectTransform choices_root;
        [SerializeField] UiButtonView choice_button_prefab;
        [SerializeField] UiButtonView save_button;
        [SerializeField] UiButtonView cancel_button;

        readonly List<CargoRuleEditorRowView> rows = new();
        readonly List<UiButtonView> choice_buttons = new();

        PrototypeWorld world;
        PrototypeUiState state;
        RoutePortCall port_call;
        int maximum_capacity;

        public int VisibleRuleCount => rows.Count;

        public void Initialize(
            PrototypeWorld prototype_world,
            PrototypeUiState ui_state)
        {
            world = prototype_world;
            state = ui_state;
            add_button.Button.onClick.AddListener(ToggleChoices);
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
            choices_panel.SetActive(false);
            RebuildRows();
            transform.SetAsLastSibling();
            visibility.SetVisible(true);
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

        void ToggleChoices()
        {
            choices_panel.SetActive(!choices_panel.activeSelf);

            if (choices_panel.activeSelf)
                RebuildChoices();
        }

        void RebuildChoices()
        {
            foreach (var button in choice_buttons)
                DestroyObject(button.gameObject);

            choice_buttons.Clear();
            var index = 0;

            if (port_call.Port.SupportsAllItemsRule)
            {
                AddChoice(
                    "모든 아이템",
                    index++,
                    AddAllItemsRule);
            }

            foreach (var policy in port_call.Port.CargoPolicies)
            {
                if (HasItemRule(policy.ItemId))
                    continue;

                var selected_policy = policy;
                AddChoice(
                    FindItem(policy.ItemId).DisplayName,
                    index++,
                    () => AddItemRule(selected_policy));
            }

            choices_root.sizeDelta = new Vector2(
                choices_root.sizeDelta.x,
                Mathf.CeilToInt(index / 2f) * 38f);
        }

        void AddChoice(
            string label,
            int index,
            UnityEngine.Events.UnityAction action)
        {
            var button = Instantiate(choice_button_prefab, choices_root);
            button.gameObject.SetActive(true);
            button.SetLabel(label);
            button.Button.onClick.RemoveAllListeners();
            button.Button.onClick.AddListener(action);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(
                index % 2 * 204f,
                -index / 2 * 38f);
            rect.sizeDelta = new Vector2(194f, 32f);
            PrototypeUiFont.ApplyTo(button.gameObject);
            choice_buttons.Add(button);
        }

        void AddAllItemsRule()
        {
            if (rows.Count > 0)
            {
                status.text = AllItemsConflictMessage;
                return;
            }

            AddRow(CargoRule.AllItems(
                CargoOperation.Unload,
                maximum_capacity));
            PositionRows();
            choices_panel.SetActive(false);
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
            foreach (var policy in port_call.Port.CargoPolicies)
            {
                if (!policy.CanChangeOperation)
                    return false;
            }

            return port_call.Port.CargoPolicies.Count > 0;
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
            choices_panel.SetActive(false);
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
