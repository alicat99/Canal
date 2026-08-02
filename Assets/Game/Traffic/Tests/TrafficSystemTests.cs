using System.Collections.Generic;
using Canel.Game.GridMap;
using Canel.Game.Routes;
using NUnit.Framework;

namespace Canel.Game.Traffic.Tests
{
    public sealed class TrafficSystemTests
    {
        [Test]
        public void DockedVessel_OccupiesTileAndBlocksEntrant()
        {
            var map = WaterMap(3, 1);
            var docked = Vessel("docked", 1f, HorizontalLoop(), route_index: 1);
            var entrant = Vessel("entrant", 1f, HorizontalLoop(), route_index: 0);
            var docking = new DockingRegistry();
            docking.Dock(docked.InstanceId, docked.Position);
            var traffic = System(map, docking, docked, entrant);

            traffic.Tick(1);

            Assert.That(docked.Position, Is.EqualTo(new GridPosition(1, 0)));
            Assert.That(entrant.Position, Is.EqualTo(new GridPosition(0, 0)));
            Assert.That(traffic.GetStatus(entrant.InstanceId),
                Is.EqualTo(TrafficStatus.WaitingForOccupancy));
        }

        [Test]
        public void FasterFollower_MatchesFrontVesselSpeed()
        {
            var map = WaterMap(4, 1);
            var rear = Vessel("rear", 1f, HorizontalLoop(), route_index: 0);
            var front = Vessel("front", 0.5f, HorizontalLoop(), route_index: 1);
            var traffic = System(map, new DockingRegistry(), rear, front);

            traffic.Tick(1);

            Assert.That(rear.Position, Is.EqualTo(new GridPosition(0, 0)));
            Assert.That(traffic.GetStatus(rear.InstanceId),
                Is.EqualTo(TrafficStatus.Following));

            traffic.Tick(2);

            Assert.That(rear.Position, Is.EqualTo(new GridPosition(1, 0)));
            Assert.That(front.Position, Is.EqualTo(new GridPosition(2, 0)));
        }

        [Test]
        public void SameRouteVessels_AdjustSpeedTowardEvenSpacing()
        {
            var map = WaterMap(8, 1);
            var route = HorizontalLoop(8);
            var first = Vessel("first", 0.25f, route, route_index: 0);
            var second = Vessel("second", 0.25f, route, route_index: 2);
            var third = Vessel("third", 0.25f, route, route_index: 5);
            var traffic = System(
                map,
                new DockingRegistry(),
                first,
                second,
                third);

            traffic.Tick(1);

            Assert.That(
                traffic.GetSpeedMultiplier(first.InstanceId),
                Is.LessThan(1f));
            Assert.That(
                traffic.GetSpeedMultiplier(second.InstanceId),
                Is.GreaterThan(1f));
            Assert.That(
                traffic.GetSpeedMultiplier(third.InstanceId),
                Is.GreaterThan(1f));
        }

        [Test]
        public void SameRouteVessels_ConvergeWithoutLargeSpeedChanges()
        {
            var map = WaterMap(12, 1);
            var route = HorizontalLoop(12);
            var vessels = new[]
            {
                Vessel("first", 0.25f, route, route_index: 0),
                Vessel("second", 0.25f, route, route_index: 3),
                Vessel("third", 0.25f, route, route_index: 8)
            };
            var traffic = System(map, new DockingRegistry(), vessels);
            var initial_error = MaximumGapError(vessels, route.Tiles.Count);

            for (var tick = 1; tick <= 400; tick++)
            {
                traffic.Tick(tick);

                foreach (var vessel in vessels)
                {
                    Assert.That(
                        traffic.GetSpeedMultiplier(vessel.InstanceId),
                        Is.InRange(
                            traffic.Settings.MinimumSpacingSpeedMultiplier,
                            traffic.Settings.MaximumSpacingSpeedMultiplier));
                }
            }

            Assert.That(
                MaximumGapError(vessels, route.Tiles.Count),
                Is.LessThan(initial_error * 0.5f));
        }

        [Test]
        public void DisabledRouteSpacing_KeepsUnevenVesselsAtBaseSpeed()
        {
            var map = WaterMap(8, 1);
            var route = HorizontalLoop(8);
            var first = Vessel("first", 0.25f, route, route_index: 0);
            var second = Vessel("second", 0.25f, route, route_index: 2);
            var third = Vessel("third", 0.25f, route, route_index: 5);
            var settings = new TrafficSettings(
                0.1f,
                0.025f,
                0.92f,
                1.08f,
                false);
            var traffic = new TrafficSystem(
                map,
                new[] { first, second, third },
                new DockingRegistry(),
                new MergeRoundRobin(),
                settings);

            traffic.Tick(1);

            Assert.That(settings.EnableRouteSpacing, Is.False);
            Assert.That(traffic.GetSpeedMultiplier(first.InstanceId), Is.EqualTo(1f));
            Assert.That(traffic.GetSpeedMultiplier(second.InstanceId), Is.EqualTo(1f));
            Assert.That(traffic.GetSpeedMultiplier(third.InstanceId), Is.EqualTo(1f));
        }

