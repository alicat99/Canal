using System;
using Canel.Game.Simulation;

namespace Canel.Game.Production
{
    [Serializable]
    public readonly struct ItemAmount
    {
        public ItemAmount(DefinitionId item_id, int amount)
        {
            ItemId = item_id;
            Amount = amount;
        }

        public DefinitionId ItemId { get; }
        public int Amount { get; }
    }
}
