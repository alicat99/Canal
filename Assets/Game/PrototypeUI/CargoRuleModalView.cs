using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.Logistics;
using Canel.Game.Prototype;
using Canel.Game.Production;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class CargoRuleModalView : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text status;
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] RectTransform rules_root;
        [SerializeField] CargoRuleEditorRowView rule_row_prefab;
        [SerializeField] UiButtonView save_button;
        [SerializeField] UiButtonView cancel_button;

        readonly List<CargoRuleEditorRowView> rows = new();

        PrototypeWorld world;
        PrototypeUiState state;
        RoutePortCall port_call;

        public void Initialize(PrototypeWorld prototype_world, PrototypeUiState ui_state)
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
            title.text = $"{port_call.Port.DisplayName} / 화물 규칙";
            status.text = string.Empty;
            RebuildRows();
            transform.SetAsLastSibling();
            visibility.SetVisible(true);
        }

        void RebuildRows()
        {
            foreach (var row in rows)
                Destroy(row.gameObject);

            rows.Clear();

            for (var i = 0; i < world.Items.Count; i++)
            {
                var item = world.Items[i];
                var row = Instantiate(rule_row_prefab, rules_root);
                var rect = (RectTransform)row.transform;
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -i * 62f);
                row.gameObject.SetActive(true);
                PrototypeUiFont.ApplyTo(row.gameObject);
                row.Bind(item, FindRule(item));
                rows.Add(row);
            }
        }

        CargoRule FindRule(ItemDefinition item)
        {
            foreach (var rule in port_call.CargoRules)
            {
                if (rule.ItemId.Equals(item.Id))
                    return rule;
            }

            return null;
        }

        void Save()
        {
            var rules = new List<CargoRule>();

            foreach (var row in rows)
            {
                if (!row.TryBuildRule(out var rule, out var error))
                {
                    status.text = error;
                    return;
                }

                if (rule != null)
                    rules.Add(rule);
            }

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

        void Close()
        {
            visibility.SetVisible(false);
        }
    }
}
