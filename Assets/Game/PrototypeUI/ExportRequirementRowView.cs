using TMPro;
using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class ExportRequirementRowView : MonoBehaviour
    {
        [SerializeField] ItemIconView item_icon;
        [SerializeField] TMP_Text item_name;
        [SerializeField] TMP_Text quantity;
        [SerializeField] UiProgressBar progress;

        public void Bind(
            DefinitionId item_id,
            string display_name,
            int current,
            int required)
        {
            item_icon.Bind(item_id);
            item_name.text = display_name;
            quantity.text = $"{current} / {required}";
            progress.SetProgress((float)current / required);
        }
    }
}
