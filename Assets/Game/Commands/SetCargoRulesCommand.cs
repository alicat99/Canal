using System.Collections.Generic;
using Canel.Game.Logistics;
using Canel.Game.Simulation;

namespace Canel.Game.Commands
{
    public sealed class SetCargoRulesCommand : IGameCommand
    {
        readonly DefinitionId route_id;
        readonly string port_id;
        readonly IReadOnlyList<CargoRule> cargo_rules;

        public SetCargoRulesCommand(
            DefinitionId route_id,
            string port_id,
            IReadOnlyList<CargoRule> cargo_rules)
        {
            this.route_id = route_id;
            this.port_id = port_id;
            this.cargo_rules = cargo_rules;
        }

        public CommandResult Execute(GameState state)
        {
            if (!state.TryGetPortCall(route_id, port_id, out var port_call))
                return new CommandResult(false, "호선의 항구 호출을 찾을 수 없습니다.");

            var items = new HashSet<DefinitionId>();
            var maximum_capacity = state.GetMaximumCargoCapacity(route_id);
            var has_all_items_rule = false;

            foreach (var rule in cargo_rules)
            {
                if (rule.MaximumTransfer < 0)
                {
                    return new CommandResult(
                        false,
                        "화물 최대 이동량은 0 이상이어야 합니다.");
                }

                if (rule.MaximumTransfer > maximum_capacity)
                {
                    return new CommandResult(
                        false,
                        "화물 최대 이동량은 호선 선박의 "
                            + "최대 화물칸을 넘을 수 없습니다.");
                }

                if (rule.AppliesToAllItems)
                {
                    if (!port_call.Port.SupportsAllItemsRule)
                    {
                        return new CommandResult(
                            false,
                            "이 항구는 모든 아이템 조건을 지원하지 않습니다.");
                    }

                    if (has_all_items_rule || items.Count > 0)
                        return AllItemsConflict();

                    foreach (var all_items_policy in port_call.Port.CargoPolicies)
                    {
                        if (!all_items_policy.Allows(rule.Operation))
                        {
                            return new CommandResult(
                                false,
                                "모든 아이템에 같은 화물 작업을 적용할 수 없습니다.");
                        }
                    }

                    has_all_items_rule = true;
                    continue;
                }

                if (has_all_items_rule)
                    return AllItemsConflict();

                if (!port_call.Port.TryGetCargoPolicy(
                        rule.ItemId,
                        out var policy))
                {
                    return new CommandResult(
                        false,
                        "이 항구에서 취급할 수 없는 아이템입니다.");
                }

                if (!policy.Allows(rule.Operation))
                {
                    return new CommandResult(
                        false,
                        "이 항구에서 사용할 수 없는 화물 작업입니다.");
                }

                if (!items.Add(rule.ItemId))
                    return new CommandResult(false, "아이템별 화물 규칙은 하나만 설정할 수 있습니다.");
            }

            port_call.SetCargoRules(cargo_rules);
            return new CommandResult(true, "화물 규칙을 저장했습니다.");
        }

        static CommandResult AllItemsConflict()
        {
            return new CommandResult(
                false,
                "'모든 아이템' 조건과 개별 아이템 조건은 함께 사용할 수 없습니다.");
        }
    }
}
