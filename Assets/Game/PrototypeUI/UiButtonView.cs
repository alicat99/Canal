using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class UiButtonView : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image background;
        [SerializeField] TMP_Text label;
        [SerializeField] Color normal_color = Color.white;
        [SerializeField] Color selected_color = Color.white;
        [SerializeField] Color normal_text_color = Color.black;
        [SerializeField] Color selected_text_color = Color.black;

        public Button Button => button;

        public void SetLabel(string value)
        {
            label.text = value;
        }

        public void SetSelected(bool is_selected)
        {
            background.color = is_selected ? selected_color : normal_color;
            label.color = is_selected ? selected_text_color : normal_text_color;
        }
    }
}
