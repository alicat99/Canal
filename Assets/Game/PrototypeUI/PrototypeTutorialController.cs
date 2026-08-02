using Canel.Game.Prototype;
using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class PrototypeTutorialController : MonoBehaviour
    {
        static readonly DefinitionId MineId = new DefinitionId("mine");

        PrototypeWorld world;
        PrototypeUiState state;
        PrototypeWorldView world_view;
        Camera world_camera;
        ExportGoalCardView goal_card;
        UiButtonView research_button;
        ResearchScreenView research_screen;
        ModeRailView mode_rail;
        EditPanelView edit_panel;
        RoutePanelView route_panel;
        BuildPanelView build_panel;
        CargoRuleModalView cargo_rule_modal;
        PrototypeTutorialFlow flow;
        TutorialOverlayView overlay;
        TutorialWorldHighlightView world_highlight;
        UiAttentionPulse research_pulse;
        int completed_export_count;

        public void Initialize(
            PrototypeWorld prototype_world,
            PrototypeUiState ui_state,
            PrototypeWorldView prototype_world_view,
            Camera camera,
            ExportGoalCardView export_goal_card,
            UiButtonView research_button_view,
            ResearchScreenView research_screen_view,
            ModeRailView mode_rail_view,
            EditPanelView edit_panel_view,
            RoutePanelView route_panel_view,
            BuildPanelView build_panel_view,
            CargoRuleModalView cargo_rule_modal_view)
        {
            world = prototype_world;
            state = ui_state;
            world_view = prototype_world_view;
            world_camera = camera;
            goal_card = export_goal_card;
            research_button = research_button_view;
            research_screen = research_screen_view;
            mode_rail = mode_rail_view;
            edit_panel = edit_panel_view;
            route_panel = route_panel_view;
            build_panel = build_panel_view;
            cargo_rule_modal = cargo_rule_modal_view;
            completed_export_count = world.Exports.CompletedOrderCount;

            overlay = TutorialOverlayView.Create(
                transform,
                goal_card.GetComponent<UnityEngine.UI.Image>().sprite,
                research_button);
            world_highlight = new GameObject(
                    "Tutorial World Highlights",
                    typeof(TutorialWorldHighlightView))
                .GetComponent<TutorialWorldHighlightView>();
            world_highlight.transform.SetParent(world_view.transform, false);
            world_highlight.Initialize(world_view);
            research_pulse = research_button.gameObject.AddComponent<
                UiAttentionPulse>();
            flow = new PrototypeTutorialFlow(world, state);
            flow.StepChanged += OnStepChanged;
            flow.GoalCelebrationRequested += ShowGoalCelebration;
            overlay.Acknowledged += flow.Acknowledge;
            overlay.WarehouseExplanationDismissed +=
                OnWarehouseExplanationDismissed;
            research_screen.Closed += OnResearchScreenClosed;
            cargo_rule_modal.Opened += flow.NotifyCargoRuleOpened;
            OnStepChanged(flow.Step);
        }

        void OnDestroy()
        {
            if (flow != null)
            {
                flow.StepChanged -= OnStepChanged;
                flow.GoalCelebrationRequested -= ShowGoalCelebration;
                flow.Dispose();
            }

            if (overlay != null)
            {
                overlay.Acknowledged -= flow.Acknowledge;
                overlay.WarehouseExplanationDismissed -=
                    OnWarehouseExplanationDismissed;
            }

            if (research_screen != null)
                research_screen.Closed -= OnResearchScreenClosed;

            if (cargo_rule_modal != null && flow != null)
                cargo_rule_modal.Opened -= flow.NotifyCargoRuleOpened;
        }

        void Update()
        {
            if (flow == null)
                return;

            flow.Refresh();
            RefreshCurrentStepView();
            RefreshExportCelebration();
        }

        void OnStepChanged(PrototypeTutorialStep step)
        {
            overlay.HideCallout();
            overlay.HideWarehouseExplanation();
            world_highlight.Hide();
            research_pulse.SetPulsing(false);
            goal_card.SetGuidanceMessage(null);

            if (step == PrototypeTutorialStep.WarehouseExplanation)
            {
                overlay.ShowWarehouseExplanation();
                return;
            }

            if (step == PrototypeTutorialStep.ResearchWarehouse)
            {
                goal_card.SetGuidanceMessage(
                    "목표 달성! 오른쪽의 연구 버튼을 눌러 연구를 진행하세요!");
                research_pulse.SetPulsing(true);
                return;
            }

            if (step == PrototypeTutorialStep.AddVessel
                && flow.CopperRoute != null)
            {
                state.SetMode(PrototypeUiMode.Edit);
                state.SetEditTab(PrototypeEditTab.Routes);
                state.SelectRoute(flow.CopperRoute);
                return;
            }

            if (step == PrototypeTutorialStep.EditWarehousePort
                && flow.TargetWarehousePort != null)
            {
                state.SetMode(PrototypeUiMode.Edit);
                state.SetEditTab(PrototypeEditTab.Routes);
                state.SelectRoute(flow.TargetWarehousePort.Route);
            }
        }

        void RefreshCurrentStepView()
        {
            switch (flow.Step)
            {
                case PrototypeTutorialStep.GoalCardIntroduction:
                    overlay.ShowCallout(
                        "현재 목표와 진행도는 이 카드에서 확인할 수 있습니다.",
                        goal_card.RectTransform,
                        new Vector2(370f, -24f),
                        true);
                    break;
                case PrototypeTutorialStep.OpenEditMode:
                    overlay.ShowCallout(
                        "'편집'을 눌러 건물과 호선을 배치하세요.",
                        mode_rail.EditButtonRect,
                        new Vector2(224f, 0f));
                    break;
                case PrototypeTutorialStep.SelectResourceTab:
                    overlay.ShowCallout(
                        "'자원' 탭을 선택하세요.",
                        edit_panel.ResourceTabRect,
                        new Vector2(-350f, 0f));
                    break;
                case PrototypeTutorialStep.SelectMine:
                    overlay.ShowCallout(
                        "채굴장을 선택하세요.",
                        build_panel.FindBuildingCard(MineId),
                        new Vector2(-350f, 0f));
                    break;
                case PrototypeTutorialStep.BuildCopperMine:
                    world_highlight.Show(flow.CopperTargets);
                    overlay.ShowCallout(
                        "강조된 구리 타일에 채굴장을 건설하세요.",
                        build_panel.FindBuildingCard(MineId),
                        new Vector2(-350f, -110f));
                    break;
                case PrototypeTutorialStep.CreateCopperRoute:
                    overlay.ShowCallout(
                        "'호선' 탭에서 구리 원석을 수출항으로 운송할 호선을 만드세요.",
                        edit_panel.RoutesTabRect,
                        new Vector2(-360f, 0f));
                    break;
                case PrototypeTutorialStep.AddVessel:
                    overlay.ShowCallout(
                        "하단의 '선박 추가'로 호선에 선박을 배치하세요.",
                        route_panel.AddVesselButtonRect,
                        new Vector2(-360f, 0f));
                    break;
                case PrototypeTutorialStep.EditWarehousePort:
                    ShowWarehousePortGuide();
                    break;
                case PrototypeTutorialStep.GatherWarehouseResearch:
                case PrototypeTutorialStep.WaitingForResearchClose:
                case PrototypeTutorialStep.SmelterGoal:
                case PrototypeTutorialStep.Finished:
                    overlay.HideCallout();
                    break;
            }
        }

        void ShowWarehousePortGuide()
        {
            var call = flow.TargetWarehousePort;

            if (call == null)
                return;

            var world_position = world_view.GridToWorldPosition(
                call.Port.DockingTile);
            var screen_point = world_camera.WorldToScreenPoint(world_position);
            overlay.ShowWorldCallout(
                "조건을 편집해 선박이 석탄을 하적하도록 설정하세요.",
                screen_point,
                new Vector2(0f, 112f));
        }

        void OnWarehouseExplanationDismissed()
        {
            flow.Acknowledge();

            if (!research_screen.IsVisible)
                flow.NotifyResearchScreenClosed();
        }

        void OnResearchScreenClosed()
        {
            flow.NotifyResearchScreenClosed();
        }

        void ShowGoalCelebration(string message)
        {
            overlay.ShowCelebration(goal_card.RectTransform, message);
        }

        void RefreshExportCelebration()
        {
            if (world.Exports.CompletedOrderCount <= completed_export_count)
                return;

            completed_export_count = world.Exports.CompletedOrderCount;
            overlay.ShowCelebration(goal_card.RectTransform, "수출 성공");
        }
    }
}
