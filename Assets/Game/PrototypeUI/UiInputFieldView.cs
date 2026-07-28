using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class UiInputFieldView : MonoBehaviour
    {
        [SerializeField] TMP_InputField input_field;

        public TMP_InputField InputField => input_field;
    }
}
