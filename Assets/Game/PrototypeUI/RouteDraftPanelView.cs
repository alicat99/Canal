using System;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class RouteDraftPanelView : MonoBehaviour
    {
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] TMP_Text instruction;
        [SerializeField] TMP_Text route_length;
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

        public void ShowCreate(int maximum_route_length)
        {
            instruction.text = "경로로 설정할 수로를 클릭하세요";
            create_button.SetLabel("호선 생성");
            Show(maximum_route_length);
        }

        public void ShowReset(int maximum_route_length)
        {
            instruction.text = "현재 경로로 기존 경로가 대체됩니다";
            create_button.SetLabel("경로 교체");
            Show(maximum_route_length);
        }

        void Show(int maximum_route_length)
        {
            status.text = string.Empty;
            create_button.Button.interactable = false;
            SetProgress(0, maximum_route_length, false);
            transform.SetAsLastSibling();
            visibility.SetVisible(true);
        }

        public void Hide()
        {
            visibility.SetVisible(false);
        }

        public void SetProgress(
            int travel_length,
            int maximum_route_length,
            bool is_closed)
        {
            route_length.text = maximum_route_length == int.MaxValue
                ? $"왕복 {travel_length}칸 / 제한 없음"
                : $"왕복 {travel_length}/{maximum_route_length}칸";
            status.text = string.Empty;
            create_button.Button.interactable = travel_length >= 2
                && travel_length <= maximum_route_length;
        }

        public void SetError(string message)
        {
            status.text = message;
        }
    }
}
