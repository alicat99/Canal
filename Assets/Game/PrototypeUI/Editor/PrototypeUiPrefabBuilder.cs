using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI.Editor
{
    public static class PrototypeUiPrefabBuilder
    {
        const string FeatureFolder = "Assets/Game/PrototypeUI";
        const string PrefabFolder = FeatureFolder + "/Prefabs";
        const string ScenePath = "Assets/Game/Prototype/Prototype.unity";

        [MenuItem("Canel/Prototype UI/Rebuild Prefabs and Scene")]
        public static void Rebuild()
        {
            EnsureFolders();

            var panel_prefab = BuildPanelPrefab();
            var button_prefab = BuildButtonPrefab();
            var progress_prefab = BuildProgressPrefab();
            var input_field_prefab = BuildInputFieldPrefab();
            var requirement_prefab = BuildRequirementPrefab(progress_prefab);
            var route_row_prefab = BuildRouteRowPrefab(button_prefab);
            var port_stop_prefab = BuildPortStopPrefab(button_prefab);
            var cargo_rule_prefab = BuildCargoRulePrefab(
                button_prefab,
                input_field_prefab);
            var building_card_prefab = BuildBuildingCardPrefab(button_prefab);
            var hud_prefab = BuildHudPrefab(
                panel_prefab,
                button_prefab,
                progress_prefab,
                input_field_prefab,
                requirement_prefab,
                route_row_prefab,
                port_stop_prefab,
                cargo_rule_prefab,
                building_card_prefab);

            InstallScene(hud_prefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static GameObject BuildPanelPrefab()
        {
            var root = CreateUiObject("UI Panel", null);
            SetRect(root, Vector2.zero, new Vector2(360f, 320f));

            var image = root.AddComponent<Image>();
            image.color = PrototypeUiPalette.Surface;
            image.raycastTarget = true;

            var outline = root.AddComponent<Outline>();
            outline.effectColor = new Color(
                PrototypeUiPalette.Ink.r,
                PrototypeUiPalette.Ink.g,
                PrototypeUiPalette.Ink.b,
                0.16f);
            outline.effectDistance = new Vector2(1f, -1f);

            return SavePrefab(root, "UiPanel.prefab");
        }

        static GameObject BuildButtonPrefab()
        {
            var root = CreateUiObject("UI Button", null);
            SetRect(root, Vector2.zero, new Vector2(104f, 42f));

            var image = root.AddComponent<Image>();
            image.color = PrototypeUiPalette.Cream;

            var button = root.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.82f);
            colors.pressedColor = new Color(0.92f, 0.82f, 0.65f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            var label = CreateText(
                "Label",
                root.transform,
                "버튼",
                15,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                PrototypeUiPalette.Ink);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one);

            var view = root.AddComponent<UiButtonView>();
            SetReference(view, "button", button);
            SetReference(view, "background", image);
            SetReference(view, "label", label);
            SetColor(view, "normal_color", PrototypeUiPalette.Cream);
            SetColor(view, "selected_color", PrototypeUiPalette.Teal);
            SetColor(view, "normal_text_color", PrototypeUiPalette.Ink);
            SetColor(view, "selected_text_color", Color.white);

            return SavePrefab(root, "UiButton.prefab");
        }

        static GameObject BuildProgressPrefab()
        {
            var root = CreateUiObject("UI Progress Bar", null);
            SetRect(root, Vector2.zero, new Vector2(320f, 8f));

            var track = root.AddComponent<Image>();
            track.color = PrototypeUiPalette.Track;
            track.raycastTarget = false;

            var fill_object = CreateUiObject("Fill", root.transform);
            Stretch((RectTransform)fill_object.transform, Vector2.zero, Vector2.one);
            var fill = fill_object.AddComponent<Image>();
            fill.color = PrototypeUiPalette.Teal;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;

            var progress = root.AddComponent<UiProgressBar>();
            SetReference(progress, "fill", fill);

            return SavePrefab(root, "UiProgressBar.prefab");
        }

        static GameObject BuildInputFieldPrefab()
        {
            var root = CreateUiObject("UI Input Field", null);
            SetRect(root, Vector2.zero, new Vector2(240f, 40f));

            var background = root.AddComponent<Image>();
            background.color = PrototypeUiPalette.Cream;

            var input = root.AddComponent<InputField>();
            input.targetGraphic = background;
            input.lineType = InputField.LineType.SingleLine;

            var placeholder = CreateText(
                "Placeholder",
                root.transform,
                "검색",
                14,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                new Color(
                    PrototypeUiPalette.MutedInk.r,
                    PrototypeUiPalette.MutedInk.g,
                    PrototypeUiPalette.MutedInk.b,
                    0.65f));
            Stretch(placeholder.rectTransform, Vector2.zero, Vector2.one);
            placeholder.rectTransform.offsetMin = new Vector2(12f, 2f);
            placeholder.rectTransform.offsetMax = new Vector2(-12f, -2f);

            var text = CreateText(
                "Text",
                root.transform,
                string.Empty,
                14,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            Stretch(text.rectTransform, Vector2.zero, Vector2.one);
            text.rectTransform.offsetMin = new Vector2(12f, 2f);
            text.rectTransform.offsetMax = new Vector2(-12f, -2f);

            input.textComponent = text;
            input.placeholder = placeholder;

            var view = root.AddComponent<UiInputFieldView>();
            SetReference(view, "input_field", input);

            return SavePrefab(root, "UiInputField.prefab");
        }

        static GameObject BuildRequirementPrefab(GameObject progress_prefab)
        {
            var root = CreateUiObject("Export Requirement Row", null);
            var root_rect = (RectTransform)root.transform;
            SetRect(root, Vector2.zero, new Vector2(328f, 48f));
            root_rect.pivot = new Vector2(0.5f, 1f);

            var item_name = CreateText(
                "Item Name",
                root.transform,
                "화물",
                14,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            SetRect(item_name.gameObject, new Vector2(-84f, -11f), new Vector2(160f, 22f));

            var quantity = CreateText(
                "Quantity",
                root.transform,
                "0 / 0",
                14,
                FontStyle.Normal,
                TextAnchor.MiddleRight,
                PrototypeUiPalette.MutedInk);
            SetRect(quantity.gameObject, new Vector2(94f, -11f), new Vector2(140f, 22f));

            var progress_instance = InstantiatePrefab(progress_prefab, root.transform);
            progress_instance.name = "Progress";
            SetRect(progress_instance, new Vector2(0f, -34f), new Vector2(328f, 8f));

            var view = root.AddComponent<ExportRequirementRowView>();
            SetReference(view, "item_name", item_name);
            SetReference(view, "quantity", quantity);
            SetReference(
                view,
                "progress",
                progress_instance.GetComponent<UiProgressBar>());

            return SavePrefab(root, "ExportRequirementRow.prefab");
        }

        static GameObject BuildRouteRowPrefab(GameObject button_prefab)
        {
            var root = InstantiatePrefab(button_prefab, null);
            root.name = "Route List Row";
            SetRect(root, Vector2.zero, new Vector2(296f, 50f));

            root.transform.Find("Label").gameObject.SetActive(false);

            var swatch = CreateUiObject("Color", root.transform);
            var swatch_image = swatch.AddComponent<Image>();
            swatch_image.color = PrototypeUiPalette.Teal;
            swatch_image.raycastTarget = false;
            SetRect(swatch, new Vector2(-128f, 0f), new Vector2(10f, 30f));

            var route_name = CreateText(
                "Route Name",
                root.transform,
                "호선",
                15,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                route_name.gameObject,
                new Vector2(-48f, 7f),
                new Vector2(138f, 22f));

            var vessel_count = CreateText(
                "Vessel Count",
                root.transform,
                "선박 0",
                12,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.MutedInk);
            SetRect(
                vessel_count.gameObject,
                new Vector2(-48f, -12f),
                new Vector2(138f, 18f));

            var arrow = CreateText(
                "Arrow",
                root.transform,
                "›",
                22,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                PrototypeUiPalette.MutedInk);
            SetRect(arrow.gameObject, new Vector2(128f, 0f), new Vector2(24f, 30f));

            var row = root.AddComponent<RouteListRowView>();
            SetReference(row, "button", root.GetComponent<UiButtonView>());
            SetReference(row, "color_swatch", swatch_image);
            SetReference(row, "route_name", route_name);
            SetReference(row, "vessel_count", vessel_count);

            return SavePrefab(root, "RouteListRow.prefab");
        }

        static GameObject BuildPortStopPrefab(GameObject button_prefab)
        {
            var root = InstantiatePrefab(button_prefab, null);
            root.name = "Port Stop Button";
            SetRect(root, Vector2.zero, new Vector2(136f, 62f));
            root.transform.Find("Label").gameObject.SetActive(false);

            var order = CreateText(
                "Order",
                root.transform,
                "1",
                15,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white);
            SetRect(order.gameObject, new Vector2(-52f, 0f), new Vector2(26f, 26f));
            var order_background = order.gameObject.AddComponent<Outline>();
            order_background.effectColor = PrototypeUiPalette.Teal;
            order_background.effectDistance = new Vector2(3f, -3f);

            var port_name = CreateText(
                "Port Name",
                root.transform,
                "항구",
                13,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                port_name.gameObject,
                new Vector2(14f, 10f),
                new Vector2(92f, 22f));

            var rules = CreateText(
                "Rule Count",
                root.transform,
                "규칙 0",
                11,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.MutedInk);
            SetRect(
                rules.gameObject,
                new Vector2(14f, -12f),
                new Vector2(92f, 18f));

            var view = root.AddComponent<PortStopButtonView>();
            SetReference(view, "button", root.GetComponent<UiButtonView>());
            SetReference(view, "order_number", order);
            SetReference(view, "port_name", port_name);
            SetReference(view, "rule_count", rules);

            return SavePrefab(root, "PortStopButton.prefab");
        }

        static GameObject BuildCargoRulePrefab(
            GameObject button_prefab,
            GameObject input_field_prefab)
        {
            var root = CreateUiObject("Cargo Rule Row", null);
            SetRect(root, Vector2.zero, new Vector2(492f, 54f));
            var background = root.AddComponent<Image>();
            background.color = PrototypeUiPalette.Cream;
            background.raycastTarget = true;

            var toggle_object = CreateUiObject("Enabled", root.transform);
            SetRect(toggle_object, new Vector2(-226f, 0f), new Vector2(24f, 24f));
            var toggle_background = toggle_object.AddComponent<Image>();
            toggle_background.color = PrototypeUiPalette.Surface;
            var toggle = toggle_object.AddComponent<Toggle>();
            toggle.targetGraphic = toggle_background;

            var check_object = CreateUiObject("Checkmark", toggle_object.transform);
            Stretch((RectTransform)check_object.transform, Vector2.zero, Vector2.one);
            var checkmark = check_object.AddComponent<Image>();
            checkmark.color = PrototypeUiPalette.Teal;
            checkmark.raycastTarget = false;
            ((RectTransform)check_object.transform).offsetMin = new Vector2(5f, 5f);
            ((RectTransform)check_object.transform).offsetMax = new Vector2(-5f, -5f);
            toggle.graphic = checkmark;

            var item_name = CreateText(
                "Item Name",
                root.transform,
                "아이템",
                14,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                item_name.gameObject,
                new Vector2(-156f, 0f),
                new Vector2(100f, 30f));

            var operation = CreateButton(
                button_prefab,
                root.transform,
                "Operation",
                "적재",
                new Vector2(136f, -7f),
                new Vector2(74f, 38f));
            var operation_rect = (RectTransform)operation.transform;
            operation_rect.anchorMin = new Vector2(0f, 0.5f);
            operation_rect.anchorMax = new Vector2(0f, 0.5f);
            operation_rect.pivot = new Vector2(0f, 0.5f);
            operation_rect.anchoredPosition = new Vector2(136f, 0f);

            var minimum = InstantiatePrefab(input_field_prefab, root.transform);
            minimum.name = "Minimum";
            SetRect(minimum, new Vector2(12f, 0f), new Vector2(64f, 38f));
            var minimum_input = minimum.GetComponent<UiInputFieldView>().InputField;
            minimum_input.contentType = InputField.ContentType.IntegerNumber;
            minimum_input.text = "0";

            var maximum = InstantiatePrefab(input_field_prefab, root.transform);
            maximum.name = "Maximum";
            SetRect(maximum, new Vector2(88f, 0f), new Vector2(64f, 38f));
            var maximum_input = maximum.GetComponent<UiInputFieldView>().InputField;
            maximum_input.contentType = InputField.ContentType.IntegerNumber;
            maximum_input.text = "0";

            var view = root.AddComponent<CargoRuleEditorRowView>();
            SetReference(view, "enabled_toggle", toggle);
            SetReference(view, "item_name", item_name);
            SetReference(view, "operation_button", operation);
            SetReference(view, "minimum_input", minimum_input);
            SetReference(view, "maximum_input", maximum_input);

            return SavePrefab(root, "CargoRuleEditorRow.prefab");
        }

        static GameObject BuildBuildingCardPrefab(GameObject button_prefab)
        {
            var root = InstantiatePrefab(button_prefab, null);
            root.name = "Building Card";
            SetRect(root, Vector2.zero, new Vector2(144f, 96f));
            root.transform.Find("Label").gameObject.SetActive(false);

            var category = CreateUiObject("Category Color", root.transform);
            var category_image = category.AddComponent<Image>();
            category_image.color = PrototypeUiPalette.Gold;
            category_image.raycastTarget = false;
            SetRect(category, new Vector2(-66f, 0f), new Vector2(8f, 72f));

            var building_name = CreateText(
                "Building Name",
                root.transform,
                "건물",
                16,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                building_name.gameObject,
                new Vector2(8f, 14f),
                new Vector2(108f, 28f));

            var footprint = CreateText(
                "Footprint",
                root.transform,
                "1×1 · 육지",
                12,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.MutedInk);
            SetRect(
                footprint.gameObject,
                new Vector2(8f, -17f),
                new Vector2(108f, 22f));

            var view = root.AddComponent<BuildingCardView>();
            SetReference(view, "button", root.GetComponent<UiButtonView>());
            SetReference(view, "category_color", category_image);
            SetReference(view, "building_name", building_name);
            SetReference(view, "footprint", footprint);

            return SavePrefab(root, "BuildingCard.prefab");
        }

        static GameObject BuildHudPrefab(
            GameObject panel_prefab,
            GameObject button_prefab,
            GameObject progress_prefab,
            GameObject input_field_prefab,
            GameObject requirement_prefab,
            GameObject route_row_prefab,
            GameObject port_stop_prefab,
            GameObject cargo_rule_prefab,
            GameObject building_card_prefab)
        {
            var root = CreateUiObject("Prototype HUD", null);
            Stretch((RectTransform)root.transform, Vector2.zero, Vector2.one);

            var overlay_root = CreateUiObject("Route Overlay", root.transform);
            Stretch((RectTransform)overlay_root.transform, Vector2.zero, Vector2.one);

            var card = InstantiatePrefab(panel_prefab, root.transform);
            card.name = "Export Goal Card";
            AnchorTopLeft(
                (RectTransform)card.transform,
                new Vector2(24f, -24f),
                new Vector2(380f, 330f));

            var title = CreateText(
                "Title",
                card.transform,
                "수출 목표",
                18,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Coral);
            AnchorTopLeft(title.rectTransform, new Vector2(18f, -14f), new Vector2(150f, 28f));

            var order_index = CreateText(
                "Order Index",
                card.transform,
                "1 / 3",
                14,
                FontStyle.Bold,
                TextAnchor.MiddleRight,
                PrototypeUiPalette.MutedInk);
            AnchorTopRight(
                order_index.rectTransform,
                new Vector2(-18f, -14f),
                new Vector2(90f, 28f));

            var order_name = CreateText(
                "Order Name",
                card.transform,
                "원료 구리",
                21,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                order_name.rectTransform,
                new Vector2(18f, -46f),
                new Vector2(330f, 30f));

            var requirements_root = CreateUiObject("Requirements", card.transform);
            var requirements_rect = (RectTransform)requirements_root.transform;
            AnchorTopLeft(
                requirements_rect,
                new Vector2(26f, -88f),
                new Vector2(328f, 108f));

            var time_label = CreateText(
                "Time Label",
                card.transform,
                "제한 시간",
                13,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                time_label.rectTransform,
                new Vector2(18f, -205f),
                new Vector2(100f, 24f));

            var remaining_time = CreateText(
                "Remaining Time",
                card.transform,
                "00:30",
                14,
                FontStyle.Bold,
                TextAnchor.MiddleRight,
                PrototypeUiPalette.Ink);
            AnchorTopRight(
                remaining_time.rectTransform,
                new Vector2(-18f, -205f),
                new Vector2(100f, 24f));

            var time_progress_object = InstantiatePrefab(progress_prefab, card.transform);
            time_progress_object.name = "Time Progress";
            AnchorTopLeft(
                (RectTransform)time_progress_object.transform,
                new Vector2(18f, -235f),
                new Vector2(344f, 10f));
            time_progress_object.transform.Find("Fill").GetComponent<Image>().color =
                PrototypeUiPalette.Gold;

            var separator = CreateUiObject("Separator", card.transform);
            var separator_image = separator.AddComponent<Image>();
            separator_image.color = new Color(
                PrototypeUiPalette.Track.r,
                PrototypeUiPalette.Track.g,
                PrototypeUiPalette.Track.b,
                0.85f);
            separator_image.raycastTarget = false;
            AnchorTopLeft(
                (RectTransform)separator.transform,
                new Vector2(18f, -260f),
                new Vector2(344f, 1f));

            var pause_button = CreateButton(
                button_prefab,
                card.transform,
                "Pause",
                "일시정지",
                new Vector2(18f, -275f),
                new Vector2(108f, 38f));
            var play_button = CreateButton(
                button_prefab,
                card.transform,
                "Play",
                "재생",
                new Vector2(136f, -275f),
                new Vector2(108f, 38f));
            var fast_button = CreateButton(
                button_prefab,
                card.transform,
                "Fast",
                "4×",
                new Vector2(254f, -275f),
                new Vector2(108f, 38f));

            var card_view = card.AddComponent<ExportGoalCardView>();
            SetReference(card_view, "order_name", order_name);
            SetReference(card_view, "order_index", order_index);
            SetReference(card_view, "requirements_root", requirements_rect);
            SetReference(
                card_view,
                "requirement_prefab",
                requirement_prefab.GetComponent<ExportRequirementRowView>());
            SetReference(
                card_view,
                "time_progress",
                time_progress_object.GetComponent<UiProgressBar>());
            SetReference(card_view, "remaining_time", remaining_time);
            SetReference(card_view, "pause_button", pause_button);
            SetReference(card_view, "play_button", play_button);
            SetReference(card_view, "fast_button", fast_button);

            var mode_rail = BuildModeRail(panel_prefab, button_prefab, root.transform);
            var route_panel = BuildRoutePanel(
                panel_prefab,
                button_prefab,
                input_field_prefab,
                route_row_prefab,
                root.transform);
            var build_panel = BuildBuildPanel(
                panel_prefab,
                button_prefab,
                building_card_prefab,
                root.transform);
            var cargo_modal = BuildCargoModal(
                panel_prefab,
                button_prefab,
                cargo_rule_prefab,
                root.transform);
            var route_stop_panel = BuildRouteStopPanel(
                panel_prefab,
                button_prefab,
                port_stop_prefab,
                cargo_modal,
                root.transform);
            cargo_modal.transform.SetAsLastSibling();
            var route_overlay = root.AddComponent<RouteOverlayView>();
            SetReference(
                route_overlay,
                "overlay_root",
                (RectTransform)overlay_root.transform);

            var controller = root.AddComponent<PrototypeHudController>();
            SetReference(controller, "export_goal_card", card_view);
            SetReference(controller, "mode_rail", mode_rail);
            SetReference(controller, "route_panel", route_panel);
            SetReference(controller, "route_overlay", route_overlay);
            SetReference(controller, "route_stop_panel", route_stop_panel);
            SetReference(controller, "cargo_rule_modal", cargo_modal);
            SetReference(controller, "build_panel", build_panel);

            return SavePrefab(root, "PrototypeHud.prefab");
        }

        static ModeRailView BuildModeRail(
            GameObject panel_prefab,
            GameObject button_prefab,
            Transform parent)
        {
            var panel = InstantiatePrefab(panel_prefab, parent);
            panel.name = "Mode Rail";
            var panel_rect = (RectTransform)panel.transform;
            panel_rect.anchorMin = new Vector2(0f, 0.5f);
            panel_rect.anchorMax = new Vector2(0f, 0.5f);
            panel_rect.pivot = new Vector2(0f, 0.5f);
            panel_rect.anchoredPosition = new Vector2(24f, 0f);
            panel_rect.sizeDelta = new Vector2(102f, 194f);

            var basic = CreateButton(
                button_prefab,
                panel.transform,
                "Basic Mode",
                "기본",
                new Vector2(12f, -12f),
                new Vector2(78f, 50f));
            var routes = CreateButton(
                button_prefab,
                panel.transform,
                "Routes Mode",
                "호선",
                new Vector2(12f, -72f),
                new Vector2(78f, 50f));
            var build = CreateButton(
                button_prefab,
                panel.transform,
                "Build Mode",
                "건설",
                new Vector2(12f, -132f),
                new Vector2(78f, 50f));

            var view = panel.AddComponent<ModeRailView>();
            SetReference(view, "basic_button", basic);
            SetReference(view, "routes_button", routes);
            SetReference(view, "build_button", build);
            return view;
        }

        static CargoRuleModalView BuildCargoModal(
            GameObject panel_prefab,
            GameObject button_prefab,
            GameObject cargo_rule_prefab,
            Transform parent)
        {
            var backdrop = CreateUiObject("Cargo Rule Modal", parent);
            Stretch((RectTransform)backdrop.transform, Vector2.zero, Vector2.one);
            var backdrop_image = backdrop.AddComponent<Image>();
            backdrop_image.color = new Color(0.1f, 0.16f, 0.16f, 0.38f);
            backdrop_image.raycastTarget = true;

            var panel = InstantiatePrefab(panel_prefab, backdrop.transform);
            panel.name = "Modal Panel";
            SetRect(panel, Vector2.zero, new Vector2(560f, 390f));

            var title = CreateText(
                "Title",
                panel.transform,
                "항구 · 화물 규칙",
                21,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(22f, -18f),
                new Vector2(420f, 32f));

            var columns = CreateText(
                "Columns",
                panel.transform,
                "사용   아이템                         최소       최대        작업",
                12,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                columns.rectTransform,
                new Vector2(26f, -62f),
                new Vector2(500f, 22f));

            var rules_root = CreateUiObject("Rules", panel.transform);
            var rules_rect = (RectTransform)rules_root.transform;
            AnchorTopLeft(
                rules_rect,
                new Vector2(34f, -90f),
                new Vector2(492f, 190f));

            var status = CreateText(
                "Status",
                panel.transform,
                string.Empty,
                12,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Coral);
            AnchorTopLeft(
                status.rectTransform,
                new Vector2(26f, -292f),
                new Vector2(500f, 24f));

            var save = CreateButton(
                button_prefab,
                panel.transform,
                "Save",
                "저장",
                new Vector2(326f, -334f),
                new Vector2(100f, 38f));
            var cancel = CreateButton(
                button_prefab,
                panel.transform,
                "Cancel",
                "취소",
                new Vector2(436f, -334f),
                new Vector2(100f, 38f));

            var view = backdrop.AddComponent<CargoRuleModalView>();
            SetReference(view, "title", title);
            SetReference(view, "status", status);
            SetReference(view, "rules_root", rules_rect);
            SetReference(
                view,
                "rule_row_prefab",
                cargo_rule_prefab.GetComponent<CargoRuleEditorRowView>());
            SetReference(view, "save_button", save);
            SetReference(view, "cancel_button", cancel);
            return view;
        }

        static RouteStopPanelView BuildRouteStopPanel(
            GameObject panel_prefab,
            GameObject button_prefab,
            GameObject port_stop_prefab,
            CargoRuleModalView cargo_modal,
            Transform parent)
        {
            var panel = InstantiatePrefab(panel_prefab, parent);
            panel.name = "Route Stop Panel";
            var panel_rect = (RectTransform)panel.transform;
            panel_rect.anchorMin = new Vector2(0.5f, 0f);
            panel_rect.anchorMax = new Vector2(0.5f, 0f);
            panel_rect.pivot = new Vector2(0.5f, 0f);
            panel_rect.anchoredPosition = new Vector2(0f, 24f);
            panel_rect.sizeDelta = new Vector2(900f, 160f);

            var swatch = CreateUiObject("Route Color", panel.transform);
            var swatch_image = swatch.AddComponent<Image>();
            swatch_image.color = PrototypeUiPalette.Teal;
            swatch_image.raycastTarget = false;
            AnchorTopLeft(
                (RectTransform)swatch.transform,
                new Vector2(20f, -18f),
                new Vector2(10f, 32f));

            var route_name = CreateText(
                "Route Name",
                panel.transform,
                "호선",
                19,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                route_name.rectTransform,
                new Vector2(40f, -18f),
                new Vector2(320f, 32f));

            var status = CreateText(
                "Status",
                panel.transform,
                string.Empty,
                12,
                FontStyle.Normal,
                TextAnchor.MiddleRight,
                PrototypeUiPalette.MutedInk);
            AnchorTopRight(
                status.rectTransform,
                new Vector2(-142f, -20f),
                new Vector2(280f, 28f));

            var reverse = CreateButton(
                button_prefab,
                panel.transform,
                "Reverse",
                "경로 반전",
                new Vector2(778f, -16f),
                new Vector2(102f, 38f));

            var stops_root = CreateUiObject("Port Stops", panel.transform);
            var stops_rect = (RectTransform)stops_root.transform;
            AnchorTopLeft(
                stops_rect,
                new Vector2(24f, -76f),
                new Vector2(852f, 64f));

            var view = panel.AddComponent<RouteStopPanelView>();
            SetReference(view, "route_color", swatch_image);
            SetReference(view, "route_name", route_name);
            SetReference(view, "status", status);
            SetReference(view, "stops_root", stops_rect);
            SetReference(
                view,
                "stop_prefab",
                port_stop_prefab.GetComponent<PortStopButtonView>());
            SetReference(view, "reverse_button", reverse);
            SetReference(view, "cargo_modal", cargo_modal);
            return view;
        }

        static RoutePanelView BuildRoutePanel(
            GameObject panel_prefab,
            GameObject button_prefab,
            GameObject input_field_prefab,
            GameObject route_row_prefab,
            Transform parent)
        {
            var panel = InstantiatePrefab(panel_prefab, parent);
            panel.name = "Route Panel";
            var panel_rect = (RectTransform)panel.transform;
            panel_rect.anchorMin = new Vector2(1f, 0f);
            panel_rect.anchorMax = Vector2.one;
            panel_rect.pivot = new Vector2(1f, 0.5f);
            panel_rect.anchoredPosition = new Vector2(-24f, 0f);
            panel_rect.sizeDelta = new Vector2(344f, -48f);

            var title = CreateText(
                "Title",
                panel.transform,
                "호선",
                22,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(18f, -16f),
                new Vector2(120f, 32f));

            var add = CreateButton(
                button_prefab,
                panel.transform,
                "Add Route",
                "+ 호선",
                new Vector2(238f, -14f),
                new Vector2(88f, 38f));

            var input = InstantiatePrefab(input_field_prefab, panel.transform);
            input.name = "Route Search";
            AnchorTopLeft(
                (RectTransform)input.transform,
                new Vector2(18f, -62f),
                new Vector2(308f, 40f));
            var input_field = input.GetComponent<UiInputFieldView>().InputField;
            ((Text)input_field.placeholder).text = "호선 검색";

            var list_root = CreateUiObject("Route List", panel.transform);
            var list_rect = (RectTransform)list_root.transform;
            list_rect.anchorMin = new Vector2(0f, 0f);
            list_rect.anchorMax = Vector2.one;
            list_rect.pivot = new Vector2(0.5f, 1f);
            list_rect.offsetMin = new Vector2(24f, 126f);
            list_rect.offsetMax = new Vector2(-24f, -116f);

            var draft = CreateUiObject("Route Draft Controls", panel.transform);
            var draft_image = draft.AddComponent<Image>();
            draft_image.color = PrototypeUiPalette.Cream;
            var draft_rect = (RectTransform)draft.transform;
            draft_rect.anchorMin = new Vector2(0f, 0f);
            draft_rect.anchorMax = new Vector2(1f, 0f);
            draft_rect.pivot = new Vector2(0.5f, 0f);
            draft_rect.anchoredPosition = new Vector2(0f, 16f);
            draft_rect.sizeDelta = new Vector2(-32f, 100f);

            var status = CreateText(
                "Status",
                draft.transform,
                "수로 타일을 순서대로 클릭하세요.",
                12,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                status.rectTransform,
                new Vector2(10f, -8f),
                new Vector2(290f, 28f));

            var finish = CreateButton(
                button_prefab,
                draft.transform,
                "Finish",
                "완료",
                new Vector2(10f, -48f),
                new Vector2(140f, 38f));
            var cancel = CreateButton(
                button_prefab,
                draft.transform,
                "Cancel",
                "취소",
                new Vector2(158f, -48f),
                new Vector2(140f, 38f));

            var view = panel.AddComponent<RoutePanelView>();
            SetReference(view, "search_field", input_field);
            SetReference(view, "route_list_root", list_rect);
            SetReference(
                view,
                "route_row_prefab",
                route_row_prefab.GetComponent<RouteListRowView>());
            SetReference(view, "add_button", add);
            SetReference(view, "draft_controls", draft);
            SetReference(view, "draft_status", status);
            SetReference(view, "finish_button", finish);
            SetReference(view, "cancel_button", cancel);
            return view;
        }

        static BuildPanelView BuildBuildPanel(
            GameObject panel_prefab,
            GameObject button_prefab,
            GameObject building_card_prefab,
            Transform parent)
        {
            var panel = InstantiatePrefab(panel_prefab, parent);
            panel.name = "Build Panel";
            var panel_rect = (RectTransform)panel.transform;
            panel_rect.anchorMin = new Vector2(1f, 0f);
            panel_rect.anchorMax = Vector2.one;
            panel_rect.pivot = new Vector2(1f, 0.5f);
            panel_rect.anchoredPosition = new Vector2(-24f, 0f);
            panel_rect.sizeDelta = new Vector2(344f, -48f);

            var title = CreateText(
                "Title",
                panel.transform,
                "건설",
                22,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(18f, -16f),
                new Vector2(120f, 32f));

            var resource = CreateButton(
                button_prefab,
                panel.transform,
                "Resource Tab",
                "자원",
                new Vector2(18f, -62f),
                new Vector2(96f, 40f));
            var production = CreateButton(
                button_prefab,
                panel.transform,
                "Production Tab",
                "생산",
                new Vector2(124f, -62f),
                new Vector2(96f, 40f));
            var logistics = CreateButton(
                button_prefab,
                panel.transform,
                "Logistics Tab",
                "물류",
                new Vector2(230f, -62f),
                new Vector2(96f, 40f));

            var hint = CreateText(
                "Hint",
                panel.transform,
                "건물을 선택한 뒤 맵 타일을 클릭하세요.",
                12,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                hint.rectTransform,
                new Vector2(20f, -112f),
                new Vector2(304f, 24f));

            var grid = CreateUiObject("Building Grid", panel.transform);
            var grid_rect = (RectTransform)grid.transform;
            grid_rect.anchorMin = new Vector2(0f, 0f);
            grid_rect.anchorMax = Vector2.one;
            grid_rect.pivot = new Vector2(0f, 1f);
            grid_rect.offsetMin = new Vector2(24f, 78f);
            grid_rect.offsetMax = new Vector2(-24f, -148f);

            var status = CreateText(
                "Status",
                panel.transform,
                "건물을 선택하세요.",
                12,
                FontStyle.Normal,
                TextAnchor.UpperLeft,
                PrototypeUiPalette.Coral);
            var status_rect = status.rectTransform;
            status_rect.anchorMin = new Vector2(0f, 0f);
            status_rect.anchorMax = new Vector2(1f, 0f);
            status_rect.pivot = new Vector2(0.5f, 0f);
            status_rect.anchoredPosition = new Vector2(0f, 18f);
            status_rect.sizeDelta = new Vector2(-40f, 48f);

            var view = panel.AddComponent<BuildPanelView>();
            SetReference(view, "resource_tab", resource);
            SetReference(view, "production_tab", production);
            SetReference(view, "logistics_tab", logistics);
            SetReference(view, "building_grid", grid_rect);
            SetReference(
                view,
                "building_card_prefab",
                building_card_prefab.GetComponent<BuildingCardView>());
            SetReference(view, "status", status);
            return view;
        }

        static UiButtonView CreateButton(
            GameObject button_prefab,
            Transform parent,
            string name,
            string label,
            Vector2 position,
            Vector2 size)
        {
            var instance = InstantiatePrefab(button_prefab, parent);
            instance.name = name;
            AnchorTopLeft((RectTransform)instance.transform, position, size);

            var view = instance.GetComponent<UiButtonView>();
            view.SetLabel(label);
            return view;
        }

        static void InstallScene(GameObject hud_prefab)
        {
            var scene = SceneManager.GetActiveScene();

            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var canvas_object = FindRoot(scene, "Game UI");

            if (canvas_object == null)
            {
                canvas_object = new GameObject(
                    "Game UI",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster));
                SceneManager.MoveGameObjectToScene(canvas_object, scene);
            }

            var canvas = canvas_object.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvas_object.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;

            var hud_transform = canvas_object.transform.Find("Prototype HUD");

            if (hud_transform == null)
            {
                var hud_instance = InstantiatePrefab(
                    hud_prefab,
                    canvas_object.transform);
                hud_instance.name = "Prototype HUD";
                Stretch(
                    (RectTransform)hud_instance.transform,
                    Vector2.zero,
                    Vector2.one);
            }

            if (FindRoot(scene, "EventSystem") == null)
            {
                var event_system = new GameObject(
                    "EventSystem",
                    typeof(EventSystem),
                    typeof(InputSystemUIInputModule));
                SceneManager.MoveGameObjectToScene(event_system, scene);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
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

        static GameObject SavePrefab(GameObject root, string file_name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(
                root,
                $"{PrefabFolder}/{file_name}");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject InstantiatePrefab(GameObject prefab, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false);
            return instance;
        }

        static GameObject CreateUiObject(string name, Transform parent)
        {
            var game_object = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer));
            game_object.transform.SetParent(parent, false);
            return game_object;
        }

        static Text CreateText(
            string name,
            Transform parent,
            string value,
            int font_size,
            FontStyle font_style,
            TextAnchor alignment,
            Color color)
        {
            var game_object = CreateUiObject(name, parent);
            var text = game_object.AddComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = font_size;
            text.fontStyle = font_style;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        static void SetRect(GameObject game_object, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)game_object.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void AnchorTopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void AnchorTopRight(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect, Vector2 anchor_min, Vector2 anchor_max)
        {
            rect.anchorMin = anchor_min;
            rect.anchorMax = anchor_max;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        static void SetReference(
            Object target,
            string property_name,
            Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property_name).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetColor(
            Object target,
            string property_name,
            Color value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property_name).colorValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
                AssetDatabase.CreateFolder(FeatureFolder, "Prefabs");
        }
    }
}
