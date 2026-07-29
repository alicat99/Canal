using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.Production;
using Canel.Game.Prototype;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class VesselDetailPanelView : MonoBehaviour
    {
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] VesselVisualPreviewView vessel_preview;
        [SerializeField] TMP_Text vessel_name;
        [SerializeField] TMP_Text description;
        [SerializeField] TMP_Text specifications;
        [SerializeField] RectTransform costs_root;
        [SerializeField] BuildingDetailCostView cost_prefab;

        readonly List<BuildingDetailCostView> cost_views = new();

        PrototypeWorld world;
        VesselPurchaseDefinition definition;
        IReadOnlyList<ItemAmount> costs;

        public bool IsVisible => visibility.IsVisible;

        public void Initialize(PrototypeWorld prototype_world)
        {
            world = prototype_world;
            visibility.SetVisible(false, true);
        }

        public void Show(VesselPurchaseDefinition selected_definition)
        {
            definition = selected_definition;
            vessel_preview.Bind();
            vessel_name.text = definition.DisplayName;
            description.text = definition.Description;
            specifications.text =
                $"화물칸 {definition.Vessel.CargoCapacity}"
                + $" · 속력 {definition.Vessel.TilesPerTick:0.##}칸/tick";
            RefreshCosts();
            visibility.SetVisible(true);
        }

        public void Hide(bool instant = false)
        {
            definition = null;
            costs = null;
            visibility.SetVisible(false, instant);
        }

        public void Refresh()
        {
            if (definition == null)
                return;

            var current_costs = definition.GetCost(
                world.GameState.PurchasedVesselCount);

            if (!SameCosts(costs, current_costs))
                RefreshCosts();
            else
                RefreshOwnedAmounts();
        }

        void LateUpdate()
        {
            Refresh();
        }

        void RefreshCosts()
        {
            foreach (var cost_view in cost_views)
            {
                if (Application.isPlaying)
                    Destroy(cost_view.gameObject);
                else
                    DestroyImmediate(cost_view.gameObject);
            }

            cost_views.Clear();
            costs = definition.GetCost(
                world.GameState.PurchasedVesselCount);

            foreach (var cost in costs)
            {
                var cost_view = Instantiate(cost_prefab, costs_root);
                cost_view.gameObject.SetActive(true);
                cost_view.Bind(
                    cost,
                    world.PlayerInventory.GetQuantity(cost.ItemId));
                cost_views.Add(cost_view);
            }
        }

        void RefreshOwnedAmounts()
        {
            for (var index = 0; index < cost_views.Count; index++)
            {
                var cost = costs[index];
                cost_views[index].RefreshOwnedAmount(
                    world.PlayerInventory.GetQuantity(cost.ItemId),
                    cost.Amount);
            }
        }

        static bool SameCosts(
            IReadOnlyList<ItemAmount> first,
            IReadOnlyList<ItemAmount> second)
        {
            if (first == null || first.Count != second.Count)
                return false;

            for (var index = 0; index < first.Count; index++)
            {
                if (!first[index].ItemId.Equals(second[index].ItemId)
                    || first[index].Amount != second[index].Amount)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
