using Canel.Game.Simulation;

namespace Canel.Game.GridMap
{
    public static class PrototypeMapFactory
    {
        public const int Width = 15;
        public const int Height = 11;

        public static GridMapState Create()
        {
            var map = new GridMapState(Width, Height);

            AddCentralLoop(map);
            AddCopperBranches(map);
            AddCoalBranch(map);
            AddSeaAndExportPort(map);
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

        static void AddSeaAndExportPort(GridMapState map)
        {
            map.SetSurface(new GridPosition(7, 0), SurfaceType.Sea);
            map.SetSurface(new GridPosition(7, 1), SurfaceType.Sea);
            map.SetBuilding(new GridPosition(7, 2), "export_port");
        }

        static void AddResourcesAndTerrain(GridMapState map)
        {
            map.SetResource(new GridPosition(0, 4), new DefinitionId("copper_ore"));
            map.SetResource(new GridPosition(0, 6), new DefinitionId("copper_ore"));
            map.SetResource(new GridPosition(14, 5), new DefinitionId("coal"));
            map.SetTerrain(new GridPosition(2, 9), new DefinitionId("rock"));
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
    }
}
