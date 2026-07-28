using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class ModeRailView : MonoBehaviour
    {
        [SerializeField] UiButtonView basic_button;
        [SerializeField] UiButtonView routes_button;
        [SerializeField] UiButtonView build_button;

        PrototypeUiState state;

        public void Initialize(PrototypeUiState ui_state)
        {
            state = ui_state;
            basic_button.Button.onClick.AddListener(
                () => state.SetMode(PrototypeUiMode.Basic));
            routes_button.Button.onClick.AddListener(
                () => state.SetMode(PrototypeUiMode.Routes));
            build_button.Button.onClick.AddListener(
                () => state.SetMode(PrototypeUiMode.Build));
            state.ModeChanged += Refresh;

            Refresh(state.Mode);
        }

        void OnDestroy()
        {
            if (state != null)
                state.ModeChanged -= Refresh;
        }

        void Refresh(PrototypeUiMode mode)
        {
            basic_button.SetSelected(mode == PrototypeUiMode.Basic);
            routes_button.SetSelected(mode == PrototypeUiMode.Routes);
            build_button.SetSelected(mode == PrototypeUiMode.Build);
        }
    }
}
