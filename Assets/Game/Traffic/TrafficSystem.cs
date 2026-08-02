using System;
using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Routes;
using Canel.Game.Simulation;

namespace Canel.Game.Traffic
{
    public sealed class TrafficSystem : ISimulationSystem
    {
        readonly GridMapState map;
        readonly IReadOnlyList<VesselState> vessels;
        readonly DockingRegistry docking;
        readonly MergeRoundRobin merge_round_robin;
        readonly Dictionary<string, TrafficStatus> statuses = new();
        readonly Dictionary<string, float> speed_multipliers = new();

        public TrafficSystem(
            GridMapState map,
            IReadOnlyList<VesselState> vessels,
            DockingRegistry docking,
            MergeRoundRobin merge_round_robin)
            : this(
                map,
                vessels,
                docking,
                merge_round_robin,
                TrafficSettings.Default)
        {
        }

        public TrafficSystem(
            GridMapState map,
            IReadOnlyList<VesselState> vessels,
            DockingRegistry docking,
            MergeRoundRobin merge_round_robin,
            TrafficSettings settings)
        {
            this.map = map;
            this.vessels = vessels;
            this.docking = docking;
            this.merge_round_robin = merge_round_robin;
            Settings = settings;

            foreach (var vessel in vessels)
            {
                statuses[vessel.InstanceId] = TrafficStatus.Moving;
                speed_multipliers[vessel.InstanceId] = 1f;
            }
        }

        public TrafficSettings Settings { get; }

        public TrafficStatus GetStatus(string vessel_id)
        {
            return statuses.TryGetValue(vessel_id, out var status)
                ? status
                : TrafficStatus.Moving;
        }

        public float GetSpeedMultiplier(string vessel_id)
        {
            return speed_multipliers.TryGetValue(
                vessel_id,
                out var multiplier)
                ? multiplier
                : 1f;
        }

        public void Tick(long tick)
        {
            ResetDecisions();

            if (Settings.EnableRouteSpacing)
                ApplyRouteSpacing();

            ApplyOpposingSlowdown();
            ApplyFollowingSpeed();

            var entering = FindEnteringVessels();
            var denied = SelectMergeEntrants(entering);
            BlockOccupiedTargets(entering, denied);

            MoveVessels(denied);
            WriteOccupancy();
        }

        void ResetDecisions()
        {
            var active_ids = new HashSet<string>();

            foreach (var vessel in vessels)
            {
                active_ids.Add(vessel.InstanceId);
                var route_unreachable = vessel.IsRouteUnreachable;
                statuses[vessel.InstanceId] = !vessel.HasRoute
                    ? TrafficStatus.Unassigned
                    : route_unreachable
                    ? TrafficStatus.RouteUnreachable
                    : docking.IsDocked(vessel.InstanceId)
                        ? TrafficStatus.Docked
                        : TrafficStatus.Moving;
                speed_multipliers[vessel.InstanceId] =
                    !vessel.HasRoute || route_unreachable ? 0f : 1f;
            }

            RemoveMissing(statuses, active_ids);
            RemoveMissing(speed_multipliers, active_ids);
            docking.RemoveMissing(active_ids);
        }

        void ApplyOpposingSlowdown()
        {
            for (var first_index = 0; first_index < vessels.Count; first_index++)
            {
                var first = vessels[first_index];

                if (!first.HasRoute || first.IsRouteUnreachable)
                    continue;

                for (var second_index = first_index + 1;
                     second_index < vessels.Count;
                     second_index++)
                {
                    var second = vessels[second_index];

                    if (!second.HasRoute
                        || second.IsRouteUnreachable
                        || !first.Position.Equals(second.NextPosition)
                        || !first.NextPosition.Equals(second.Position))
                        continue;

                    speed_multipliers[first.InstanceId] =
                        Settings.OpposingSpeedMultiplier;
                    speed_multipliers[second.InstanceId] =
                        Settings.OpposingSpeedMultiplier;
                    statuses[first.InstanceId] = TrafficStatus.OpposingTraffic;
                    statuses[second.InstanceId] = TrafficStatus.OpposingTraffic;
                }
            }
        }

