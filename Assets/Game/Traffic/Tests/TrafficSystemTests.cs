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
            return new RouteDefinition(
                "loop",
                "Loop",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0),
                    new GridPosition(2, 0),
                    new GridPosition(3, 0)
                });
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
