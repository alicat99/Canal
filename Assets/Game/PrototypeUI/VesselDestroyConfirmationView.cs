using System;
using Canel.Game.Routes;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class VesselDestroyConfirmationView : MonoBehaviour
    {
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] TMP_Text vessel_name;
        [SerializeField] UiButtonView confirm_button;
        [SerializeField] UiButtonView cancel_button;

        VesselState pending_vessel;

        public bool IsOpen => visibility.IsVisible;

        public event Action<VesselState> Confirmed;

        public void Initialize()
        {
            confirm_button.Button.onClick.AddListener(Confirm);
            cancel_button.Button.onClick.AddListener(Close);
            visibility.SetVisible(false, true);
        }

        public void Open(VesselState vessel)
        {
            pending_vessel = vessel;
            vessel_name.text = $"선박 {vessel.InstanceId}";
            transform.SetAsLastSibling();
            visibility.SetVisible(true);
        }

        public void Close()
        {
            pending_vessel = null;
            visibility.SetVisible(false);
        }

        void Confirm()
        {
            var vessel = pending_vessel;
            VesselDestroyWarningState.Acknowledge();
            Close();
            Confirmed?.Invoke(vessel);
        }
    }
}
