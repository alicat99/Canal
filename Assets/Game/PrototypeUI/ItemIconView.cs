using Canel.Game.Prototype;
using Canel.Game.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class ItemIconView : MonoBehaviour
    {
        [SerializeField] Image icon;

        public Image Image => icon;

        public void Bind(DefinitionId item_id)
        {
            Bind(item_id.Value);
        }

        public void Bind(string item_id)
        {
            icon.sprite = PrototypeItemIconProvider.Get(item_id);
            icon.enabled = icon.sprite != null;
        }
    }
}
