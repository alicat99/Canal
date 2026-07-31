using System;
using System.Collections.Generic;
using Canel.Game.Production;
using Canel.Game.Simulation;

namespace Canel.Game.Exports
{
    public sealed class ExportCampaignDefinition : IDefinition
    {
        public ExportCampaignDefinition(
            string id,
            IReadOnlyList<ExportOrderDefinition> orders)
            : this(id, orders, Array.Empty<ItemAmount>())
        {
        }

        public ExportCampaignDefinition(
            string id,
            IReadOnlyList<ExportOrderDefinition> orders,
            IReadOnlyList<ItemAmount> initial_inventory)
        {
            Id = new DefinitionId(id);
            Orders = orders;
            InitialInventory = initial_inventory;
        }

        public DefinitionId Id { get; }
        public IReadOnlyList<ExportOrderDefinition> Orders { get; }
        public IReadOnlyList<ItemAmount> InitialInventory { get; }
    }
}
