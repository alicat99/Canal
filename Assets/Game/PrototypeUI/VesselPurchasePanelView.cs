using System;
using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.Prototype;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class VesselPurchasePanelView : MonoBehaviour
    {
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] RectTransform category_tabs_root;
        [SerializeField] UiButtonView category_tab_prefab;
        [SerializeField] RectTransform vessel_grid;
        [SerializeField] VesselPurchaseCardView vessel_card_prefab;
        [SerializeField] VesselDetailPanelView detail_panel;
        [SerializeField] TMP_Text status;

        readonly List<CategoryTab> category_tabs = new();
        readonly List<VesselPurchaseCardView> cards = new();
        readonly List<VesselPurchaseDefinition> categories = new();

        PrototypeWorld world;
        DefinitionId selected_category_id;

        public bool IsVisible => visibility.IsVisible;
        public RouteDefinition Route { get; private set; }
        public VesselPurchaseDefinition SelectedPurchase { get; private set; }

        public event Action<VesselPurchaseDefinition> SelectionChanged;

        public RectTransform FindPurchaseCard(DefinitionId definition_id)
        {
            foreach (var card in cards)
            {
                if (card.Definition.Id.Equals(definition_id))
                    return (RectTransform)card.transform;
            }

            return null;
        }

        public void Initialize(PrototypeWorld prototype_world)
        {
            world = prototype_world;
            detail_panel.Initialize(world);
            world.Research.Progress.Changed += OnResearchChanged;
            visibility.SetVisible(false, true);
        }

        void OnDestroy()
        {
            if (world != null)
                world.Research.Progress.Changed -= OnResearchChanged;
        }

        public void Open(RouteDefinition route)
        {
            Route = route;
            ClearSelection();
            RebuildCategories();
            visibility.SetVisible(true);
            status.text = "배치할 선박을 선택하세요.";
        }

        public void Close(bool instant = false)
        {
            ClearSelection();
            Route = null;
            visibility.SetVisible(false, instant);
        }

        public void ClearSelection()
        {
            if (SelectedPurchase == null)
                return;

            SelectedPurchase = null;
            detail_panel.Hide();
            RebuildGrid();
            status.text = "배치할 선박을 선택하세요.";
            SelectionChanged?.Invoke(null);
        }

        public void RefreshAfterPurchase()
        {
            RebuildGrid();
            detail_panel.Refresh();
        }

        void RebuildCategories()
        {
            foreach (var tab in category_tabs)
            {
                if (Application.isPlaying)
                    Destroy(tab.Button.gameObject);
                else
                    DestroyImmediate(tab.Button.gameObject);
            }

            category_tabs.Clear();
            categories.Clear();

            foreach (var purchase in world.GameState.VesselPurchases)
            {
                if (!world.GameState.Progression.IsVesselUnlocked(purchase.Id)
                    || ContainsCategory(purchase.CategoryId))
                    continue;

                categories.Add(purchase);
            }

            if (categories.Count == 0)
            {
                status.text = "추가할 수 있는 선박이 없습니다.";
                RebuildGrid();
                return;
            }

            selected_category_id = categories[0].CategoryId;

            foreach (var category in categories)
            {
                var tab = Instantiate(
                    category_tab_prefab,
                    category_tabs_root);
                tab.gameObject.SetActive(true);
                tab.SetLabel(category.CategoryName);
                var category_id = category.CategoryId;
                tab.Button.onClick.AddListener(
                    () => SetCategory(category_id));
                var layout = tab.gameObject.GetComponent<LayoutElement>();

                if (layout == null)
                    layout = tab.gameObject.AddComponent<LayoutElement>();

                layout.flexibleWidth = 1f;
                layout.preferredHeight = 40f;
                category_tabs.Add(new CategoryTab(category_id, tab));
            }

            RefreshCategoryTabs();
            RebuildGrid();
        }

        void SetCategory(DefinitionId category_id)
        {
            if (selected_category_id.Equals(category_id))
                return;

            if (SelectedPurchase != null)
            {
                SelectedPurchase = null;
                detail_panel.Hide();
                SelectionChanged?.Invoke(null);
            }

            selected_category_id = category_id;
            RefreshCategoryTabs();
            RebuildGrid();
        }

        void RefreshCategoryTabs()
        {
            foreach (var tab in category_tabs)
                tab.Button.SetSelected(tab.Id.Equals(selected_category_id));
        }

        void RebuildGrid()
        {
            foreach (var card in cards)
            {
                if (Application.isPlaying)
                    Destroy(card.gameObject);
                else
                    DestroyImmediate(card.gameObject);
            }

            cards.Clear();
            var index = 0;

            foreach (var purchase in world.GameState.VesselPurchases)
            {
                if (!purchase.CategoryId.Equals(selected_category_id)
                    || !world.GameState.Progression.IsVesselUnlocked(purchase.Id))
                    continue;

                var card = Instantiate(vessel_card_prefab, vessel_grid);
                var rect = (RectTransform)card.transform;
                var column = index % 2;
                var row = index / 2;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(
                    column * 152f,
                    -row * 116f);
                card.gameObject.SetActive(true);
                PrototypeUiFont.ApplyTo(card.gameObject);
                card.Bind(
                    purchase,
                    purchase.GetCost(world.GameState.PurchasedVesselCount),
                    ReferenceEquals(SelectedPurchase, purchase),
                    ToggleSelection);
                cards.Add(card);
                index++;
            }
        }

        void ToggleSelection(VesselPurchaseDefinition purchase)
        {
            SelectedPurchase = ReferenceEquals(SelectedPurchase, purchase)
                ? null
                : purchase;

            if (SelectedPurchase == null)
            {
                detail_panel.Hide();
                status.text = "배치할 선박을 선택하세요.";
            }
            else
            {
                detail_panel.Show(SelectedPurchase);
                status.text =
                    "호선 위에 선박을 배치하세요. ESC: 선택 취소";
            }

            RebuildGrid();
            SelectionChanged?.Invoke(SelectedPurchase);
        }

        bool ContainsCategory(DefinitionId category_id)
        {
            foreach (var category in categories)
            {
                if (category.CategoryId.Equals(category_id))
                    return true;
            }

            return false;
        }

        void OnResearchChanged()
        {
            if (IsVisible)
                RebuildCategories();
        }

        readonly struct CategoryTab
        {
            public CategoryTab(DefinitionId id, UiButtonView button)
            {
                Id = id;
                Button = button;
            }

            public DefinitionId Id { get; }
            public UiButtonView Button { get; }
        }
    }
}