        [Test]
        public void OppositeDirections_UseReducedSpeed()
        {
            var map = WaterMap(2, 1);
            var eastbound = Vessel(
                "eastbound",
                1f,
                new RouteDefinition(
                    "east",
                    "East",
                    new[]
                    {
                        new GridPosition(0, 0),
                        new GridPosition(1, 0)
                    }));
            var westbound = Vessel(
                "westbound",
                1f,
                new RouteDefinition(
                    "west",
                    "West",
                    new[]
                    {
                        new GridPosition(1, 0),
                        new GridPosition(0, 0)
                    }));
            var traffic = System(map, new DockingRegistry(), eastbound, westbound);

            traffic.Tick(1);

            Assert.That(eastbound.Position, Is.EqualTo(new GridPosition(0, 0)));
            Assert.That(westbound.Position, Is.EqualTo(new GridPosition(1, 0)));
            Assert.That(
                traffic.GetSpeedMultiplier(eastbound.InstanceId),
                Is.EqualTo(0.1f));
            Assert.That(
                traffic.GetSpeedMultiplier(westbound.InstanceId),
                Is.EqualTo(0.1f));
            Assert.That(traffic.GetStatus(westbound.InstanceId),
                Is.EqualTo(TrafficStatus.OpposingTraffic));
        }

        [Test]
        public void CustomSettings_ControlOpposingAndSpacingMultipliers()
        {
            var map = WaterMap(2, 1);
            var eastbound = Vessel(
                "eastbound",
                1f,
                new RouteDefinition(
                    "east",
                    "East",
                    new[]
                    {
                        new GridPosition(0, 0),
                        new GridPosition(1, 0)
                    }));
            var westbound = Vessel(
                "westbound",
                1f,
                new RouteDefinition(
                    "west",
                    "West",
                    new[]
                    {
                        new GridPosition(1, 0),
                        new GridPosition(0, 0)
                    }));
            var settings = new TrafficSettings(0.25f, 0.05f, 0.8f, 1.2f);
            var traffic = new TrafficSystem(
                map,
                new[] { eastbound, westbound },
                new DockingRegistry(),
                new MergeRoundRobin(),
                settings);

            traffic.Tick(1);

            Assert.That(
                traffic.GetSpeedMultiplier(eastbound.InstanceId),
                Is.EqualTo(0.25f));
            Assert.That(traffic.Settings, Is.SameAs(settings));
        }

        [Test]
        public void OppositeDirections_WithDifferentProgressNeverShareTile()
        {
            var map = WaterMap(2, 1);
            var eastbound = Vessel(
                "eastbound",
                1f,
                new RouteDefinition(
                    "east",
                    "East",
                    new[]
                    {
                        new GridPosition(0, 0),
                        new GridPosition(1, 0)
                    }));
            var westbound = Vessel(
                "westbound",
                1f,
                new RouteDefinition(
                    "west",
                    "West",
                    new[]
                    {
                        new GridPosition(1, 0),
                        new GridPosition(0, 0)
                    }));
            eastbound.Advance(0.99f);
            var traffic = System(
                map,
                new DockingRegistry(),
                eastbound,
                westbound);

            for (var tick = 1; tick <= 25; tick++)
            {
                traffic.Tick(tick);

                Assert.That(
                    traffic.GetStatus(eastbound.InstanceId),
                    Is.EqualTo(TrafficStatus.OpposingTraffic));
                Assert.That(
                    traffic.GetStatus(westbound.InstanceId),
                    Is.EqualTo(TrafficStatus.OpposingTraffic));
                Assert.That(
                    eastbound.Position,
                    Is.Not.EqualTo(westbound.Position),
                    $"tick {tick}에서 선박 위치가 중복되었습니다.");
            }
        }

        [Test]
        public void MergeSelection_AlternatesInboundDirections()
        {
            var target = new GridPosition(1, 1);
            var horizontal = Vessel(
                "horizontal",
                1f,
                new RouteDefinition(
                    "horizontal",
                    "Horizontal",
                    new[] { new GridPosition(0, 1), target }));
            var vertical = Vessel(
                "vertical",
                1f,
                new RouteDefinition(
                    "vertical",
                    "Vertical",
                    new[] { new GridPosition(1, 0), target }));
            var round_robin = new MergeRoundRobin();

            var first = round_robin.Select(target, new[] { horizontal, vertical });
            var second = round_robin.Select(target, new[] { horizontal, vertical });

            Assert.That(first, Is.Not.SameAs(second));
            Assert.That(round_robin.Select(target, new[] { horizontal, vertical }),
                Is.SameAs(first));
        }

