using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.Production;
using Canel.Game.Prototype;
using Canel.Game.Routes;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class WorldInventoryPopupView : MonoBehaviour
    {
        const float HeaderHeight = 46f;
        const float RowHeight = 28f;
        const float BottomPadding = 10f;
        const float VesselControlsHeight = 100f;
        const float BuildingControlsHeight = 64f;
        const float ReferenceResolutionHeight = 1080f;

        [SerializeField] RectTransform panel;
        [SerializeField] TMP_Text title;
        [SerializeField] RectTransform items_root;
        [SerializeField] InventoryItemRowView item_row_prefab;
        [SerializeField] TMP_Text empty_inventory;
        [SerializeField] RectTransform vessel_controls;
        [SerializeField] TMP_Text vessel_route;
        [SerializeField] UiButtonView change_route_button;
        [SerializeField] UiButtonView clear_vessel_cargo_button;
        [SerializeField] UiButtonView destroy_vessel_button;
        [SerializeField] RectTransform building_controls;
        [SerializeField] TMP_Text building_status;
        [SerializeField] UiButtonView destroy_building_button;

        readonly List<InventoryItemRowView> rows = new();

        PrototypeWorld world;
        PrototypeWorldView world_view;
        Camera world_camera;
        Inventory inventory;
        string title_prefix;
        string followed_vessel_id;
        VesselState selected_vessel;
        PlacedBuilding selected_building;
        int content_hash;

        public event System.Action<VesselState> RouteChangeRequested;
        public event System.Action<VesselState> ClearCargoRequested;
        public event System.Action<VesselState> DestroyRequested;
        public event System.Action<PlacedBuilding> DestroyBuildingRequested;

        public bool IsVisible => gameObject.activeSelf;
        public int VisibleItemCount { get; private set; }

        public bool IsShowingVessel(string instance_id)
        {
            return IsVisible && followed_vessel_id == instance_id;
        }

        public bool IsShowingBuilding(string instance_id)
        {
            return IsVisible
                && selected_building != null
                && selected_building.InstanceId == instance_id;
        }

        public void Initialize(
            PrototypeWorld prototype_world,
            PrototypeWorldView prototype_world_view,
            Camera camera)
        {
            world = prototype_world;
            world_view = prototype_world_view;
            world_camera = camera;
            GetComponent<Canvas>().worldCamera = camera;
            EnsureClearCargoButton();
            change_route_button.Button.onClick.AddListener(
                RequestRouteChange);
            clear_vessel_cargo_button.Button.onClick.AddListener(
                RequestClearCargo);
            destroy_vessel_button.Button.onClick.AddListener(
                RequestDestroy);
            destroy_building_button.Button.onClick.AddListener(
                RequestDestroyBuilding);
            gameObject.SetActive(false);
        }

        void EnsureClearCargoButton()
        {
            if (clear_vessel_cargo_button != null)
                return;

            clear_vessel_cargo_button = Instantiate(
                destroy_vessel_button,
                vessel_controls);
            clear_vessel_cargo_button.name = "Clear Cargo";
            clear_vessel_cargo_button.SetLabel("화물 비우기");
            clear_vessel_cargo_button.Button.onClick.RemoveAllListeners();
            var clear_rect =
                (RectTransform)clear_vessel_cargo_button.transform;
            clear_rect.anchoredPosition = new Vector2(102f, -26f);
            clear_rect.sizeDelta = new Vector2(94f, 30f);
            vessel_controls.sizeDelta = new Vector2(
                vessel_controls.sizeDelta.x,
                94f);
            var destroy_rect =
                (RectTransform)destroy_vessel_button.transform;
            destroy_rect.anchoredPosition = new Vector2(0f, -62f);
            destroy_rect.sizeDelta = new Vector2(196f, 30f);
        }

        public void OpenVessel(VesselState vessel)
        {
            inventory = vessel.Cargo;
            title_prefix = "선박 화물";
            followed_vessel_id = vessel.InstanceId;
            selected_vessel = vessel;
            selected_building = null;
            content_hash = int.MinValue;
            gameObject.SetActive(true);
            UpdateScale();
            Refresh();
            FollowVessel();
        }

        public void OpenBuilding(PlacedBuilding building, Vector3 anchor)
        {
            inventory = building.Inventory;
            title_prefix = building.DisplayName;
            followed_vessel_id = null;
            selected_vessel = null;
            selected_building = building;
            content_hash = int.MinValue;
            var can_destroy = world.GameState.TryGetBuildingDefinition(
                building.Definition.Id,
                out _);
            destroy_building_button.Button.interactable = can_destroy;
            building_status.text = can_destroy
                ? "건설 비용 환불 · 초과분 폐기"
                : "이 건물은 파괴할 수 없습니다";
            transform.position = anchor;
            gameObject.SetActive(true);
            UpdateScale();
            Refresh();
        }

        public void Close()
        {
            followed_vessel_id = null;
            selected_vessel = null;
            selected_building = null;
            gameObject.SetActive(false);
        }

        public void SetBuildingStatus(string message)
        {
            building_status.text = message;
        }

        public void RefreshNow()
        {
            content_hash = int.MinValue;
            Refresh();
        }

        void LateUpdate()
        {
            UpdateScale();
            Refresh();

            if (followed_vessel_id != null)
                FollowVessel();
        }

        void FollowVessel()
        {
            world_view.TryGetVesselWorldPosition(
                followed_vessel_id,
                out var vessel_position);
            transform.position =
                vessel_position
                + new Vector3(
                    0f,
                    world_view.CellSize * 0.45f,
                    -0.1f);
        }

        void UpdateScale()
        {
            var scale =
                world_camera.orthographicSize
                * 2f
                / ReferenceResolutionHeight;
            transform.localScale = Vector3.one * scale;
        }

        void Refresh()
        {
            var next_hash = inventory.Total;

            foreach (var item in world.Items)
                next_hash = next_hash * 31 + inventory.GetQuantity(item.Id);

            if (selected_vessel != null)
            {
                next_hash = next_hash * 31
                    + (selected_vessel.HasRoute
                        ? selected_vessel.Route.Id.GetHashCode()
                        : 0);
            }

            if (next_hash == content_hash)
                return;

            content_hash = next_hash;
            title.text = GetInventoryTitle();
            VisibleItemCount = 0;

            foreach (var item in world.Items)
            {
                var amount = inventory.GetQuantity(item.Id);

                if (amount <= 0)
                    continue;

                var row = GetRow(VisibleItemCount);
                row.Bind(
                    item,
                    amount,
                    inventory.HasTotalCapacity
                        ? null
                        : inventory.PerItemCapacity);
                row.gameObject.SetActive(true);
                var row_rect = (RectTransform)row.transform;
                row_rect.anchorMin = new Vector2(0f, 1f);
                row_rect.anchorMax = new Vector2(1f, 1f);
                row_rect.pivot = new Vector2(0.5f, 1f);
                row_rect.sizeDelta = new Vector2(0f, 24f);
                row_rect.anchoredPosition =
                    new Vector2(0f, -VisibleItemCount * RowHeight);
                VisibleItemCount++;
            }

            for (var index = VisibleItemCount; index < rows.Count; index++)
                rows[index].gameObject.SetActive(false);

            empty_inventory.gameObject.SetActive(VisibleItemCount == 0);
            var content_rows = Mathf.Max(1, VisibleItemCount);
            var has_vessel = selected_vessel != null;
            var has_building = selected_building != null;
            vessel_controls.gameObject.SetActive(has_vessel);
            building_controls.gameObject.SetActive(has_building);

            if (has_vessel)
            {
                vessel_route.text =
                    selected_vessel.HasRoute
                        ? $"현재 호선  {selected_vessel.Route.DisplayName}"
                        : "현재 호선  무소속";
                vessel_controls.anchoredPosition = new Vector2(
                    vessel_controls.anchoredPosition.x,
                    -HeaderHeight - content_rows * RowHeight);
            }

            else if (has_building)
            {
                building_controls.anchoredPosition = new Vector2(
                    building_controls.anchoredPosition.x,
                    -HeaderHeight - content_rows * RowHeight);
            }

            panel.sizeDelta = new Vector2(
                panel.sizeDelta.x,
                HeaderHeight
                + content_rows * RowHeight
                + BottomPadding
                + (has_vessel ? VesselControlsHeight : 0f)
                + (has_building ? BuildingControlsHeight : 0f));
        }

        string GetInventoryTitle()
        {
            if (!inventory.HasTotalCapacity)
                return title_prefix;

            return $"{title_prefix}  {inventory.Total}/{inventory.Capacity}";
        }

        InventoryItemRowView GetRow(int index)
        {
            if (index < rows.Count)
                return rows[index];

            var row = Instantiate(item_row_prefab, items_root);
            row.gameObject.SetActive(true);
            PrototypeUiFont.ApplyTo(row.gameObject);
            rows.Add(row);
            return row;
        }

        void RequestRouteChange()
        {
            RouteChangeRequested?.Invoke(selected_vessel);
        }

        void RequestDestroy()
        {
            DestroyRequested?.Invoke(selected_vessel);
        }

        void RequestClearCargo()
        {
            ClearCargoRequested?.Invoke(selected_vessel);
        }

        void RequestDestroyBuilding()
        {
            DestroyBuildingRequested?.Invoke(selected_building);
        }
    }
}
