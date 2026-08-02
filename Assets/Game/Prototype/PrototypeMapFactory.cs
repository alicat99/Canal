using System;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using Canel.Game.MapAuthoring;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public static class PrototypeMapFactory
    {
        public const int RouteCreationTestMinX = 23;
        public const int RouteCreationTestMaxX = 34;
        public const int RouteCreationTestMinY = 15;
        public const int RouteCreationTestMaxY = 22;

        static MapDefinitionAsset definition;

        public static int Width => Definition.Width;
        public static int Height => Definition.Height;
        public static GridPosition ExportPortPosition =>
            Definition.ExportPortPosition;
        public static GridPosition ExportPortDockingTile =>
            Definition.ExportPortDockingTile;
        public static BuildingPortDirection ExportPortDirection =>
            ToBuildingPortDirection(Definition.ExportPortDirection);
        public static bool OverridesInitialCamera =>
            Definition.OverridesInitialCamera;
        public static Vector2 InitialCameraPosition =>
            Definition.InitialCameraPosition;
        public static float InitialCameraOrthographicSize =>
            Definition.InitialCameraOrthographicSize;

        public static GridMapState Create()
        {
            return Definition.CreateMapState();
        }

        static MapDefinitionAsset Definition
        {
            get
            {
                definition ??= Resources.Load<MapDefinitionAsset>(
                    MapDefinitionAsset.DefaultResourcePath);

                if (definition == null)
                {
                    throw new InvalidOperationException(
                        $"Resources/{MapDefinitionAsset.DefaultResourcePath} 맵 에셋을 찾을 수 없습니다.");
                }

                return definition;
            }
        }

        static BuildingPortDirection ToBuildingPortDirection(
            MapDirection direction)
        {
            switch (direction)
            {
                case MapDirection.North:
                    return BuildingPortDirection.North;
                case MapDirection.West:
                    return BuildingPortDirection.West;
                case MapDirection.South:
                    return BuildingPortDirection.South;
                default:
                    return BuildingPortDirection.East;
            }
        }
    }
}
