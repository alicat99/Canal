using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class ModeRailView : MonoBehaviour
    {
        [SerializeField] UiButtonView basic_button;
        [SerializeField] UiButtonView routes_button;
        [SerializeField] UiButtonView build_button;
        [SerializeField] TMP_Text caption_title;
        [SerializeField] TMP_Text caption_detail;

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

            switch (mode)
            {
                case PrototypeUiMode.Routes:
                    caption_title.text = "호선 모드";
                    caption_detail.text = "경로 타일 클릭 / 중첩 호선 반복 선택";
                    break;
                case PrototypeUiMode.Build:
                    caption_title.text = "건설 모드";
                    caption_detail.text = "건물 선택 / 맵 타일에 배치";
                    break;
                default:
                    caption_title.text = "기본 모드";
                    caption_detail.text = "호선 색상 숨김 / 운영 상태 확인";
                    break;
            }
        }
    }
}
