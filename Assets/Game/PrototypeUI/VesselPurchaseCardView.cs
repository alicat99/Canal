using System;
using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.Production;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class VesselPurchaseCardView : MonoBehaviour
    {
        [SerializeField] UiButtonView button;
        [SerializeField] Image category_color;
        [SerializeField] VesselVisualPreviewView vessel_preview;
        [SerializeField] TMP_Text vessel_name;
        [SerializeField] TMP_Text specifications;
        [SerializeField] RectTransform costs_root;
        [SerializeField] BuildingCostView cost_prefab;

        readonly List<BuildingCostView> cost_views = new();

        public VesselPurchaseDefinition Definition { get; private set; }

        public void Bind(
            VesselPurchaseDefinition definition,
            IReadOnlyList<ItemAmount> costs,
            bool selected,
            Action<VesselPurchaseDefinition> select)
        {
            Definition = definition;
            category_color.color = PrototypeUiPalette.Teal;
            vessel_preview.Bind();
            vessel_name.text = definition.DisplayName;
            specifications.text =
                $"화물 {definition.Vessel.CargoCapacity}"
                + $" · 속력 {definition.Vessel.TilesPerTick:0.##}";
            RefreshCosts(costs);
            button.SetSelected(selected);
            button.Button.onClick.RemoveAllListeners();
            button.Button.onClick.AddListener(() => select(definition));
        }

        void RefreshCosts(IReadOnlyList<ItemAmount> costs)
        {
            foreach (var cost_view in cost_views)
            {
                if (Application.isPlaying)
                    Destroy(cost_view.gameObject);
                else
                    DestroyImmediate(cost_view.gameObject);
            }

            cost_views.Clear();

            foreach (var cost in costs)
            {
                var cost_view = Instantiate(cost_prefab, costs_root);
                cost_view.gameObject.SetActive(true);
                cost_view.Bind(cost);
                cost_views.Add(cost_view);
            }
        }
    }
}
