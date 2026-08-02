using System.Text;
using Canel.Game.Exports;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI.Editor
{
    public static class PrototypeUiPrefabBuilder
    {
        const string FeatureFolder = "Assets/Game/PrototypeUI";
        const string PrefabFolder = FeatureFolder + "/Prefabs";
        const string ScenePath = "Assets/Game/Prototype/Prototype.unity";
        const string SourceFontPath =
            "Assets/TextMesh Pro/Fonts/Cafe24PROSlimFit.ttf";
        const string FontAssetPath =
            FeatureFolder + "/Resources/Fonts/Cafe24PROSlimFit SDF.asset";
        const string RoundedSpritePath =
            FeatureFolder + "/Art/RoundedRectangle.png";
        const string UiGlyphs =
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 "
            + "[]()+-x/:,.<>"
            + "버튼 검색 화물 호선 운행 선박 척 항구 규칙 아이템 선적 "
            + "광산 육지 수면 첫 제련 구리 수출선 출항 전 목표량 투입 "
            + "수출 제한 시간 제어 기본 건설 모드 색상 숨김 운영 상태 확인 "
            + "경로 타일 클릭 중첩 반복 선택 건물 맵 배치 목록 또는 신규 추가 "
            + "선택하세요 대분류 고른 뒤 저장 취소 사용 최소 최대 "
            + "자원 생산 물류 일반 수로 순서대로 직전 인접 이미 포함 시작점 완료 "
            + "화물 규칙을 편집합니다 왕복 순환 신규 배속 남은 실패 성공 전체 접기 "
            + "호선 이름 입력 생성할 설정할 한 칸 되돌리기 생성 "
            + "개까지 하적 보유 필요 상세 설명 ESC 취소 "
            + "인접 지형 원료 채굴 재고 저장 소비 운송 사이 환적 거점 구성 "
            + "현재 변경 파괴 위치 비용 부족 대기 "
            + "경로 재설정 현재 경로로 기존 경로가 대체됩니다 교체 "
            + "구매 재료 화물칸 속력 "
            + "모두 자동 "
            + "조건 추가 모든 아이템 선하적 활성 함께 사용할 수 없습니다 없음 "
            + "연구 기술 기초 취급 대형 관제 가능 선행 부족 드래그 휠 닫기 "
            + "아이콘을 클릭해 연구하세요 완료 분당 다음 수출선 연속 회 "
            + "게임오버 라운드 이동 누적되면 "
            + "환불되지 않습니다 계속할까요 경고 "
            + "의 를 할 르 업";

        static TMP_FontAsset font_asset;
        static Sprite rounded_sprite;

        [MenuItem("Canel/Prototype UI/Rebuild Prefabs and Scene")]
        public static void Rebuild()
        {
            EnsureFolders();
            font_asset = GetOrCreateFontAsset();
            PrewarmFontAsset(font_asset);
            rounded_sprite = ConfigureRoundedSprite();

            var panel_prefab = BuildPanelPrefab();
            var button_prefab = BuildButtonPrefab();
            var progress_prefab = BuildProgressPrefab();
            var input_field_prefab = BuildInputFieldPrefab();
            var item_icon_prefab = BuildItemIconPrefab();
            var research_cost_prefab = BuildResearchCostPrefab(
                item_icon_prefab);
            var research_node_prefab = BuildResearchNodePrefab(
                research_cost_prefab);
            var route_draft_bubble_prefab = BuildRouteDraftBubblePrefab();
            var cargo_rule_badge_prefab =
                BuildCargoRuleBadgePrefab(item_icon_prefab);
            var building_cost_prefab =
                BuildBuildingCostPrefab(item_icon_prefab);
            var building_detail_cost_prefab =
                BuildBuildingDetailCostPrefab(item_icon_prefab);
            var building_detail_panel_prefab =
                BuildBuildingDetailPanelPrefab(
                    panel_prefab,
                    building_detail_cost_prefab);
            var inventory_item_row_prefab =
                BuildInventoryItemRowPrefab(item_icon_prefab);
            var inventory_tooltip_item_prefab =
                BuildInventoryTooltipItemPrefab(item_icon_prefab);
            var world_inventory_popup_prefab =
                BuildWorldInventoryPopupPrefab(
                    inventory_item_row_prefab,
                    button_prefab);
            var requirement_prefab = BuildRequirementPrefab(
                progress_prefab,
                item_icon_prefab);
            var route_row_prefab = BuildRouteRowPrefab(button_prefab);
            var route_port_tooltip_row_prefab =
                BuildRoutePortTooltipRowPrefab(item_icon_prefab);
            var cargo_rule_choice_prefab =
                BuildCargoRuleChoicePrefab(
                    button_prefab,
                    item_icon_prefab);
            var cargo_rule_prefab = BuildCargoRulePrefab(
                button_prefab,
                cargo_rule_badge_prefab);
            var building_card_prefab = BuildBuildingCardPrefab(
                button_prefab,
                building_cost_prefab);
            var vessel_card_prefab = BuildVesselPurchaseCardPrefab(
                button_prefab,
                building_cost_prefab);
            var vessel_detail_panel_prefab =
                BuildVesselDetailPanelPrefab(
                    panel_prefab,
                    building_detail_cost_prefab);
            var hud_prefab = BuildHudPrefab(
                panel_prefab,
                button_prefab,
                progress_prefab,
                input_field_prefab,
                requirement_prefab,
                route_row_prefab,
                route_port_tooltip_row_prefab,
                cargo_rule_prefab,
                cargo_rule_choice_prefab,
                building_card_prefab,
                building_detail_panel_prefab,
                vessel_card_prefab,
                vessel_detail_panel_prefab,
                inventory_tooltip_item_prefab,
                world_inventory_popup_prefab,
                research_node_prefab,
                research_cost_prefab,
                route_draft_bubble_prefab);

            InstallScene(hud_prefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void PrewarmFontAsset(TMP_FontAsset asset)
        {
            asset.ReadFontAssetDefinition();
            var characters_to_add = new StringBuilder();

            foreach (var character in UiGlyphs)
            {
                if (!asset.HasCharacter(character, false, false)
                    && characters_to_add.ToString().IndexOf(character) < 0)
                {
                    characters_to_add.Append(character);
                }
            }

            var missing_characters = string.Empty;

            if (characters_to_add.Length > 0)
            {
                asset.TryAddCharacters(
                    characters_to_add.ToString(),
                    out missing_characters,
                    true);
                asset.ReadFontAssetDefinition();
            }

            EditorUtility.SetDirty(asset);

            if (missing_characters.Length > 0)
            {
                Debug.LogWarning(
                    $"Cafe24PROSlimFit에 없는 UI 문자가 있습니다: "
                    + missing_characters);
            }
        }

        static GameObject BuildPanelPrefab()
        {
            var root = CreateUiObject("UI Panel", null);
            SetRect(root, Vector2.zero, new Vector2(360f, 320f));

            var image = root.AddComponent<Image>();
            image.color = PrototypeUiPalette.Surface;
            image.raycastTarget = true;
            ApplyRounded(image, 14f);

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
            image.color = PrototypeUiPalette.SurfaceRaised;
            ApplyRounded(image, 7f);

            var button = root.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.82f);
            colors.pressedColor = new Color(0.92f, 0.82f, 0.65f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            root.AddComponent<UiButtonMotion>();

            var label = CreateText(
                "Label",
                root.transform,
                "버튼",
                15,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.Ink);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one);

            var view = root.AddComponent<UiButtonView>();
            SetReference(view, "button", button);
            SetReference(view, "background", image);
            SetReference(view, "label", label);
            SetColor(view, "normal_color", PrototypeUiPalette.SurfaceRaised);
            SetColor(view, "selected_color", PrototypeUiPalette.TealLight);
            SetColor(view, "normal_text_color", PrototypeUiPalette.Ink);
            SetColor(view, "selected_text_color", PrototypeUiPalette.TealInk);

            return SavePrefab(root, "UiButton.prefab");
        }

        static GameObject BuildProgressPrefab()
        {
            var root = CreateUiObject("UI Progress Bar", null);
            SetRect(root, Vector2.zero, new Vector2(320f, 8f));

            var track = root.AddComponent<Image>();
            track.color = PrototypeUiPalette.Track;
            track.raycastTarget = false;
            ApplyRounded(track, 4f);

            var fill_object = CreateUiObject("Fill", root.transform);
            Stretch((RectTransform)fill_object.transform, Vector2.zero, Vector2.one);
            var fill = fill_object.AddComponent<Image>();
            fill.color = PrototypeUiPalette.Teal;
            fill.raycastTarget = false;
            ApplyRounded(fill, 4f);

            var progress = root.AddComponent<UiProgressBar>();
            SetReference(progress, "fill", fill);

            return SavePrefab(root, "UiProgressBar.prefab");
        }

        static GameObject BuildInputFieldPrefab()
        {
            var root = CreateUiObject("UI Input Field", null);
            SetRect(root, Vector2.zero, new Vector2(240f, 40f));

            var background = root.AddComponent<Image>();
            background.color = PrototypeUiPalette.Surface;
            ApplyRounded(background, 7f);

            var viewport = CreateUiObject("Text Area", root.transform);
            var viewport_rect = (RectTransform)viewport.transform;
            Stretch(viewport_rect, Vector2.zero, Vector2.one);
            viewport_rect.offsetMin = new Vector2(12f, 2f);
            viewport_rect.offsetMax = new Vector2(-12f, -2f);
            viewport.AddComponent<RectMask2D>();

            var input = root.AddComponent<TMP_InputField>();
            input.targetGraphic = background;
            input.textViewport = viewport_rect;
            input.lineType = TMP_InputField.LineType.SingleLine;

            var placeholder = CreateText(
                "Placeholder",
                viewport.transform,
                "검색",
                14,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                new Color(
                    PrototypeUiPalette.MutedInk.r,
                    PrototypeUiPalette.MutedInk.g,
                    PrototypeUiPalette.MutedInk.b,
                    0.65f));
            Stretch(placeholder.rectTransform, Vector2.zero, Vector2.one);

            var text = CreateText(
                "Text",
                viewport.transform,
                string.Empty,
                14,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            Stretch(text.rectTransform, Vector2.zero, Vector2.one);

            input.textComponent = text;
            input.placeholder = placeholder;

            var view = root.AddComponent<UiInputFieldView>();
            SetReference(view, "input_field", input);

            return SavePrefab(root, "UiInputField.prefab");
        }

        static GameObject BuildItemIconPrefab()
        {
            var root = CreateUiObject("Item Icon", null);
            SetRect(root, Vector2.zero, new Vector2(24f, 24f));

            var image = root.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;

            var view = root.AddComponent<ItemIconView>();
            SetReference(view, "icon", image);

            return SavePrefab(root, "ItemIcon.prefab");
        }

        static GameObject BuildResearchCostPrefab(GameObject item_icon_prefab)
        {
            var root = CreateUiObject("Research Cost", null);
            SetRect(root, Vector2.zero, new Vector2(122f, 22f));
            var layout = root.AddComponent<LayoutElement>();
            layout.preferredWidth = 122f;
            layout.preferredHeight = 22f;

            var icon = InstantiatePrefab(item_icon_prefab, root.transform);
            icon.name = "Item Icon";
            AnchorTopLeft(
                (RectTransform)icon.transform,
                Vector2.zero,
                new Vector2(20f, 20f));

            var quantity = CreateText(
                "Quantity",
                root.transform,
                "0/0",
                12,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Coral);
            AnchorTopLeft(
                quantity.rectTransform,
                new Vector2(23f, 0f),
                new Vector2(99f, 20f));
            quantity.overflowMode = TextOverflowModes.Overflow;

            var view = root.AddComponent<ResearchCostView>();
            SetReference(
                view,
                "item_icon",
                icon.GetComponent<ItemIconView>());
            SetReference(view, "quantity", quantity);
            return SavePrefab(root, "ResearchCost.prefab");
        }

        static GameObject BuildResearchNodePrefab(GameObject research_cost_prefab)
        {
            var root = CreateUiObject("Research Node", null);
            SetRect(root, Vector2.zero, new Vector2(150f, 126f));

            var background = root.AddComponent<Image>();
            background.color = PrototypeUiPalette.Surface;
            ApplyRounded(background, 12f);

            var outline = root.AddComponent<Outline>();
            outline.effectColor = PrototypeUiPalette.Gold;
            outline.effectDistance = new Vector2(3f, -3f);

            var button = root.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.8f);
            colors.pressedColor = new Color(0.9f, 0.82f, 0.66f);
            colors.disabledColor = Color.white;
            button.colors = colors;
            root.AddComponent<UiButtonMotion>();
            var canvas_group = root.AddComponent<CanvasGroup>();

            var icon_object = CreateUiObject("Research Icon", root.transform);
            var icon = icon_object.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            AnchorTopLeft(
                (RectTransform)icon_object.transform,
                new Vector2(49f, -7f),
                new Vector2(52f, 52f));

            var name = CreateText(
                "Research Name",
                root.transform,
                "기초 물류",
                14,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                name.rectTransform,
                new Vector2(8f, -61f),
                new Vector2(134f, 19f));

            var state = CreateText(
                "State",
                root.transform,
                "연구 가능",
                10,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.TealInk);
            AnchorTopLeft(
                state.rectTransform,
                new Vector2(8f, -80f),
                new Vector2(134f, 16f));

            var costs = CreateUiObject("Costs", root.transform);
            var costs_rect = (RectTransform)costs.transform;
            AnchorTopLeft(
                costs_rect,
                new Vector2(8f, -99f),
                new Vector2(134f, 22f));

            var view = root.AddComponent<ResearchNodeView>();
            SetReference(view, "button", button);
            SetReference(view, "background", background);
            SetReference(view, "outline", outline);
            SetReference(view, "icon", icon);
            SetReference(view, "research_name", name);
            SetReference(view, "state_label", state);
            SetReference(view, "costs_root", costs_rect);
            SetReference(
                view,
                "cost_prefab",
                research_cost_prefab.GetComponent<ResearchCostView>());
            SetReference(view, "canvas_group", canvas_group);
            return SavePrefab(root, "ResearchNode.prefab");
        }

        static GameObject BuildRouteDraftBubblePrefab()
        {
            var root = CreateUiObject("Route Draft Bubble", null);
            SetRect(root, Vector2.zero, new Vector2(80f, 50f));
            var root_rect = (RectTransform)root.transform;
            root_rect.pivot = new Vector2(0.5f, 0f);
            var bubble = root.AddComponent<RouteDraftBubbleGraphic>();
            bubble.raycastTarget = false;
            bubble.SetColors(
                new Color(0.48f, 0.5f, 0.48f),
                PrototypeUiPalette.Surface);

            var label = CreateText(
                "Label",
                root.transform,
                "5/9",
                15,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.Ink);
            var label_rect = label.rectTransform;
            label_rect.anchorMin = new Vector2(0f, 0f);
            label_rect.anchorMax = new Vector2(1f, 0f);
            label_rect.pivot = new Vector2(0.5f, 0f);
            label_rect.anchoredPosition = new Vector2(0f, 14f);
            label_rect.sizeDelta = new Vector2(-16f, 34f);
            label.overflowMode = TextOverflowModes.Overflow;

            var view = root.AddComponent<RouteDraftBubbleView>();
            SetReference(view, "label", label);
            return SavePrefab(root, "RouteDraftBubble.prefab");
        }

        static GameObject BuildCargoRuleBadgePrefab(GameObject item_icon_prefab)
        {
            var root = CreateUiObject("Cargo Rule Badge", null);
            SetRect(root, Vector2.zero, new Vector2(30f, 26f));
            var layout = root.AddComponent<LayoutElement>();
            layout.preferredWidth = 30f;
            layout.preferredHeight = 26f;

            var item_icon = InstantiatePrefab(item_icon_prefab, root.transform);
            item_icon.name = "Item Icon";
            SetRect(item_icon, new Vector2(-2f, 1f), new Vector2(22f, 22f));

            var operation = CreateUiObject("Operation", root.transform);
            var operation_image = operation.AddComponent<Image>();
            operation_image.color = PrototypeUiPalette.Teal;
            operation_image.raycastTarget = false;
            ApplyRounded(operation_image, 6f);
            SetRect(operation, new Vector2(9f, -7f), new Vector2(12f, 12f));

            var sign = CreateText(
                "Sign",
                operation.transform,
                "+",
                10,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.Surface);
            Stretch(sign.rectTransform, Vector2.zero, Vector2.one);

            var view = root.AddComponent<CargoRuleBadgeView>();
            SetReference(
                view,
                "item_icon",
                item_icon.GetComponent<ItemIconView>());
            SetReference(view, "operation_background", operation_image);
            SetReference(view, "operation_sign", sign);

            return SavePrefab(root, "CargoRuleBadge.prefab");
        }

        static GameObject BuildBuildingCostPrefab(GameObject item_icon_prefab)
        {
            var root = CreateUiObject("Building Cost", null);
            SetRect(root, Vector2.zero, new Vector2(44f, 22f));
            var layout = root.AddComponent<LayoutElement>();
            layout.preferredWidth = 44f;
            layout.preferredHeight = 22f;

            var item_icon = InstantiatePrefab(item_icon_prefab, root.transform);
            item_icon.name = "Item Icon";
            SetRect(item_icon, new Vector2(-11f, 0f), new Vector2(20f, 20f));

            var amount = CreateText(
                "Amount",
                root.transform,
                "0",
                14,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                amount.gameObject,
                new Vector2(12f, 0f),
                new Vector2(20f, 22f));

            var view = root.AddComponent<BuildingCostView>();
            SetReference(
                view,
                "item_icon",
                item_icon.GetComponent<ItemIconView>());
            SetReference(view, "amount", amount);

            return SavePrefab(root, "BuildingCost.prefab");
        }

        static GameObject BuildBuildingDetailCostPrefab(
            GameObject item_icon_prefab)
        {
            var root = CreateUiObject("Building Detail Cost", null);
            SetRect(root, Vector2.zero, new Vector2(84f, 36f));
            var layout = root.AddComponent<LayoutElement>();
            layout.preferredWidth = 84f;
            layout.preferredHeight = 36f;

            var item_icon = InstantiatePrefab(item_icon_prefab, root.transform);
            item_icon.name = "Item Icon";
            SetRect(item_icon, new Vector2(-25f, 0f), new Vector2(30f, 30f));

            var amount = CreateText(
                "Amount",
                root.transform,
                "0 / 0",
                14,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                amount.gameObject,
                new Vector2(17f, 0f),
                new Vector2(52f, 28f));

            var view = root.AddComponent<BuildingDetailCostView>();
            SetReference(
                view,
                "item_icon",
                item_icon.GetComponent<ItemIconView>());
            SetReference(view, "amount", amount);

            return SavePrefab(root, "BuildingDetailCost.prefab");
        }

        static GameObject BuildBuildingDetailPanelPrefab(
            GameObject panel_prefab,
            GameObject building_detail_cost_prefab)
        {
            var root = InstantiatePrefab(panel_prefab, null);
            root.name = "Building Detail Panel";
            SetRect(root, Vector2.zero, new Vector2(308f, 250f));

            var sprite_object = CreateUiObject(
                "Building Sprite",
                root.transform);
            var sprite = sprite_object.AddComponent<Image>();
            sprite.preserveAspect = true;
            sprite.raycastTarget = false;
            SetRect(
                sprite_object,
                new Vector2(-94f, 69f),
                new Vector2(86f, 86f));

            var name = CreateText(
                "Building Name",
                root.transform,
                "건물",
                20,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                name.gameObject,
                new Vector2(49f, 93f),
                new Vector2(174f, 30f));

            var description = CreateText(
                "Description",
                root.transform,
                "건물 상세 설명",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                PrototypeUiPalette.MutedInk);
            description.textWrappingMode = TextWrappingModes.Normal;
            SetRect(
                description.gameObject,
                new Vector2(49f, 46f),
                new Vector2(174f, 62f));

            var costs_label = CreateText(
                "Costs Label",
                root.transform,
                "건설 재료  ·  보유 / 필요",
                12,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                costs_label.gameObject,
                new Vector2(0f, -22f),
                new Vector2(272f, 24f));

            var costs = CreateUiObject("Construction Costs", root.transform);
            SetRect(
                costs,
                new Vector2(0f, -65f),
                new Vector2(272f, 42f));
            var costs_layout = costs.AddComponent<HorizontalLayoutGroup>();
            costs_layout.spacing = 8f;
            costs_layout.childAlignment = TextAnchor.MiddleLeft;
            costs_layout.childControlWidth = false;
            costs_layout.childControlHeight = false;
            costs_layout.childForceExpandWidth = false;
            costs_layout.childForceExpandHeight = false;

            var controls = CreateText(
                "Controls",
                root.transform,
                "R: 회전  ·  ESC: 선택 취소",
                11,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            SetRect(
                controls.gameObject,
                new Vector2(0f, -101f),
                new Vector2(272f, 22f));

            var view = root.AddComponent<BuildingDetailPanelView>();
            var visibility = AddVisibility(
                root,
                UiEntrance.SlideUp,
                180f);
            SetReference(view, "visibility", visibility);
            SetReference(view, "building_sprite", sprite);
            SetReference(view, "building_name", name);
            SetReference(view, "description", description);
            SetReference(
                view,
                "costs_root",
                costs.GetComponent<RectTransform>());
            SetReference(
                view,
                "cost_prefab",
                building_detail_cost_prefab
                    .GetComponent<BuildingDetailCostView>());

            return SavePrefab(root, "BuildingDetailPanel.prefab");
        }

        static GameObject BuildInventoryItemRowPrefab(
            GameObject item_icon_prefab)
        {
            var root = CreateUiObject("Inventory Item Row", null);
            AnchorTopLeft(
                (RectTransform)root.transform,
                Vector2.zero,
                new Vector2(156f, 28f));

            var item_icon = InstantiatePrefab(item_icon_prefab, root.transform);
            item_icon.name = "Item Icon";
            SetRect(item_icon, new Vector2(-67f, 0f), new Vector2(22f, 22f));

            var item_name = CreateText(
                "Item Name",
                root.transform,
                "아이템",
                13,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                item_name.gameObject,
                new Vector2(-13f, 0f),
                new Vector2(82f, 24f));

            var quantity = CreateText(
                "Quantity",
                root.transform,
                "0",
                14,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineRight,
                PrototypeUiPalette.MutedInk);
            SetRect(
                quantity.gameObject,
                new Vector2(53f, 0f),
                new Vector2(54f, 24f));

            var view = root.AddComponent<InventoryItemRowView>();
            SetReference(
                view,
                "item_icon",
                item_icon.GetComponent<ItemIconView>());
            SetReference(view, "item_name", item_name);
            SetReference(view, "quantity", quantity);

            return SavePrefab(root, "InventoryItemRow.prefab");
        }

        static GameObject BuildInventoryTooltipItemPrefab(
            GameObject item_icon_prefab)
        {
            var root = CreateUiObject("Inventory Tooltip Item", null);
            SetRect(root, Vector2.zero, new Vector2(58f, 24f));

            var icon = InstantiatePrefab(item_icon_prefab, root.transform);
            icon.name = "Item Icon";
            SetRect(icon, new Vector2(-18f, 0f), new Vector2(22f, 22f));

            var quantity = CreateText(
                "Quantity",
                root.transform,
                "0",
                13,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                quantity.gameObject,
                new Vector2(13f, 0f),
                new Vector2(30f, 22f));
            quantity.raycastTarget = false;

            var view = root.AddComponent<InventoryTooltipItemView>();
            SetReference(
                view,
                "item_icon",
                icon.GetComponent<ItemIconView>());
            SetReference(view, "quantity", quantity);
            return SavePrefab(root, "InventoryTooltipItem.prefab");
        }

        static GameObject BuildWorldInventoryPopupPrefab(
            GameObject inventory_item_row_prefab,
            GameObject button_prefab)
        {
            var root = CreateUiObject("World Inventory Popup", null);
            var rect = (RectTransform)root.transform;
            SetRect(root, Vector2.zero, new Vector2(220f, 112f));
            rect.pivot = new Vector2(0.5f, 0f);
            rect.localScale = Vector3.one * 0.006f;

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = short.MaxValue;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 16f;
            var canvas_group = root.AddComponent<CanvasGroup>();
            canvas_group.interactable = true;
            canvas_group.blocksRaycasts = true;
            root.AddComponent<GraphicRaycaster>();

            var background = root.AddComponent<Image>();
            background.color = new Color(
                PrototypeUiPalette.Surface.r,
                PrototypeUiPalette.Surface.g,
                PrototypeUiPalette.Surface.b,
                0.96f);
            background.raycastTarget = false;
            ApplyRounded(background, 12f);
            var outline = root.AddComponent<Outline>();
            outline.effectColor = new Color(
                PrototypeUiPalette.Ink.r,
                PrototypeUiPalette.Ink.g,
                PrototypeUiPalette.Ink.b,
                0.22f);
            outline.effectDistance = new Vector2(1f, -1f);

            var title = CreateText(
                "Title",
                root.transform,
                "화물 0/0",
                15,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(12f, -8f),
                new Vector2(196f, 24f));

            var separator = CreateUiObject("Separator", root.transform);
            var separator_image = separator.AddComponent<Image>();
            separator_image.color = PrototypeUiPalette.Line;
            separator_image.raycastTarget = false;
            AnchorTopLeft(
                (RectTransform)separator.transform,
                new Vector2(12f, -39f),
                new Vector2(196f, 1f));

            var items_root = CreateUiObject("Items", root.transform);
            var items_rect = (RectTransform)items_root.transform;
            AnchorTopLeft(
                items_rect,
                new Vector2(12f, -46f),
                new Vector2(196f, 84f));

            var empty = CreateText(
                "Empty Inventory",
                root.transform,
                "비어 있음",
                13,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                empty.rectTransform,
                new Vector2(12f, -48f),
                new Vector2(196f, 28f));

            var vessel_controls = CreateUiObject(
                "Vessel Controls",
                root.transform);
            var vessel_controls_rect =
                (RectTransform)vessel_controls.transform;
            AnchorTopLeft(
                vessel_controls_rect,
                new Vector2(12f, -74f),
                new Vector2(196f, 94f));

            var vessel_route = CreateText(
                "Route",
                vessel_controls.transform,
                "현재 호선",
                12,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                vessel_route.rectTransform,
                Vector2.zero,
                new Vector2(196f, 22f));

            var change_route = CreateButton(
                button_prefab,
                vessel_controls.transform,
                "Change Route",
                "호선 변경",
                new Vector2(0f, -26f),
                new Vector2(94f, 30f));
            var clear_vessel_cargo = CreateButton(
                button_prefab,
                vessel_controls.transform,
                "Clear Cargo",
                "화물 비우기",
                new Vector2(102f, -26f),
                new Vector2(94f, 30f));
            var destroy_vessel = CreateButton(
                button_prefab,
                vessel_controls.transform,
                "Destroy Vessel",
                "선박 파괴",
                new Vector2(0f, -62f),
                new Vector2(196f, 30f));

            var building_controls = CreateUiObject(
                "Building Controls",
                root.transform);
            var building_controls_rect =
                (RectTransform)building_controls.transform;
            AnchorTopLeft(
                building_controls_rect,
                new Vector2(12f, -74f),
                new Vector2(196f, 58f));

            var building_status = CreateText(
                "Status",
                building_controls.transform,
                "건설 비용 환불 · 초과분 폐기",
                12,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                building_status.rectTransform,
                Vector2.zero,
                new Vector2(196f, 22f));

            var destroy_building = CreateButton(
                button_prefab,
                building_controls.transform,
                "Destroy Building",
                "건물 파괴",
                new Vector2(0f, -26f),
                new Vector2(196f, 30f));

            var view = root.AddComponent<WorldInventoryPopupView>();
            SetReference(view, "panel", rect);
            SetReference(view, "title", title);
            SetReference(view, "items_root", items_rect);
            SetReference(
                view,
                "item_row_prefab",
                inventory_item_row_prefab
                    .GetComponent<InventoryItemRowView>());
            SetReference(view, "empty_inventory", empty);
            SetReference(
                view,
                "vessel_controls",
                vessel_controls_rect);
            SetReference(view, "vessel_route", vessel_route);
            SetReference(view, "change_route_button", change_route);
            SetReference(
                view,
                "clear_vessel_cargo_button",
                clear_vessel_cargo);
            SetReference(
                view,
                "destroy_vessel_button",
                destroy_vessel);
            SetReference(
                view,
                "building_controls",
                building_controls_rect);
            SetReference(view, "building_status", building_status);
            SetReference(
                view,
                "destroy_building_button",
                destroy_building);

            return SavePrefab(root, "WorldInventoryPopup.prefab");
        }

        static GameObject BuildRequirementPrefab(
            GameObject progress_prefab,
            GameObject item_icon_prefab)
        {
            var root = CreateUiObject("Export Requirement Row", null);
            var root_rect = (RectTransform)root.transform;
            AnchorTopLeft(
                root_rect,
                Vector2.zero,
                new Vector2(358f, 43f));

            var item_icon = InstantiatePrefab(item_icon_prefab, root.transform);
            item_icon.name = "Item Icon";
            AnchorTopLeft(
                (RectTransform)item_icon.transform,
                Vector2.zero,
                new Vector2(22f, 22f));

            var item_name = CreateText(
                "Item Name",
                root.transform,
                "화물",
                14,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                item_name.rectTransform,
                new Vector2(28f, 0f),
                new Vector2(152f, 22f));

            var quantity = CreateText(
                "Quantity",
                root.transform,
                "0 / 0",
                14,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineRight,
                PrototypeUiPalette.MutedInk);
            AnchorTopRight(
                quantity.rectTransform,
                Vector2.zero,
                new Vector2(140f, 22f));

            var progress_instance = InstantiatePrefab(progress_prefab, root.transform);
            progress_instance.name = "Progress";
            AnchorTopLeft(
                (RectTransform)progress_instance.transform,
                new Vector2(0f, -29f),
                new Vector2(358f, 6f));

            var view = root.AddComponent<ExportRequirementRowView>();
            SetReference(
                view,
                "item_icon",
                item_icon.GetComponent<ItemIconView>());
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
            ApplyRounded(root.GetComponent<Image>(), 9f);

            root.transform.Find("Label").gameObject.SetActive(false);

            var swatch = CreateUiObject("Color", root.transform);
            var swatch_image = swatch.AddComponent<Image>();
            swatch_image.color = PrototypeUiPalette.Teal;
            swatch_image.raycastTarget = false;
            ApplyRounded(swatch_image, 4f);
            SetRect(swatch, new Vector2(-134f, 0f), new Vector2(8f, 34f));

            var route_name = CreateText(
                "Route Name",
                root.transform,
                "호선",
                15,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                route_name.gameObject,
                new Vector2(-49f, 9f),
                new Vector2(154f, 22f));

            var route_meta = CreateText(
                "Route Meta",
                root.transform,
                "운행 / 선박 0척",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            SetRect(
                route_meta.gameObject,
                new Vector2(-49f, -11f),
                new Vector2(154f, 18f));

            var port_count = CreateText(
                "Port Count",
                root.transform,
                "2항구",
                11,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineRight,
                PrototypeUiPalette.MutedInk);
            SetRect(
                port_count.gameObject,
                new Vector2(122f, 0f),
                new Vector2(40f, 26f));

            var row = root.AddComponent<RouteListRowView>();
            SetReference(row, "button", root.GetComponent<UiButtonView>());
            SetReference(row, "color_swatch", swatch_image);
            SetReference(row, "route_name", route_name);
            SetReference(row, "route_meta", route_meta);
            SetReference(row, "port_count", port_count);

            return SavePrefab(root, "RouteListRow.prefab");
        }

        static GameObject BuildRoutePortTooltipRowPrefab(
            GameObject item_icon_prefab)
        {
            var root = CreateUiObject("Route Port Tooltip Row", null);
            SetRect(root, Vector2.zero, new Vector2(108f, 26f));

            var icon = InstantiatePrefab(item_icon_prefab, root.transform);
            icon.name = "Item Icon";
            SetRect(icon, new Vector2(-43f, 0f), new Vector2(20f, 20f));

            var amount = CreateText(
                "Amount",
                root.transform,
                "모두",
                13,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineRight,
                PrototypeUiPalette.Ink);
            SetRect(
                amount.gameObject,
                new Vector2(-16f, 0f),
                new Vector2(30f, 22f));

            var operation_badge = CreateUiObject(
                "Operation Badge",
                root.transform);
            SetRect(
                operation_badge,
                new Vector2(31f, 0f),
                new Vector2(40f, 22f));
            var operation_background = operation_badge.AddComponent<Image>();
            operation_background.color = PrototypeUiPalette.Coral;
            operation_background.raycastTarget = false;
            ApplyRounded(operation_background, 8f);

            var operation = CreateText(
                "Operation",
                operation_badge.transform,
                "하적",
                12,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Color.white);
            Stretch(operation.rectTransform, Vector2.zero, Vector2.one);
            operation.raycastTarget = false;

            var view = root.AddComponent<RoutePortTooltipRowView>();
            SetReference(
                view,
                "item_icon",
                icon.GetComponent<ItemIconView>());
            SetReference(view, "amount", amount);
            SetReference(
                view,
                "operation_background",
                operation_background);
            SetReference(view, "operation", operation);
            return SavePrefab(root, "RoutePortTooltipRow.prefab");
        }

        static GameObject BuildCargoRuleChoicePrefab(
            GameObject button_prefab,
            GameObject item_icon_prefab)
        {
            var root = InstantiatePrefab(button_prefab, null);
            root.name = "Cargo Rule Choice";
            SetRect(root, Vector2.zero, Vector2.one * 48f);
            root.GetComponent<UiButtonView>().SetLabel("ALL");

            var icon = InstantiatePrefab(item_icon_prefab, root.transform);
            icon.name = "Item Icon";
            SetRect(icon, Vector2.zero, Vector2.one * 30f);
            icon.SetActive(false);

            var view = root.AddComponent<CargoRuleChoiceView>();
            SetReference(view, "button", root.GetComponent<UiButtonView>());
            SetReference(
                view,
                "item_icon",
                icon.GetComponent<ItemIconView>());
            return SavePrefab(root, "CargoRuleChoice.prefab");
        }

        static GameObject BuildCargoRulePrefab(
            GameObject button_prefab,
            GameObject cargo_rule_badge_prefab)
        {
            var root = CreateUiObject("Cargo Rule Row", null);
            SetRect(root, Vector2.zero, new Vector2(492f, 54f));
            var background = root.AddComponent<Image>();
            background.color = PrototypeUiPalette.Cream;
            background.raycastTarget = true;
            ApplyRounded(background, 10f);

            var item_badge = InstantiatePrefab(
                cargo_rule_badge_prefab,
                root.transform);
            item_badge.name = "Item Badge";
            SetRect(item_badge, new Vector2(-224f, 0f), new Vector2(30f, 26f));

            var item_name = CreateText(
                "Item Name",
                root.transform,
                "아이템을",
                14,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                item_name.gameObject,
                new Vector2(-162f, 0f),
                new Vector2(90f, 30f));

            var operation = CreateButton(
                button_prefab,
                root.transform,
                "Operation",
                "선적",
                Vector2.zero,
                new Vector2(124f, 38f));
            SetRect(
                operation.gameObject,
                new Vector2(137f, 0f),
                new Vector2(84f, 38f));
            SetColor(
                operation,
                "normal_color",
                PrototypeUiPalette.Teal);
            SetColor(
                operation,
                "selected_color",
                PrototypeUiPalette.Coral);
            SetColor(
                operation,
                "normal_text_color",
                Color.white);
            SetColor(
                operation,
                "selected_text_color",
                Color.white);
            var operation_colors = operation.Button.colors;
            operation_colors.normalColor = Color.white;
            operation_colors.selectedColor = Color.white;
            operation_colors.disabledColor = Color.white;
            operation.Button.colors = operation_colors;

            var target = CreateUiObject("Target Slider", root.transform);
            SetRect(target, new Vector2(-48f, 0f), new Vector2(126f, 30f));
            var slider = target.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.wholeNumbers = true;

            var track = CreateUiObject("Track", target.transform);
            var track_rect = (RectTransform)track.transform;
            Stretch(track_rect, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f));
            track_rect.offsetMin = new Vector2(7f, -4f);
            track_rect.offsetMax = new Vector2(-7f, 4f);
            var track_image = track.AddComponent<Image>();
            track_image.color = new Color(
                PrototypeUiPalette.Teal.r,
                PrototypeUiPalette.Teal.g,
                PrototypeUiPalette.Teal.b,
                0.22f);
            track_image.raycastTarget = false;
            ApplyRounded(track_image, 4f);

            var fill_area = CreateUiObject("Fill Area", target.transform);
            var fill_area_rect = (RectTransform)fill_area.transform;
            Stretch(fill_area_rect, Vector2.zero, Vector2.one);
            fill_area_rect.offsetMin = new Vector2(7f, 11f);
            fill_area_rect.offsetMax = new Vector2(-7f, -11f);
            var fill = CreateUiObject("Fill", fill_area.transform);
            var fill_rect = (RectTransform)fill.transform;
            Stretch(fill_rect, Vector2.zero, Vector2.one);
            var fill_image = fill.AddComponent<Image>();
            fill_image.color = PrototypeUiPalette.Teal;
            fill_image.raycastTarget = false;
            ApplyRounded(fill_image, 4f);

            var handle_area = CreateUiObject("Handle Slide Area", target.transform);
            var handle_area_rect = (RectTransform)handle_area.transform;
            Stretch(handle_area_rect, Vector2.zero, Vector2.one);
            handle_area_rect.offsetMin = new Vector2(8f, 0f);
            handle_area_rect.offsetMax = new Vector2(-8f, 0f);
            var handle = CreateUiObject("Handle", handle_area.transform);
            SetRect(handle, Vector2.zero, new Vector2(18f, 18f));
            var handle_image = handle.AddComponent<Image>();
            handle_image.color = PrototypeUiPalette.Teal;
            ApplyRounded(handle_image, 9f);

            slider.fillRect = fill_rect;
            slider.handleRect = (RectTransform)handle.transform;
            slider.targetGraphic = handle_image;

            var target_label = CreateText(
                "Target Label",
                root.transform,
                "0",
                13,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.Ink);
            SetRect(
                target_label.gameObject,
                new Vector2(34f, 0f),
                new Vector2(38f, 30f));

            var unit = CreateText(
                "Unit",
                root.transform,
                "개까지",
                13,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            SetRect(
                unit.gameObject,
                new Vector2(70f, 0f),
                new Vector2(42f, 30f));

            var remove = CreateButton(
                button_prefab,
                root.transform,
                "Remove",
                "X",
                Vector2.zero,
                new Vector2(38f, 38f));
            SetRect(
                remove.gameObject,
                new Vector2(220f, 0f),
                new Vector2(38f, 38f));

            var view = root.AddComponent<CargoRuleEditorRowView>();
            SetReference(
                view,
                "item_badge",
                item_badge.GetComponent<CargoRuleBadgeView>());
            SetReference(view, "item_name", item_name);
            SetReference(view, "operation_button", operation);
            SetReference(view, "target_slider", slider);
            SetReference(view, "target_label", target_label);
            SetReference(view, "remove_button", remove);

            return SavePrefab(root, "CargoRuleEditorRow.prefab");
        }

        static GameObject BuildBuildingCardPrefab(
            GameObject button_prefab,
            GameObject building_cost_prefab)
        {
            var root = InstantiatePrefab(button_prefab, null);
            root.name = "Building Card";
            SetRect(root, Vector2.zero, new Vector2(144f, 96f));
            ApplyRounded(root.GetComponent<Image>(), 10f);
            root.transform.Find("Label").gameObject.SetActive(false);

            var icon_object = CreateUiObject("Building Icon", root.transform);
            var icon = icon_object.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            SetRect(
                icon_object,
                new Vector2(-44f, 22f),
                new Vector2(42f, 42f));

            var building_name = CreateText(
                "Building Name",
                root.transform,
                "건물",
                16,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                building_name.gameObject,
                new Vector2(29f, 26f),
                new Vector2(78f, 24f));

            var footprint = CreateText(
                "Footprint",
                root.transform,
                "1x1 / 육지",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            SetRect(
                footprint.gameObject,
                new Vector2(29f, 5f),
                new Vector2(78f, 18f));

            var construction_costs = CreateUiObject(
                "Construction Costs",
                root.transform);
            SetRect(
                construction_costs,
                new Vector2(8f, -27f),
                new Vector2(108f, 24f));
            var costs_layout =
                construction_costs.AddComponent<HorizontalLayoutGroup>();
            costs_layout.spacing = 4f;
            costs_layout.childAlignment = TextAnchor.MiddleLeft;
            costs_layout.childControlWidth = false;
            costs_layout.childControlHeight = false;
            costs_layout.childForceExpandWidth = false;
            costs_layout.childForceExpandHeight = false;

            var view = root.AddComponent<BuildingCardView>();
            SetReference(view, "button", root.GetComponent<UiButtonView>());
            SetReference(view, "building_icon", icon);
            SetReference(view, "building_name", building_name);
            SetReference(view, "footprint", footprint);
            SetReference(
                view,
                "construction_costs",
                construction_costs.GetComponent<RectTransform>());
            SetReference(
                view,
                "construction_cost_prefab",
                building_cost_prefab.GetComponent<BuildingCostView>());

            return SavePrefab(root, "BuildingCard.prefab");
        }

        static GameObject BuildVesselPurchaseCardPrefab(
            GameObject button_prefab,
            GameObject building_cost_prefab)
        {
            var root = InstantiatePrefab(button_prefab, null);
            root.name = "Vessel Purchase Card";
            SetRect(root, Vector2.zero, new Vector2(144f, 106f));
            ApplyRounded(root.GetComponent<Image>(), 10f);
            root.transform.Find("Label").gameObject.SetActive(false);

            var preview = CreateVesselPreview(
                root.transform,
                "Vessel Preview",
                new Vector2(-40f, 23f),
                new Vector2(46f, 38f));

            var vessel_name = CreateText(
                "Vessel Name",
                root.transform,
                "일반 선박",
                15,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                vessel_name.gameObject,
                new Vector2(29f, 31f),
                new Vector2(78f, 24f));

            var specifications = CreateText(
                "Specifications",
                root.transform,
                "화물 18 · 속력 0.25",
                10,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            SetRect(
                specifications.gameObject,
                new Vector2(29f, 11f),
                new Vector2(78f, 18f));

            var costs = CreateUiObject("Purchase Costs", root.transform);
            SetRect(
                costs,
                new Vector2(8f, -31f),
                new Vector2(108f, 24f));
            var costs_layout = costs.AddComponent<HorizontalLayoutGroup>();
            costs_layout.spacing = 4f;
            costs_layout.childAlignment = TextAnchor.MiddleLeft;
            costs_layout.childControlWidth = false;
            costs_layout.childControlHeight = false;
            costs_layout.childForceExpandWidth = false;
            costs_layout.childForceExpandHeight = false;

            var view = root.AddComponent<VesselPurchaseCardView>();
            SetReference(view, "button", root.GetComponent<UiButtonView>());
            SetReference(view, "vessel_preview", preview);
            SetReference(view, "vessel_name", vessel_name);
            SetReference(view, "specifications", specifications);
            SetReference(
                view,
                "costs_root",
                costs.GetComponent<RectTransform>());
            SetReference(
                view,
                "cost_prefab",
                building_cost_prefab.GetComponent<BuildingCostView>());

            return SavePrefab(root, "VesselPurchaseCard.prefab");
        }

        static GameObject BuildVesselDetailPanelPrefab(
            GameObject panel_prefab,
            GameObject building_detail_cost_prefab)
        {
            var root = InstantiatePrefab(panel_prefab, null);
            root.name = "Vessel Detail Panel";
            SetRect(root, Vector2.zero, new Vector2(308f, 250f));

            var preview = CreateVesselPreview(
                root.transform,
                "Vessel Preview",
                new Vector2(-94f, 69f),
                new Vector2(86f, 86f));

            var name = CreateText(
                "Vessel Name",
                root.transform,
                "일반 선박",
                20,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                name.gameObject,
                new Vector2(49f, 93f),
                new Vector2(174f, 30f));

            var specifications = CreateText(
                "Specifications",
                root.transform,
                "화물칸 18 · 속력 0.25칸/tick",
                11,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Teal);
            SetRect(
                specifications.gameObject,
                new Vector2(49f, 68f),
                new Vector2(174f, 22f));

            var description = CreateText(
                "Description",
                root.transform,
                "선택한 호선을 따라 화물을 운송하는 기본 선박입니다.",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                PrototypeUiPalette.MutedInk);
            description.textWrappingMode = TextWrappingModes.Normal;
            SetRect(
                description.gameObject,
                new Vector2(49f, 31f),
                new Vector2(174f, 48f));

            var costs_label = CreateText(
                "Costs Label",
                root.transform,
                "구매 재료  ·  보유 / 필요",
                12,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            SetRect(
                costs_label.gameObject,
                new Vector2(0f, -22f),
                new Vector2(272f, 24f));

            var costs = CreateUiObject("Purchase Costs", root.transform);
            SetRect(
                costs,
                new Vector2(0f, -65f),
                new Vector2(272f, 42f));
            var costs_layout = costs.AddComponent<HorizontalLayoutGroup>();
            costs_layout.spacing = 8f;
            costs_layout.childAlignment = TextAnchor.MiddleLeft;
            costs_layout.childControlWidth = false;
            costs_layout.childControlHeight = false;
            costs_layout.childForceExpandWidth = false;
            costs_layout.childForceExpandHeight = false;

            var controls = CreateText(
                "Controls",
                root.transform,
                "호선 위 클릭: 배치  ·  ESC: 선택 취소",
                11,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            SetRect(
                controls.gameObject,
                new Vector2(0f, -101f),
                new Vector2(272f, 22f));

            var view = root.AddComponent<VesselDetailPanelView>();
            var visibility = AddVisibility(
                root,
                UiEntrance.SlideUp,
                180f);
            SetReference(view, "visibility", visibility);
            SetReference(view, "vessel_preview", preview);
            SetReference(view, "vessel_name", name);
            SetReference(view, "description", description);
            SetReference(view, "specifications", specifications);
            SetReference(
                view,
                "costs_root",
                costs.GetComponent<RectTransform>());
            SetReference(
                view,
                "cost_prefab",
                building_detail_cost_prefab
                    .GetComponent<BuildingDetailCostView>());

            return SavePrefab(root, "VesselDetailPanel.prefab");
        }

        static VesselVisualPreviewView CreateVesselPreview(
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size)
        {
            var root = CreateUiObject(name, parent);
            SetRect(root, position, size);

            var fill_object = CreateUiObject("Fill", root.transform);
            Stretch(
                (RectTransform)fill_object.transform,
                Vector2.zero,
                Vector2.one);
            var fill = fill_object.AddComponent<Image>();
            fill.raycastTarget = false;
            fill.preserveAspect = true;

            var outline_object = CreateUiObject("Outline", root.transform);
            Stretch(
                (RectTransform)outline_object.transform,
                Vector2.zero,
                Vector2.one);
            var outline = outline_object.AddComponent<Image>();
            outline.raycastTarget = false;
            outline.preserveAspect = true;

            var view = root.AddComponent<VesselVisualPreviewView>();
            SetReference(view, "fill", fill);
            SetReference(view, "outline", outline);
            return view;
        }

        static GameObject BuildHudPrefab(
            GameObject panel_prefab,
            GameObject button_prefab,
            GameObject progress_prefab,
            GameObject input_field_prefab,
            GameObject requirement_prefab,
            GameObject route_row_prefab,
            GameObject route_port_tooltip_row_prefab,
            GameObject cargo_rule_prefab,
            GameObject cargo_rule_choice_prefab,
            GameObject building_card_prefab,
            GameObject building_detail_panel_prefab,
            GameObject vessel_card_prefab,
            GameObject vessel_detail_panel_prefab,
            GameObject inventory_tooltip_item_prefab,
            GameObject world_inventory_popup_prefab,
            GameObject research_node_prefab,
            GameObject research_cost_prefab,
            GameObject route_draft_bubble_prefab)
        {
            var root = CreateUiObject("Prototype HUD", null);
            Stretch((RectTransform)root.transform, Vector2.zero, Vector2.one);

            var overlay_root = CreateUiObject("Route Overlay", root.transform);
            Stretch((RectTransform)overlay_root.transform, Vector2.zero, Vector2.one);

            var card = InstantiatePrefab(panel_prefab, root.transform);
            card.name = "Export Goal Card";
            AnchorTopLeft(
                (RectTransform)card.transform,
                new Vector2(18f, -18f),
                new Vector2(390f, 342f));

            var order_name = CreateText(
                "Order Name",
                card.transform,
                "첫 제련 구리",
                20,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                order_name.rectTransform,
                new Vector2(16f, -12f),
                new Vector2(248f, 28f));

            var order_subtitle = CreateText(
                "Order Subtitle",
                card.transform,
                "수출선 출항 전 목표량 투입",
                11,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                order_subtitle.rectTransform,
                new Vector2(16f, -39f),
                new Vector2(248f, 18f));

            var order_badge = CreateUiObject("Order Badge", card.transform);
            var order_badge_image = order_badge.AddComponent<Image>();
            order_badge_image.color = new Color(
                PrototypeUiPalette.Gold.r,
                PrototypeUiPalette.Gold.g,
                PrototypeUiPalette.Gold.b,
                0.48f);
            ApplyRounded(order_badge_image, 6f);
            AnchorTopRight(
                (RectTransform)order_badge.transform,
                new Vector2(-16f, -16f),
                new Vector2(84f, 32f));

            var order_index = CreateText(
                "Order Index",
                order_badge.transform,
                "수출 2 / 3",
                12,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Color(0.44f, 0.34f, 0.13f));
            Stretch(order_index.rectTransform, Vector2.zero, Vector2.one);

            var requirements_root = CreateUiObject("Requirements", card.transform);
            var requirements_rect = (RectTransform)requirements_root.transform;
            AnchorTopLeft(
                requirements_rect,
                new Vector2(16f, -68f),
                new Vector2(358f, 137f));

            var expansion_button = CreateButton(
                button_prefab,
                card.transform,
                "Expand Requirements",
                "전체",
                new Vector2(284f, -213f),
                new Vector2(90f, 28f));

            var time_group = CreateUiObject("Time Group", card.transform);
            var time_group_rect = (RectTransform)time_group.transform;
            AnchorTopLeft(
                time_group_rect,
                new Vector2(0f, -229f),
                new Vector2(390f, 113f));

            var time_separator = CreateUiObject("Time Separator", time_group.transform);
            var time_separator_image = time_separator.AddComponent<Image>();
            time_separator_image.color = PrototypeUiPalette.Line;
            time_separator_image.raycastTarget = false;
            AnchorTopLeft(
                (RectTransform)time_separator.transform,
                new Vector2(16f, 0f),
                new Vector2(358f, 1f));

            var time_label = CreateText(
                "Time Label",
                time_group.transform,
                "다음 수출선",
                13,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                time_label.rectTransform,
                new Vector2(16f, -8f),
                new Vector2(76f, 24f));

            var remaining_time = CreateText(
                "Remaining Time",
                time_group.transform,
                "00:30",
                13,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineRight,
                new Color(0.6f, 0.44f, 0.15f));
            AnchorTopRight(
                remaining_time.rectTransform,
                new Vector2(-16f, -8f),
                new Vector2(64f, 24f));

            var time_progress_object = InstantiatePrefab(
                progress_prefab,
                time_group.transform);
            time_progress_object.name = "Time Progress";
            AnchorTopLeft(
                (RectTransform)time_progress_object.transform,
                new Vector2(92f, -16f),
                new Vector2(210f, 8f));
            time_progress_object.transform.Find("Fill").GetComponent<Image>().color =
                new Color(0.86f, 0.55f, 0.36f);

            var separator = CreateUiObject("Control Separator", time_group.transform);
            var separator_image = separator.AddComponent<Image>();
            separator_image.color = PrototypeUiPalette.Line;
            separator_image.raycastTarget = false;
            AnchorTopLeft(
                (RectTransform)separator.transform,
                new Vector2(16f, -42f),
                new Vector2(358f, 1f));

            var control_label = CreateText(
                "Control Label",
                time_group.transform,
                "시간 제어",
                11,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                control_label.rectTransform,
                new Vector2(150f, -57f),
                new Vector2(72f, 32f));

            var shipment_status = CreateUiObject(
                "Shipment Status",
                time_group.transform);
            var shipment_status_rect =
                (RectTransform)shipment_status.transform;
            AnchorTopLeft(
                shipment_status_rect,
                new Vector2(16f, -55f),
                new Vector2(230f, 34f));

            for (var index = 0;
                 index < ExportSystem.RequiredSuccessStreak;
                 index++)
            {
                var circle = CreateUiObject(
                    $"Success {index + 1}",
                    shipment_status.transform);
                var circle_image = circle.AddComponent<Image>();
                circle_image.color = PrototypeUiPalette.Line;
                circle_image.raycastTarget = false;
                ApplyRounded(circle_image, 8f);
                var circle_rect = (RectTransform)circle.transform;
                circle_rect.anchorMin =
                    circle_rect.anchorMax = new Vector2(0f, 0.5f);
                circle_rect.pivot = new Vector2(0f, 0.5f);
                circle_rect.anchoredPosition =
                    new Vector2(index * 22f, 0f);
                circle_rect.sizeDelta = Vector2.one * 16f;
            }

            var shipment_status_text = CreateText(
                "Status",
                shipment_status.transform,
                "연속 0회 성공",
                11,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            Stretch(
                shipment_status_text.rectTransform,
                Vector2.zero,
                Vector2.one);
            shipment_status_text.rectTransform.offsetMin =
                new Vector2(72f, 0f);
            shipment_status_text.rectTransform.offsetMax =
                new Vector2(-76f, 0f);

            var shipment_failure_status = CreateText(
                "Failure",
                shipment_status.transform,
                "실패 0/3",
                11,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            Stretch(
                shipment_failure_status.rectTransform,
                Vector2.zero,
                Vector2.one);
            shipment_failure_status.rectTransform.offsetMin =
                new Vector2(156f, 0f);

            var play_pause_button = CreateButton(
                button_prefab,
                time_group.transform,
                "Play Pause",
                "II",
                new Vector2(260f, -57f),
                new Vector2(64f, 34f));
            var fast_button = CreateButton(
                button_prefab,
                time_group.transform,
                "Fast",
                "x4",
                new Vector2(332f, -57f),
                new Vector2(42f, 34f));

            var card_view = card.AddComponent<ExportGoalCardView>();
            SetReference(card_view, "order_name", order_name);
            SetReference(card_view, "order_index", order_index);
            SetReference(card_view, "requirements_root", requirements_rect);
            SetReference(
                card_view,
                "requirement_prefab",
                requirement_prefab.GetComponent<ExportRequirementRowView>());
            SetReference(card_view, "expansion_button", expansion_button);
            SetReference(card_view, "time_group", time_group_rect);
            SetReference(
                card_view,
                "time_progress",
                time_progress_object.GetComponent<UiProgressBar>());
            SetReference(card_view, "remaining_time", remaining_time);
            SetReference(
                card_view,
                "shipment_status_root",
                shipment_status_rect);
            SetReference(
                card_view,
                "shipment_status",
                shipment_status_text);
            SetReference(
                card_view,
                "shipment_failure_status",
                shipment_failure_status);
            SetReference(
                card_view,
                "play_pause_button",
                play_pause_button);
            SetReference(card_view, "fast_button", fast_button);
            var mode_rail = BuildModeRail(panel_prefab, button_prefab, root.transform);
            card.transform.SetSiblingIndex(mode_rail.transform.GetSiblingIndex() + 1);
            var research_button = CreateButton(
                button_prefab,
                root.transform,
                "Research Button",
                "연구",
                Vector2.zero,
                new Vector2(76f, 38f));
            AnchorTopLeft(
                (RectTransform)research_button.transform,
                new Vector2(420f, -18f),
                new Vector2(76f, 38f));
            var route_name_modal = BuildRouteNameModal(
                panel_prefab,
                button_prefab,
                input_field_prefab,
                root.transform);
            var route_draft_panel = BuildRouteDraftPanel(
                panel_prefab,
                button_prefab,
                root.transform);
            var edit_panel = BuildEditPanel(
                panel_prefab,
                button_prefab,
                input_field_prefab,
                route_row_prefab,
                building_card_prefab,
                building_detail_panel_prefab,
                route_name_modal,
                route_draft_panel,
                root.transform);
            var vessel_purchase_panel = BuildVesselPurchasePanel(
                panel_prefab,
                button_prefab,
                vessel_card_prefab,
                vessel_detail_panel_prefab,
                root.transform);
            var route_port_tooltip = BuildRoutePortTooltip(
                panel_prefab,
                route_port_tooltip_row_prefab,
                root.transform);
            var world_inventory_tooltip = BuildWorldInventoryTooltip(
                panel_prefab,
                inventory_tooltip_item_prefab,
                root.transform);
            var cargo_modal = BuildCargoModal(
                panel_prefab,
                button_prefab,
                cargo_rule_prefab,
                cargo_rule_choice_prefab,
                root.transform);
            var vessel_route_modal = BuildVesselRouteModal(
                panel_prefab,
                button_prefab,
                route_row_prefab,
                root.transform);
            var vessel_destroy_confirmation =
                BuildVesselDestroyConfirmation(
                    panel_prefab,
                    button_prefab,
                    root.transform);
            cargo_modal.transform.SetAsLastSibling();
            vessel_route_modal.transform.SetAsLastSibling();
            vessel_destroy_confirmation.transform.SetAsLastSibling();
            route_name_modal.transform.SetAsLastSibling();
            var research_screen = BuildResearchScreen(
                button_prefab,
                research_node_prefab,
                research_cost_prefab,
                root.transform);
            research_button.transform.SetAsLastSibling();
            research_screen.transform.SetAsLastSibling();
            var route_overlay = root.AddComponent<RouteOverlayView>();
            SetReference(
                route_overlay,
                "overlay_root",
                (RectTransform)overlay_root.transform);
            SetReference(
                route_overlay,
                "draft_bubble_prefab",
                route_draft_bubble_prefab.GetComponent<RouteDraftBubbleView>());

            var controller = root.AddComponent<PrototypeHudController>();
            SetReference(controller, "export_goal_card", card_view);
            SetReference(controller, "research_button", research_button);
            SetReference(controller, "research_screen", research_screen);
            SetReference(controller, "mode_rail", mode_rail);
            SetReference(controller, "edit_panel", edit_panel.View);
            SetReference(controller, "route_panel", edit_panel.RoutePanel);
            SetReference(controller, "route_overlay", route_overlay);
            SetReference(
                controller,
                "route_port_tooltip",
                route_port_tooltip);
            SetReference(
                controller,
                "world_inventory_tooltip",
                world_inventory_tooltip);
            SetReference(controller, "cargo_rule_modal", cargo_modal);
            SetReference(controller, "build_panel", edit_panel.BuildPanel);
            SetReference(
                controller,
                "vessel_purchase_panel",
                vessel_purchase_panel);
            SetReference(
                controller,
                "vessel_route_modal",
                vessel_route_modal);
            SetReference(
                controller,
                "vessel_destroy_confirmation",
                vessel_destroy_confirmation);
            SetReference(
                controller,
                "inventory_popup_prefab",
                world_inventory_popup_prefab
                    .GetComponent<WorldInventoryPopupView>());

            return SavePrefab(root, "PrototypeHud.prefab");
        }

        static ResearchScreenView BuildResearchScreen(
            GameObject button_prefab,
            GameObject research_node_prefab,
            GameObject research_cost_prefab,
            Transform parent)
        {
            var screen = CreateUiObject("Research Screen", parent);
            Stretch((RectTransform)screen.transform, Vector2.zero, Vector2.one);
            var background = screen.AddComponent<Image>();
            background.color = new Color(0.075f, 0.11f, 0.1f, 0.985f);
            background.raycastTarget = true;

            var title = CreateText(
                "Title",
                screen.transform,
                "연구",
                30,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Cream);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(36f, -22f),
                new Vector2(240f, 42f));

            var subtitle = CreateText(
                "Subtitle",
                screen.transform,
                "자원을 투자해 새로운 기술을 연구하세요",
                13,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                new Color(1f, 1f, 1f, 0.58f));
            AnchorTopLeft(
                subtitle.rectTransform,
                new Vector2(38f, -62f),
                new Vector2(420f, 24f));

            var close = CreateButton(
                button_prefab,
                screen.transform,
                "Close",
                "닫기  ESC",
                Vector2.zero,
                new Vector2(116f, 42f));
            AnchorTopRight(
                (RectTransform)close.transform,
                new Vector2(-30f, -24f),
                new Vector2(116f, 42f));

            var viewport = CreateUiObject("Tree Viewport", screen.transform);
            var viewport_rect = (RectTransform)viewport.transform;
            Stretch(viewport_rect, Vector2.zero, Vector2.one);
            viewport_rect.offsetMin = new Vector2(24f, 72f);
            viewport_rect.offsetMax = new Vector2(-24f, -96f);
            var viewport_input = viewport.AddComponent<Image>();
            viewport_input.color = new Color(0f, 0f, 0f, 0f);
            viewport_input.raycastTarget = true;
            viewport.AddComponent<RectMask2D>();

            var content = CreateUiObject("Tree Content", viewport.transform);
            var content_rect = (RectTransform)content.transform;
            content_rect.anchorMin = new Vector2(0.5f, 0.5f);
            content_rect.anchorMax = content_rect.anchorMin;
            content_rect.pivot = new Vector2(0.5f, 0.5f);
            content_rect.anchoredPosition = Vector2.zero;
            content_rect.sizeDelta = new Vector2(2200f, 1800f);

            var connection_object = CreateUiObject(
                "Connections",
                content.transform);
            Stretch(
                (RectTransform)connection_object.transform,
                Vector2.zero,
                Vector2.one);
            var connections = connection_object.AddComponent<
                ResearchConnectionGraphic>();
            connections.raycastTarget = false;

            var pan_zoom = viewport.AddComponent<ResearchTreePanZoom>();
            SetReference(pan_zoom, "viewport", viewport_rect);
            SetReference(pan_zoom, "content", content_rect);

            var tree = viewport.AddComponent<ResearchTreeView>();
            SetReference(tree, "content", content_rect);
            SetReference(tree, "connections", connections);
            SetReference(
                tree,
                "node_prefab",
                research_node_prefab.GetComponent<ResearchNodeView>());
            SetReference(tree, "pan_zoom", pan_zoom);

            var tooltip = BuildResearchNodeTooltip(
                research_cost_prefab,
                screen.transform);
            SetReference(tree, "tooltip", tooltip);

            var legend = CreateText(
                "Legend",
                screen.transform,
                "드래그: 이동    휠: 확대/축소",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                new Color(1f, 1f, 1f, 0.48f));
            var legend_rect = legend.rectTransform;
            legend_rect.anchorMin = new Vector2(0f, 0f);
            legend_rect.anchorMax = new Vector2(0f, 0f);
            legend_rect.pivot = new Vector2(0f, 0f);
            legend_rect.anchoredPosition = new Vector2(36f, 24f);
            legend_rect.sizeDelta = new Vector2(300f, 28f);

            var status = CreateText(
                "Status",
                screen.transform,
                "아이콘을 클릭해 연구하세요.",
                14,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.Cream);
            var status_rect = status.rectTransform;
            status_rect.anchorMin = new Vector2(0.5f, 0f);
            status_rect.anchorMax = status_rect.anchorMin;
            status_rect.pivot = new Vector2(0.5f, 0f);
            status_rect.anchoredPosition = new Vector2(0f, 22f);
            status_rect.sizeDelta = new Vector2(620f, 30f);

            var visibility = AddVisibility(screen, UiEntrance.Fade);
            var view = screen.AddComponent<ResearchScreenView>();
            SetReference(view, "visibility", visibility);
            SetReference(view, "close_button", close);
            SetReference(view, "tree", tree);
            SetReference(view, "status", status);
            screen.SetActive(false);
            return view;
        }

        static ResearchNodeTooltipView BuildResearchNodeTooltip(
            GameObject research_cost_prefab,
            Transform parent)
        {
            var panel = CreateUiObject("Research Node Tooltip", parent);
            var panel_rect = (RectTransform)panel.transform;
            panel_rect.anchorMin = Vector2.zero;
            panel_rect.anchorMax = Vector2.zero;
            panel_rect.pivot = new Vector2(0f, 1f);
            panel_rect.sizeDelta = new Vector2(340f, 190f);

            var background = panel.AddComponent<Image>();
            background.color = PrototypeUiPalette.Surface;
            background.raycastTarget = false;
            ApplyRounded(background, 12f);

            var outline = panel.AddComponent<Outline>();
            outline.effectColor = new Color(
                PrototypeUiPalette.Gold.r,
                PrototypeUiPalette.Gold.g,
                PrototypeUiPalette.Gold.b,
                0.72f);
            outline.effectDistance = new Vector2(2f, -2f);

            var title = CreateText(
                "Research Name",
                panel.transform,
                "기초 물류",
                18,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(16f, -14f),
                new Vector2(210f, 28f));

            var state_object = CreateUiObject("State Badge", panel.transform);
            var state_background = state_object.AddComponent<Image>();
            state_background.color = PrototypeUiPalette.Gold;
            state_background.raycastTarget = false;
            ApplyRounded(state_background, 7f);
            AnchorTopRight(
                (RectTransform)state_object.transform,
                new Vector2(-16f, -15f),
                new Vector2(92f, 26f));

            var state = CreateText(
                "State",
                state_object.transform,
                "연구 가능",
                11,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.Ink);
            Stretch(state.rectTransform, Vector2.zero, Vector2.one);

            var description = CreateText(
                "Description",
                panel.transform,
                "기본적인 화물 운송 체계를 연구합니다.",
                13,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                PrototypeUiPalette.MutedInk);
            description.textWrappingMode = TextWrappingModes.Normal;
            description.overflowMode = TextOverflowModes.Ellipsis;
            AnchorTopLeft(
                description.rectTransform,
                new Vector2(16f, -52f),
                new Vector2(308f, 58f));

            var separator = CreateUiObject("Separator", panel.transform);
            var separator_image = separator.AddComponent<Image>();
            separator_image.color = PrototypeUiPalette.Line;
            separator_image.raycastTarget = false;
            AnchorTopLeft(
                (RectTransform)separator.transform,
                new Vector2(16f, -119f),
                new Vector2(308f, 1f));

            var costs_label = CreateText(
                "Costs Label",
                panel.transform,
                "연구 비용  ·  보유 / 필요",
                11,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                costs_label.rectTransform,
                new Vector2(16f, -128f),
                new Vector2(308f, 20f));

            var costs = CreateUiObject("Costs", panel.transform);
            var costs_rect = (RectTransform)costs.transform;
            AnchorTopLeft(
                costs_rect,
                new Vector2(16f, -154f),
                new Vector2(308f, 46f));
            var costs_layout = costs.AddComponent<VerticalLayoutGroup>();
            costs_layout.spacing = 2f;
            costs_layout.childAlignment = TextAnchor.UpperLeft;
            costs_layout.childControlWidth = false;
            costs_layout.childControlHeight = false;
            costs_layout.childForceExpandWidth = false;
            costs_layout.childForceExpandHeight = false;

            var view = panel.AddComponent<ResearchNodeTooltipView>();
            SetReference(view, "panel", panel_rect);
            SetReference(view, "research_name", title);
            SetReference(view, "state_background", state_background);
            SetReference(view, "state_label", state);
            SetReference(view, "description", description);
            SetReference(view, "costs_root", costs_rect);
            SetReference(
                view,
                "cost_prefab",
                research_cost_prefab.GetComponent<ResearchCostView>());
            panel.SetActive(false);
            return view;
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
            panel_rect.anchoredPosition = new Vector2(18f, 0f);
            panel_rect.sizeDelta = new Vector2(86f, 152f);

            var basic = CreateButton(
                button_prefab,
                panel.transform,
                "Basic Mode",
                "[]\n기본",
                new Vector2(8f, -8f),
                new Vector2(70f, 64f));
            var edit = CreateButton(
                button_prefab,
                panel.transform,
                "Edit Mode",
                "+\n편집",
                new Vector2(8f, -80f),
                new Vector2(70f, 64f));

            var view = panel.AddComponent<ModeRailView>();
            var visibility = AddVisibility(
                panel,
                UiEntrance.SlideLeft,
                128f);
            SetReference(view, "basic_button", basic);
            SetReference(view, "edit_button", edit);
            SetReference(view, "visibility", visibility);
            return view;
        }

        static RouteNameModalView BuildRouteNameModal(
            GameObject panel_prefab,
            GameObject button_prefab,
            GameObject input_field_prefab,
            Transform parent)
        {
            var backdrop = CreateUiObject("Route Name Modal", parent);
            Stretch((RectTransform)backdrop.transform, Vector2.zero, Vector2.one);
            var backdrop_image = backdrop.AddComponent<Image>();
            backdrop_image.color = new Color(0.1f, 0.16f, 0.16f, 0.34f);
            backdrop_image.raycastTarget = true;

            var panel = InstantiatePrefab(panel_prefab, backdrop.transform);
            panel.name = "Modal Panel";
            SetRect(panel, Vector2.zero, new Vector2(460f, 238f));

            var title = CreateText(
                "Title",
                panel.transform,
                "호선 이름 입력",
                22,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(24f, -20f),
                new Vector2(360f, 32f));

            var subtitle = CreateText(
                "Subtitle",
                panel.transform,
                "생성할 호선 이름을 입력하세요.",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                subtitle.rectTransform,
                new Vector2(24f, -56f),
                new Vector2(400f, 22f));

            var input = InstantiatePrefab(input_field_prefab, panel.transform);
            input.name = "Route Name";
            AnchorTopLeft(
                (RectTransform)input.transform,
                new Vector2(24f, -88f),
                new Vector2(412f, 44f));
            var input_field = input.GetComponent<UiInputFieldView>().InputField;
            ((TMP_Text)input_field.placeholder).text = "호선 이름";

            var status = CreateText(
                "Status",
                panel.transform,
                string.Empty,
                12,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Coral);
            AnchorTopLeft(
                status.rectTransform,
                new Vector2(26f, -140f),
                new Vector2(278f, 24f));

            var confirm = CreateButton(
                button_prefab,
                panel.transform,
                "Confirm",
                "다음",
                new Vector2(244f, -180f),
                new Vector2(90f, 38f));
            var cancel = CreateButton(
                button_prefab,
                panel.transform,
                "Cancel",
                "취소",
                new Vector2(344f, -180f),
                new Vector2(90f, 38f));

            var view = backdrop.AddComponent<RouteNameModalView>();
            var visibility = AddVisibility(backdrop, UiEntrance.Fade);
            SetReference(view, "visibility", visibility);
            SetReference(view, "name_field", input_field);
            SetReference(view, "status", status);
            SetReference(view, "confirm_button", confirm);
            SetReference(view, "cancel_button", cancel);
            return view;
        }

        static RouteDraftPanelView BuildRouteDraftPanel(
            GameObject panel_prefab,
            GameObject button_prefab,
            Transform parent)
        {
            var panel = InstantiatePrefab(panel_prefab, parent);
            panel.name = "Route Draft Panel";
            var panel_rect = (RectTransform)panel.transform;
            panel_rect.anchorMin = new Vector2(0.5f, 0f);
            panel_rect.anchorMax = new Vector2(0.5f, 0f);
            panel_rect.pivot = new Vector2(0.5f, 0f);
            panel_rect.anchoredPosition = new Vector2(0f, 48f);
            panel_rect.sizeDelta = new Vector2(720f, 96f);

            var instruction = CreateText(
                "Instruction",
                panel.transform,
                "경로로 설정할 수로를 클릭하세요",
                18,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                instruction.rectTransform,
                new Vector2(22f, -14f),
                new Vector2(420f, 30f));

            var undo_hint = CreateText(
                "Undo Hint",
                panel.transform,
                "Z: 한 칸 되돌리기",
                13,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                undo_hint.rectTransform,
                new Vector2(22f, -48f),
                new Vector2(260f, 24f));

            var route_length = CreateText(
                "Route Length",
                panel.transform,
                "왕복 0/9칸",
                13,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.TealInk);
            AnchorTopLeft(
                route_length.rectTransform,
                new Vector2(282f, -48f),
                new Vector2(160f, 24f));

            var create = CreateButton(
                button_prefab,
                panel.transform,
                "Create Route",
                "호선 생성",
                new Vector2(478f, -39f),
                new Vector2(104f, 44f));
            var cancel = CreateButton(
                button_prefab,
                panel.transform,
                "Cancel",
                "취소",
                new Vector2(594f, -39f),
                new Vector2(104f, 44f));

            var view = panel.AddComponent<RouteDraftPanelView>();
            var visibility = AddVisibility(panel, UiEntrance.SlideUp);
            SetReference(view, "visibility", visibility);
            SetReference(view, "instruction", instruction);
            SetReference(view, "route_length", route_length);
            SetReference(view, "create_button", create);
            SetReference(view, "cancel_button", cancel);
            return view;
        }

        static VesselDestroyConfirmationView BuildVesselDestroyConfirmation(
            GameObject panel_prefab,
            GameObject button_prefab,
            Transform parent)
        {
            var backdrop = CreateUiObject(
                "Vessel Destroy Confirmation",
                parent);
            Stretch(
                (RectTransform)backdrop.transform,
                Vector2.zero,
                Vector2.one);
            var backdrop_image = backdrop.AddComponent<Image>();
            backdrop_image.color = new Color(0.1f, 0.16f, 0.16f, 0.42f);
            backdrop_image.raycastTarget = true;

            var panel = InstantiatePrefab(panel_prefab, backdrop.transform);
            panel.name = "Modal Panel";
            SetRect(panel, Vector2.zero, new Vector2(460f, 238f));

            var title = CreateText(
                "Title",
                panel.transform,
                "선박 파괴",
                22,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(24f, -20f),
                new Vector2(280f, 32f));

            var warning = CreateText(
                "Warning",
                panel.transform,
                "선박 건설에 사용된 비용이 환불되지 않습니다.\n"
                + "계속할까요?",
                16,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.Coral);
            warning.textWrappingMode = TextWrappingModes.Normal;
            warning.overflowMode = TextOverflowModes.Overflow;
            AnchorTopLeft(
                warning.rectTransform,
                new Vector2(30f, -70f),
                new Vector2(400f, 72f));

            var confirm = CreateButton(
                button_prefab,
                panel.transform,
                "Confirm Destroy",
                "파괴",
                new Vector2(122f, -166f),
                new Vector2(100f, 44f));
            var cancel = CreateButton(
                button_prefab,
                panel.transform,
                "Cancel",
                "취소",
                new Vector2(238f, -166f),
                new Vector2(100f, 44f));

            var visibility = AddVisibility(backdrop, UiEntrance.Scale);
            var view = backdrop.AddComponent<VesselDestroyConfirmationView>();
            SetReference(view, "visibility", visibility);
            SetReference(view, "confirm_button", confirm);
            SetReference(view, "cancel_button", cancel);
            return view;
        }

        static VesselRouteModalView BuildVesselRouteModal(
            GameObject panel_prefab,
            GameObject button_prefab,
            GameObject route_row_prefab,
            Transform parent)
        {
            var backdrop = CreateUiObject(
                "Vessel Route Modal",
                parent);
            Stretch(
                (RectTransform)backdrop.transform,
                Vector2.zero,
                Vector2.one);
            var backdrop_image = backdrop.AddComponent<Image>();
            backdrop_image.color =
                new Color(0.1f, 0.16f, 0.16f, 0.38f);
            backdrop_image.raycastTarget = true;

            var panel = InstantiatePrefab(
                panel_prefab,
                backdrop.transform);
            panel.name = "Modal Panel";
            SetRect(panel, Vector2.zero, new Vector2(520f, 500f));

            var title = CreateText(
                "Title",
                panel.transform,
                "선박 호선 변경",
                21,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(24f, -18f),
                new Vector2(360f, 32f));

            var status = CreateText(
                "Status",
                panel.transform,
                "현재 호선",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                status.rectTransform,
                new Vector2(24f, -52f),
                new Vector2(360f, 22f));

            var viewport = CreateUiObject(
                "Route Viewport",
                panel.transform);
            var viewport_rect = (RectTransform)viewport.transform;
            AnchorTopLeft(
                viewport_rect,
                new Vector2(24f, -84f),
                new Vector2(472f, 342f));
            var viewport_image = viewport.AddComponent<Image>();
            viewport_image.color = new Color(1f, 1f, 1f, 0.01f);
            viewport.AddComponent<RectMask2D>();
            var scroll = viewport.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;

            var route_list = CreateUiObject(
                "Routes",
                viewport.transform);
            var route_list_rect =
                (RectTransform)route_list.transform;
            route_list_rect.anchorMin = new Vector2(0f, 1f);
            route_list_rect.anchorMax = new Vector2(1f, 1f);
            route_list_rect.pivot = new Vector2(0.5f, 1f);
            route_list_rect.anchoredPosition = Vector2.zero;
            route_list_rect.sizeDelta = Vector2.zero;
            scroll.viewport = viewport_rect;
            scroll.content = route_list_rect;

            var close = CreateButton(
                button_prefab,
                panel.transform,
                "Close",
                "취소",
                new Vector2(398f, -446f),
                new Vector2(98f, 38f));

            var view = backdrop.AddComponent<VesselRouteModalView>();
            var visibility = AddVisibility(
                backdrop,
                UiEntrance.Fade);
            SetReference(view, "visibility", visibility);
            SetReference(view, "title", title);
            SetReference(view, "status", status);
            SetReference(
                view,
                "route_list_root",
                route_list_rect);
            SetReference(
                view,
                "route_row_prefab",
                route_row_prefab.GetComponent<RouteListRowView>());
            SetReference(view, "close_button", close);
            return view;
        }

        static RoutePortTooltipView BuildRoutePortTooltip(
            GameObject panel_prefab,
            GameObject row_prefab,
            Transform parent)
        {
            var panel = InstantiatePrefab(panel_prefab, parent);
            panel.name = "Route Port Tooltip";
            var panel_rect = (RectTransform)panel.transform;
            panel_rect.anchorMin = new Vector2(0f, 0f);
            panel_rect.anchorMax = new Vector2(0f, 0f);
            panel_rect.pivot = new Vector2(0f, 1f);
            panel_rect.sizeDelta = new Vector2(126f, 42f);
            var panel_image = panel.GetComponent<Image>();
            panel_image.raycastTarget = false;
            ApplyRounded(panel_image, 9f);

            var rows = CreateUiObject("Rows", panel.transform);
            var rows_rect = (RectTransform)rows.transform;
            Stretch(rows_rect, Vector2.zero, Vector2.one);
            rows_rect.offsetMin = new Vector2(9f, 8f);
            rows_rect.offsetMax = new Vector2(-9f, -8f);

            var empty = CreateText(
                "Empty",
                panel.transform,
                "조건 없음",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.MutedInk);
            Stretch(empty.rectTransform, Vector2.zero, Vector2.one);
            empty.raycastTarget = false;

            var view = panel.AddComponent<RoutePortTooltipView>();
            SetReference(view, "panel", panel_rect);
            SetReference(view, "rows_root", rows_rect);
            SetReference(
                view,
                "row_prefab",
                row_prefab.GetComponent<RoutePortTooltipRowView>());
            SetReference(view, "empty_label", empty.gameObject);
            return view;
        }

        static WorldInventoryTooltipView BuildWorldInventoryTooltip(
            GameObject panel_prefab,
            GameObject item_prefab,
            Transform parent)
        {
            var panel = InstantiatePrefab(panel_prefab, parent);
            panel.name = "World Inventory Tooltip";
            var panel_rect = (RectTransform)panel.transform;
            panel_rect.anchorMin = Vector2.zero;
            panel_rect.anchorMax = Vector2.zero;
            panel_rect.pivot = new Vector2(0f, 1f);
            panel_rect.sizeDelta = new Vector2(198f, 40f);
            var panel_image = panel.GetComponent<Image>();
            panel_image.raycastTarget = false;
            ApplyRounded(panel_image, 9f);

            var items = CreateUiObject("Items", panel.transform);
            var items_rect = (RectTransform)items.transform;
            Stretch(items_rect, Vector2.zero, Vector2.one);
            items_rect.offsetMin = Vector2.one * 8f;
            items_rect.offsetMax = Vector2.one * -8f;

            var empty = CreateText(
                "Empty",
                panel.transform,
                "비어 있음",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                PrototypeUiPalette.MutedInk);
            Stretch(empty.rectTransform, Vector2.zero, Vector2.one);
            empty.raycastTarget = false;

            var view = panel.AddComponent<WorldInventoryTooltipView>();
            SetReference(view, "panel", panel_rect);
            SetReference(view, "items_root", items_rect);
            SetReference(
                view,
                "item_prefab",
                item_prefab.GetComponent<InventoryTooltipItemView>());
            SetReference(view, "empty_label", empty.gameObject);
            return view;
        }

        static CargoRuleModalView BuildCargoModal(
            GameObject panel_prefab,
            GameObject button_prefab,
            GameObject cargo_rule_prefab,
            GameObject cargo_rule_choice_prefab,
            Transform parent)
        {
            var backdrop = CreateUiObject("Cargo Rule Modal", parent);
            Stretch((RectTransform)backdrop.transform, Vector2.zero, Vector2.one);
            var backdrop_image = backdrop.AddComponent<Image>();
            backdrop_image.color = new Color(0.1f, 0.16f, 0.16f, 0.38f);
            backdrop_image.raycastTarget = true;

            var panel = InstantiatePrefab(panel_prefab, backdrop.transform);
            panel.name = "Modal Panel";
            SetRect(panel, Vector2.zero, new Vector2(548f, 526f));

            var title = CreateText(
                "Title",
                panel.transform,
                "항구 / 선하적 조건",
                21,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(22f, -18f),
                new Vector2(420f, 32f));

            var columns = CreateText(
                "Columns",
                panel.transform,
                "활성 조건",
                12,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                columns.rectTransform,
                new Vector2(26f, -62f),
                new Vector2(500f, 22f));

            var rules_viewport = CreateUiObject(
                "Rules Viewport",
                panel.transform);
            var rules_viewport_rect =
                (RectTransform)rules_viewport.transform;
            AnchorTopLeft(
                rules_viewport_rect,
                new Vector2(34f, -90f),
                new Vector2(480f, 250f));
            var rules_viewport_image =
                rules_viewport.AddComponent<Image>();
            rules_viewport_image.color = new Color(1f, 1f, 1f, 0.01f);
            rules_viewport.AddComponent<RectMask2D>();
            var rules_scroll = rules_viewport.AddComponent<ScrollRect>();
            rules_scroll.horizontal = false;
            rules_scroll.vertical = true;
            rules_scroll.movementType = ScrollRect.MovementType.Clamped;
            rules_scroll.scrollSensitivity = 30f;

            var rules_root = CreateUiObject("Rules", rules_viewport.transform);
            var rules_rect = (RectTransform)rules_root.transform;
            rules_rect.anchorMin = new Vector2(0f, 1f);
            rules_rect.anchorMax = new Vector2(1f, 1f);
            rules_rect.pivot = new Vector2(0.5f, 1f);
            rules_rect.anchoredPosition = Vector2.zero;
            rules_rect.sizeDelta = Vector2.zero;
            rules_scroll.viewport = rules_viewport_rect;
            rules_scroll.content = rules_rect;

            var add_label = CreateText(
                "Add Condition Label",
                panel.transform,
                "조건 추가",
                13,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                add_label.rectTransform,
                new Vector2(34f, -352f),
                new Vector2(82f, 28f));

            var choices_panel = CreateUiObject(
                "Condition Choices",
                panel.transform);
            AnchorTopLeft(
                (RectTransform)choices_panel.transform,
                new Vector2(34f, -390f),
                new Vector2(240f, 64f));
            var choices_background = choices_panel.AddComponent<Image>();
            choices_background.color = PrototypeUiPalette.Cream;
            ApplyRounded(choices_background, 9f);

            var choices_root = CreateUiObject(
                "Choices",
                choices_panel.transform);
            var choices_rect = (RectTransform)choices_root.transform;
            choices_rect.anchorMin = new Vector2(0f, 1f);
            choices_rect.anchorMax = new Vector2(0f, 1f);
            choices_rect.pivot = new Vector2(0f, 1f);
            choices_rect.anchoredPosition = new Vector2(8f, -8f);
            choices_rect.sizeDelta = Vector2.zero;

            var status = CreateText(
                "Status",
                panel.transform,
                string.Empty,
                12,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Coral);
            AnchorTopLeft(
                status.rectTransform,
                new Vector2(124f, -352f),
                new Vector2(390f, 28f));

            var save = CreateButton(
                button_prefab,
                panel.transform,
                "Save",
                "저장",
                new Vector2(304f, -470f),
                new Vector2(100f, 38f));
            var cancel = CreateButton(
                button_prefab,
                panel.transform,
                "Cancel",
                "취소",
                new Vector2(414f, -470f),
                new Vector2(100f, 38f));

            var view = backdrop.AddComponent<CargoRuleModalView>();
            var visibility = AddVisibility(backdrop, UiEntrance.Fade);
            SetReference(
                view,
                "modal_panel",
                (RectTransform)panel.transform);
            SetReference(view, "title", title);
            SetReference(view, "status", status);
            SetReference(view, "visibility", visibility);
            SetReference(view, "rules_viewport", rules_viewport_rect);
            SetReference(view, "rules_root", rules_rect);
            SetReference(
                view,
                "rule_row_prefab",
                cargo_rule_prefab.GetComponent<CargoRuleEditorRowView>());
            SetReference(
                view,
                "choices_panel",
                (RectTransform)choices_panel.transform);
            SetReference(view, "choices_root", choices_rect);
            SetReference(
                view,
                "choice_prefab",
                cargo_rule_choice_prefab.GetComponent<CargoRuleChoiceView>());
            SetReference(view, "save_button", save);
            SetReference(view, "cancel_button", cancel);
            return view;
        }

        static EditPanelParts BuildEditPanel(
            GameObject panel_prefab,
            GameObject button_prefab,
            GameObject input_field_prefab,
            GameObject route_row_prefab,
            GameObject building_card_prefab,
            GameObject building_detail_panel_prefab,
            RouteNameModalView name_modal,
            RouteDraftPanelView draft_panel,
            Transform parent)
        {
            var panel = InstantiatePrefab(panel_prefab, parent);
            panel.name = "Edit Panel";
            var panel_rect = (RectTransform)panel.transform;
            panel_rect.anchorMin = new Vector2(1f, 0f);
            panel_rect.anchorMax = Vector2.one;
            panel_rect.pivot = new Vector2(1f, 0.5f);
            panel_rect.anchoredPosition = new Vector2(-24f, 0f);
            panel_rect.sizeDelta = new Vector2(344f, -48f);

            var title = CreateText(
                "Title",
                panel.transform,
                "편집",
                22,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(18f, -16f),
                new Vector2(120f, 32f));

            var subtitle = CreateText(
                "Subtitle",
                panel.transform,
                "호선을 선택하거나 새 호선을 만드세요.",
                11,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                subtitle.rectTransform,
                new Vector2(18f, -47f),
                new Vector2(308f, 18f));

            var routes = CreateButton(
                button_prefab,
                panel.transform,
                "Routes Tab",
                "호선",
                new Vector2(18f, -76f),
                new Vector2(70f, 40f));
            var resource = CreateButton(
                button_prefab,
                panel.transform,
                "Resource Tab",
                "자원",
                new Vector2(97f, -76f),
                new Vector2(70f, 40f));
            var production = CreateButton(
                button_prefab,
                panel.transform,
                "Production Tab",
                "생산",
                new Vector2(176f, -76f),
                new Vector2(70f, 40f));
            var logistics = CreateButton(
                button_prefab,
                panel.transform,
                "Logistics Tab",
                "물류",
                new Vector2(255f, -76f),
                new Vector2(70f, 40f));

            var route_content = CreateUiObject(
                "Route Content",
                panel.transform);
            var route_content_rect = (RectTransform)route_content.transform;
            Stretch(route_content_rect, Vector2.zero, Vector2.one);
            route_content_rect.offsetMax = new Vector2(0f, -126f);

            var add = CreateButton(
                button_prefab,
                route_content.transform,
                "Add Route",
                "+ 추가",
                new Vector2(238f, 0f),
                new Vector2(88f, 38f));

            var input = InstantiatePrefab(
                input_field_prefab,
                route_content.transform);
            input.name = "Route Search";
            AnchorTopLeft(
                (RectTransform)input.transform,
                new Vector2(18f, 0f),
                new Vector2(212f, 40f));
            var input_field = input.GetComponent<UiInputFieldView>().InputField;
            ((TMP_Text)input_field.placeholder).text = "호선 검색 또는 새 이름";
            input_field.textViewport.offsetMin = new Vector2(36f, 2f);
            var search_icon = CreateUiObject(
                "Search Icon",
                input.transform);
            var search_icon_rect = (RectTransform)search_icon.transform;
            search_icon_rect.anchorMin = new Vector2(0f, 0.5f);
            search_icon_rect.anchorMax = new Vector2(0f, 0.5f);
            search_icon_rect.pivot = new Vector2(0.5f, 0.5f);
            search_icon_rect.anchoredPosition = new Vector2(18f, 0f);
            search_icon_rect.sizeDelta = new Vector2(18f, 18f);
            var search_icon_graphic =
                search_icon.AddComponent<SearchIconGraphic>();
            search_icon_graphic.color = PrototypeUiPalette.MutedInk;
            search_icon_graphic.raycastTarget = false;

            var route_list = CreateUiObject(
                "Route List",
                route_content.transform);
            var route_list_rect = (RectTransform)route_list.transform;
            Stretch(route_list_rect, Vector2.zero, Vector2.one);
            route_list_rect.offsetMin = new Vector2(24f, 176f);
            route_list_rect.offsetMax = new Vector2(-24f, -56f);

            var selected_actions = CreateUiObject(
                "Selected Route Actions",
                route_content.transform);
            var selected_actions_rect =
                (RectTransform)selected_actions.transform;
            selected_actions_rect.anchorMin = new Vector2(0f, 0f);
            selected_actions_rect.anchorMax = new Vector2(1f, 0f);
            selected_actions_rect.pivot = new Vector2(0.5f, 0f);
            selected_actions_rect.anchoredPosition = new Vector2(0f, 18f);
            selected_actions_rect.sizeDelta = new Vector2(-36f, 142f);
            var selected_background = selected_actions.AddComponent<Image>();
            selected_background.color = PrototypeUiPalette.Cream;
            ApplyRounded(selected_background, 10f);

            var selected_color = CreateUiObject(
                "Route Color",
                selected_actions.transform);
            var selected_color_image = selected_color.AddComponent<Image>();
            selected_color_image.color = PrototypeUiPalette.Teal;
            selected_color_image.raycastTarget = false;
            ApplyRounded(selected_color_image, 4f);
            AnchorTopLeft(
                (RectTransform)selected_color.transform,
                new Vector2(12f, -12f),
                new Vector2(8f, 34f));

            var selected_name = CreateText(
                "Route Name",
                selected_actions.transform,
                "호선",
                17,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                selected_name.rectTransform,
                new Vector2(30f, -10f),
                new Vector2(174f, 28f));

            var selected_status = CreateText(
                "Status",
                selected_actions.transform,
                "선박 0척 / 항구 0곳",
                11,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                selected_status.rectTransform,
                new Vector2(30f, -36f),
                new Vector2(252f, 22f));

            var reset_route = CreateButton(
                button_prefab,
                selected_actions.transform,
                "Reset Route",
                "경로 재설정",
                new Vector2(12f, -82f),
                new Vector2(88f, 42f));
            var add_vessel = CreateButton(
                button_prefab,
                selected_actions.transform,
                "Add Vessel",
                "선박 추가",
                new Vector2(106f, -82f),
                new Vector2(88f, 42f));
            var delete_route = CreateButton(
                button_prefab,
                selected_actions.transform,
                "Delete Route",
                "호선 삭제",
                new Vector2(200f, -82f),
                new Vector2(88f, 42f));

            var route_panel =
                route_content.AddComponent<RoutePanelView>();
            SetReference(route_panel, "search_field", input_field);
            SetReference(route_panel, "route_list_root", route_list_rect);
            SetReference(
                route_panel,
                "route_row_prefab",
                route_row_prefab.GetComponent<RouteListRowView>());
            SetReference(route_panel, "add_button", add);
            SetReference(route_panel, "name_modal", name_modal);
            SetReference(route_panel, "draft_panel", draft_panel);
            SetReference(route_panel, "selected_actions", selected_actions);
            SetReference(
                route_panel,
                "selected_route_color",
                selected_color_image);
            SetReference(route_panel, "selected_route_name", selected_name);
            SetReference(
                route_panel,
                "selected_route_status",
                selected_status);
            SetReference(route_panel, "reset_route_button", reset_route);
            SetReference(route_panel, "add_vessel_button", add_vessel);
            SetReference(route_panel, "delete_route_button", delete_route);

            var building_content = CreateUiObject(
                "Building Content",
                panel.transform);
            var building_content_rect =
                (RectTransform)building_content.transform;
            Stretch(building_content_rect, Vector2.zero, Vector2.one);
            building_content_rect.offsetMax = new Vector2(0f, -126f);

            var hint = CreateText(
                "Hint",
                building_content.transform,
                "건물을 선택한 뒤 맵 타일을 클릭하세요.",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                hint.rectTransform,
                new Vector2(20f, 0f),
                new Vector2(304f, 24f));

            var grid = CreateUiObject(
                "Building Grid",
                building_content.transform);
            var grid_rect = (RectTransform)grid.transform;
            grid_rect.anchorMin = new Vector2(0f, 0f);
            grid_rect.anchorMax = Vector2.one;
            grid_rect.pivot = new Vector2(0f, 1f);
            grid_rect.offsetMin = new Vector2(24f, 78f);
            grid_rect.offsetMax = new Vector2(-24f, -36f);

            var detail_panel = InstantiatePrefab(
                building_detail_panel_prefab,
                building_content.transform);
            detail_panel.name = "Building Detail Panel";
            var detail_rect = (RectTransform)detail_panel.transform;
            detail_rect.anchorMin = new Vector2(0.5f, 0f);
            detail_rect.anchorMax = new Vector2(0.5f, 0f);
            detail_rect.pivot = new Vector2(0.5f, 0f);
            detail_rect.anchoredPosition = new Vector2(0f, 70f);
            detail_rect.sizeDelta = new Vector2(308f, 250f);

            var status = CreateText(
                "Status",
                building_content.transform,
                "건물을 선택하세요.",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                PrototypeUiPalette.Coral);
            var status_rect = status.rectTransform;
            status_rect.anchorMin = new Vector2(0f, 0f);
            status_rect.anchorMax = new Vector2(1f, 0f);
            status_rect.pivot = new Vector2(0.5f, 0f);
            status_rect.anchoredPosition = new Vector2(0f, 18f);
            status_rect.sizeDelta = new Vector2(-40f, 48f);

            var build_panel =
                building_content.AddComponent<BuildPanelView>();
            SetReference(build_panel, "building_grid", grid_rect);
            SetReference(
                build_panel,
                "building_card_prefab",
                building_card_prefab.GetComponent<BuildingCardView>());
            SetReference(
                build_panel,
                "detail_panel",
                detail_panel.GetComponent<BuildingDetailPanelView>());
            SetReference(build_panel, "status", status);

            var view = panel.AddComponent<EditPanelView>();
            var visibility = AddVisibility(
                panel,
                UiEntrance.SlideRight,
                380f);
            var route_content_visibility = AddVisibility(
                route_content,
                UiEntrance.Fade);
            var building_content_visibility = AddVisibility(
                building_content,
                UiEntrance.Fade);
            SetReference(view, "subtitle", subtitle);
            SetReference(view, "routes_tab", routes);
            SetReference(view, "resource_tab", resource);
            SetReference(view, "production_tab", production);
            SetReference(view, "logistics_tab", logistics);
            SetReference(view, "visibility", visibility);
            SetReference(
                view,
                "route_content_visibility",
                route_content_visibility);
            SetReference(
                view,
                "building_content_visibility",
                building_content_visibility);
            SetReference(view, "build_panel", build_panel);
            return new EditPanelParts(view, route_panel, build_panel);
        }

        static VesselPurchasePanelView BuildVesselPurchasePanel(
            GameObject panel_prefab,
            GameObject button_prefab,
            GameObject vessel_card_prefab,
            GameObject vessel_detail_panel_prefab,
            Transform parent)
        {
            var panel = InstantiatePrefab(panel_prefab, parent);
            panel.name = "Vessel Purchase Panel";
            var panel_rect = (RectTransform)panel.transform;
            panel_rect.anchorMin = new Vector2(1f, 0f);
            panel_rect.anchorMax = Vector2.one;
            panel_rect.pivot = new Vector2(1f, 0.5f);
            panel_rect.anchoredPosition = new Vector2(-24f, 0f);
            panel_rect.sizeDelta = new Vector2(344f, -48f);

            var title = CreateText(
                "Title",
                panel.transform,
                "선박 추가",
                22,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.Ink);
            AnchorTopLeft(
                title.rectTransform,
                new Vector2(18f, -16f),
                new Vector2(160f, 32f));

            var subtitle = CreateText(
                "Subtitle",
                panel.transform,
                "대분류를 선택한 뒤 배치할 선박을 고르세요.",
                11,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                subtitle.rectTransform,
                new Vector2(18f, -47f),
                new Vector2(308f, 18f));

            var category_tabs = CreateUiObject(
                "Category Tabs",
                panel.transform);
            var category_tabs_rect =
                (RectTransform)category_tabs.transform;
            AnchorTopLeft(
                category_tabs_rect,
                new Vector2(18f, -76f),
                new Vector2(308f, 40f));
            var category_layout =
                category_tabs.AddComponent<HorizontalLayoutGroup>();
            category_layout.spacing = 8f;
            category_layout.childAlignment = TextAnchor.MiddleLeft;
            category_layout.childControlWidth = true;
            category_layout.childControlHeight = true;
            category_layout.childForceExpandWidth = true;
            category_layout.childForceExpandHeight = false;

            var hint = CreateText(
                "Hint",
                panel.transform,
                "선박 선택 후 선택 호선 위를 클릭하세요.",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft,
                PrototypeUiPalette.MutedInk);
            AnchorTopLeft(
                hint.rectTransform,
                new Vector2(20f, -126f),
                new Vector2(304f, 24f));

            var grid = CreateUiObject("Vessel Grid", panel.transform);
            var grid_rect = (RectTransform)grid.transform;
            grid_rect.anchorMin = new Vector2(0f, 0f);
            grid_rect.anchorMax = Vector2.one;
            grid_rect.pivot = new Vector2(0f, 1f);
            grid_rect.offsetMin = new Vector2(24f, 78f);
            grid_rect.offsetMax = new Vector2(-24f, -162f);

            var detail_panel = InstantiatePrefab(
                vessel_detail_panel_prefab,
                panel.transform);
            detail_panel.name = "Vessel Detail Panel";
            var detail_rect = (RectTransform)detail_panel.transform;
            detail_rect.anchorMin = new Vector2(0.5f, 0f);
            detail_rect.anchorMax = new Vector2(0.5f, 0f);
            detail_rect.pivot = new Vector2(0.5f, 0f);
            detail_rect.anchoredPosition = new Vector2(0f, 70f);
            detail_rect.sizeDelta = new Vector2(308f, 250f);

            var status = CreateText(
                "Status",
                panel.transform,
                "배치할 선박을 선택하세요.",
                12,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                PrototypeUiPalette.Coral);
            var status_rect = status.rectTransform;
            status_rect.anchorMin = new Vector2(0f, 0f);
            status_rect.anchorMax = new Vector2(1f, 0f);
            status_rect.pivot = new Vector2(0.5f, 0f);
            status_rect.anchoredPosition = new Vector2(0f, 18f);
            status_rect.sizeDelta = new Vector2(-40f, 48f);

            var view = panel.AddComponent<VesselPurchasePanelView>();
            var visibility = AddVisibility(panel, UiEntrance.SlideRight);
            SetReference(view, "visibility", visibility);
            SetReference(
                view,
                "category_tabs_root",
                category_tabs_rect);
            SetReference(
                view,
                "category_tab_prefab",
                button_prefab.GetComponent<UiButtonView>());
            SetReference(view, "vessel_grid", grid_rect);
            SetReference(
                view,
                "vessel_card_prefab",
                vessel_card_prefab.GetComponent<VesselPurchaseCardView>());
            SetReference(
                view,
                "detail_panel",
                detail_panel.GetComponent<VesselDetailPanelView>());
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

            if (hud_transform != null)
                Object.DestroyImmediate(hud_transform.gameObject);

            var hud_instance = InstantiatePrefab(
                hud_prefab,
                canvas_object.transform);
            hud_instance.name = "Prototype HUD";
            Stretch(
                (RectTransform)hud_instance.transform,
                Vector2.zero,
                Vector2.one);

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

        static TMP_Text CreateText(
            string name,
            Transform parent,
            string value,
            int font_size,
            FontStyles font_style,
            TextAlignmentOptions alignment,
            Color color)
        {
            var game_object = CreateUiObject(name, parent);
            var text = game_object.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.font = font_asset;
            text.fontSize = font_size;
            text.fontStyle = font_style;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            return text;
        }

        static UiAnimatedVisibility AddVisibility(
            GameObject game_object,
            UiEntrance entrance,
            float distance = 48f)
        {
            var canvas_group = game_object.AddComponent<CanvasGroup>();
            var visibility = game_object.AddComponent<UiAnimatedVisibility>();
            SetReference(visibility, "canvas_group", canvas_group);

            var serialized = new SerializedObject(visibility);
            serialized.FindProperty("entrance").enumValueIndex = (int)entrance;
            serialized.FindProperty("distance").floatValue = distance;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return visibility;
        }

        static void ApplyRounded(Image image, float radius)
        {
            image.sprite = rounded_sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 49.609375f / radius;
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

        readonly struct EditPanelParts
        {
            public EditPanelParts(
                EditPanelView view,
                RoutePanelView route_panel,
                BuildPanelView build_panel)
            {
                View = view;
                RoutePanel = route_panel;
                BuildPanel = build_panel;
            }

            public EditPanelView View { get; }
            public RoutePanelView RoutePanel { get; }
            public BuildPanelView BuildPanel { get; }
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
                AssetDatabase.CreateFolder(FeatureFolder, "Prefabs");

            EnsureFolder(FeatureFolder, "Resources");
            EnsureFolder(FeatureFolder + "/Resources", "Fonts");
            EnsureFolder(FeatureFolder, "Art");
        }

        static void EnsureFolder(string parent, string name)
        {
            var path = $"{parent}/{name}";

            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, name);
        }

        static TMP_FontAsset GetOrCreateFontAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

            if (existing != null)
            {
                if (existing.atlasWidth == 2048
                    && existing.atlasHeight == 2048
                    && existing.atlasTextures.Length == 1
                    && Mathf.Approximately(existing.faceInfo.pointSize, 32f))
                {
                    return existing;
                }

                AssetDatabase.DeleteAsset(FontAssetPath);
            }

            var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            var created = TMP_FontAsset.CreateFontAsset(
                source,
                32,
                4,
                GlyphRenderMode.SDFAA,
                2048,
                2048,
                AtlasPopulationMode.Dynamic,
                false);
            created.name = "Cafe24PROSlimFit SDF";
            AssetDatabase.CreateAsset(created, FontAssetPath);

            foreach (var atlas in created.atlasTextures)
            {
                atlas.name = "Cafe24PROSlimFit Atlas";
                AssetDatabase.AddObjectToAsset(atlas, created);
            }

            created.material.name = "Cafe24PROSlimFit Material";
            AssetDatabase.AddObjectToAsset(created.material, created);
            EditorUtility.SetDirty(created);
            AssetDatabase.SaveAssets();
            return created;
        }

        static Sprite ConfigureRoundedSprite()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(RoundedSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 256f;
            importer.spriteBorder = new Vector4(127f, 127f, 127f, 127f);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);
        }
    }
}
