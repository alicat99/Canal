using Canel.Game.GridMap;
using Canel.Game.Prototype;
using UnityEngine;
using UnityEngine.Rendering;

namespace Canel.Game.PrototypeUI
{
    public sealed class VesselPlacementGhostView : MonoBehaviour
    {
        static readonly Color ValidFill =
            new(1f, 1f, 1f, 0.74f);
        static readonly Color InvalidFill =
            new(1f, 0.16f, 0.14f, 0.82f);

        PrototypeWorldView world_view;
        SpriteRenderer outline;
        SpriteRenderer fill;

        public bool IsVisible => gameObject.activeSelf;
        public bool IsValid { get; private set; }

        public void Initialize(PrototypeWorldView prototype_world_view)
        {
            world_view = prototype_world_view;
            var sorting_group = gameObject.AddComponent<SortingGroup>();
            sorting_group.sortingOrder =
                PrototypeWorldView.VesselGroupSortingOrder + 100000;
            outline = CreateRenderer(
                "Outline",
                VesselAppearance.OutlineSprite,
                Color.black,
                PrototypeWorldView.VesselOutlineSortingOrder);
            fill = CreateRenderer(
                "Fill",
                VesselAppearance.FillSprite,
                ValidFill,
                PrototypeWorldView.VesselFillSortingOrder);
            gameObject.SetActive(false);
        }

        public void Show(GridPosition position, bool valid)
        {
            transform.position = world_view.GridToWorldPosition(position);
            IsValid = valid;
            fill.color = valid ? ValidFill : InvalidFill;
            var outline_color = valid
                ? new Color(0f, 0f, 0f, ValidFill.a)
                : new Color(0.55f, 0.04f, 0.03f, InvalidFill.a);
            outline.color = outline_color;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        SpriteRenderer CreateRenderer(
            string object_name,
            Sprite sprite,
            Color color,
            int sorting_order)
        {
            var visual = new GameObject(
                object_name,
                typeof(SpriteRenderer));
            visual.transform.SetParent(transform, false);
            visual.transform.localScale =
                Vector3.one * world_view.CellSize;
            var renderer = visual.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sorting_order;
            return renderer;
        }
    }
}
