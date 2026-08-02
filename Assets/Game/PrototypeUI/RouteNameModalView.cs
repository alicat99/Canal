using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteNameModalView : MonoBehaviour
    {
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] TMP_InputField name_field;
        [SerializeField] TMP_Text status;
        [SerializeField] UiButtonView confirm_button;
        [SerializeField] UiButtonView cancel_button;

        Coroutine focus_routine;

        public bool IsOpen => visibility.IsVisible;

        public event Action<string> Confirmed;
        public event Action Canceled;

        public void Initialize()
        {
            confirm_button.Button.onClick.AddListener(Confirm);
            cancel_button.Button.onClick.AddListener(Cancel);
            name_field.onSubmit.AddListener(_ => Confirm());
            visibility.SetVisible(false, true);
        }

        public void Open(string initial_name = "")
        {
            name_field.text = initial_name;
            status.text = string.Empty;
            transform.SetAsLastSibling();
            visibility.SetVisible(true);

            if (focus_routine != null)
                StopCoroutine(focus_routine);

            focus_routine = StartCoroutine(FocusNameField());
        }

        public void Close()
        {
            visibility.SetVisible(false);
        }

        void Confirm()
        {
            var route_name = name_field.text.Trim();

            if (route_name.Length == 0)
            {
                status.text = "호선 이름을 입력하세요.";
                return;
            }

            Confirmed?.Invoke(route_name);
        }

        IEnumerator FocusNameField()
        {
            while (IsOpen && !name_field.IsInteractable())
                yield return null;

            if (!IsOpen)
            {
                focus_routine = null;
                yield break;
            }

            name_field.Select();
            name_field.ActivateInputField();
            name_field.selectionStringAnchorPosition = 0;
            name_field.selectionStringFocusPosition = name_field.text.Length;
            focus_routine = null;
        }

        void Cancel()
        {
            Canceled?.Invoke();
        }
    }
}
