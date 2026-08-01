using Canel.Game.Simulation;
using UnityEngine;
using UnityEngine.Events;

namespace Canel.Game.PrototypeUI
{
    public sealed class CargoRuleChoiceView : MonoBehaviour
    {
        [SerializeField] UiButtonView button;
        [SerializeField] ItemIconView item_icon;

        public UiButtonView Button => button;

        public void BindItem(
            DefinitionId item_id,
            bool interactable,
            UnityAction action)
        {
            item_icon.gameObject.SetActive(true);
            item_icon.Bind(item_id);
            button.SetLabel(string.Empty);
            Configure(interactable, action);
        }

        public void BindAll(bool interactable, UnityAction action)
        {
            item_icon.gameObject.SetActive(false);
            button.SetLabel("ALL");
            Configure(interactable, action);
        }

        void Configure(bool interactable, UnityAction action)
        {
            button.Button.interactable = interactable;
            button.Button.onClick.RemoveAllListeners();

            if (interactable)
                button.Button.onClick.AddListener(action);
        }
    }
}