        void ApplyRouteSpacing()
        {
            foreach (var vessel in vessels)
            {
                if (!CanAdjustSpacing(vessel))
                    continue;

                var route_vessel_count = CountRouteVessels(vessel.Route.Id);

                if (route_vessel_count < 2)
                    continue;

                var gap = FindForwardGap(vessel, vessel.Route.Id);
                var target_gap = vessel.Route.Tiles.Count
                    / (float)route_vessel_count;
                var correction = Clamp(
                    (gap - target_gap) * Settings.SpacingResponsePerTile,
                    Settings.MinimumSpacingSpeedMultiplier - 1f,
                    Settings.MaximumSpacingSpeedMultiplier - 1f);
                speed_multipliers[vessel.InstanceId] = 1f + correction;
            }
        }

        void ApplyFollowingSpeed()
        {
            foreach (var rear in vessels)
            {
                if (!rear.HasRoute || rear.IsRouteUnreachable)
                    continue;

                foreach (var front in vessels)
                {
                    if (rear == front
                        || !front.HasRoute
                        || front.IsRouteUnreachable
                        || !IsFollowing(rear, front))
                        continue;

                    var front_speed = front.Definition.TilesPerTick
                        * speed_multipliers[front.InstanceId];
                    var following_multiplier = front_speed / rear.Definition.TilesPerTick;

                    if (following_multiplier < speed_multipliers[rear.InstanceId])
                        speed_multipliers[rear.InstanceId] = following_multiplier;

                    if (statuses[rear.InstanceId] == TrafficStatus.Moving)
                        statuses[rear.InstanceId] = TrafficStatus.Following;
                }
            }
        }

        List<VesselState> FindEnteringVessels()
        {
            var entering = new List<VesselState>();

            foreach (var vessel in vessels)
            {
                if (statuses[vessel.InstanceId] == TrafficStatus.Docked
                    || statuses[vessel.InstanceId]
                    == TrafficStatus.RouteUnreachable
                    || statuses[vessel.InstanceId]
                    == TrafficStatus.Unassigned)
                    continue;

                if (vessel.WillEnterNextTile(speed_multipliers[vessel.InstanceId]))
                    entering.Add(vessel);
            }

            return entering;
        }

        HashSet<string> SelectMergeEntrants(IReadOnlyList<VesselState> entering)
        {
            var groups = new Dictionary<GridPosition, List<VesselState>>();

            foreach (var vessel in entering)
            {
                if (!groups.TryGetValue(vessel.NextPosition, out var group))
                {
                    group = new List<VesselState>();
                    groups.Add(vessel.NextPosition, group);
                }

                group.Add(vessel);
            }

            var denied = new HashSet<string>();

            foreach (var pair in groups)
            {
                if (pair.Value.Count < 2)
                    continue;

                var selected = merge_round_robin.Select(pair.Key, pair.Value);

                foreach (var vessel in pair.Value)
                {
                    if (vessel == selected)
                        continue;

                    denied.Add(vessel.InstanceId);
                    statuses[vessel.InstanceId] = TrafficStatus.WaitingForMerge;
                }
            }

            return denied;
        }

        void BlockOccupiedTargets(
            IReadOnlyList<VesselState> entering,
            HashSet<string> denied)
        {
            var vessels_by_position = new Dictionary<GridPosition, VesselState>();

            foreach (var vessel in vessels)
                vessels_by_position.Add(vessel.Position, vessel);

            var changed = true;

            while (changed)
            {
                changed = false;

                foreach (var vessel in entering)
                {
                    if (denied.Contains(vessel.InstanceId))
                        continue;

                    if (docking.IsOccupiedByOther(
                            vessel.NextPosition,
                            vessel.InstanceId)
                        || IsBlockedByVessel(
                            vessel,
                            vessels_by_position,
                            entering,
                            denied))
                    {
                        denied.Add(vessel.InstanceId);

                        if (statuses[vessel.InstanceId]
                            != TrafficStatus.OpposingTraffic)
                        {
                            statuses[vessel.InstanceId] =
                                TrafficStatus.WaitingForOccupancy;
                        }

                        changed = true;
                    }
                }
            }
        }

