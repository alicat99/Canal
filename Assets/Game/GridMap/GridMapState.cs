using System;
using System.Collections.Generic;
using Canel.Game.Simulation;

namespace Canel.Game.GridMap
{
    public sealed class GridMapState
    {
        readonly SurfaceType[,] surfaces;
        readonly DefinitionId?[,] resources;
        readonly DefinitionId?[,] terrains;
        readonly string[,] buildings;
        readonly string[,] vessels;

        public GridMapState(int width, int height)
        {
            Width = width;
            Height = height;
            surfaces = new SurfaceType[width, height];
            resources = new DefinitionId?[width, height];
            terrains = new DefinitionId?[width, height];
            buildings = new string[width, height];
            vessels = new string[width, height];
        }

        public int Width { get; }
        public int Height { get; }
        public event Action<GridPosition, SurfaceType> SurfaceChanged;

        public IEnumerable<GridPosition> Positions
        {
            get
            {
                for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                    yield return new GridPosition(x, y);
            }
        }

        public SurfaceType GetSurface(GridPosition position)
        {
            return surfaces[position.X, position.Y];
        }

        public void SetSurface(GridPosition position, SurfaceType surface)
        {
            if (surfaces[position.X, position.Y] == surface)
                return;

            surfaces[position.X, position.Y] = surface;
            SurfaceChanged?.Invoke(position, surface);
        }

        public DefinitionId? GetResource(GridPosition position)
        {
            return resources[position.X, position.Y];
        }

        public void SetResource(GridPosition position, DefinitionId? resource_id)
        {
            resources[position.X, position.Y] = resource_id;
        }

        public DefinitionId? GetTerrain(GridPosition position)
        {
            return terrains[position.X, position.Y];
        }

        public void SetTerrain(GridPosition position, DefinitionId? terrain_id)
        {
            terrains[position.X, position.Y] = terrain_id;
        }

        public string GetBuilding(GridPosition position)
        {
            return buildings[position.X, position.Y];
        }

        public void SetBuilding(GridPosition position, string building_id)
        {
            buildings[position.X, position.Y] = building_id;
        }

        public string GetVessel(GridPosition position)
        {
            return vessels[position.X, position.Y];
        }

        public void SetVessel(GridPosition position, string vessel_id)
        {
            vessels[position.X, position.Y] = vessel_id;
        }

        public bool IsNavigable(GridPosition position)
        {
            return GetSurface(position) == SurfaceType.Water;
        }
    }
}
