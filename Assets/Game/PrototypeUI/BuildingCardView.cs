using System;
using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.Prototype;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class BuildingCardView : MonoBehaviour
    {
        [SerializeField] UiButtonView button;
        [SerializeField] Image building_icon;
        [SerializeField] TMP_Text building_name;
        [SerializeField] TMP_Text footprint;
        [SerializeField] RectTransform construction_costs;
        [SerializeField] BuildingCostView construction_cost_prefab;

        readonly List<BuildingCostView> cost_views = new();

        public BuildingPlacementDefinition Definition { get; private set; }

        public void Bind(
            BuildingPlacementDefinition definition,
            bool selected,
            Action<BuildingPlacementDefinition> select)
        {
            Definition = definition;
            var visuals = Resources.Load<PrototypeTileVisualCatalog>(
                PrototypeTileVisualCatalog.ResourcePath);
            building_icon.sprite = visuals.GetBuilding(definition.Id.Value);
            building_name.text = definition.DisplayName;
            footprint.text =
                $"{definition.Width}x{definition.Height} / {SurfaceLabel(definition)}";
            RefreshConstructionCosts(definition);
            button.SetSelected(selected);
            button.Button.onClick.RemoveAllListeners();
            button.Button.onClick.AddListener(() => select(definition));
        }

        void RefreshConstructionCosts(BuildingPlacementDefinition definition)
        {
            foreach (var cost_view in cost_views)
                Destroy(cost_view.gameObject);

            cost_views.Clear();

            foreach (var cost in definition.ConstructionCost)
            {
                var cost_view = Instantiate(
                    construction_cost_prefab,
                    construction_costs);
                cost_view.gameObject.SetActive(true);
                cost_view.Bind(cost);
                cost_views.Add(cost_view);
            }
        }

        static string SurfaceLabel(BuildingPlacementDefinition definition)
        {
            return definition.AllowedSurface == SurfaceType.Land
                ? "육지"
                : "수면";
        }
    }
}
