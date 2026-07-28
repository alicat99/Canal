using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class ExportRequirementRowView : MonoBehaviour
    {
        [SerializeField] Text item_name;
        [SerializeField] Text quantity;
        [SerializeField] UiProgressBar progress;

        public void Bind(string display_name, int current, int required)
        {
            item_name.text = display_name;
            quantity.text = $"{current} / {required}";
            progress.SetProgress((float)current / required);
        }
    }
}
