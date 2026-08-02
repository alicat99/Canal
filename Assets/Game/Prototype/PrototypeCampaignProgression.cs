using System;
using Canel.Game.Exports;
using Canel.Game.Research;
using Canel.Game.Simulation;

namespace Canel.Game.Prototype
{
    public sealed class PrototypeCampaignProgression : IDisposable
    {
        public static readonly DefinitionId WarehouseResearchId =
            new DefinitionId("unlock_warehouse");
        public static readonly DefinitionId SmelterResearchId =
            new DefinitionId("unlock_smelter");

        readonly ResearchApplication research;
        readonly ExportSystem exports;

        public PrototypeCampaignProgression(
            ResearchApplication research,
            ExportSystem exports)
        {
            this.research = research;
            this.exports = exports;
            research.Progress.Changed += Refresh;
            Refresh();
        }

        public PrototypeCampaignPhase Phase { get; private set; }
        public ResearchDefinition CurrentResearch
        {
            get
            {
                switch (Phase)
                {
                    case PrototypeCampaignPhase.WarehouseResearch:
                        return research.Catalog.Get(WarehouseResearchId);
                    case PrototypeCampaignPhase.SmelterResearch:
                        return research.Catalog.Get(SmelterResearchId);
                    default:
                        return null;
                }
            }
        }

        public event Action Changed;

        public void Dispose()
        {
            research.Progress.Changed -= Refresh;
        }

        void Refresh()
        {
            var next_phase = ResolvePhase();
            exports.SetEnabled(next_phase == PrototypeCampaignPhase.Exports);

            if (Phase == next_phase)
                return;

            Phase = next_phase;
            Changed?.Invoke();
        }

        PrototypeCampaignPhase ResolvePhase()
        {
            if (!research.Progress.IsCompleted(WarehouseResearchId))
                return PrototypeCampaignPhase.WarehouseResearch;

            if (!research.Progress.IsCompleted(SmelterResearchId))
                return PrototypeCampaignPhase.SmelterResearch;

            return PrototypeCampaignPhase.Exports;
        }
    }
}
