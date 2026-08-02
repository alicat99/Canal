using Canel.Game.Prototype;
using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class PrototypeTutorialController : MonoBehaviour
    {
        static readonly DefinitionId MineId = new DefinitionId("mine");
        static readonly DefinitionId GeneralVesselId =
            new DefinitionId("general_vessel");
        const float WarehouseExplanationDelay = 1f;
        const float CameraControlsFallbackDelay = 20f;

        PrototypeWorld world;
        PrototypeUiState state;
        PrototypeWorldView world_view;
        Camera world_camera;
        PrototypeMapCameraController map_camera;
        ExportGoalCardView goal_card;
        UiButtonView research_button;
        ResearchScreenView research_screen;
        ModeRailView mode_rail;
        EditPanelView edit_panel;
        RoutePanelView route_panel;
        BuildPanelView build_panel;
        VesselPurchasePanelView vessel_purchase_panel;
        CargoRuleModalView cargo_rule_modal;
        PrototypeTutorialFlow flow;
        TutorialOverlayView overlay;
        TutorialWorldHighlightView world_highlight;
        UiAttentionPulse research_pulse;
        int completed_export_count;
        float warehouse_explanation_due_at = float.PositiveInfinity;
        float camera_controls_fallback_due_at = float.PositiveInfinity;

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
            VesselPurchasePanelView vessel_purchase_panel_view,
            CargoRuleModalView cargo_rule_modal_view)
        {
            world = prototype_world;
            state = ui_state;
            world_view = prototype_world_view;
            world_camera = camera;
            map_camera = camera.GetComponent<PrototypeMapCameraController>();
            goal_card = export_goal_card;
            research_button = research_button_view;
            research_screen = research_screen_view;
            mode_rail = mode_rail_view;
            edit_panel = edit_panel_view;
            route_panel = route_panel_view;
            build_panel = build_panel_view;
            vessel_purchase_panel = vessel_purchase_panel_view;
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
            overlay.CameraControlsAcknowledged +=
                flow.AcknowledgeCameraControlsAfterTimeout;
            overlay.CelebrationFinished += goal_card.RevealGoal;
            overlay.WarehouseExplanationDismissed +=
                OnWarehouseExplanationDismissed;
            research_screen.Closed += OnResearchScreenClosed;
            research_screen.Opened += OnResearchScreenOpened;
            map_camera.NavigationInputUsed += OnNavigationInputUsed;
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
                overlay.CameraControlsAcknowledged -=
                    flow.AcknowledgeCameraControlsAfterTimeout;
                overlay.CelebrationFinished -= goal_card.RevealGoal;
                overlay.WarehouseExplanationDismissed -=
                    OnWarehouseExplanationDismissed;
            }

            if (research_screen != null)
            {
                research_screen.Closed -= OnResearchScreenClosed;
                research_screen.Opened -= OnResearchScreenOpened;
            }

            if (map_camera != null)
                map_camera.NavigationInputUsed -= OnNavigationInputUsed;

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
            warehouse_explanation_due_at = float.PositiveInfinity;
            camera_controls_fallback_due_at = float.PositiveInfinity;

            if (step == PrototypeTutorialStep.CameraControls)
            {
                camera_controls_fallback_due_at =
                    Time.unscaledTime + CameraControlsFallbackDelay;
            }

            if (step == PrototypeTutorialStep.WarehouseExplanation)
            {
                warehouse_explanation_due_at =
                    Time.unscaledTime + WarehouseExplanationDelay;
                return;
            }

            if (step == PrototypeTutorialStep.ResearchWarehouse)
            {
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
                case PrototypeTutorialStep.Welcome:
                    overlay.ShowCenteredCallout(
                        "Canel 세계에 오신 걸 환영합니다!",
                        true);
                    break;
                case PrototypeTutorialStep.CameraControls:
                    overlay.ShowCenteredCallout(
                        "우클릭 드래그로 이동, 휠로 줌인&줌아웃할 수 있습니다.",
                        Time.unscaledTime
                            >= camera_controls_fallback_due_at,
                        false);
                    break;
                case PrototypeTutorialStep.GoalCardIntroduction:
                    overlay.ShowCallout(
                        "현재 목표와 진행도는 이 카드에서 확인할 수 있습니다.",
                        goal_card.RectTransform,
                        new Vector2(370f, -24f),
                        true,
                        18f);
                    break;
                case PrototypeTutorialStep.OpenEditMode:
                    overlay.ShowCallout(
                        "'편집'을 눌러 건물과 호선을 배치하세요.",
                        mode_rail.EditButtonRect,
                        new Vector2(224f, 0f),
                        false,
                        10f);
                    break;
                case PrototypeTutorialStep.SelectResourceTab:
                    overlay.ShowCallout(
                        "'자원' 탭을 선택하세요.",
                        edit_panel.ResourceTabRect,
                        new Vector2(-350f, 0f),
                        false,
                        9f);
                    break;
                case PrototypeTutorialStep.SelectMine:
                    overlay.ShowCallout(
                        "채굴장을 선택하세요.",
                        build_panel.FindBuildingCard(MineId),
                        new Vector2(-350f, 0f),
                        false,
                        14f);
                    break;
                case PrototypeTutorialStep.BuildCopperMine:
                    world_highlight.Show(flow.CopperTargets);
                    overlay.ShowCallout(
                        "강조된 구리 타일에 채굴장을 건설하세요.",
                        build_panel.FindBuildingCard(MineId),
                        new Vector2(-350f, -110f),
                        false,
                        14f);
                    break;
                case PrototypeTutorialStep.CreateCopperRoute:
                    ShowRouteCreationGuide();
                    break;
                case PrototypeTutorialStep.AddVessel:
                    ShowVesselPlacementGuide();
                    break;
                case PrototypeTutorialStep.ResearchWarehouse:
                    if (research_screen.IsVisible)
                    {
                        overlay.HideCallout();
                        break;
                    }

                    overlay.ShowCallout(
                        "창고 연구에 필요한 재료를 모았습니다. '연구'를 눌러 진행하세요.",
                        (RectTransform)research_button.transform,
                        new Vector2(220f, -62f),
                        false,
                        10f);
                    break;
                case PrototypeTutorialStep.WarehouseExplanation:
                    overlay.HideCallout();

                    if (Time.unscaledTime >= warehouse_explanation_due_at)
                        overlay.ShowWarehouseExplanation();

                    break;
                case PrototypeTutorialStep.EditWarehousePort:
                    ShowWarehousePortGuide();
                    break;
                case PrototypeTutorialStep.FirstExportIntroduction:
                    if (research_screen.IsVisible || overlay.IsCelebrating)
                    {
                        overlay.HideCallout();
                        break;
                    }

                    overlay.ShowCallout(
                        "수출 실패가 "
                        + world.Exports.CurrentOrder.MaximumFailedShipments
                        + "회 누적되면 게임오버됩니다.",
                        goal_card.RectTransform,
                        new Vector2(378f, -28f),
                        true,
                        18f);
                    break;
                case PrototypeTutorialStep.FirstExportRoundAdvance:
                    if (overlay.IsCelebrating)
                    {
                        overlay.HideCallout();
                        break;
                    }

                    overlay.ShowCallout(
                        "수출에 3회 연속 성공했습니다. 다음 목표가 시작됩니다.",
                        goal_card.RectTransform,
                        new Vector2(378f, -28f),
                        true,
                        18f);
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
            world_highlight.ShowCircle(call.Port.DockingTile);
            overlay.ShowWorldCallout(
                "조건을 편집해 선박이 석탄을 하적하도록 설정하세요.",
                screen_point,
                new Vector2(0f, 112f),
                false);
        }

        void ShowVesselPlacementGuide()
        {
            if (!vessel_purchase_panel.IsVisible)
            {
                overlay.ShowCallout(
                    "하단의 '선박 추가'로 호선에 선박을 배치하세요.",
                    route_panel.AddVesselButtonRect,
                    new Vector2(-360f, 0f),
                    false,
                    10f);
                return;
            }

            if (vessel_purchase_panel.SelectedPurchase != null)
            {
                overlay.HideCallout();
                return;
            }

            var card = vessel_purchase_panel.FindPurchaseCard(
                GeneralVesselId);

            if (card == null)
            {
                overlay.HideCallout();
                return;
            }

            overlay.ShowCallout(
                "'일반 선박'을 선택하세요.",
                card,
                new Vector2(-360f, 0f),
                false,
                10f);
        }

        void ShowRouteCreationGuide()
        {
            if (route_panel.IsCreating)
            {
                world_highlight.ShowCircles(flow.CopperRouteGuidePorts);
                var screen_point = world_camera.WorldToScreenPoint(
                    FindRouteGuideWorldAnchor());
                overlay.ShowWorldCallout(
                    "수출항과 광산을 잇는 호선 경로를 그리세요.",
                    screen_point,
                    new Vector2(-250f, 96f),
                    false);
                return;
            }

            world_highlight.Hide();

            if (route_panel.IsEditing)
            {
                overlay.HideCallout();
                return;
            }

            if (state.Mode == PrototypeUiMode.Edit
                && state.EditTab == PrototypeEditTab.Routes)
            {
                overlay.ShowCallout(
                    "'호선 추가'를 눌러 구리 원석 운송 경로를 만드세요.",
                    route_panel.AddRouteButtonRect,
                    new Vector2(-360f, 0f),
                    false,
                    10f);
                return;
            }

            overlay.ShowCallout(
                "'호선' 탭을 선택하세요.",
                edit_panel.RoutesTabRect,
                new Vector2(-360f, 0f),
                false,
                9f);
        }

        Vector3 FindRouteGuideWorldAnchor()
        {
            var ports = flow.CopperRouteGuidePorts;
            var minimum = world_view.GridToWorldPosition(ports[0]);
            var maximum = minimum;

            for (var index = 1; index < ports.Count; index++)
            {
                var position = world_view.GridToWorldPosition(ports[index]);
                minimum = Vector3.Min(minimum, position);
                maximum = Vector3.Max(maximum, position);
            }

            return (minimum + maximum) * 0.5f;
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

        void OnResearchScreenOpened()
        {
            overlay.HideCallout();
        }

        void OnNavigationInputUsed(bool panned, bool zoomed)
        {
            flow.NotifyCameraNavigationUsed(panned, zoomed);
        }

        void ShowGoalCelebration(string message)
        {
            goal_card.PrepareGoalReveal();
            overlay.ShowCelebration(goal_card.RectTransform, message);
        }

        void RefreshExportCelebration()
        {
            if (world.Exports.CompletedOrderCount <= completed_export_count)
                return;

            completed_export_count = world.Exports.CompletedOrderCount;
            goal_card.PrepareGoalReveal();
            overlay.ShowCelebration(goal_card.RectTransform, "수출 성공");
        }
    }
}
