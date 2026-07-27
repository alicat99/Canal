using System.Collections.Generic;
using Canel.Game.Simulation;

namespace Canel.Game.Exports
{
    public sealed class ExportCampaignDefinition : IDefinition
    {
        public ExportCampaignDefinition(
            string id,
            IReadOnlyList<ExportOrderDefinition> orders)
        {
            Id = new DefinitionId(id);
            Orders = orders;
        }

        public DefinitionId Id { get; }
        public IReadOnlyList<ExportOrderDefinition> Orders { get; }
    }
}
