using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.Exports;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
using Canel.Game.Prototype;
using Canel.Game.Research;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI.Tests
{
    public sealed class PrototypeUiPrefabTests
    {
        const string PrefabFolder = "Assets/Game/PrototypeUI/Prefabs";
        const string ScenePath = "Assets/Game/Prototype/Prototype.unity";
        const string FontAssetPath =
            "Assets/Game/PrototypeUI/Resources/Fonts/Cafe24PROSlimFit SDF.asset";
        const string RoundedSpritePath =
            "Assets/Game/PrototypeUI/Art/RoundedRectangle.png";

        [Test]
        public void CommonPrefabs_ContainReusableViewComponents()
        {
            var button = LoadPrefab("UiButton");
            var progress = LoadPrefab("UiProgressBar");
            var input = LoadPrefab("UiInputField");
            var item_icon = LoadPrefab("ItemIcon");
            var cargo_badge = LoadPrefab("CargoRuleBadge");
            var research_cost = LoadPrefab("ResearchCost");
            var research_node = LoadPrefab("ResearchNode");
            var route_draft_bubble = LoadPrefab("RouteDraftBubble");

            Assert.That(button.GetComponent<UiButtonView>(), Is.Not.Null);
            Assert.That(button.GetComponent<Button>(), Is.Not.Null);
            Assert.That(progress.GetComponent<UiProgressBar>(), Is.Not.Null);
            Assert.That(progress.transform.Find("Fill"), Is.Not.Null);
            Assert.That(input.GetComponent<UiInputFieldView>(), Is.Not.Null);
            Assert.That(input.GetComponent<TMP_InputField>(), Is.Not.Null);
            Assert.That(button.GetComponent<UiButtonMotion>(), Is.Not.Null);
            Assert.That(item_icon.GetComponent<ItemIconView>(), Is.Not.Null);
            Assert.That(
                cargo_badge.GetComponent<CargoRuleBadgeView>(),
                Is.Not.Null);
            Assert.That(
                LoadPrefab("CargoRuleChoice")
                    .GetComponent<CargoRuleChoiceView>(),
                Is.Not.Null);
            Assert.That(
                LoadPrefab("RoutePortTooltipRow")
                    .GetComponent<RoutePortTooltipRowView>(),
                Is.Not.Null);
            Assert.That(
                LoadPrefab("InventoryItemRow")
                    .GetComponent<InventoryItemRowView>(),
                Is.Not.Null);
            Assert.That(
                LoadPrefab("InventoryTooltipItem")
                    .GetComponent<InventoryTooltipItemView>(),
                Is.Not.Null);
            Assert.That(
                LoadPrefab("WorldInventoryPopup")
                    .GetComponent<WorldInventoryPopupView>(),
                Is.Not.Null);
            Assert.That(
                LoadPrefab("BuildingDetailCost")
                    .GetComponent<BuildingDetailCostView>(),
                Is.Not.Null);
            Assert.That(
                LoadPrefab("BuildingDetailPanel")
                    .GetComponent<BuildingDetailPanelView>(),
                Is.Not.Null);
            Assert.That(
                research_cost.GetComponent<ResearchCostView>(),
                Is.Not.Null);
            Assert.That(
                ((RectTransform)research_cost.transform).sizeDelta.x,
                Is.EqualTo(122f));
            Assert.That(
                research_cost.transform.Find("Quantity")
                    .GetComponent<TMP_Text>().overflowMode,
                Is.EqualTo(TextOverflowModes.Overflow));
            Assert.That(
                research_node.GetComponent<ResearchNodeView>(),
                Is.Not.Null);
            Assert.That(
                route_draft_bubble.GetComponent<RouteDraftBubbleView>(),
                Is.Not.Null);
            Assert.That(
                route_draft_bubble.GetComponent<RouteDraftBubbleGraphic>(),
                Is.Not.Null);
            Assert.That(
                route_draft_bubble.transform.childCount,
                Is.EqualTo(1));
            Assert.That(
                ((RectTransform)route_draft_bubble.transform).pivot,
                Is.EqualTo(new Vector2(0.5f, 0f)));
        }

        [Test]
        public void WorldInventoryPopup_ShowsCargoAndInteractiveVesselControls()
        {
            var world = PrototypeWorldFactory.Create();
            var vessel = CreateTestVessel(world);
            vessel.Cargo.Add(world.Items[0].Id, 2);
            vessel.Cargo.Add(world.Items[2].Id, 3);
            var world_root = new GameObject("Popup World");
            var world_view = world_root.AddComponent<PrototypeWorldView>();
            world_view.Initialize(world);
            var camera_object = new GameObject("Popup Camera");
            var camera = camera_object.AddComponent<Camera>();
            camera.orthographic = true;
            var instance = Object.Instantiate(
                LoadPrefab("WorldInventoryPopup"));
            var popup = instance.GetComponent<WorldInventoryPopupView>();
            VesselState route_request = null;
            VesselState clear_request = null;
            VesselState destroy_request = null;
            popup.RouteChangeRequested +=
                requested => route_request = requested;
            popup.ClearCargoRequested +=
                requested => clear_request = requested;
            popup.DestroyRequested +=
                requested => destroy_request = requested;

            popup.Initialize(world, world_view, camera);
            popup.OpenVessel(vessel);

            Assert.That(popup.IsVisible, Is.True);
            Assert.That(popup.IsShowingVessel(vessel.InstanceId), Is.True);
            Assert.That(popup.VisibleItemCount, Is.EqualTo(2));
            Assert.That(
                instance.GetComponent<Canvas>().renderMode,
                Is.EqualTo(RenderMode.WorldSpace));
            Assert.That(
                instance.GetComponent<CanvasGroup>().blocksRaycasts,
                Is.True);
            Assert.That(
                instance.GetComponent<GraphicRaycaster>(),
                Is.Not.Null);
            Assert.That(
                instance.transform.Find("Vessel Controls/Change Route")
                    .GetComponent<UiButtonView>(),
                Is.Not.Null);
            Assert.That(
                instance.transform.Find("Vessel Controls/Clear Cargo")
                    .GetComponent<UiButtonView>(),
                Is.Not.Null);
            Assert.That(
                instance.transform.Find("Vessel Controls/Destroy Vessel")
                    .GetComponent<UiButtonView>(),
                Is.Not.Null);
            Assert.That(
                instance.GetComponentsInChildren<InventoryItemRowView>(),
                Has.Length.EqualTo(2));
            Assert.That(
                instance.GetComponentsInChildren<InventoryItemRowView>()[0]
                    .transform.Find("Quantity")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("2"));
            Assert.That(
                instance.transform.Find("Title")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo(
                    $"선박 화물  {vessel.Cargo.Total}/{vessel.Cargo.Capacity}"));
            instance.transform.Find("Vessel Controls/Change Route")
                .GetComponent<UiButtonView>().Button.onClick.Invoke();
            instance.transform.Find("Vessel Controls/Clear Cargo")
                .GetComponent<UiButtonView>().Button.onClick.Invoke();
            instance.transform.Find("Vessel Controls/Destroy Vessel")
                .GetComponent<UiButtonView>().Button.onClick.Invoke();
            Assert.That(route_request, Is.SameAs(vessel));
            Assert.That(clear_request, Is.SameAs(vessel));
            Assert.That(destroy_request, Is.SameAs(vessel));

            Object.DestroyImmediate(instance);
            Object.DestroyImmediate(camera_object);
            Object.DestroyImmediate(world_root);
        }

        [Test]
        public void WorldInventoryPopup_RequestsDestructionForPlayerBuilding()
        {
            var world = PrototypeWorldFactory.Create();
            BuildingPlacementDefinition definition = null;

            foreach (var candidate in world.GameState.BuildingDefinitions)
            {
                if (candidate.Id.Value == "warehouse")
                {
                    definition = candidate;
                    break;
                }
            }

            Assert.That(definition, Is.Not.Null);
            var building = new PlacedBuilding(
                "test-building",
                definition,
                new GridPosition(0, 0));
            building.Inventory.Add(world.Items[0].Id, 2);
            building.Inventory.Add(world.Items[1].Id, 3);
            var world_root = new GameObject("Building Popup World");
            var world_view = world_root.AddComponent<PrototypeWorldView>();
            world_view.Initialize(world);
            var camera_object = new GameObject("Building Popup Camera");
            var camera = camera_object.AddComponent<Camera>();
            camera.orthographic = true;
            var instance = Object.Instantiate(
                LoadPrefab("WorldInventoryPopup"));
            var popup = instance.GetComponent<WorldInventoryPopupView>();
            PlacedBuilding destroy_request = null;
            popup.DestroyBuildingRequested +=
                requested => destroy_request = requested;

            popup.Initialize(world, world_view, camera);
            popup.OpenBuilding(building, Vector3.zero);

            Assert.That(
                popup.IsShowingBuilding(building.InstanceId),
                Is.True);
            var building_controls =
                instance.transform.Find("Building Controls");
            Assert.That(building_controls.gameObject.activeSelf, Is.True);
            Assert.That(
                instance.transform.Find("Vessel Controls").gameObject.activeSelf,
                Is.False);
            Assert.That(
                instance.transform.Find("Title")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("창고  5/200"));

            foreach (var row in
                     instance.GetComponentsInChildren<InventoryItemRowView>())
            {
                Assert.That(
                    row.transform.Find("Quantity")
                        .GetComponent<TMP_Text>().text,
                    Does.Not.Contain("/"));
            }

            building_controls.Find("Destroy Building")
                .GetComponent<UiButtonView>().Button.onClick.Invoke();
            Assert.That(destroy_request, Is.SameAs(building));

            Object.DestroyImmediate(instance);
            Object.DestroyImmediate(camera_object);
            Object.DestroyImmediate(world_root);
        }

        [Test]
        public void WorldInventoryPopup_ShowsOnlyPerItemCapacityForExportPort()
        {
            var world = PrototypeWorldFactory.Create();
            var export_port = world.GameState.Buildings[0];
            var world_root = new GameObject("Export Popup World");
            var world_view = world_root.AddComponent<PrototypeWorldView>();
            world_view.Initialize(world);
            var camera_object = new GameObject("Export Popup Camera");
            var camera = camera_object.AddComponent<Camera>();
            camera.orthographic = true;
            var instance = Object.Instantiate(
                LoadPrefab("WorldInventoryPopup"));
            var popup = instance.GetComponent<WorldInventoryPopupView>();

            popup.Initialize(world, world_view, camera);
            popup.OpenBuilding(export_port, Vector3.zero);

            Assert.That(
                instance.transform.Find("Title")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("수출항"));

            foreach (var row in
                     instance.GetComponentsInChildren<InventoryItemRowView>())
            {
                Assert.That(
                    row.transform.Find("Quantity")
                        .GetComponent<TMP_Text>().text,
                    Does.EndWith("/ 1000"));
            }

            Object.DestroyImmediate(instance);
            Object.DestroyImmediate(camera_object);
            Object.DestroyImmediate(world_root);
        }

        [Test]
        public void ExportGoalCard_RefreshesInventoryWhilePaused()
        {
            var world = PrototypeWorldFactory.Create();
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var runner_object = new GameObject("Paused Export Runner");
            var runner = runner_object.AddComponent<SimulationRunner>();
            var settings = AssetDatabase.LoadAssetAtPath<SimulationSettings>(
                "Assets/Game/Prototype/SimulationSettings.asset");
            var runner_data = new SerializedObject(runner);
            runner_data.FindProperty("settings").objectReferenceValue = settings;
            runner_data.ApplyModifiedPropertiesWithoutUndo();
            runner.Initialize(world.Systems);
            runner.SetPaused(true);
            var card = hud.transform.Find("Export Goal Card")
                .GetComponent<ExportGoalCardView>();
            card.Initialize(world, runner);
            var requirement = world.Campaign.CurrentResearch.Costs[0];
            var before = world.PlayerInventory.GetQuantity(requirement.ItemId);

            world.PlayerInventory.Add(requirement.ItemId, 1);

            ExportRequirementRowView matching_row = null;

            foreach (var row in card.GetComponentsInChildren<
                         ExportRequirementRowView>(true))
            {
                if (row.transform.Find("Quantity")
                        .GetComponent<TMP_Text>().text
                    == $"{before + 1} / {requirement.Amount}")
                {
                    matching_row = row;
                    break;
                }
            }

            Assert.That(matching_row, Is.Not.Null);
            Assert.That(
                card.transform.Find("Order Name").GetComponent<TMP_Text>().text,
                Is.EqualTo("창고 연구하기"));
            Assert.That(
                card.transform.Find("Time Group/Time Progress").gameObject.activeSelf,
                Is.False);
            var manual_export = card.transform.Find("Time Group/Export");
            Assert.That(
                manual_export == null
                    || !manual_export.gameObject.activeSelf,
                Is.True);

            Object.DestroyImmediate(hud);
            Object.DestroyImmediate(runner_object);
        }

        [Test]
        public void ExportGoalCard_TogglesPlaybackAndSpeedControls()
        {
            var world = PrototypeWorldFactory.Create();
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var runner_object = new GameObject("Playback Export Runner");
            var runner = runner_object.AddComponent<SimulationRunner>();
            var settings = AssetDatabase.LoadAssetAtPath<SimulationSettings>(
                "Assets/Game/Prototype/SimulationSettings.asset");
            var runner_data = new SerializedObject(runner);
            runner_data.FindProperty("settings").objectReferenceValue = settings;
            runner_data.ApplyModifiedPropertiesWithoutUndo();
            runner.Initialize(world.Systems);
            var card = hud.transform.Find("Export Goal Card")
                .GetComponent<ExportGoalCardView>();
            card.Initialize(world, runner);
            var play_pause = card.transform.Find("Time Group/Play Pause")
                .GetComponent<UiButtonView>();
            var fast = card.transform.Find("Time Group/Fast")
                .GetComponent<UiButtonView>();

            Assert.That(play_pause.transform.Find("Label")
                .GetComponent<TMP_Text>().text, Is.EqualTo("II"));
            play_pause.Button.onClick.Invoke();
            Assert.That(runner.Clock.IsPaused, Is.True);
            Assert.That(play_pause.transform.Find("Label")
                .GetComponent<TMP_Text>().text, Is.EqualTo(">"));
            play_pause.Button.onClick.Invoke();
            Assert.That(runner.Clock.IsPaused, Is.False);

            fast.Button.onClick.Invoke();
            Assert.That(runner.Clock.Speed, Is.GreaterThan(1f));
            Assert.That(fast.transform.Find("Label")
                .GetComponent<TMP_Text>().text, Is.EqualTo("x1"));
            fast.Button.onClick.Invoke();
            Assert.That(runner.Clock.Speed, Is.EqualTo(1f));
            Assert.That(fast.transform.Find("Label")
                .GetComponent<TMP_Text>().text, Is.EqualTo("x4"));

            Object.DestroyImmediate(hud);
            Object.DestroyImmediate(runner_object);
        }

        [Test]
        public void ExportGoalCard_ShowsShipmentStreakAndFatalFailureWarning()
        {
            var world = PrototypeWorldFactory.Create();

            foreach (var item in world.Items)
                world.PlayerInventory.Add(item.Id, 1000);

            world.Research.Research(
                PrototypeCampaignProgression.WarehouseResearchId);
            world.Research.Research(
                PrototypeCampaignProgression.SmelterResearchId);
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var runner_object = new GameObject("Shipment Export Runner");
            var runner = runner_object.AddComponent<SimulationRunner>();
            var settings = AssetDatabase.LoadAssetAtPath<SimulationSettings>(
                "Assets/Game/Prototype/SimulationSettings.asset");
            var runner_data = new SerializedObject(runner);
            runner_data.FindProperty("settings").objectReferenceValue = settings;
            runner_data.ApplyModifiedPropertiesWithoutUndo();
            runner.Initialize(world.Systems);
            var card = hud.transform.Find("Export Goal Card")
                .GetComponent<ExportGoalCardView>();

            card.Initialize(world, runner);

            var shipment_status = card.transform.Find(
                "Time Group/Shipment Status");
            Assert.That(shipment_status, Is.Not.Null);
            Assert.That(shipment_status.gameObject.activeSelf, Is.True);
            Assert.That(
                shipment_status.GetComponentsInChildren<Image>(),
                Has.Length.EqualTo(ExportSystem.RequiredSuccessStreak));
            Assert.That(
                shipment_status.Find("Status").GetComponent<TMP_Text>().text,
                Does.Contain("연속 0회 성공"));
            Assert.That(shipment_status.Find("Failure"), Is.Not.Null);

            foreach (var row in card.GetComponentsInChildren<
                         ExportRequirementRowView>())
            {
                Assert.That(
                    row.transform.Find("Item Name")
                        .GetComponent<TMP_Text>().text,
                    Does.Not.Contain("분당"));
            }

            var manual_export = card.transform.Find("Time Group/Export");
            Assert.That(
                manual_export == null
                    || !manual_export.gameObject.activeSelf,
                Is.True);

            foreach (var requirement in
                     world.Exports.CurrentOrder.RequirementsPerMinute)
            {
                world.PlayerInventory.Remove(
                    requirement.ItemId,
                    int.MaxValue);
            }

            var ticks = world.Exports.CurrentOrder.ShipmentIntervalTicks
                * (world.Exports.CurrentOrder.MaximumFailedShipments - 1);

            for (var tick = 1; tick <= ticks; tick++)
                world.Exports.Tick(tick);

            var refresh = typeof(ExportGoalCardView).GetMethod(
                "Refresh",
                System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.NonPublic);
            refresh.Invoke(card, null);
            var failure = shipment_status.Find("Failure")
                .GetComponent<TMP_Text>();
            Assert.That(
                failure.text,
                Is.EqualTo(
                    $"실패 {world.Exports.FailedShipmentCount}/"
                    + world.Exports.CurrentOrder.MaximumFailedShipments));
            var apply_warning = typeof(ExportGoalCardView).GetMethod(
                "ApplyFailureWarningPulse",
                System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.NonPublic);
            apply_warning.Invoke(card, new object[] { 0f });
            var first_warning_color = failure.color;
            apply_warning.Invoke(
                card,
                new object[] { Mathf.PI / 2f / 7f });
            Assert.That(failure.color, Is.Not.EqualTo(first_warning_color));

            Object.DestroyImmediate(hud);
            Object.DestroyImmediate(runner_object);
        }

        [Test]
        public void TutorialOverlay_ShowsCompactCalloutAndWarehouseDiagram()
        {
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var card = hud.transform.Find("Export Goal Card");
            var research_button = hud.transform.Find("Research Button")
                .GetComponent<UiButtonView>();
            var overlay = TutorialOverlayView.Create(
                hud.transform,
                card.GetComponent<Image>().sprite,
                research_button);

            overlay.ShowCallout(
                "현재 목표를 확인하세요.",
                (RectTransform)card,
                new Vector2(360f, 0f),
                true);

            Assert.That(
                overlay.transform.Find("Callout/Message")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("현재 목표를 확인하세요."));
            Assert.That(
                overlay.transform.Find("Callout/Acknowledge").gameObject.activeSelf,
                Is.True);
            Assert.That(
                overlay.transform.Find("Callout")
                    .GetComponent<CanvasGroup>().blocksRaycasts,
                Is.True);
            Assert.That(
                overlay.transform.Find("Callout")
                    .GetComponent<CanvasGroup>().interactable,
                Is.True);

            overlay.ShowCenteredCallout("카메라를 움직이세요.", false, false);
            var centered_callout = overlay.transform.Find("Callout");
            Assert.That(
                ((RectTransform)centered_callout).anchoredPosition,
                Is.EqualTo(Vector2.zero));
            Assert.That(
                centered_callout.Find("Acknowledge")
                    .gameObject.activeSelf,
                Is.False);

            overlay.ShowCenteredCallout("카메라를 움직이세요.", true, false);
            Assert.That(
                centered_callout.Find("Acknowledge")
                    .gameObject.activeSelf,
                Is.True);

            overlay.HideCallout();
            Assert.That(
                overlay.transform.Find("Callout").gameObject.activeSelf,
                Is.True);
            Assert.That(
                overlay.transform.Find("Callout")
                    .GetComponent<CanvasGroup>().blocksRaycasts,
                Is.False);
            overlay.ShowCallout(
                "현재 목표를 확인하세요.",
                (RectTransform)card,
                new Vector2(360f, 0f),
                true);
            Assert.That(
                overlay.transform.Find("Callout")
                    .GetComponent<CanvasGroup>().blocksRaycasts,
                Is.True);

            overlay.ShowCelebration((RectTransform)card, "연구 완료");
            var completion = overlay.transform.Find("Completion Overlay");
            var completion_image = completion.GetComponent<Image>();
            Assert.That(completion.gameObject.activeSelf, Is.True);
            Assert.That(
                ((RectTransform)completion).sizeDelta,
                Is.EqualTo(((RectTransform)card).rect.size));
            Assert.That(
                (Color32)completion_image.color,
                Is.EqualTo(new Color32(0x22, 0x9D, 0x8F, 0xD8)));
            Assert.That(
                completion.Find("Message").GetComponent<TMP_Text>().text,
                Is.EqualTo("연구 완료"));

            card.GetComponent<ExportGoalCardView>().PrepareGoalReveal();

            foreach (Transform child in card)
            {
                Assert.That(
                    child.GetComponent<CanvasGroup>().alpha,
                    Is.Zero);
            }
            Assert.That(
                completion.Find("Message").GetComponent<TMP_Text>().color,
                Is.EqualTo(Color.white));
            Assert.That(
                completion_image.pixelsPerUnitMultiplier,
                Is.EqualTo(card.GetComponent<Image>()
                    .pixelsPerUnitMultiplier));

            overlay.ShowWarehouseExplanation();

            Assert.That(
                overlay.transform.Find("Warehouse Explanation").gameObject.activeSelf,
                Is.True);
            var diagram = overlay.transform.Find(
                "Warehouse Explanation/Panel/Diagram/World Render");
            Assert.That(diagram, Is.Not.Null);
            var catalog = Resources.Load<PrototypeTileVisualCatalog>(
                PrototypeTileVisualCatalog.ResourcePath);
            var diagram_renderer = diagram.GetComponent<
                TutorialWarehouseDiagramRenderer>();
            Assert.That(
                diagram_renderer.WarehouseSprite,
                Is.SameAs(catalog.GetBuilding("warehouse")));
            Assert.That(
                diagram_renderer.CargoSprite,
                Is.SameAs(catalog.GetItem("coal")));
            Assert.That(
                diagram_renderer.UsesWaterMaterial,
                Is.True);
            Assert.That(diagram_renderer.UsesSdfWaterRenderer, Is.True);
            Assert.That(diagram_renderer.WaterTileCount, Is.EqualTo(6));
            Assert.That(
                diagram_renderer.CameraOrthographicSize,
                Is.EqualTo(1.08f));
            Assert.That(diagram_renderer.CargoIconScale, Is.EqualTo(0.76f));
            Assert.That(
                diagram.GetComponent<RawImage>().texture,
                Is.TypeOf<RenderTexture>());
            Assert.That(
                overlay.transform.Find("Focus")
                    .GetComponent<TutorialFocusGraphic>(),
                Is.Not.Null);

            Object.DestroyImmediate(hud);
        }

        [Test]
        public void PlacementShortcutHint_UsesContextSpecificBottomMessage()
        {
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var rounded_sprite = hud.transform.Find("Export Goal Card")
                .GetComponent<Image>().sprite;
            var hint = PlacementShortcutHintView.Create(
                hud.transform,
                rounded_sprite);

            hint.ShowBuilding();

            var rect = (RectTransform)hint.transform;
            Assert.That(hint.IsVisible, Is.True);
            Assert.That(rect.anchorMin, Is.EqualTo(new Vector2(0.5f, 0f)));
            Assert.That(
                hint.transform.Find("Message").GetComponent<TMP_Text>().text,
                Is.EqualTo("R키를 눌러 회전 | Esc로 건설 취소"));
            Assert.That(rect.sizeDelta.x, Is.EqualTo(370f));

            hint.ShowVessel();

            Assert.That(
                hint.transform.Find("Message").GetComponent<TMP_Text>().text,
                Is.EqualTo("Esc로 배치 취소"));
            Assert.That(rect.sizeDelta.x, Is.EqualTo(210f));
            Assert.That(
                hint.GetComponent<CanvasGroup>().blocksRaycasts,
                Is.False);

            hint.Hide(true);
            Assert.That(hint.IsVisible, Is.False);
            Assert.That(hint.gameObject.activeSelf, Is.False);
            Object.DestroyImmediate(hud);
        }

        [Test]
        public void CommonPrefabs_UseSlicedRoundedSprite()
        {
            var rounded_sprite =
                AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);

            Assert.That(rounded_sprite, Is.Not.Null);

            foreach (var name in new[]
                     {
                         "UiPanel",
                         "UiButton",
                         "UiInputField",
                         "UiProgressBar"
                     })
            {
                var image = LoadPrefab(name).GetComponent<Image>();

                Assert.That(image.sprite, Is.SameAs(rounded_sprite), name);
                Assert.That(image.type, Is.EqualTo(Image.Type.Sliced), name);
                Assert.That(image.pixelsPerUnitMultiplier, Is.GreaterThan(0f), name);
            }
        }

        [Test]
        public void ExportRequirementRow_IsTopAnchored()
        {
            var row = (RectTransform)LoadPrefab("ExportRequirementRow").transform;

            Assert.That(row.anchorMin, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(row.anchorMax, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(row.pivot, Is.EqualTo(new Vector2(0f, 1f)));
        }

        [Test]
        public void ProgressBar_ClampsFillAmount()
        {
            var instance = Object.Instantiate(LoadPrefab("UiProgressBar"));
            var progress = instance.GetComponent<UiProgressBar>();

            progress.SetProgress(2f);
            Assert.That(progress.Progress, Is.EqualTo(1f));

            progress.SetProgress(-1f);
            Assert.That(progress.Progress, Is.Zero);

            Object.DestroyImmediate(instance);
        }

        [Test]
        public void ProgressBar_CanApplyValueImmediately()
        {
            var instance = Object.Instantiate(LoadPrefab("UiProgressBar"));
            var progress = instance.GetComponent<UiProgressBar>();
            var fill = (RectTransform)instance.transform.Find("Fill");
            progress.SetProgress(1f);

            progress.SetProgress(0.25f, false);

            Assert.That(progress.Progress, Is.EqualTo(0.25f));
            Assert.That(fill.anchorMax.x, Is.EqualTo(0.25f));

            Object.DestroyImmediate(instance);
        }

        [Test]
        public void CargoRuleRow_BuildsUnloadRuleFromSingleTarget()
        {
            var instance = Object.Instantiate(LoadPrefab("CargoRuleEditorRow"));
            var row = instance.GetComponent<CargoRuleEditorRowView>();
            var item = new ItemDefinition("copper_ore", "구리 원석");
            var source = new CargoRule(
                item.Id,
                CargoOperation.Unload,
                2);

            var policy = new PortCargoPolicy(
                item.Id,
                CargoOperationAvailability.LoadAndUnload,
                CargoOperation.Unload);
            row.BindItem(item, policy, source, 10);
            var result = row.BuildRule();

            Assert.That(result.ItemId, Is.EqualTo(item.Id));
            Assert.That(result.Operation, Is.EqualTo(CargoOperation.Unload));
            Assert.That(result.MaximumTransfer, Is.EqualTo(2));
            Assert.That(
                instance.transform.Find("Item Name")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("구리 원석을"));
            Assert.That(
                instance.transform.Find("Target Slider")
                    .GetComponent<Slider>().value,
                Is.EqualTo(2));
            Assert.That(
                instance.transform.Find("Target Label")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("2"));
            Assert.That(
                instance.transform.Find("Operation/Label")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("하적"));
            Assert.That(
                instance.transform.Find("Operation")
                    .GetComponent<Image>().color,
                Is.EqualTo(PrototypeUiPalette.Coral));
            Assert.That(
                instance.GetComponentInChildren<ItemIconView>().Image.sprite,
                Is.Not.Null);
            Assert.That(
                instance.transform.Find("Item Badge/Operation/Sign")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("-"));

            Object.DestroyImmediate(instance);
        }

        [Test]
        public void CargoRuleRow_BuildsLoadRuleFromSingleTarget()
        {
            var instance = Object.Instantiate(LoadPrefab("CargoRuleEditorRow"));
            var row = instance.GetComponent<CargoRuleEditorRowView>();
            var item = new ItemDefinition("refined_copper", "제련 구리");
            var source = new CargoRule(
                item.Id,
                CargoOperation.Load,
                7);

            var policy = new PortCargoPolicy(
                item.Id,
                CargoOperationAvailability.Load,
                CargoOperation.Load);
            row.BindItem(item, policy, source, 7);
            var result = row.BuildRule();

            Assert.That(result.Operation, Is.EqualTo(CargoOperation.Load));
            Assert.That(result.MaximumTransfer, Is.EqualTo(7));
            Assert.That(
                instance.transform.Find("Item Name")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("제련 구리를"));
            Assert.That(
                instance.transform.Find("Target Slider")
                    .GetComponent<Slider>().value,
                Is.EqualTo(7));
            Assert.That(
                instance.transform.Find("Target Label")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("모두"));
            Assert.That(
                instance.transform.Find("Operation/Label")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("선적"));
            Assert.That(
                instance.transform.Find("Operation")
                    .GetComponent<Image>().color,
                Is.EqualTo(PrototypeUiPalette.Teal));
            Assert.That(
                instance.transform.Find("Operation")
                    .GetComponent<Button>().interactable,
                Is.False);

            Object.DestroyImmediate(instance);
        }

        [Test]
        public void CargoRuleRow_BuildsAllItemsRuleWithoutItemBadge()
        {
            var instance = Object.Instantiate(
                LoadPrefab("CargoRuleEditorRow"));
            var row = instance.GetComponent<CargoRuleEditorRowView>();

            row.BindAllItems(
                CargoRule.AllItems(CargoOperation.Unload, 12),
                12,
                true);
            var result = row.BuildRule();

            Assert.That(result.AppliesToAllItems, Is.True);
            Assert.That(result.Operation, Is.EqualTo(CargoOperation.Unload));
            Assert.That(result.MaximumTransfer, Is.EqualTo(12));
            Assert.That(
                instance.transform.Find("Item Name")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("모든 아이템을"));
            Assert.That(
                instance.transform.Find("Item Badge").gameObject.activeSelf,
                Is.False);
            Assert.That(
                instance.transform.Find("Remove")
                    .GetComponent<UiButtonView>(),
                Is.Not.Null);

            Object.DestroyImmediate(instance);
        }

        [Test]
        public void CargoRuleModal_RejectsAllItemsAndSpecificRuleConflict()
        {
            var world = PrototypeWorldFactory.Create();
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var state = new PrototypeUiState();
            var route = CreateTestRoute(world);
            var port = CreateAllItemsPort(world, route.Tiles[0]);
            var call = new RoutePortCall(
                route,
                port,
                new[]
                {
                    CargoRule.AllItems(CargoOperation.Unload, 20)
                });
            world.GameState.AddPortCall(call);
            var modal = hud.transform.Find("Cargo Rule Modal")
                .GetComponent<CargoRuleModalView>();
            modal.Initialize(world, state);

            modal.Open(call);
            var choices = modal.GetComponentsInChildren<CargoRuleChoiceView>();
            Assert.That(
                choices,
                Has.Length.EqualTo(port.CargoPolicies.Count + 1));
            Assert.That(choices[0].Button.Button.interactable, Is.False);
            choices[1].Button.Button.onClick.Invoke();

            Assert.That(modal.VisibleRuleCount, Is.EqualTo(1));
            Assert.That(
                hud.transform.Find("Cargo Rule Modal/Modal Panel/Status")
                    .GetComponent<TMP_Text>().text,
                Does.Contain("함께 사용할 수 없습니다"));

            modal.GetComponentInChildren<CargoRuleEditorRowView>()
                .transform.Find("Remove")
                .GetComponent<UiButtonView>().Button.onClick.Invoke();

            Assert.That(modal.VisibleRuleCount, Is.Zero);

            Object.DestroyImmediate(hud);
        }

        [Test]
        public void CargoRuleModal_OffersAllItemsForEveryPort()
        {
            var world = PrototypeWorldFactory.Create();
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var state = new PrototypeUiState();
            var route = CreateTestRoute(world);
            var item = world.Items[0];
            var port = new PortState(
                "mine-port",
                route.Tiles[0],
                new Inventory(100),
                new[]
                {
                    new PortCargoPolicy(
                        item.Id,
                        CargoOperationAvailability.Load,
                        CargoOperation.Load)
                });
            var call = new RoutePortCall(
                route,
                port,
                new CargoRule[0]);
            world.GameState.AddPortCall(call);
            var modal = hud.transform.Find("Cargo Rule Modal")
                .GetComponent<CargoRuleModalView>();
            modal.Initialize(world, state);

            modal.Open(call);
            var choices = modal.GetComponentsInChildren<CargoRuleChoiceView>();
            choices[0].Button.Button.onClick.Invoke();

            Assert.That(modal.VisibleChoiceCount, Is.EqualTo(2));
            Assert.That(modal.VisibleRuleCount, Is.EqualTo(1));
            Assert.That(
                modal.GetComponentInChildren<CargoRuleEditorRowView>()
                    .BuildRule().AppliesToAllItems,
                Is.True);

            Object.DestroyImmediate(hud);
        }

        [Test]
        public void RoutePortTooltip_SummarizesAllItemsRuleAsAllIcon()
        {
            var world = PrototypeWorldFactory.Create();
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var route = CreateTestRoute(world);
            var port = CreateAllItemsPort(world, route.Tiles[0]);
            var call = new RoutePortCall(
                route,
                port,
                new[]
                {
                    CargoRule.AllItems(CargoOperation.Unload, 20)
                });
            var tooltip = hud.transform.Find("Route Port Tooltip")
                .GetComponent<RoutePortTooltipView>();
            tooltip.Initialize();

            tooltip.Show(call, 20, Vector2.zero);

            Assert.That(
                tooltip.VisibleRowCount,
                Is.EqualTo(1));
            var rows = tooltip.GetComponentsInChildren<
                RoutePortTooltipRowView>();
            Assert.That(rows, Has.Length.EqualTo(1));

            foreach (var row in rows)
            {
                Assert.That(
                    row.transform.Find("Item Icon")
                        .GetComponent<ItemIconView>().Image.enabled,
                    Is.False);
                Assert.That(
                    row.transform.Find("Item Icon/All Items Icon/Label")
                        .GetComponent<TMP_Text>().text,
                    Is.EqualTo("ALL"));
                Assert.That(
                    row.transform.Find("Operation Badge/Operation")
                        .GetComponent<TMP_Text>().text,
                    Is.EqualTo("하적"));
                Assert.That(
                    row.transform.Find("Operation Badge")
                        .GetComponent<Image>().color,
                    Is.EqualTo(PrototypeUiPalette.Coral));
                Assert.That(
                    row.transform.Find("Operation Badge/Operation")
                        .GetComponent<TMP_Text>().color,
                    Is.EqualTo(Color.white));
            }

            Object.DestroyImmediate(hud);
        }

        [Test]
        public void WorldInventoryTooltip_UsesThreeColumnVariableHeightGrid()
        {
            var world = PrototypeWorldFactory.Create();
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var tooltip = hud.transform.Find("World Inventory Tooltip")
                .GetComponent<WorldInventoryTooltipView>();
            var inventory = new Inventory(100);
            var definitions = new List<ItemDefinition>(world.Items)
            {
                new("test_item", "테스트")
            };

            foreach (var definition in definitions)
                inventory.Add(definition.Id, 2);

            tooltip.Initialize();
            tooltip.Show(inventory, definitions, Vector2.zero);

            Assert.That(tooltip.VisibleItemCount, Is.EqualTo(4));
            Assert.That(
                ((RectTransform)tooltip.transform).sizeDelta.y,
                Is.EqualTo(68f));
            var items = tooltip.GetComponentsInChildren<
                InventoryTooltipItemView>();
            Assert.That(items, Has.Length.EqualTo(4));
            Assert.That(
                ((RectTransform)items[3].transform).anchoredPosition.y,
                Is.LessThan(((RectTransform)items[0].transform)
                    .anchoredPosition.y));

            Object.DestroyImmediate(hud);
        }

        [Test]
        public void BuildingCard_BindsCatalogDefinition()
        {
            var instance = Object.Instantiate(LoadPrefab("BuildingCard"));
            var card = instance.GetComponent<BuildingCardView>();
            var costs = new[]
            {
                new ItemAmount(new DefinitionId("copper_ore"), 4),
                new ItemAmount(new DefinitionId("coal"), 2)
            };
            var definition = new BuildingPlacementDefinition(
                "warehouse",
                "창고",
                BuildingCategory.Logistics,
                2,
                1,
                SurfaceType.Land,
                new BuildingPortDefinition[0],
                costs);

            card.Bind(definition, true, _ => { });

            Assert.That(card.Definition, Is.SameAs(definition));
            Assert.That(
                instance.transform.Find("Building Name").GetComponent<TMP_Text>().text,
                Is.EqualTo("창고"));
            Assert.That(instance.transform.Find("Category Color"), Is.Null);
            Assert.That(
                instance.transform.Find("Building Icon")
                    .GetComponent<Image>().sprite,
                Is.SameAs(Resources.Load<PrototypeTileVisualCatalog>(
                    PrototypeTileVisualCatalog.ResourcePath)
                    .GetBuilding("warehouse")));
            var cost_root = instance.transform.Find("Construction Costs");
            var cost_views =
                cost_root.GetComponentsInChildren<BuildingCostView>();
            Assert.That(cost_views, Has.Length.EqualTo(2));
            Assert.That(
                cost_views[0].ItemIcon.Image.sprite,
                Is.Not.Null);
            Assert.That(cost_views[0].Amount.text, Is.EqualTo("4"));
            Assert.That(
                cost_views[1].ItemIcon.Image.sprite,
                Is.Not.Null);
            Assert.That(cost_views[1].Amount.text, Is.EqualTo("2"));
            Assert.That(
                cost_root.GetComponentsInChildren<TMP_Text>(),
                Has.All.Matches<TMP_Text>(text =>
                    text.text == "4" || text.text == "2"));
            Assert.That(instance.GetComponent<UiButtonView>(), Is.Not.Null);

            Object.DestroyImmediate(instance);
        }

        [Test]
        public void BuildingDetailPanel_ShowsSpriteDescriptionAndOwnedCosts()
        {
            var world = PrototypeWorldFactory.Create();
            var world_root = new GameObject("Building Detail World");
            var world_view =
                world_root.AddComponent<PrototypeWorldView>();
            world_view.Initialize(world);
            var instance = Object.Instantiate(
                LoadPrefab("BuildingDetailPanel"));
            var panel = instance.GetComponent<BuildingDetailPanelView>();
            BuildingPlacementDefinition definition = null;

            foreach (var candidate in world.GameState.BuildingDefinitions)
            {
                if (candidate.Id.Value == "smelter")
                {
                    definition = candidate;
                    break;
                }
            }

            panel.Initialize(world, world_view);
            panel.Show(definition);

            Assert.That(panel.IsVisible, Is.True);
            Assert.That(
                instance.transform.Find("Building Sprite")
                    .GetComponent<Image>().sprite,
                Is.Not.Null);
            Assert.That(
                instance.transform.Find("Building Name")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("제련소"));
            Assert.That(
                instance.transform.Find("Description")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo(definition.Description));
            var cost_views = instance
                .transform.Find("Construction Costs")
                .GetComponentsInChildren<BuildingDetailCostView>();
            Assert.That(
                cost_views,
                Has.Length.EqualTo(definition.ConstructionCost.Count));

            for (var index = 0; index < cost_views.Length; index++)
            {
                var cost = definition.ConstructionCost[index];
                Assert.That(
                    cost_views[index].Amount.text,
                    Is.EqualTo(
                        $"{world.PlayerInventory.GetQuantity(cost.ItemId)}"
                        + $" / {cost.Amount}"));
            }

            var first_cost = definition.ConstructionCost[0];
            world.PlayerInventory.Add(first_cost.ItemId, first_cost.Amount);
            typeof(BuildingDetailPanelView)
                .GetMethod(
                    "LateUpdate",
                    System.Reflection.BindingFlags.Instance
                        | System.Reflection.BindingFlags.NonPublic)
                .Invoke(panel, null);
            Assert.That(
                cost_views[0].Amount.text,
                Is.EqualTo(
                    $"{world.PlayerInventory.GetQuantity(first_cost.ItemId)}"
                    + $" / {first_cost.Amount}"));

            Object.DestroyImmediate(instance);
            Object.DestroyImmediate(world_root);
        }

        [Test]
        public void BuildPanel_SelectedCardAndCancelTogglePlacement()
        {
            var world = PrototypeWorldFactory.Create();
            var world_root = new GameObject("Build Panel World");
            var world_view =
                world_root.AddComponent<PrototypeWorldView>();
            world_view.Initialize(world);
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var panel = hud.transform.Find("Edit Panel/Building Content")
                .GetComponent<BuildPanelView>();
            var state = new PrototypeUiState();
            state.SetMode(PrototypeUiMode.Edit);
            state.SetEditTab(PrototypeEditTab.Resource);

            panel.Initialize(world, world_view, state);
            var card = hud.transform
                .Find("Edit Panel/Building Content/Building Grid")
                .GetComponentInChildren<BuildingCardView>();

            card.GetComponent<UiButtonView>().Button.onClick.Invoke();
            Assert.That(state.SelectedBuilding, Is.SameAs(card.Definition));
            Assert.That(
                hud.transform.Find(
                    "Edit Panel/Building Content/Building Detail Panel")
                    .GetComponent<BuildingDetailPanelView>().IsVisible,
                Is.True);

            card = hud.transform
                .Find("Edit Panel/Building Content/Building Grid")
                .GetComponentInChildren<BuildingCardView>();
            card.GetComponent<UiButtonView>().Button.onClick.Invoke();
            Assert.That(state.SelectedBuilding, Is.Null);

            card = hud.transform
                .Find("Edit Panel/Building Content/Building Grid")
                .GetComponentInChildren<BuildingCardView>();
            card.GetComponent<UiButtonView>().Button.onClick.Invoke();
            panel.CancelSelection();
            Assert.That(state.SelectedBuilding, Is.Null);

            Object.DestroyImmediate(hud);
            Object.DestroyImmediate(world_root);
        }

        [Test]
        public void EditPanel_TabsSwapRouteAndBuildingContents()
        {
            var world = PrototypeWorldFactory.Create();
            var world_root = new GameObject("Edit Panel World");
            var world_view =
                world_root.AddComponent<PrototypeWorldView>();
            world_view.Initialize(world);
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var state = new PrototypeUiState();
            state.SetMode(PrototypeUiMode.Edit);
            var edit_panel = hud.transform.Find("Edit Panel");
            var build_panel = edit_panel.Find("Building Content")
                .GetComponent<BuildPanelView>();
            build_panel.Initialize(world, world_view, state);
            edit_panel.GetComponent<EditPanelView>().Initialize(state);
            var route_visibility = edit_panel.Find("Route Content")
                .GetComponent<UiAnimatedVisibility>();
            var building_visibility = edit_panel.Find("Building Content")
                .GetComponent<UiAnimatedVisibility>();

            Assert.That(route_visibility.IsVisible, Is.True);
            Assert.That(building_visibility.IsVisible, Is.False);

            edit_panel.Find("Resource Tab")
                .GetComponent<UiButtonView>()
                .Button.onClick.Invoke();

            Assert.That(state.EditTab, Is.EqualTo(PrototypeEditTab.Resource));
            Assert.That(route_visibility.IsVisible, Is.False);
            Assert.That(building_visibility.IsVisible, Is.True);
            Assert.That(
                edit_panel.Find("Building Content/Building Grid")
                    .GetComponentsInChildren<BuildingCardView>().Length,
                Is.GreaterThan(0));

            Object.DestroyImmediate(hud);
            Object.DestroyImmediate(world_root);
        }

        [Test]
        public void RouteResetFlow_KeepsSelectionAndShowsReplacementWarning()
        {
            var world = PrototypeWorldFactory.Create();
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var state = new PrototypeUiState();
            state.SetMode(PrototypeUiMode.Edit);
            var route = CreateTestRoute(world);
            state.SelectRoute(route);
            var mode_rail = hud.transform.Find("Mode Rail")
                .GetComponent<ModeRailView>();
            var route_panel = hud.transform.Find("Edit Panel/Route Content")
                .GetComponent<RoutePanelView>();
            DefinitionId? draft_route_id = null;
            mode_rail.Initialize(state);
            route_panel.Initialize(world, state);
            route_panel.DraftStarted += id => draft_route_id = id;

            route_panel.BeginReset(route);

            Assert.That(route_panel.IsCreating, Is.True);
            Assert.That(state.SelectedRoute, Is.SameAs(route));
            Assert.That(draft_route_id, Is.EqualTo(route.Id));
            Assert.That(
                hud.transform.Find("Route Draft Panel/Instruction")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("현재 경로로 기존 경로가 대체됩니다"));
            Assert.That(
                hud.transform.Find("Route Draft Panel/Create Route/Label")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("경로 교체"));

            hud.transform.Find("Route Draft Panel/Cancel")
                .GetComponent<UiButtonView>().Button.onClick.Invoke();

            Assert.That(route_panel.IsCreating, Is.False);
            Assert.That(state.SelectedRoute, Is.SameAs(route));

            Object.DestroyImmediate(hud);
        }

        [Test]
        public void RoutePanel_RequestsResetForSelectedRoute()
        {
            var world = PrototypeWorldFactory.Create();
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var state = new PrototypeUiState();
            state.SetMode(PrototypeUiMode.Edit);
            var route = CreateTestRoute(world);
            state.SelectRoute(route);
            var route_panel = hud.transform.Find("Edit Panel/Route Content")
                .GetComponent<RoutePanelView>();
            RouteDefinition requested = null;
            route_panel.ResetRouteRequested += value => requested = value;
            route_panel.Initialize(world, state);

            hud.transform.Find(
                    "Edit Panel/Route Content/Selected Route Actions/Reset Route")
                .GetComponent<UiButtonView>().Button.onClick.Invoke();

            Assert.That(requested, Is.SameAs(route));

            Object.DestroyImmediate(hud);
        }

        [Test]
        public void VesselPurchasePanel_ShowsDataDrivenCatalogAndDetail()
        {
            var world = PrototypeWorldFactory.Create();
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var panel = hud.transform.Find("Vessel Purchase Panel")
                .GetComponent<VesselPurchasePanelView>();
            panel.Initialize(world);
            var route = CreateTestRoute(world);

            panel.Open(route);

            Assert.That(panel.IsVisible, Is.True);
            Assert.That(
                hud.transform.Find("Vessel Purchase Panel/Category Tabs")
                    .childCount,
                Is.EqualTo(1));
            var card = hud.transform
                .Find("Vessel Purchase Panel/Vessel Grid")
                .GetComponentInChildren<VesselPurchaseCardView>();
            Assert.That(card.Definition.DisplayName, Is.EqualTo("일반 선박"));
            Assert.That(card.transform.Find("Category Color"), Is.Null);
            Assert.That(
                panel.FindPurchaseCard(new DefinitionId("general_vessel")),
                Is.SameAs((RectTransform)card.transform));

            card.GetComponent<UiButtonView>().Button.onClick.Invoke();

            Assert.That(
                panel.SelectedPurchase.DisplayName,
                Is.EqualTo("일반 선박"));
            Assert.That(
                hud.transform
                    .Find(
                        "Vessel Purchase Panel/Vessel Detail Panel")
                    .GetComponent<VesselDetailPanelView>()
                    .IsVisible,
                Is.True);

            Object.DestroyImmediate(hud);
        }

        [Test]
        public void HudPrefab_UsesTopLeftCardAndCommonNestedPrefabs()
        {
            var hud = LoadPrefab("PrototypeHud");
            var card = hud.transform.Find("Export Goal Card");
            var play_pause = card.Find("Time Group/Play Pause");
            var time_progress = card.Find("Time Group/Time Progress");
            var requirements = (RectTransform)card.Find("Requirements");
            var mode_rail = hud.transform.Find("Mode Rail");
            var edit_panel = hud.transform.Find("Edit Panel");
            var route_panel = edit_panel.Find("Route Content");
            var route_name_modal = hud.transform.Find("Route Name Modal");
            var route_draft_panel = hud.transform.Find("Route Draft Panel");
            var selected_actions =
                route_panel.Find("Selected Route Actions");
            var port_tooltip = hud.transform.Find("Route Port Tooltip");
            var cargo_modal = hud.transform.Find("Cargo Rule Modal");
            var build_panel = edit_panel.Find("Building Content");
            var building_detail =
                build_panel.Find("Building Detail Panel");
            var vessel_purchase_panel =
                hud.transform.Find("Vessel Purchase Panel");
            var vessel_detail =
                vessel_purchase_panel.Find("Vessel Detail Panel");
            var research_button = hud.transform.Find("Research Button");
            var research_screen = hud.transform.Find("Research Screen");
            var vessel_destroy_confirmation = hud.transform.Find(
                "Vessel Destroy Confirmation");
            var card_rect = (RectTransform)card;
            var edit_rect = (RectTransform)edit_panel;

            Assert.That(card_rect.anchorMin, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(card_rect.anchorMax, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(card_rect.sizeDelta, Is.EqualTo(new Vector2(390f, 342f)));
            Assert.That(card.Find("Title"), Is.Null);
            Assert.That(card.Find("Order Subtitle"), Is.Not.Null);
            Assert.That(card.Find("Order Badge"), Is.Not.Null);
            Assert.That(card.Find("Expand Requirements"), Is.Not.Null);
            Assert.That(card.Find("Time Group"), Is.Not.Null);
            Assert.That(requirements.pivot, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(PrefabUtility.IsAnyPrefabInstanceRoot(card.gameObject), Is.True);
            Assert.That(card.Find("Time Group/Pause"), Is.Null);
            Assert.That(card.Find("Time Group/Play"), Is.Null);
            Assert.That(
                PrefabUtility.IsAnyPrefabInstanceRoot(play_pause.gameObject),
                Is.True);
            Assert.That(
                PrefabUtility.IsAnyPrefabInstanceRoot(time_progress.gameObject),
                Is.True);
            Assert.That(mode_rail.GetComponent<ModeRailView>(), Is.Not.Null);
            Assert.That(
                mode_rail.GetComponent<UiAnimatedVisibility>(),
                Is.Not.Null);
            Assert.That(hud.transform.Find("Mode Caption"), Is.Null);
            Assert.That(card.GetSiblingIndex(), Is.GreaterThan(mode_rail.GetSiblingIndex()));
            Assert.That(edit_panel.GetComponent<EditPanelView>(), Is.Not.Null);
            Assert.That(edit_rect.anchorMin, Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(edit_rect.anchorMax, Is.EqualTo(new Vector2(1f, 1f)));
            Assert.That(
                edit_panel.GetComponent<UiAnimatedVisibility>(),
                Is.Not.Null);
            Assert.That(edit_panel.Find("Routes Tab"), Is.Not.Null);
            Assert.That(edit_panel.Find("Resource Tab"), Is.Not.Null);
            Assert.That(edit_panel.Find("Production Tab"), Is.Not.Null);
            Assert.That(edit_panel.Find("Logistics Tab"), Is.Not.Null);
            Assert.That(route_panel.GetComponent<RoutePanelView>(), Is.Not.Null);
            Assert.That(
                route_panel.GetComponent<UiAnimatedVisibility>(),
                Is.Not.Null);
            Assert.That(
                route_panel.Find("Route Search").GetComponent<UiInputFieldView>(),
                Is.Not.Null);
            Assert.That(route_panel.Find("Route Draft Controls"), Is.Null);
            Assert.That(
                route_name_modal.GetComponent<RouteNameModalView>(),
                Is.Not.Null);
            Assert.That(
                route_name_modal.GetComponent<UiAnimatedVisibility>(),
                Is.Not.Null);
            Assert.That(
                route_name_modal.Find("Modal Panel/Route Name")
                    .GetComponent<UiInputFieldView>(),
                Is.Not.Null);
            Assert.That(
                route_draft_panel.GetComponent<RouteDraftPanelView>(),
                Is.Not.Null);
            Assert.That(
                route_draft_panel.GetComponent<UiAnimatedVisibility>(),
                Is.Not.Null);
            var draft_rect = (RectTransform)route_draft_panel;
            Assert.That(
                draft_rect.anchorMin,
                Is.EqualTo(new Vector2(0.5f, 0f)));
            Assert.That(draft_rect.anchorMax, Is.EqualTo(draft_rect.anchorMin));
            Assert.That(
                draft_rect.anchoredPosition.y,
                Is.EqualTo(48f));
            Assert.That(draft_rect.sizeDelta.y, Is.EqualTo(96f));
            Assert.That(route_draft_panel.Find("Status"), Is.Null);
            Assert.That(
                route_draft_panel.Find("Instruction")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("경로로 설정할 수로를 클릭하세요"));
            Assert.That(
                route_draft_panel.Find("Undo Hint")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("Z: 한 칸 되돌리기"));
            Assert.That(
                route_draft_panel.Find("Route Length")
                    .GetComponent<TMP_Text>().text,
                Does.StartWith("왕복"));
            var draft_panel_instance = Object.Instantiate(
                route_draft_panel.gameObject);
            var draft_panel_view = draft_panel_instance
                .GetComponent<RouteDraftPanelView>();
            draft_panel_view.Initialize();
            draft_panel_view.SetProgress(2, 9, false);
            Assert.That(
                draft_panel_instance.transform.Find("Create Route")
                    .GetComponent<Button>().interactable,
                Is.True);
            draft_panel_view.SetProgress(32, int.MaxValue, false);
            Assert.That(
                draft_panel_instance.transform.Find("Route Length")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo("왕복 32칸 / 제한 없음"));
            Object.DestroyImmediate(draft_panel_instance);
            Assert.That(hud.transform.Find("Route Stop Panel"), Is.Null);
            Assert.That(selected_actions, Is.Not.Null);
            Assert.That(
                selected_actions.Find("Add Vessel")
                    .GetComponent<UiButtonView>(),
                Is.Not.Null);
            Assert.That(
                selected_actions.Find("Delete Route")
                    .GetComponent<UiButtonView>(),
                Is.Not.Null);
            Assert.That(
                selected_actions.Find("Reset Route")
                    .GetComponent<UiButtonView>(),
                Is.Not.Null);
            Assert.That(
                port_tooltip.GetComponent<RoutePortTooltipView>(),
                Is.Not.Null);
            Assert.That(
                hud.transform.Find("Vessel Route Modal")
                    .GetComponent<VesselRouteModalView>(),
                Is.Not.Null);
            Assert.That(
                cargo_modal.GetComponent<CargoRuleModalView>(),
                Is.Not.Null);
            Assert.That(
                cargo_modal.GetComponent<UiAnimatedVisibility>(),
                Is.Not.Null);
            Assert.That(build_panel.GetComponent<BuildPanelView>(), Is.Not.Null);
            Assert.That(
                build_panel.GetComponent<UiAnimatedVisibility>(),
                Is.Not.Null);
            Assert.That(
                building_detail.GetComponent<BuildingDetailPanelView>(),
                Is.Not.Null);
            Assert.That(
                building_detail.GetComponent<UiAnimatedVisibility>(),
                Is.Not.Null);
            Assert.That(
                vessel_purchase_panel.GetComponent<VesselPurchasePanelView>(),
                Is.Not.Null);
            Assert.That(
                vessel_purchase_panel.GetComponent<UiAnimatedVisibility>(),
                Is.Not.Null);
            Assert.That(
                vessel_detail.GetComponent<VesselDetailPanelView>(),
                Is.Not.Null);
            Assert.That(
                vessel_detail.GetComponent<UiAnimatedVisibility>(),
                Is.Not.Null);
            var detail_visibility = new SerializedObject(
                building_detail.GetComponent<UiAnimatedVisibility>());
            Assert.That(
                detail_visibility.FindProperty("distance").floatValue,
                Is.EqualTo(180f));
            Assert.That(
                ((RectTransform)building_detail).anchorMin,
                Is.EqualTo(new Vector2(0.5f, 0f)));
            Assert.That(
                PrefabUtility.IsAnyPrefabInstanceRoot(
                    building_detail.gameObject),
                Is.True);
            Assert.That(
                research_button.GetComponent<UiButtonView>(),
                Is.Not.Null);
            Assert.That(
                ((RectTransform)research_button).anchorMin,
                Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(
                ((RectTransform)research_button).anchoredPosition,
                Is.EqualTo(new Vector2(420f, -18f)));
            Assert.That(
                ((RectTransform)research_button).sizeDelta,
                Is.EqualTo(new Vector2(76f, 38f)));
            Assert.That(
                research_button.GetSiblingIndex(),
                Is.GreaterThan(edit_panel.GetSiblingIndex()));
            Assert.That(
                research_screen.GetComponent<ResearchScreenView>(),
                Is.Not.Null);
            Assert.That(
                research_screen.Find("Tree Viewport")
                    .GetComponent<ResearchTreeView>(),
                Is.Not.Null);
            Assert.That(
                research_screen.Find("Tree Viewport")
                    .GetComponent<ResearchTreePanZoom>(),
                Is.Not.Null);
            Assert.That(
                research_screen.Find("Research Node Tooltip")
                    .GetComponent<ResearchNodeTooltipView>(),
                Is.Not.Null);
            Assert.That(research_screen.gameObject.activeSelf, Is.False);
            Assert.That(
                vessel_destroy_confirmation
                    .GetComponent<VesselDestroyConfirmationView>(),
                Is.Not.Null);
            Assert.That(
                vessel_destroy_confirmation.Find("Modal Panel/Warning")
                    .GetComponent<TMP_Text>().text,
                Is.EqualTo(
                    "선박 건설에 사용된 비용이 환불되지 않습니다.\n"
                    + "계속할까요?"));
            Assert.That(
                vessel_destroy_confirmation.Find("Modal Panel/Vessel Name"),
                Is.Null);
        }

        [Test]
        public void ResearchScreen_PausesAndRevealsDirectSuccessors()
        {
            var world = PrototypeWorldFactory.Create();
            world.PlayerInventory.Add(new DefinitionId("copper_ore"), 50);
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var runner_object = new GameObject("Research Runner");
            var runner = runner_object.AddComponent<SimulationRunner>();
            var settings = AssetDatabase.LoadAssetAtPath<SimulationSettings>(
                "Assets/Game/Prototype/SimulationSettings.asset");
            var runner_data = new SerializedObject(runner);
            runner_data.FindProperty("settings").objectReferenceValue = settings;
            runner_data.ApplyModifiedPropertiesWithoutUndo();
            runner.Initialize(world.Systems);
            var screen = hud.transform.Find("Research Screen")
                .GetComponent<ResearchScreenView>();
            screen.Initialize(world, runner);

            screen.Open();

            Assert.That(screen.IsVisible, Is.True);
            Assert.That(runner.Clock.IsPaused, Is.True);
            var visible_before = 0;
            ResearchNodeView root = null;

            foreach (var node in screen.GetComponentsInChildren<
                         ResearchNodeView>(true))
            {
                if (node.gameObject.activeSelf)
                    visible_before++;

                if (node.Definition.Id.Value == "unlock_warehouse")
                    root = node;
            }

            Assert.That(visible_before, Is.EqualTo(1));
            Assert.That(root, Is.Not.Null);
            Assert.That(root.transform.Find("Costs").gameObject.activeSelf, Is.True);
            var tooltip = screen.GetComponentInChildren<
                ResearchNodeTooltipView>(true);
            root.OnPointerEnter(new PointerEventData(null)
            {
                position = Vector2.zero
            });
            Assert.That(tooltip.IsVisible, Is.True);
            Assert.That(tooltip.Definition, Is.SameAs(root.Definition));
            root.OnPointerExit(new PointerEventData(null));
            Assert.That(tooltip.IsVisible, Is.False);
            root.Button.onClick.Invoke();

            var visible_after = 0;
            ResearchNodeView smelter_node = null;
            var direct_successors = new List<ResearchDefinition>();

            foreach (var definition in world.Research.Catalog.Definitions)
            {
                if (HasPrerequisite(
                        definition,
                        root.Definition.Id))
                {
                    direct_successors.Add(definition);
                }
            }

            foreach (var node in screen.GetComponentsInChildren<
                         ResearchNodeView>(true))
            {
                if (node.gameObject.activeSelf)
                    visible_after++;

                if (node.Definition.Id.Value == "unlock_smelter")
                    smelter_node = node;
            }

            Assert.That(
                visible_after,
                Is.EqualTo(1 + direct_successors.Count));
            Assert.That(smelter_node, Is.Not.Null);
            Assert.That(
                ((RectTransform)smelter_node.transform).sizeDelta.y,
                Is.EqualTo(
                    102f
                    + Mathf.Max(1, smelter_node.Definition.Costs.Count)
                    * 24f));
            var smelter_costs = smelter_node.transform.Find("Costs");
            Assert.That(
                smelter_costs.childCount,
                Is.EqualTo(smelter_node.Definition.Costs.Count));

            if (smelter_costs.childCount > 1)
            {
                Assert.That(
                    ((RectTransform)smelter_costs.GetChild(1))
                        .anchoredPosition.y,
                    Is.EqualTo(-24f));
            }
            Assert.That(
                world.Research.Progress.IsCompleted(
                    new DefinitionId("unlock_warehouse")),
                Is.True);
            Assert.That(root.transform.Find("Costs").gameObject.activeSelf, Is.False);
            var connections = screen.GetComponentInChildren<
                ResearchConnectionGraphic>(true);
            Assert.That(
                connections.Segments,
                Has.Count.EqualTo(direct_successors.Count));
            var root_position = new Vector2(
                root.Definition.Position.X,
                root.Definition.Position.Y);

            for (var index = 0;
                 index < direct_successors.Count;
                 index++)
            {
                Assert.That(
                    connections.Segments[index].Start,
                    Is.EqualTo(root_position));
                Assert.That(
                    connections.Segments[index].End,
                    Is.EqualTo(new Vector2(
                        direct_successors[index].Position.X,
                        direct_successors[index].Position.Y)));
            }

            Assert.That(ResearchConnectionGraphic.LineWidth, Is.EqualTo(6f));

            screen.Close();
            Assert.That(runner.Clock.IsPaused, Is.False);

            Object.DestroyImmediate(hud);
            Object.DestroyImmediate(runner_object);
        }

        [Test]
        public void RouteSearch_PrefillsNewRouteNameModal()
        {
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var route_content = hud.transform.Find("Edit Panel/Route Content");
            var route_panel = route_content.GetComponent<RoutePanelView>();
            var search = route_content.Find("Route Search")
                .GetComponent<TMP_InputField>();
            var name_modal = hud.transform.Find("Route Name Modal")
                .GetComponent<RouteNameModalView>();
            route_panel.Initialize(
                PrototypeWorldFactory.Create(),
                new PrototypeUiState());

            search.text = "구리 장거리선";
            route_content.Find("Add Route")
                .GetComponent<UiButtonView>().Button.onClick.Invoke();

            Assert.That(name_modal.IsOpen, Is.True);
            Assert.That(
                hud.transform.Find("Route Name Modal/Modal Panel/Route Name")
                    .GetComponent<TMP_InputField>().text,
                Is.EqualTo("구리 장거리선"));

            Object.DestroyImmediate(hud);
        }

        [Test]
        public void RouteSearch_ShowsIconAndClearsWheneverRoutePanelReopens()
        {
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var route_content = hud.transform.Find("Edit Panel/Route Content");
            var route_panel = route_content.GetComponent<RoutePanelView>();
            var search = route_content.Find("Route Search")
                .GetComponent<TMP_InputField>();
            var state = new PrototypeUiState();
            route_panel.Initialize(PrototypeWorldFactory.Create(), state);

            Assert.That(
                search.transform.Find("Search Icon")
                    .GetComponent<SearchIconGraphic>(),
                Is.Not.Null);
            Assert.That(search.textViewport.offsetMin.x, Is.EqualTo(36f));

            search.text = "첫 검색";
            state.SetMode(PrototypeUiMode.Edit);
            Assert.That(search.text, Is.Empty);

            state.SetEditTab(PrototypeEditTab.Resource);
            search.text = "두 번째 검색";
            state.SetEditTab(PrototypeEditTab.Routes);
            Assert.That(search.text, Is.Empty);

            Object.DestroyImmediate(hud);
        }

        [Test]
        public void RouteDraftOverlay_ShowsStartLengthAndWorldErrorBubbles()
        {
            var world = PrototypeWorldFactory.Create();
            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var world_root = new GameObject("Draft Bubble World");
            var world_view = world_root.AddComponent<PrototypeWorldView>();
            world_view.Initialize(world);
            var camera_object = new GameObject("Draft Bubble Camera");
            camera_object.tag = "MainCamera";
            camera_object.transform.position = new Vector3(0f, 0f, -10f);
            var camera = camera_object.AddComponent<Camera>();
            camera.orthographic = true;
            var overlay = hud.GetComponent<RouteOverlayView>();
            overlay.Initialize(world, world_view, new PrototypeUiState());
            overlay.BeginDraft(new DefinitionId("bubble-test"));
            var tiles = new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0)
            };

            overlay.SetDraft(
                tiles,
                System.Array.Empty<PortState>(),
                false);

            var overlay_root = hud.transform.Find("Route Overlay");
            var start = overlay_root.Find("Draft Start Bubble");
            var length = overlay_root.Find("Draft Length Bubble");
            Assert.That(start.gameObject.activeSelf, Is.True);
            Assert.That(length.gameObject.activeSelf, Is.True);
            Assert.That(
                start.Find("Label").GetComponent<TMP_Text>().text,
                Is.EqualTo("시작"));
            Assert.That(
                length.Find("Label").GetComponent<TMP_Text>().text,
                Is.EqualTo("2/9"));

            overlay.ShowDraftError(
                tiles[1],
                "시작점으로 되돌아가 경로를 닫으세요.");

            var error_label = length.Find("Label").GetComponent<TMP_Text>();
            Assert.That(error_label.text, Does.Contain("시작점"));
            Assert.That(error_label.color, Is.EqualTo(PrototypeUiPalette.Coral));

            overlay.SetDraft(
                new[] { tiles[0] },
                System.Array.Empty<PortState>(),
                false);

            Assert.That(start.gameObject.activeSelf, Is.True);
            Assert.That(length.gameObject.activeSelf, Is.False);

            overlay.SetDraft(
                new[]
                {
                    tiles[0],
                    tiles[1],
                    new GridPosition(1, 1),
                    new GridPosition(0, 1)
                },
                System.Array.Empty<PortState>(),
                true);

            Assert.That(length.gameObject.activeSelf, Is.False);

            Object.DestroyImmediate(hud);
            Object.DestroyImmediate(world_root);
            Object.DestroyImmediate(camera_object);
        }

        [Test]
        public void RouteDraftOverlay_HidesUnlimitedLengthButShowsWorldError()
        {
            var world = PrototypeWorldFactory.Create();

            foreach (var item in world.Items)
                world.PlayerInventory.Add(item.Id, 1000);
            CompleteResearchWithPrerequisites(
                world,
                new DefinitionId("route_length_unlimited"));
            Assert.That(
                world.GameState.Progression.MaximumRouteLength,
                Is.EqualTo(int.MaxValue));

            var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
            var world_root = new GameObject("Unlimited Draft Bubble World");
            var world_view = world_root.AddComponent<PrototypeWorldView>();
            world_view.Initialize(world);
            var camera_object = new GameObject("Unlimited Draft Bubble Camera");
            camera_object.tag = "MainCamera";
            camera_object.transform.position = new Vector3(0f, 0f, -10f);
            var camera = camera_object.AddComponent<Camera>();
            camera.orthographic = true;
            var overlay = hud.GetComponent<RouteOverlayView>();
            overlay.Initialize(world, world_view, new PrototypeUiState());
            overlay.BeginDraft(new DefinitionId("unlimited-bubble-test"));
            var tiles = new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0)
            };

            overlay.SetDraft(
                tiles,
                System.Array.Empty<PortState>(),
                false);

            var overlay_root = hud.transform.Find("Route Overlay");
            var start = overlay_root.Find("Draft Start Bubble");
            var length = overlay_root.Find("Draft Length Bubble");
            Assert.That(start.gameObject.activeSelf, Is.True);
            Assert.That(length.gameObject.activeSelf, Is.False);

            overlay.ShowDraftError(tiles[1], "수로 타일이 아닙니다.");

            Assert.That(length.gameObject.activeSelf, Is.True);
            Assert.That(
                length.Find("Label").GetComponent<TMP_Text>().text,
                Does.Contain("수로"));

            Object.DestroyImmediate(hud);
            Object.DestroyImmediate(world_root);
            Object.DestroyImmediate(camera_object);
        }

        [Test]
        public void VesselDestroyWarning_AcknowledgesOnlyAfterConfirmation()
        {
            var had_value = PlayerPrefs.HasKey(
                VesselDestroyWarningState.PlayerPrefsKey);
            var previous_value = PlayerPrefs.GetInt(
                VesselDestroyWarningState.PlayerPrefsKey,
                0);

            try
            {
                PlayerPrefs.DeleteKey(VesselDestroyWarningState.PlayerPrefsKey);
                var hud = Object.Instantiate(LoadPrefab("PrototypeHud"));
                var modal = hud.transform.Find("Vessel Destroy Confirmation")
                    .GetComponent<VesselDestroyConfirmationView>();
                var vessel = CreateTestVessel(PrototypeWorldFactory.Create());
                VesselState confirmed = null;
                modal.Confirmed += value => confirmed = value;
                modal.Initialize();

                modal.Open(vessel);
                hud.transform.Find(
                        "Vessel Destroy Confirmation/Modal Panel/Cancel")
                    .GetComponent<UiButtonView>().Button.onClick.Invoke();

                Assert.That(VesselDestroyWarningState.IsAcknowledged, Is.False);
                Assert.That(confirmed, Is.Null);

                modal.Open(vessel);
                hud.transform.Find(
                        "Vessel Destroy Confirmation/Modal Panel/Confirm Destroy")
                    .GetComponent<UiButtonView>().Button.onClick.Invoke();

                Assert.That(VesselDestroyWarningState.IsAcknowledged, Is.True);
                Assert.That(confirmed, Is.SameAs(vessel));
                Object.DestroyImmediate(hud);
            }
            finally
            {
                if (had_value)
                {
                    PlayerPrefs.SetInt(
                        VesselDestroyWarningState.PlayerPrefsKey,
                        previous_value);
                }
                else
                {
                    PlayerPrefs.DeleteKey(
                        VesselDestroyWarningState.PlayerPrefsKey);
                }

                PlayerPrefs.Save();
            }
        }

        [Test]
        public void ExportGoalCardLayout_CollapsesToThreeAndExpandsDownward()
        {
            var collapsed = ExportGoalCardLayout.Calculate(5, false);
            var expanded = ExportGoalCardLayout.Calculate(5, true);

            Assert.That(collapsed.VisibleRequirementCount, Is.EqualTo(3));
            Assert.That(expanded.VisibleRequirementCount, Is.EqualTo(5));
            Assert.That(collapsed.CanExpand, Is.True);
            Assert.That(expanded.CardHeight, Is.GreaterThan(collapsed.CardHeight));
            Assert.That(expanded.CardHeight, Is.GreaterThan(410f));
        }

        [Test]
        public void ResearchGoalCardLayout_HidesDeadlineAndUsesCompactControls()
        {
            var export = ExportGoalCardLayout.Calculate(2, false, true);
            var research = ExportGoalCardLayout.Calculate(2, false, false);

            Assert.That(research.CardHeight, Is.LessThan(export.CardHeight));
            Assert.That(research.TimeGroupTop, Is.EqualTo(export.TimeGroupTop));
        }

        [Test]
        public void ExportRequirementRow_AlignsContentToItsTopEdge()
        {
            var row = LoadPrefab("ExportRequirementRow");
            var item_name = (RectTransform)row.transform.Find("Item Name");
            var item_icon = (RectTransform)row.transform.Find("Item Icon");
            var quantity = (RectTransform)row.transform.Find("Quantity");
            var progress = (RectTransform)row.transform.Find("Progress");

            Assert.That(item_icon.anchorMin, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(item_icon.anchorMax, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(item_icon.anchoredPosition, Is.EqualTo(Vector2.zero));
            Assert.That(item_name.anchorMin, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(item_name.anchorMax, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(item_name.anchoredPosition.y, Is.EqualTo(0f));
            Assert.That(quantity.anchorMin, Is.EqualTo(Vector2.one));
            Assert.That(quantity.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(quantity.anchoredPosition.y, Is.EqualTo(0f));
            Assert.That(progress.anchorMin, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(progress.anchorMax, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(progress.anchoredPosition.y, Is.EqualTo(-29f));
        }

        [Test]
        public void ExportRequirements_OrderByAscendingCompletionThenId()
        {
            var copper = new DefinitionId("copper");
            var coal = new DefinitionId("coal");
            var refined = new DefinitionId("refined");
            var requirements = new[]
            {
                new ItemAmount(copper, 10),
                new ItemAmount(coal, 10),
                new ItemAmount(refined, 4)
            };
            var quantities = new Dictionary<DefinitionId, int>
            {
                [copper] = 5,
                [coal] = 2,
                [refined] = 2
            };

            var ordered = ExportRequirementOrdering.ByCompletion(
                requirements,
                item_id => quantities[item_id]);

            Assert.That(ordered[0].ItemId, Is.EqualTo(coal));
            Assert.That(ordered[1].ItemId, Is.EqualTo(copper));
            Assert.That(ordered[2].ItemId, Is.EqualTo(refined));
        }

        [Test]
        public void HudPrimaryPanels_ShareRoundedCornerStyle()
        {
            var hud = LoadPrefab("PrototypeHud");
            var panel_image = LoadPrefab("UiPanel").GetComponent<Image>();
            var panels = new[]
            {
                hud.transform.Find("Export Goal Card"),
                hud.transform.Find("Mode Rail"),
                hud.transform.Find("Edit Panel"),
                hud.transform.Find("Route Name Modal/Modal Panel"),
                hud.transform.Find("Route Draft Panel"),
                hud.transform.Find("Cargo Rule Modal/Modal Panel")
            };

            foreach (var panel in panels)
            {
                var image = panel.GetComponent<Image>();

                Assert.That(image.sprite, Is.SameAs(panel_image.sprite), panel.name);
                Assert.That(image.type, Is.EqualTo(panel_image.type), panel.name);
                Assert.That(
                    image.pixelsPerUnitMultiplier,
                    Is.EqualTo(panel_image.pixelsPerUnitMultiplier),
                    panel.name);
            }
        }

        [Test]
        public void HudPrefab_UsesCafe24TmpForEveryText()
        {
            var hud = LoadPrefab("PrototypeHud");
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            var texts = hud.GetComponentsInChildren<TMP_Text>(true);

            Assert.That(font, Is.Not.Null);
            Assert.That(font.sourceFontFile.name, Is.EqualTo("Cafe24PROSlimFit"));
            Assert.That(font.atlasWidth, Is.EqualTo(2048));
            Assert.That(font.atlasHeight, Is.EqualTo(2048));
            Assert.That(font.atlasTextures, Has.Length.EqualTo(1));
            Assert.That(texts, Is.Not.Empty);
            Assert.That(hud.GetComponentsInChildren<Text>(true), Is.Empty);

            foreach (var text in texts)
                Assert.That(text.font, Is.SameAs(font), text.name);
        }

        [Test]
        public void PrototypeScene_UsesResolutionAdaptiveCanvas()
        {
            var existing_scene = SceneManager.GetSceneByPath(ScenePath);
            var scene_was_loaded = existing_scene.IsValid() && existing_scene.isLoaded;
            var scene = scene_was_loaded
                ? existing_scene
                : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                var canvas = FindRoot(scene, "Game UI");
                var scaler = canvas.GetComponent<CanvasScaler>();

                Assert.That(
                    scaler.uiScaleMode,
                    Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
                Assert.That(
                    scaler.referenceResolution,
                    Is.EqualTo(new Vector2(1920f, 1080f)));
                Assert.That(scaler.matchWidthOrHeight, Is.EqualTo(0.5f));
                Assert.That(canvas.transform.Find("Prototype HUD"), Is.Not.Null);
                Assert.That(FindRoot(scene, "EventSystem"), Is.Not.Null);
            }
            finally
            {
                if (!scene_was_loaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        static GameObject LoadPrefab(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(
                $"{PrefabFolder}/{name}.prefab");
        }

        static bool HasPrerequisite(
            ResearchDefinition definition,
            DefinitionId prerequisite_id)
        {
            foreach (var candidate in definition.PrerequisiteIds)
            {
                if (candidate.Equals(prerequisite_id))
                    return true;
            }

            return false;
        }

        static void CompleteResearchWithPrerequisites(
            PrototypeWorld world,
            DefinitionId research_id)
        {
            var definition = world.Research.Catalog.Get(research_id);

            foreach (var prerequisite_id in definition.PrerequisiteIds)
            {
                if (!world.Research.Progress.IsCompleted(prerequisite_id))
                {
                    CompleteResearchWithPrerequisites(
                        world,
                        prerequisite_id);
                }
            }

            var result = world.Research.Research(research_id);
            Assert.That(result.Succeeded, Is.True, result.Message);
        }

        static UiButtonView FindButtonByLabel(
            Transform root,
            string label)
        {
            foreach (var button in root.GetComponentsInChildren<
                         UiButtonView>(true))
            {
                if (button.transform.Find("Label")
                        .GetComponent<TMP_Text>().text == label)
                {
                    return button;
                }
            }

            return null;
        }

        static PortState CreateAllItemsPort(
            PrototypeWorld world,
            GridPosition tile)
        {
            return new PortState(
                "warehouse-port",
                "창고",
                tile,
                Inventory.CreatePerItemCapacity(200),
                new[]
                {
                    new PortCargoPolicy(
                        world.Items[0].Id,
                        CargoOperationAvailability.LoadAndUnload,
                        CargoOperation.Unload),
                    new PortCargoPolicy(
                        world.Items[1].Id,
                        CargoOperationAvailability.LoadAndUnload,
                        CargoOperation.Unload)
                },
                false,
                true);
        }

        static VesselState CreateTestVessel(PrototypeWorld world)
        {
            CreateTestRoute(world);
            var purchase = world.GameState.VesselPurchases[0];

            foreach (var cost in purchase.GetCost(
                         world.GameState.PurchasedVesselCount))
            {
                world.PlayerInventory.Add(cost.ItemId, cost.Amount);
            }

            var result = world.Application.Execute(
                new AddVesselCommand(
                    "test-route",
                    new GridPosition(5, 5)));

            Assert.That(result.Succeeded, Is.True, result.Message);
            return world.Vessels[0];
        }

        static RouteDefinition CreateTestRoute(PrototypeWorld world)
        {
            var route = new RouteDefinition(
                "test-route",
                "테스트 호선",
                new[]
                {
                    new GridPosition(5, 5),
                    new GridPosition(6, 5),
                    new GridPosition(6, 6),
                    new GridPosition(5, 6)
                });
            world.GameState.SetRoute(route);
            return route;
        }

        static GameObject FindRoot(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                    return root;
            }

            return null;
        }
    }
}
