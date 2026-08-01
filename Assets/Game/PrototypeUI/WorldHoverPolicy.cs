namespace Canel.Game.PrototypeUI
{
    public static class WorldHoverPolicy
    {
        public static bool IsBlocked(
            bool pointer_over_ui,
            bool route_editing,
            bool building_placement,
            bool vessel_placement,
            bool vessel_purchase,
            bool vessel_route_modal,
            bool cargo_rule_modal)
        {
            return pointer_over_ui
                || route_editing
                || building_placement
                || vessel_placement
                || vessel_purchase
                || vessel_route_modal
                || cargo_rule_modal;
        }
    }
}
