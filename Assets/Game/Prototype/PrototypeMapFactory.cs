using Canel.Game.GridMap;
using Canel.Game.Simulation;

namespace Canel.Game.Prototype
{
    public static class PrototypeMapFactory
    {
        public const int Width = 36;
        public const int Height = 24;
        public const int RouteCreationTestMinX = 23;
        public const int RouteCreationTestMaxX = 34;
        public const int RouteCreationTestMinY = 15;
        public const int RouteCreationTestMaxY = 22;

        public static GridMapState Create()
        {
            var map = new GridMapState(Width, Height);

            AddCentralLoop(map);
            AddCopperBranches(map);
            AddCoalBranch(map);
            AddPassingDemoCanal(map);
            AddMixedRouteDemoCanal(map);
            AddRouteCreationTestBasin(map);
            AddSeaAndExportPort(map);
            AddWarehouseDockingWater(map);
            AddResourcesAndTerrain(map);

            return map;
        }

        static void AddCentralLoop(GridMapState map)
        {
            SetHorizontalWater(map, 4, 10, 3);
            SetHorizontalWater(map, 4, 10, 7);
            SetVerticalWater(map, 3, 7, 4);
            SetVerticalWater(map, 3, 7, 10);
        }

        static void AddCopperBranches(GridMapState map)
        {
            SetHorizontalWater(map, 1, 4, 4);
            SetHorizontalWater(map, 1, 4, 6);
        }

        static void AddCoalBranch(GridMapState map)
        {
            SetHorizontalWater(map, 10, 13, 5);
        }

        static void AddPassingDemoCanal(GridMapState map)
        {
            SetHorizontalWater(map, 12, 18, 9);
        }

        static void AddMixedRouteDemoCanal(GridMapState map)
        {
            SetHorizontalWater(map, 11, 19, 12);
            SetHorizontalWater(map, 14, 19, 16);
            SetVerticalWater(map, 12, 16, 14);
            SetVerticalWater(map, 12, 16, 19);
        }

        static void AddRouteCreationTestBasin(GridMapState map)
        {
            for (var y = RouteCreationTestMinY;
                 y <= RouteCreationTestMaxY;
                 y++)
            for (var x = RouteCreationTestMinX;
                 x <= RouteCreationTestMaxX;
                 x++)
            {
                map.SetSurface(
                    new GridPosition(x, y),
                    SurfaceType.Water);
            }
        }

        static void AddSeaAndExportPort(GridMapState map)
        {
            for (var y = 0; y < 2; y++)
            for (var x = 0; x < Width; x++)
                map.SetSurface(new GridPosition(x, y), SurfaceType.Sea);

            map.SetBuilding(new GridPosition(7, 2), "export_port");
        }

        static void AddWarehouseDockingWater(GridMapState map)
        {
            SetCardinalWater(map, new GridPosition(3, 3));
            SetCardinalWater(map, new GridPosition(3, 7));
            SetCardinalWater(map, new GridPosition(11, 6));
        }

        static void AddResourcesAndTerrain(GridMapState map)
        {
            map.SetResource(new GridPosition(0, 4), new DefinitionId("copper_ore"));
            map.SetResource(new GridPosition(0, 6), new DefinitionId("copper_ore"));
            map.SetResource(new GridPosition(14, 5), new DefinitionId("coal"));
            map.SetResource(new GridPosition(22, 17), new DefinitionId("copper_ore"));
            map.SetResource(new GridPosition(35, 18), new DefinitionId("coal"));
            map.SetTerrain(new GridPosition(2, 9), new DefinitionId("rock"));
            map.SetTerrain(new GridPosition(17, 4), new DefinitionId("rock"));
            map.SetTerrain(new GridPosition(22, 8), new DefinitionId("rock"));
            map.SetTerrain(new GridPosition(28, 13), new DefinitionId("rock"));
            map.SetTerrain(new GridPosition(21, 19), new DefinitionId("rock"));
        }

        static void SetHorizontalWater(GridMapState map, int first_x, int last_x, int y)
        {
            for (var x = first_x; x <= last_x; x++)
                map.SetSurface(new GridPosition(x, y), SurfaceType.Water);
        }

        static void SetVerticalWater(GridMapState map, int first_y, int last_y, int x)
        {
            for (var y = first_y; y <= last_y; y++)
                map.SetSurface(new GridPosition(x, y), SurfaceType.Water);
        }

        static void SetCardinalWater(GridMapState map, GridPosition center)
        {
            map.SetSurface(new GridPosition(center.X, center.Y + 1), SurfaceType.Water);
            map.SetSurface(new GridPosition(center.X + 1, center.Y), SurfaceType.Water);
            map.SetSurface(new GridPosition(center.X, center.Y - 1), SurfaceType.Water);
            map.SetSurface(new GridPosition(center.X - 1, center.Y), SurfaceType.Water);
        }
    }
}
