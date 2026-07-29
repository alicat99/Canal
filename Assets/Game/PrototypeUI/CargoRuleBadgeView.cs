using Canel.Game.Logistics;
using Canel.Game.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class CargoRuleBadgeView : MonoBehaviour
    {
        [SerializeField] ItemIconView item_icon;
        [SerializeField] Image operation_background;
        [SerializeField] TMP_Text operation_sign;

        public void Bind(DefinitionId item_id, CargoOperation operation)
        {
            item_icon.Bind(item_id);
            var loads = operation == CargoOperation.Load;
            operation_background.color = loads
                ? PrototypeUiPalette.Teal
                : PrototypeUiPalette.Coral;
            operation_sign.text = loads ? "+" : "-";
        }
    }
}