        void MoveVessels(HashSet<string> denied)
        {
            foreach (var vessel in vessels)
            {
                if (statuses[vessel.InstanceId] == TrafficStatus.Docked
                    || statuses[vessel.InstanceId]
                    == TrafficStatus.RouteUnreachable
                    || statuses[vessel.InstanceId]
                    == TrafficStatus.Unassigned
                    || denied.Contains(vessel.InstanceId))
                    continue;

                vessel.Advance(speed_multipliers[vessel.InstanceId]);
            }
        }

        void WriteOccupancy()
        {
            foreach (var position in map.Positions)
                map.SetVessel(position, null);

            foreach (var vessel in vessels)
                map.SetVessel(vessel.Position, vessel.InstanceId);
        }

        static bool IsFollowing(VesselState rear, VesselState front)
        {
            if (!rear.NextPosition.Equals(front.Position))
                return false;

            var rear_x = rear.NextPosition.X - rear.Position.X;
            var rear_y = rear.NextPosition.Y - rear.Position.Y;
            var front_x = front.NextPosition.X - front.Position.X;
            var front_y = front.NextPosition.Y - front.Position.Y;

            return rear_x == front_x && rear_y == front_y;
        }

        bool CanAdjustSpacing(VesselState vessel)
        {
            return vessel.IsFollowingRoute
                && statuses[vessel.InstanceId] == TrafficStatus.Moving;
        }

        int CountRouteVessels(DefinitionId route_id)
        {
            var count = 0;

            foreach (var vessel in vessels)
            {
                if (CanAdjustSpacing(vessel)
                    && vessel.Route.Id.Equals(route_id))
                {
                    count++;
                }
            }

            return count;
        }

        float FindForwardGap(
            VesselState rear,
            DefinitionId route_id)
        {
            var route_length = rear.Route.Tiles.Count;
            var rear_distance = rear.NavigationIndex + rear.TravelProgress;
            var nearest_gap = (float)route_length;

            foreach (var front in vessels)
            {
                if (front == rear
                    || !CanAdjustSpacing(front)
                    || !front.Route.Id.Equals(route_id))
                {
                    continue;
                }

                var front_distance = front.NavigationIndex
                    + front.TravelProgress;
                var gap = front_distance - rear_distance;

                if (gap <= 0f)
                    gap += route_length;

                if (gap < nearest_gap)
                    nearest_gap = gap;
            }

            return nearest_gap;
        }

        static float Clamp(float value, float minimum, float maximum)
        {
            return Math.Max(minimum, Math.Min(maximum, value));
        }

        static bool IsBlockedByVessel(
            VesselState vessel,
            IReadOnlyDictionary<GridPosition, VesselState> vessels_by_position,
            IReadOnlyList<VesselState> entering,
            HashSet<string> denied)
        {
            if (!vessels_by_position.TryGetValue(vessel.NextPosition, out var occupant))
                return false;

            var occupant_is_entering = false;

            foreach (var candidate in entering)
            {
                if (candidate == occupant)
                {
                    occupant_is_entering = true;
                    break;
                }
            }

            return !occupant_is_entering || denied.Contains(occupant.InstanceId);
        }

        static void RemoveMissing<T>(
            IDictionary<string, T> values,
            ISet<string> active_ids)
        {
            var missing = new List<string>();

            foreach (var vessel_id in values.Keys)
            {
                if (!active_ids.Contains(vessel_id))
                    missing.Add(vessel_id);
            }

            foreach (var vessel_id in missing)
                values.Remove(vessel_id);
        }
    }
}
