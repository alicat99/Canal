using System;
using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Production;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public enum InventoryCapacityMode
    {
        PerItem,
        Total
    }

    public sealed class BuildingPlacementDefinition : IDefinition
    {
        public BuildingPlacementDefinition(
            string id,
            int width,
            int height,
            SurfaceType allowed_surface)
            : this(
                id,
                id,
                BuildingCategory.Resource,
                width,
                height,
                allowed_surface,
                Array.Empty<BuildingPortDefinition>(),
                Array.Empty<ItemAmount>())
        {
        }

        public BuildingPlacementDefinition(
            string id,
            string display_name,
            BuildingCategory category,
            int width,
            int height,
            SurfaceType allowed_surface)
            : this(
                id,
                display_name,
                category,
                width,
                height,
                allowed_surface,
                Array.Empty<BuildingPortDefinition>(),
                Array.Empty<ItemAmount>())
        {
        }

        public BuildingPlacementDefinition(
            string id,
            string display_name,
            BuildingCategory category,
            int width,
            int height,
            SurfaceType allowed_surface,
            IReadOnlyList<BuildingPortDefinition> ports)
            : this(
                id,
                display_name,
                category,
                width,
                height,
                allowed_surface,
                ports,
                Array.Empty<ItemAmount>())
        {
        }

        public BuildingPlacementDefinition(
            string id,
            string display_name,
            BuildingCategory category,
            int width,
            int height,
            SurfaceType allowed_surface,
            IReadOnlyList<BuildingPortDefinition> ports,
            IReadOnlyList<ItemAmount> construction_cost)
            : this(
                id,
                display_name,
                string.Empty,
                category,
                width,
                height,
                allowed_surface,
                ports,
                construction_cost)
        {
        }

        public BuildingPlacementDefinition(
            string id,
            string display_name,
            string description,
            BuildingCategory category,
            int width,
            int height,
            SurfaceType allowed_surface,
            IReadOnlyList<BuildingPortDefinition> ports,
            IReadOnlyList<ItemAmount> construction_cost,
            int inventory_capacity = 0,
            IReadOnlyList<BuildingProductionVariant> production_variants = null,
            InventoryCapacityMode inventory_capacity_mode =
                InventoryCapacityMode.PerItem)
        {
            Id = new DefinitionId(id);
            DisplayName = display_name;
            Description = description;
            Category = category;
            Width = width;
            Height = height;
            AllowedSurface = allowed_surface;
            Ports = ports;
            ConstructionCost = construction_cost;
            InventoryCapacity = inventory_capacity;
            InventoryCapacityMode = inventory_capacity_mode;
            ProductionVariants = production_variants
                ?? Array.Empty<BuildingProductionVariant>();

            ValidatePorts();
            ValidateConstructionCost();
            ValidateProductionVariants();
        }

        public DefinitionId Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public BuildingCategory Category { get; }
        public int Width { get; }
        public int Height { get; }
        public SurfaceType AllowedSurface { get; }
        public IReadOnlyList<BuildingPortDefinition> Ports { get; }
        public IReadOnlyList<ItemAmount> ConstructionCost { get; }
        public int InventoryCapacity { get; }
        public InventoryCapacityMode InventoryCapacityMode { get; }
        public IReadOnlyList<BuildingProductionVariant> ProductionVariants { get; }

        public Inventory CreateInventory()
        {
            return InventoryCapacityMode == InventoryCapacityMode.Total
                ? new Inventory(InventoryCapacity)
                : Inventory.CreatePerItemCapacity(InventoryCapacity);
        }

        public bool TryGetProduction(
            DefinitionId? resource_id,
            out ProductionBuildingDefinition production)
        {
            foreach (var variant in ProductionVariants)
            {
                if (!variant.Matches(resource_id))
                    continue;

                production = variant.Production;
                return true;
            }

            production = null;
            return false;
        }

        public int GetWidth(BuildingRotation rotation)
        {
            return rotation == BuildingRotation.Clockwise90
                || rotation == BuildingRotation.Clockwise270
                    ? Height
                    : Width;
        }

        public int GetHeight(BuildingRotation rotation)
        {
            return rotation == BuildingRotation.Clockwise90
                || rotation == BuildingRotation.Clockwise270
                    ? Width
                    : Height;
        }

        public GridPosition RotateCellOffset(
            GridPosition offset,
            BuildingRotation rotation)
        {
            switch (rotation)
            {
                case BuildingRotation.Clockwise90:
                    return new GridPosition(offset.Y, Width - 1 - offset.X);
                case BuildingRotation.Degrees180:
                    return new GridPosition(
                        Width - 1 - offset.X,
                        Height - 1 - offset.Y);
                case BuildingRotation.Clockwise270:
                    return new GridPosition(Height - 1 - offset.Y, offset.X);
                default:
                    return offset;
            }
        }

        public GridPosition RotateDirection(
            BuildingPortDirection direction,
            BuildingRotation rotation)
        {
            var offset = BuildingPortDirections.ToOffset(direction);

            switch (rotation)
            {
                case BuildingRotation.Clockwise90:
                    return new GridPosition(offset.Y, -offset.X);
                case BuildingRotation.Degrees180:
                    return new GridPosition(-offset.X, -offset.Y);
                case BuildingRotation.Clockwise270:
                    return new GridPosition(-offset.Y, offset.X);
                default:
                    return offset;
            }
        }

        public GridPosition GetPortTile(
            GridPosition origin,
            BuildingPortDefinition port,
            BuildingRotation rotation)
        {
            var cell = RotateCellOffset(port.CellOffset, rotation);
            var direction = RotateDirection(port.Direction, rotation);
            return new GridPosition(
                origin.X + cell.X + direction.X,
                origin.Y + cell.Y + direction.Y);
        }

        void ValidatePorts()
        {
            foreach (var port in Ports)
            {
                var cell = port.CellOffset;

                if (cell.X < 0 || cell.X >= Width
                    || cell.Y < 0 || cell.Y >= Height)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(Ports),
                        "항구 기준 셀은 건물 영역 안에 있어야 합니다.");
                }

                var direction =
                    BuildingPortDirections.ToOffset(port.Direction);
                var adjacent = new GridPosition(
                    cell.X + direction.X,
                    cell.Y + direction.Y);

                if (adjacent.X >= 0 && adjacent.X < Width
                    && adjacent.Y >= 0 && adjacent.Y < Height)
                {
                    throw new ArgumentException(
                        "항구 방향은 건물 바깥쪽을 향해야 합니다.",
                        nameof(Ports));
                }
            }
        }

        void ValidateConstructionCost()
        {
            var item_ids = new HashSet<DefinitionId>();

            foreach (var cost in ConstructionCost)
            {
                if (cost.Amount <= 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(ConstructionCost),
                        "건설 비용은 1 이상이어야 합니다.");
                }

                if (!item_ids.Add(cost.ItemId))
                {
                    throw new ArgumentException(
                        "건설 비용에 같은 아이템을 중복 지정할 수 없습니다.",
                        nameof(ConstructionCost));
                }
            }
        }

        void ValidateProductionVariants()
        {
            var resource_ids = new HashSet<DefinitionId>();
            var has_fallback = false;

            foreach (var variant in ProductionVariants)
            {
                if (!variant.RequiredResourceId.HasValue)
                {
                    if (has_fallback)
                    {
                        throw new ArgumentException(
                            "자원 조건이 없는 생산 변형은 하나만 지정할 수 있습니다.",
                            nameof(ProductionVariants));
                    }

                    has_fallback = true;
                    continue;
                }

                if (!resource_ids.Add(variant.RequiredResourceId.Value))
                {
                    throw new ArgumentException(
                        "같은 자원에 대한 생산 변형을 중복 지정할 수 없습니다.",
                        nameof(ProductionVariants));
                }
            }
        }
    }
}
