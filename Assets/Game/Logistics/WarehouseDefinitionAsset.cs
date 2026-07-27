using System;
using Canel.Game.GridMap;
using UnityEngine;

namespace Canel.Game.Logistics
{
    [CreateAssetMenu(fileName = "Warehouse", menuName = "Canel/Logistics/Warehouse")]
    public sealed class WarehouseDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField, Min(1)] int inventory_capacity = 500;
        [SerializeField] PortOffset[] port_offsets = Array.Empty<PortOffset>();

        public WarehouseDefinition ToDefinition()
        {
            var offsets = new GridPosition[port_offsets.Length];

            for (var i = 0; i < port_offsets.Length; i++)
                offsets[i] = port_offsets[i].ToPosition();

            return new WarehouseDefinition(id, inventory_capacity, offsets);
        }

        [Serializable]
        sealed class PortOffset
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
