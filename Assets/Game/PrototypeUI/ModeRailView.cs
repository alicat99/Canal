using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class ModeRailView : MonoBehaviour
    {
        [SerializeField] UiButtonView basic_button;
        [SerializeField] UiButtonView edit_button;
        [SerializeField] UiAnimatedVisibility visibility;

        PrototypeUiState state;

        public RectTransform EditButtonRect =>
            (RectTransform)edit_button.transform;

        public void Initialize(PrototypeUiState ui_state)
        {
            state = ui_state;
            basic_button.Button.onClick.AddListener(
                () => state.SetMode(PrototypeUiMode.Basic));
            edit_button.Button.onClick.AddListener(
                () => state.SetMode(PrototypeUiMode.Edit));
            state.ModeChanged += Refresh;

            Refresh(state.Mode);
            visibility.SetVisible(true, true);
        }

        public void SetVisible(bool visible)
        {
            visibility.SetVisible(visible);
        }

        void OnDestroy()
        {
            if (state != null)
                state.ModeChanged -= Refresh;
        }

        void Refresh(PrototypeUiMode mode)
        {
            basic_button.SetSelected(mode == PrototypeUiMode.Basic);
            edit_button.SetSelected(mode == PrototypeUiMode.Edit);
        }
    }
}
