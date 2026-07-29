using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.Prototype;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class BuildingDetailPanelView : MonoBehaviour
    {
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] Image building_sprite;
        [SerializeField] TMP_Text building_name;
        [SerializeField] TMP_Text description;
        [SerializeField] RectTransform costs_root;
        [SerializeField] BuildingDetailCostView cost_prefab;

        readonly List<BuildingDetailCostView> cost_views = new();

        PrototypeWorld world;
        PrototypeWorldView world_view;
        BuildingPlacementDefinition definition;

        public bool IsVisible => visibility.IsVisible;

        public void Initialize(
            PrototypeWorld prototype_world,
            PrototypeWorldView prototype_world_view)
        {
            world = prototype_world;
            world_view = prototype_world_view;
            visibility.SetVisible(false, true);
        }

        public void Show(BuildingPlacementDefinition selected_definition)
        {
            definition = selected_definition;
            building_name.text = definition.DisplayName;
            description.text = definition.Description;
            building_sprite.sprite =
                world_view.GetBuildingSprite(definition.Id.Value);
            building_sprite.enabled = building_sprite.sprite != null;
            RefreshCosts();
            visibility.SetVisible(true);
        }

        public void Hide(bool instant = false)
        {
            definition = null;
            visibility.SetVisible(false, instant);
        }

        public void Refresh()
        {
            if (definition != null)
                RefreshOwnedAmounts();
        }

        void LateUpdate()
        {
            if (definition != null)
                RefreshOwnedAmounts();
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

            foreach (var cost in definition.ConstructionCost)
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
                var cost = definition.ConstructionCost[index];
                cost_views[index].RefreshOwnedAmount(
                    world.PlayerInventory.GetQuantity(cost.ItemId),
                    cost.Amount);
            }
        }
    }
}
