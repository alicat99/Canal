using System;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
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
            if (state.TryGetBuilding(instance_id, out _))
            {
                return new CommandResult(
                    false,
                    $"건물 인스턴스 '{instance_id}'이 이미 존재합니다.");
            }

            if (!state.TryGetBuildingDefinition(definition_id, out var definition))
                return new CommandResult(false, $"건물 정의 '{definition_id}'을 찾을 수 없습니다.");

            var validation = BuildingPlacementValidator.Validate(
                state.Map,
                definition,
                origin,
                rotation);

            if (!validation.Succeeded)
                return validation;

            var active_ports = BuildingPlacementValidator.ResolveActivePorts(
                state.Map,
                definition,
                origin,
                rotation,
                state.Ports);

            var production_result = ResolveProduction(
                state.Map,
                definition,
                out var production);

            if (!production_result.Succeeded)
                return production_result;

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

            var production_building = production == null
                ? null
                : new ProductionBuilding(instance_id, production);

            for (var y = 0; y < definition.GetHeight(rotation); y++)
            for (var x = 0; x < definition.GetWidth(rotation); x++)
            {
                state.Map.SetBuilding(
                    new GridPosition(origin.X + x, origin.Y + y),
                    instance_id);
            }

            var building = production_building == null
                ? new PlacedBuilding(
                    instance_id,
                    definition,
                    origin,
                    rotation,
                    active_ports)
                : new PlacedBuilding(
                    instance_id,
                    definition.DisplayName,
                    definition,
                    origin,
                    rotation,
                    production_building.Inventory,
                    production,
                    active_ports);
            state.AddBuilding(building);

            if (production_building != null)
                state.AddProductionBuilding(production_building);

            RegisterRouteCalls(state, building);
            return new CommandResult(true, $"건물 '{instance_id}'을 건설했습니다.");
        }

        CommandResult ResolveProduction(
            GridMapState map,
            BuildingPlacementDefinition definition,
            out ProductionBuildingDefinition production)
        {
            if (definition.ProductionVariants.Count == 0)
            {
                production = null;
                return new CommandResult(true, string.Empty);
            }

            var resource_id = GetFootprintResource(map, definition);

            if (definition.TryGetProduction(resource_id, out production))
                return new CommandResult(true, string.Empty);

            return new CommandResult(
                false,
                resource_id.HasValue
                    ? $"자원 '{resource_id.Value}'에 맞는 생산 정의가 없습니다."
                    : "이 건물은 생산 자원 위에 건설해야 합니다.");
        }

        DefinitionId? GetFootprintResource(
            GridMapState map,
            BuildingPlacementDefinition definition)
        {
            for (var y = 0; y < definition.GetHeight(rotation); y++)
            for (var x = 0; x < definition.GetWidth(rotation); x++)
            {
                var resource = map.GetResource(
                    new GridPosition(origin.X + x, origin.Y + y));

                if (resource.HasValue)
                    return resource;
            }

            return null;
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
                        port.CreateDefaultCargoRules(
                            state.GetMaximumCargoCapacity(route.Id))));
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
