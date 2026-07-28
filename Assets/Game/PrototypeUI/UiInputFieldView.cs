using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class UiInputFieldView : MonoBehaviour
    {
        [SerializeField] InputField input_field;

        public InputField InputField => input_field;
    }
}
