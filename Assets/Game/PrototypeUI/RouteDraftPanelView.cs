using System;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteDraftPanelView : MonoBehaviour
    {
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] TMP_Text instruction;
        [SerializeField] TMP_Text status;
        [SerializeField] UiButtonView create_button;
        [SerializeField] UiButtonView cancel_button;

        public event Action CreateRequested;
        public event Action CancelRequested;

        public void Initialize()
        {
            create_button.Button.onClick.AddListener(
                () => CreateRequested?.Invoke());
            cancel_button.Button.onClick.AddListener(
                () => CancelRequested?.Invoke());
            visibility.SetVisible(false, true);
        }

        public void ShowCreate()
        {
            instruction.text = "경로로 설정할 수로를 클릭하세요";
            create_button.SetLabel("호선 생성");
            Show();
        }

        public void ShowReset()
        {
            instruction.text = "현재 경로로 기존 경로가 대체됩니다";
            create_button.SetLabel("경로 교체");
            Show();
        }

        void Show()
        {
            status.text = string.Empty;
            create_button.Button.interactable = false;
            transform.SetAsLastSibling();
            visibility.SetVisible(true);
        }

        public void Hide()
        {
            visibility.SetVisible(false);
        }

        public void SetProgress(int tile_count)
        {
            status.text = tile_count == 0
                ? string.Empty
                : $"{tile_count}개 타일 선택";
            create_button.Button.interactable = tile_count >= 2;
        }

        public void SetError(string message)
        {
            status.text = message;
        }
    }
}
