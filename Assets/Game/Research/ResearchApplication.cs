using System;
using Canel.Game.Commands;
using Canel.Game.Production;
using Canel.Game.Simulation;

namespace Canel.Game.Research
{
    public sealed class ResearchApplication : IGameProgression
    {
        static readonly ItemAmount[] NoAdditions = Array.Empty<ItemAmount>();

        readonly ResearchCatalog catalog;
        readonly ResearchProgress progress;
        readonly Inventory inventory;

        public ResearchApplication(
            ResearchCatalog catalog,
            ResearchProgress progress,
            Inventory inventory)
        {
            this.catalog = catalog;
            this.progress = progress;
            this.inventory = inventory;
        }

        public ResearchCatalog Catalog => catalog;
        public ResearchProgress Progress => progress;
        public Inventory Inventory => inventory;
        public int MaximumRouteLength
        {
            get
            {
                var maximum = catalog.InitialMaximumRouteLength;

                foreach (var definition in catalog.Definitions)
                {
                    if (!progress.IsCompleted(definition.Id))
                        continue;

                    foreach (var effect in definition.Effects)
                    {
                        if (effect.Type == ResearchEffectType.SetMaximumRouteLength)
                            maximum = Math.Max(maximum, effect.Value);
                    }
                }

                return maximum;
            }
        }

        public bool IsBuildingUnlocked(DefinitionId id)
        {
            return !catalog.RestrictsBuildingUnlocks
                || catalog.IsBuildingInitiallyUnlocked(id)
                || HasCompletedUnlock(ResearchEffectType.UnlockBuilding, id);
        }

        public bool IsVesselUnlocked(DefinitionId id)
        {
            return !catalog.RestrictsVesselUnlocks
                || catalog.IsVesselInitiallyUnlocked(id)
                || HasCompletedUnlock(ResearchEffectType.UnlockVessel, id);
        }

        public ResearchNodeState GetNodeState(DefinitionId id)
        {
            var definition = catalog.Get(id);

            if (progress.IsCompleted(id))
                return ResearchNodeState.Completed;

            if (!IsVisible(definition))
                return ResearchNodeState.Hidden;

            return ArePrerequisitesCompleted(definition)
                ? ResearchNodeState.Available
                : ResearchNodeState.Locked;
        }

        public bool CanAfford(DefinitionId id)
        {
            return inventory.CanApply(catalog.Get(id).Costs, NoAdditions);
        }

        public ResearchResult Research(DefinitionId id)
        {
            if (!catalog.TryGet(id, out var definition))
                return new ResearchResult(false, "존재하지 않는 연구입니다.");

            var state = GetNodeState(id);

            if (state == ResearchNodeState.Completed)
                return new ResearchResult(false, "이미 완료한 연구입니다.");

            if (state != ResearchNodeState.Available)
                return new ResearchResult(false, "선행 연구가 필요합니다.");

            if (!inventory.CanApply(definition.Costs, NoAdditions))
                return new ResearchResult(false, "연구 자원이 부족합니다.");

            foreach (var cost in definition.Costs)
                inventory.Remove(cost.ItemId, cost.Amount);

            progress.Complete(id);
            return new ResearchResult(true, $"{definition.DisplayName} 연구 완료");
        }

        bool IsVisible(ResearchDefinition definition)
        {
            if (definition.PrerequisiteIds.Count == 0)
                return true;

            foreach (var prerequisite_id in definition.PrerequisiteIds)
            {
                if (progress.IsCompleted(prerequisite_id))
                    return true;
            }

            return false;
        }

        bool ArePrerequisitesCompleted(ResearchDefinition definition)
        {
            foreach (var prerequisite_id in definition.PrerequisiteIds)
            {
                if (!progress.IsCompleted(prerequisite_id))
                    return false;
            }

            return true;
        }

        bool HasCompletedUnlock(
            ResearchEffectType effect_type,
            DefinitionId target_id)
        {
            foreach (var definition in catalog.Definitions)
            {
                if (!progress.IsCompleted(definition.Id))
                    continue;

                foreach (var effect in definition.Effects)
                {
                    if (effect.Type == effect_type
                        && effect.TargetId.Equals(target_id))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
