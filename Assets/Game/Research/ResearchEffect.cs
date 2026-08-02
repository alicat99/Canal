using System;
using Canel.Game.Simulation;

namespace Canel.Game.Research
{
    public enum ResearchEffectType
    {
        UnlockBuilding,
        UnlockVessel,
        SetMaximumRouteLength
    }

    public readonly struct ResearchEffect
    {
        public ResearchEffect(
            ResearchEffectType type,
            DefinitionId target_id,
            int value = 0)
        {
            if (type == ResearchEffectType.SetMaximumRouteLength && value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            if (type != ResearchEffectType.SetMaximumRouteLength
                && string.IsNullOrWhiteSpace(target_id.Value))
            {
                throw new ArgumentException(
                    "해금 효과에는 대상 ID가 필요합니다.",
                    nameof(target_id));
            }

            Type = type;
            TargetId = target_id;
            Value = value;
        }

        public ResearchEffectType Type { get; }
        public DefinitionId TargetId { get; }
        public int Value { get; }

        public static ResearchEffect UnlockBuilding(DefinitionId id)
        {
            return new ResearchEffect(ResearchEffectType.UnlockBuilding, id);
        }

        public static ResearchEffect UnlockVessel(DefinitionId id)
        {
            return new ResearchEffect(ResearchEffectType.UnlockVessel, id);
        }

        public static ResearchEffect SetMaximumRouteLength(int value)
        {
            return new ResearchEffect(
                ResearchEffectType.SetMaximumRouteLength,
                new DefinitionId(string.Empty),
                value);
        }
    }
}
