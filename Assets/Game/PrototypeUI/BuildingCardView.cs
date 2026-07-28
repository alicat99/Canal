using System;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class BuildingCardView : MonoBehaviour
    {
        [SerializeField] UiButtonView button;
        [SerializeField] Image category_color;
        [SerializeField] TMP_Text building_name;
        [SerializeField] TMP_Text footprint;

        public BuildingPlacementDefinition Definition { get; private set; }

        public void Bind(
            BuildingPlacementDefinition definition,
            Color color,
            bool selected,
            Action<BuildingPlacementDefinition> select)
        {
            Definition = definition;
            category_color.color = color;
            building_name.text = definition.DisplayName;
            footprint.text =
                $"{definition.Width}x{definition.Height} / {SurfaceLabel(definition)}";
            button.SetSelected(selected);
            button.Button.onClick.RemoveAllListeners();
            button.Button.onClick.AddListener(() => select(definition));
        }

        static string SurfaceLabel(BuildingPlacementDefinition definition)
        {
            return definition.AllowedSurface == SurfaceType.Land
                ? "육지"
                : "수면";
        }
    }
}
