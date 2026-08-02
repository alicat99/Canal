using System;

namespace Canel.Game.PrototypeUI
{
    public readonly struct ExportGoalCardLayout
    {
        const int CollapsedRequirementCount = 3;
        const float RequirementsTop = 68f;
        const float RequirementHeight = 43f;
        const float RequirementSpacing = 47f;
        const float ExpandGap = 8f;
        const float ExpandHeight = 28f;
        const float TimeGap = 12f;
        const float TimeGapWithoutExpand = 24f;
        const float ShipmentGroupHeight = 113f;
        const float ResearchGroupHeight = 62f;

        ExportGoalCardLayout(
            int visible_requirement_count,
            bool can_expand,
            float requirements_height,
            float expand_button_top,
            float time_group_top,
            bool has_shipment_schedule)
        {
            VisibleRequirementCount = visible_requirement_count;
            CanExpand = can_expand;
            RequirementsHeight = requirements_height;
            ExpandButtonTop = expand_button_top;
            TimeGroupTop = time_group_top;
            CardHeight = time_group_top + (has_shipment_schedule
                ? ShipmentGroupHeight
                : ResearchGroupHeight);
        }

        public int VisibleRequirementCount { get; }
        public bool CanExpand { get; }
        public float RequirementsHeight { get; }
        public float ExpandButtonTop { get; }
        public float TimeGroupTop { get; }
        public float CardHeight { get; }

        public static ExportGoalCardLayout Calculate(
            int requirement_count,
            bool expanded)
        {
            return Calculate(requirement_count, expanded, true);
        }

        public static ExportGoalCardLayout Calculate(
            int requirement_count,
            bool expanded,
            bool has_shipment_schedule)
        {
            var visible_count = expanded
                ? requirement_count
                : Math.Min(CollapsedRequirementCount, requirement_count);
            var requirements_height = visible_count == 0
                ? 0f
                : RequirementHeight
                    + (visible_count - 1) * RequirementSpacing;
            var content_bottom = RequirementsTop + requirements_height;
            var can_expand = requirement_count > CollapsedRequirementCount;
            var expand_top = content_bottom + ExpandGap;
            var time_top = can_expand
                ? expand_top + ExpandHeight + TimeGap
                : content_bottom + TimeGapWithoutExpand;

            return new ExportGoalCardLayout(
                visible_count,
                can_expand,
                requirements_height,
                expand_top,
                time_top,
                has_shipment_schedule);
        }
    }
}
