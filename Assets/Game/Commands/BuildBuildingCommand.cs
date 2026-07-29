using System;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Routes;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class BuildBuildingCommand : IGameCommand
    {
        readonly string instance_id;
        readonly DefinitionId definition_id;
        readonly GridPosition origin;
        readonly BuildingRotation rotation;

        public BuildBuildingCommand(
            string instance_id,
            string definition_id,
            GridPosition origin)
            : this(
                instance_id,
                definition_id,
                origin,
                BuildingRotation.Degrees0)
        {
        }

        public BuildBuildingCommand(
            string instance_id,
            string definition_id,
            GridPosition origin,
            BuildingRotation rotation)
        {
            this.instance_id = instance_id;
            this.definition_id = new DefinitionId(definition_id);
            this.origin = origin;
            this.rotation = rotation;
        }

        public CommandResult Execute(GameState state)
        {
            if (!state.TryGetBuildingDefinition(definition_id, out var definition))
                return new CommandResult(false, $"건물 정의 '{definition_id}'을 찾을 수 없습니다.");

            var validation = BuildingPlacementValidator.Validate(
                state.Map,
                definition,
                origin,
                rotation);

            if (!validation.Succeeded)
                return validation;

            foreach (var cost in definition.ConstructionCost)
            {
                if (state.PlayerInventory.GetQuantity(cost.ItemId) < cost.Amount)
                {
                    return new CommandResult(
                        false,
                        $"건설 자원 '{cost.ItemId}'이 부족합니다.");
                }
            }

            foreach (var cost in definition.ConstructionCost)
                state.PlayerInventory.Remove(cost.ItemId, cost.Amount);

            for (var y = 0; y < definition.GetHeight(rotation); y++)
            for (var x = 0; x < definition.GetWidth(rotation); x++)
            {
                state.Map.SetBuilding(
                    new GridPosition(origin.X + x, origin.Y + y),
                    instance_id);
            }

            var building = new PlacedBuilding(
                instance_id,
                definition,
                origin,
                rotation);
            state.AddBuilding(building);
            RegisterRouteCalls(state, building);
            return new CommandResult(true, $"건물 '{instance_id}'을 건설했습니다.");
        }

        static void RegisterRouteCalls(
            GameState state,
            PlacedBuilding building)
        {
            foreach (var route in state.Routes)
            foreach (var port in building.Ports)
            {
                if (!ContainsTile(route, port.DockingTile)
                    || state.TryGetPortCall(
                        route.Id,
                        port.InstanceId,
                        out _))
                {
                    continue;
                }

                state.AddPortCallInRouteOrder(
                    new RoutePortCall(
                        route,
                        port,
                        Array.Empty<CargoRule>()));
            }
        }

        static bool ContainsTile(
            RouteDefinition route,
            GridPosition tile)
        {
            foreach (var route_tile in route.Tiles)
            {
                if (route_tile.Equals(tile))
                    return true;
            }

            return false;
        }
    }
}
