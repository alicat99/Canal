using System;
using Canel.Game.GridMap;
using UnityEngine;

namespace Canel.Game.Routes
{
    [CreateAssetMenu(fileName = "Route", menuName = "Canel/Routes/Route")]
    public sealed class RouteDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string display_name;
        [SerializeField] GridPositionReference[] tiles = Array.Empty<GridPositionReference>();

        public RouteDefinition ToDefinition()
        {
            var positions = new GridPosition[tiles.Length];

            for (var i = 0; i < tiles.Length; i++)
                positions[i] = tiles[i].ToPosition();

            return new RouteDefinition(id, display_name, positions);
        }

        [Serializable]
        sealed class GridPositionReference
        {
            [SerializeField] int x;
            [SerializeField] int y;

            public GridPosition ToPosition()
            {
                return new GridPosition(x, y);
            }
        }
    }
}
