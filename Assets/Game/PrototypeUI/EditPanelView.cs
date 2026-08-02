using Canel.Game.Commands;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class EditPanelView : MonoBehaviour
    {
        [SerializeField] TMP_Text subtitle;
        [SerializeField] UiButtonView routes_tab;
        [SerializeField] UiButtonView resource_tab;
        [SerializeField] UiButtonView production_tab;
        [SerializeField] UiButtonView logistics_tab;
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] UiAnimatedVisibility route_content_visibility;
        [SerializeField] UiAnimatedVisibility building_content_visibility;
        [SerializeField] BuildPanelView build_panel;

        PrototypeUiState state;
        bool initialized;
        bool suppressed;

        public RectTransform RoutesTabRect =>
            (RectTransform)routes_tab.transform;
        public RectTransform ResourceTabRect =>
            (RectTransform)resource_tab.transform;

        public void Initialize(PrototypeUiState ui_state)
        {
            state = ui_state;
            routes_tab.Button.onClick.AddListener(
                () => state.SetEditTab(PrototypeEditTab.Routes));
            resource_tab.Button.onClick.AddListener(
                () => state.SetEditTab(PrototypeEditTab.Resource));
            production_tab.Button.onClick.AddListener(
                () => state.SetEditTab(PrototypeEditTab.Production));
            logistics_tab.Button.onClick.AddListener(
                () => state.SetEditTab(PrototypeEditTab.Logistics));
            state.ModeChanged += OnModeChanged;
            state.EditTabChanged += OnEditTabChanged;

            OnEditTabChanged(state.EditTab);
            OnModeChanged(state.Mode);
        }

        public void SetSuppressed(bool value)
        {
            suppressed = value;
            visibility.SetVisible(
                state.Mode == PrototypeUiMode.Edit && !suppressed);
        }

        void OnDestroy()
        {
            if (state == null)
                return;

            state.ModeChanged -= OnModeChanged;
            state.EditTabChanged -= OnEditTabChanged;
        }

        void OnModeChanged(PrototypeUiMode mode)
        {
            visibility.SetVisible(
                mode == PrototypeUiMode.Edit && !suppressed,
                !initialized);
            initialized = true;
        }

        void OnEditTabChanged(PrototypeEditTab tab)
        {
            routes_tab.SetSelected(tab == PrototypeEditTab.Routes);
            resource_tab.SetSelected(tab == PrototypeEditTab.Resource);
            production_tab.SetSelected(tab == PrototypeEditTab.Production);
            logistics_tab.SetSelected(tab == PrototypeEditTab.Logistics);

            var routes_visible = tab == PrototypeEditTab.Routes;
            route_content_visibility.SetVisible(
                routes_visible,
                !initialized || !routes_visible);
            building_content_visibility.SetVisible(
                !routes_visible,
                !initialized || routes_visible);

            if (routes_visible)
            {
                subtitle.text = "호선을 선택하거나 새 호선을 만드세요.";
                return;
            }

            subtitle.text = "배치할 건물을 선택하세요.";
            build_panel.SetCategory(ToBuildingCategory(tab));
        }

        static BuildingCategory ToBuildingCategory(PrototypeEditTab tab)
        {
            switch (tab)
            {
                case PrototypeEditTab.Production:
                    return BuildingCategory.Production;
                case PrototypeEditTab.Logistics:
                    return BuildingCategory.Logistics;
                default:
                    return BuildingCategory.Resource;
            }
        }
    }
}
