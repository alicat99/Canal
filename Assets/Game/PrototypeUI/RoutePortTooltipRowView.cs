using Canel.Game.Logistics;
using Canel.Game.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class RoutePortTooltipRowView : MonoBehaviour
    {
        [SerializeField] ItemIconView item_icon;
        [SerializeField] TMP_Text amount;
        [SerializeField] Image operation_background;
        [SerializeField] TMP_Text operation;

        public void Bind(
            DefinitionId item_id,
            CargoOperation cargo_operation,
            int maximum_transfer,
            int vessel_capacity)
        {
            item_icon.Bind(item_id);
            amount.text = vessel_capacity > 0
                && maximum_transfer == vessel_capacity
                    ? "모두"
                    : maximum_transfer.ToString();
            var loads = cargo_operation == CargoOperation.Load;
            operation.text = loads ? "선적" : "하적";
            operation_background.color = loads
                ? PrototypeUiPalette.Teal
                : PrototypeUiPalette.Coral;
            operation.color = Color.white;
        }
    }
}
