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
        const float ReferenceResolutionHeight = 1080f;

        [SerializeField] RectTransform panel;
        [SerializeField] TMP_Text title;
        [SerializeField] RectTransform items_root;
        [SerializeField] InventoryItemRowView item_row_prefab;
        [SerializeField] TMP_Text empty_inventory;

        readonly List<InventoryItemRowView> rows = new();

        PrototypeWorld world;
        PrototypeWorldView world_view;
        Camera world_camera;
        Inventory inventory;
        string title_prefix;
        string followed_vessel_id;
        int content_hash;

        public bool IsVisible => gameObject.activeSelf;
        public int VisibleItemCount { get; private set; }

        public void Initialize(
            PrototypeWorld prototype_world,
            PrototypeWorldView prototype_world_view,
            Camera camera)
        {
            world = prototype_world;
            world_view = prototype_world_view;
            world_camera = camera;
            gameObject.SetActive(false);
        }

        public void OpenVessel(VesselState vessel)
        {
            inventory = vessel.Cargo;
            title_prefix = "선박 화물";
            followed_vessel_id = vessel.InstanceId;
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
            content_hash = int.MinValue;
            transform.position = anchor;
            gameObject.SetActive(true);
            UpdateScale();
            Refresh();
        }

        public void Close()
        {
            gameObject.SetActive(false);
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

            if (next_hash == content_hash)
                return;

            content_hash = next_hash;
            title.text =
                $"{title_prefix}  {inventory.Total}/{inventory.Capacity}";
            VisibleItemCount = 0;

            foreach (var item in world.Items)
            {
                var amount = inventory.GetQuantity(item.Id);

                if (amount <= 0)
                    continue;

                var row = GetRow(VisibleItemCount);
                row.Bind(item, amount);
                row.gameObject.SetActive(true);
                ((RectTransform)row.transform).anchoredPosition =
                    new Vector2(0f, -VisibleItemCount * RowHeight);
                VisibleItemCount++;
            }

            for (var index = VisibleItemCount; index < rows.Count; index++)
                rows[index].gameObject.SetActive(false);

            empty_inventory.gameObject.SetActive(VisibleItemCount == 0);
            var content_rows = Mathf.Max(1, VisibleItemCount);
            panel.sizeDelta = new Vector2(
                panel.sizeDelta.x,
                HeaderHeight + content_rows * RowHeight + BottomPadding);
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
    }
}