        [Test]
        public void VesselAddedAfterConstruction_IsRegisteredOnNextTick()
        {
            var map = WaterMap(4, 1);
            var vessels = new List<VesselState>();
            var traffic = new TrafficSystem(
                map,
                vessels,
                new DockingRegistry(),
                new MergeRoundRobin());
            var vessel = Vessel("dynamic", 1f, HorizontalLoop());
            vessels.Add(vessel);

            traffic.Tick(1);

            Assert.That(vessel.Position, Is.EqualTo(new GridPosition(1, 0)));
            Assert.That(
                traffic.GetStatus(vessel.InstanceId),
                Is.EqualTo(TrafficStatus.Moving));
        }

        [Test]
        public void UnreachableRoute_KeepsOccupancyAndWarningStatus()
        {
            var map = WaterMap(4, 1);
            var original = HorizontalLoop();
            var target = new RouteDefinition(
                "target",
                "Target",
                new[]
                {
                    new GridPosition(2, 0),
                    new GridPosition(3, 0)
                });
            var vessel = Vessel("blocked", 1f, original);
            vessel.SetRouteUnreachable(target);
            var traffic = System(
                map,
                new DockingRegistry(),
                vessel);

            traffic.Tick(1);

            Assert.That(vessel.Position, Is.EqualTo(new GridPosition(0, 0)));
            Assert.That(
                map.GetVessel(new GridPosition(0, 0)),
                Is.EqualTo(vessel.InstanceId));
            Assert.That(
                traffic.GetStatus(vessel.InstanceId),
                Is.EqualTo(TrafficStatus.RouteUnreachable));
            Assert.That(
                traffic.GetSpeedMultiplier(vessel.InstanceId),
                Is.Zero);
        }

        [Test]
        public void UnassignedVessel_StaysOnItsOccupiedTile()
        {
            var map = WaterMap(4, 1);
            var vessel = Vessel("unassigned", 1f, HorizontalLoop());
            vessel.DetachRoute();
            var traffic = System(
                map,
                new DockingRegistry(),
                vessel);

            traffic.Tick(1);

            Assert.That(vessel.Position, Is.EqualTo(new GridPosition(0, 0)));
            Assert.That(
                map.GetVessel(vessel.Position),
                Is.EqualTo(vessel.InstanceId));
            Assert.That(
                traffic.GetStatus(vessel.InstanceId),
                Is.EqualTo(TrafficStatus.Unassigned));
            Assert.That(
                traffic.GetSpeedMultiplier(vessel.InstanceId),
                Is.Zero);
        }

        static TrafficSystem System(
            GridMapState map,
            DockingRegistry docking,
            params VesselState[] vessels)
        {
            return new TrafficSystem(map, vessels, docking, new MergeRoundRobin());
        }

        static VesselState Vessel(
            string id,
            float speed,
            RouteDefinition route,
            int route_index = 0)
        {
            return new VesselState(
                id,
                new VesselDefinition($"{id}_type", speed, 10),
                route,
                route_index);
        }

        static RouteDefinition HorizontalLoop()
        {
            return HorizontalLoop(4);
        }

        static RouteDefinition HorizontalLoop(int length)
        {
            var tiles = new GridPosition[length];

            for (var index = 0; index < length; index++)
                tiles[index] = new GridPosition(index, 0);

            return new RouteDefinition("loop", "Loop", tiles);
        }

        static float MaximumGapError(
            IReadOnlyList<VesselState> vessels,
            int route_length)
        {
            var distances = new List<float>();

            foreach (var vessel in vessels)
                distances.Add(vessel.NavigationIndex + vessel.TravelProgress);

            distances.Sort();
            var target_gap = route_length / (float)vessels.Count;
            var maximum_error = 0f;

            for (var index = 0; index < distances.Count; index++)
            {
                var next = distances[(index + 1) % distances.Count];

                if (index == distances.Count - 1)
                    next += route_length;

                maximum_error = global::System.Math.Max(
                    maximum_error,
                    global::System.Math.Abs(
                        next - distances[index] - target_gap));
            }

            return maximum_error;
        }

        static GridMapState WaterMap(int width, int height)
        {
            var map = new GridMapState(width, height);

            foreach (var position in map.Positions)
                map.SetSurface(position, SurfaceType.Water);

            return map;
        }
    }
}
