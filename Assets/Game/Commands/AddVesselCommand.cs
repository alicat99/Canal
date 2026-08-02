using Canel.Game.GridMap;
using Canel.Game.Production;
using Canel.Game.Routes;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class AddVesselCommand : IGameCommand
    {
        readonly DefinitionId route_id;
        readonly DefinitionId? purchase_id;
        readonly GridPosition position;

        public AddVesselCommand(string route_id, GridPosition position)
        {
            this.route_id = new DefinitionId(route_id);
            this.position = position;
        }

        public AddVesselCommand(
            string route_id,
            string purchase_id,
            GridPosition position)
        {
            this.route_id = new DefinitionId(route_id);
            this.purchase_id = new DefinitionId(purchase_id);
            this.position = position;
        }

        public CommandResult Execute(GameState state)
        {
            var validation = Validate(
                state,
                route_id,
                purchase_id,
                position);

            if (!validation.Succeeded)
                return validation;

            state.TryGetRoute(route_id, out var route);
            ResolvePurchase(state, purchase_id, out var purchase);
            var cost = purchase.GetCost(state.PurchasedVesselCount);

            foreach (var item in cost)
                state.PlayerInventory.Remove(item.ItemId, item.Amount);

            var route_index = FindRouteIndex(route, position);
            var instance_id = $"player-vessel-{state.PurchasedVesselCount + 1}";
            var vessel = new VesselState(
                instance_id,
                purchase.Vessel,
                route,
                route_index);
            state.AddPurchasedVessel(vessel);
            state.Map.SetVessel(position, instance_id);

            return new CommandResult(
                true,
                $"선박을 '{route.DisplayName}' 호선에 추가했습니다.");
        }

        public static CommandResult Validate(
            GameState state,
            DefinitionId route_id,
            GridPosition position)
        {
            return Validate(state, route_id, null, position);
        }

        public static CommandResult Validate(
            GameState state,
            DefinitionId route_id,
            DefinitionId purchase_id,
            GridPosition position)
        {
            return Validate(
                state,
                route_id,
                (DefinitionId?)purchase_id,
                position);
        }

        static CommandResult Validate(
            GameState state,
            DefinitionId route_id,
            DefinitionId? purchase_id,
            GridPosition position)
        {
            if (!ResolvePurchase(state, purchase_id, out var purchase))
                return new CommandResult(false, "구매 가능한 선박이 없습니다.");

            if (!state.Progression.IsVesselUnlocked(purchase.Id))
                return new CommandResult(false, $"'{purchase.DisplayName}' 연구가 필요합니다.");

            if (!state.TryGetRoute(route_id, out var route))
                return new CommandResult(false, $"호선 '{route_id}'을 찾을 수 없습니다.");

            if (FindRouteIndex(route, position) < 0)
                return new CommandResult(false, "선박은 선택한 호선 경로에만 추가할 수 있습니다.");

            foreach (var vessel in state.Vessels)
            {
                if (vessel.Position.Equals(position))
                    return new CommandResult(false, "다른 선박이 있는 타일입니다.");
            }

            var cost = purchase.GetCost(
                state.PurchasedVesselCount);

            if (!state.PlayerInventory.CanApply(
                    cost,
                    System.Array.Empty<ItemAmount>()))
            {
                return new CommandResult(false, "선박 추가에 필요한 자원이 부족합니다.");
            }

            return new CommandResult(true, string.Empty);
        }

        static bool ResolvePurchase(
            GameState state,
            DefinitionId? purchase_id,
            out VesselPurchaseDefinition purchase)
        {
            if (purchase_id.HasValue)
            {
                return state.TryGetVesselPurchase(
                    purchase_id.Value,
                    out purchase);
            }

            if (state.VesselPurchases.Count == 1)
            {
                purchase = state.VesselPurchases[0];
                return true;
            }

            purchase = null;
            return false;
        }

        static int FindRouteIndex(
            RouteDefinition route,
            GridPosition position)
        {
            for (var index = 0; index < route.Tiles.Count; index++)
            {
                if (route.Tiles[index].Equals(position))
                    return index;
            }

            return -1;
        }
    }
}
