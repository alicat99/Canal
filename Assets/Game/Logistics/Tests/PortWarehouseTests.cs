using Canel.Game.GridMap;
using Canel.Game.Production;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using Canel.Game.Traffic;
using NUnit.Framework;

namespace Canel.Game.Logistics.Tests
{
    public sealed class PortWarehouseTests
    {
        static readonly DefinitionId Copper = new DefinitionId("copper_ore");
        static readonly DefinitionId Coal = new DefinitionId("coal");

        [Test]
        public void WarehousePorts_ShareOneInventory()
        {
            var definition = new WarehouseDefinition(
                "warehouse",
                200,
                new[]
                {
                    new GridPosition(-1, 0),
                    new GridPosition(1, 0)
                });
            var warehouse = new WarehouseState(
                "warehouse-1",
                new GridPosition(5, 5),
                definition);

            warehouse.Ports[0].Inventory.Add(Copper, 30);

            Assert.That(warehouse.Ports[1].Inventory.GetQuantity(Copper), Is.EqualTo(30));
            Assert.That(warehouse.Ports[0].Inventory,
                Is.SameAs(warehouse.Ports[1].Inventory));
        }

        [Test]
        public void WarehouseInventory_SharesTotalCapacityAcrossItems()
        {
            var definition = new WarehouseDefinition(
                "warehouse",
                200,
                new[] { new GridPosition(1, 0) });
            var warehouse = new WarehouseState(
                "warehouse-1",
                new GridPosition(5, 5),
                definition);

            warehouse.Inventory.Add(Copper, 300);
            warehouse.Inventory.Add(Coal, 300);

            Assert.That(warehouse.Inventory.HasTotalCapacity, Is.True);
            Assert.That(warehouse.Inventory.GetQuantity(Copper), Is.EqualTo(200));
            Assert.That(warehouse.Inventory.GetQuantity(Coal), Is.Zero);
            Assert.That(warehouse.Inventory.Total, Is.EqualTo(200));
        }

        [Test]
        public void PortService_DocksForOneTickThenReleasesVessel()
        {
            var tile = new GridPosition(0, 0);
            var route = new RouteDefinition(
                "route",
                "Route",
                new[] { tile, new GridPosition(1, 0) });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 50),
                route);
            var port = new PortState("port-1", tile, new Inventory(100));
            port.Inventory.Add(Copper, 10);
            var call = new RoutePortCall(
                route,
                port,
                new[] { new CargoRule(Copper, CargoOperation.Load, 10) });
            var docking = new DockingRegistry();
            var service = new PortServiceSystem(
                new[] { vessel },
                new[] { call },
                docking);

            service.Tick(1);

            Assert.That(docking.IsDocked(vessel.InstanceId), Is.True);
            Assert.That(vessel.Cargo.GetQuantity(Copper), Is.EqualTo(10));

            service.Tick(2);

            Assert.That(docking.IsDocked(vessel.InstanceId), Is.False);
        }

        [Test]
        public void PortService_RaisesOneVisitEventPerPhysicalVisit()
        {
            var port_tile = new GridPosition(0, 0);
            var other_tile = new GridPosition(1, 0);
            var route = new RouteDefinition(
                "route",
                "Route",
                new[] { port_tile, other_tile });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 50),
                route);
            var call = new RoutePortCall(
                route,
                new PortState("port-1", port_tile, new Inventory(100)),
                new CargoRule[0]);
            var service = new PortServiceSystem(
                new[] { vessel },
                new[] { call },
                new DockingRegistry());
            var visit_count = 0;
            VesselState visited_vessel = null;
            RoutePortCall visited_call = null;
            service.PortVisited += (candidate_vessel, candidate_call) =>
            {
                visit_count++;
                visited_vessel = candidate_vessel;
                visited_call = candidate_call;
            };

            service.Tick(1);
            service.Tick(2);
            service.Tick(3);

            Assert.That(visit_count, Is.EqualTo(1));
            Assert.That(visited_vessel, Is.SameAs(vessel));
            Assert.That(visited_call, Is.SameAs(call));

            vessel.Advance();
            service.Tick(4);
            vessel.Advance();
            service.Tick(5);

            Assert.That(visit_count, Is.EqualTo(2));
        }

        [Test]
        public void PortService_DoesNotRedockUntilVesselLeavesAndReturns()
        {
            var port_tile = new GridPosition(0, 0);
            var other_tile = new GridPosition(1, 0);
            var route = new RouteDefinition(
                "route",
                "Route",
                new[] { port_tile, other_tile });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 50),
                route);
            var port = new PortState(
                "port-1",
                port_tile,
                new Inventory(100));
            var docking = new DockingRegistry();
            var service = new PortServiceSystem(
                new[] { vessel },
                new[]
                {
                    new RoutePortCall(
                        route,
                        port,
                        new CargoRule[0])
                },
                docking);

            service.Tick(1);
            service.Tick(2);
            service.Tick(3);

            Assert.That(docking.IsDocked(vessel.InstanceId), Is.False);

            vessel.Advance();
            service.Tick(4);
            vessel.Advance();
            service.Tick(5);

            Assert.That(docking.IsDocked(vessel.InstanceId), Is.True);
        }

        [Test]
        public void PortService_UnloadsOnlyOnceWhileVesselRemainsOnPortTile()
        {
            var port_tile = new GridPosition(0, 0);
            var route = new RouteDefinition(
                "route",
                "Route",
                new[] { port_tile, new GridPosition(1, 0) });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 100),
                route);
            vessel.Cargo.Add(Copper, 70);
            var port = new PortState(
                "port-1",
                port_tile,
                new Inventory(15));
            var service = new PortServiceSystem(
                new[] { vessel },
                new[]
                {
                    new RoutePortCall(
                        route,
                        port,
                        new[]
                        {
                            new CargoRule(
                                Copper,
                                CargoOperation.Unload,
                                60)
                        })
                },
                new DockingRegistry());

            service.Tick(1);
            service.Tick(2);
            service.Tick(3);

            Assert.That(port.Inventory.GetQuantity(Copper), Is.EqualTo(15));
            Assert.That(vessel.Cargo.GetQuantity(Copper), Is.EqualTo(55));
        }

        [Test]
        public void PortService_UnloadsBeforeLoadingRegardlessOfRuleOrder()
        {
            var port_tile = new GridPosition(0, 0);
            var route = new RouteDefinition(
                "route",
                "Route",
                new[] { port_tile, new GridPosition(1, 0) });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 50),
                route);
            vessel.Cargo.Add(Copper, 50);
            var port = new PortState(
                "port-1",
                port_tile,
                new Inventory(100));
            port.Inventory.Add(Coal, 50);
            var service = new PortServiceSystem(
                new[] { vessel },
                new[]
                {
                    new RoutePortCall(
                        route,
                        port,
                        new[]
                        {
                            new CargoRule(
                                Coal,
                                CargoOperation.Load,
                                50),
                            new CargoRule(
                                Copper,
                                CargoOperation.Unload,
                                50)
                        })
                },
                new DockingRegistry());

            service.Tick(1);

            Assert.That(vessel.Cargo.GetQuantity(Copper), Is.Zero);
            Assert.That(vessel.Cargo.GetQuantity(Coal), Is.EqualTo(50));
            Assert.That(port.Inventory.GetQuantity(Copper), Is.EqualTo(50));
            Assert.That(port.Inventory.GetQuantity(Coal), Is.Zero);
        }

        [Test]
        public void PortService_AllItemsRuleUnloadsEverySupportedCargoType()
        {
            var port_tile = new GridPosition(0, 0);
            var route = new RouteDefinition(
                "route",
                "Route",
                new[] { port_tile, new GridPosition(1, 0) });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 50),
                route);
            vessel.Cargo.Add(Copper, 20);
            vessel.Cargo.Add(Coal, 15);
            var port = new PortState(
                "warehouse-port",
                "창고",
                port_tile,
                Inventory.CreatePerItemCapacity(100),
                new[]
                {
                    new PortCargoPolicy(
                        Copper,
                        CargoOperationAvailability.LoadAndUnload,
                        CargoOperation.Unload),
                    new PortCargoPolicy(
                        Coal,
                        CargoOperationAvailability.LoadAndUnload,
                        CargoOperation.Unload)
                },
                false,
                true);
            var service = new PortServiceSystem(
                new[] { vessel },
                new[]
                {
                    new RoutePortCall(
                        route,
                        port,
                        new[]
                        {
                            CargoRule.AllItems(
                                CargoOperation.Unload,
                                50)
                        })
                },
                new DockingRegistry());

            service.Tick(1);

            Assert.That(vessel.Cargo.GetQuantity(Copper), Is.Zero);
            Assert.That(vessel.Cargo.GetQuantity(Coal), Is.Zero);
            Assert.That(port.Inventory.GetQuantity(Copper), Is.EqualTo(20));
            Assert.That(port.Inventory.GetQuantity(Coal), Is.EqualTo(15));
        }

        [Test]
        public void PortService_DiscardsUnloadOverflowWhenPortAllowsIt()
        {
            var port_tile = new GridPosition(0, 0);
            var route = new RouteDefinition(
                "route",
                "Route",
                new[] { port_tile, new GridPosition(1, 0) });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 100),
                route);
            vessel.Cargo.Add(Copper, 20);
            var inventory = new Inventory(3000, 1000);
            inventory.Add(Copper, 995);
            var port = new PortState(
                "export-port",
                "Export Port",
                port_tile,
                inventory,
                System.Array.Empty<PortCargoPolicy>(),
                true);
            var service = new PortServiceSystem(
                new[] { vessel },
                new[]
                {
                    new RoutePortCall(
                        route,
                        port,
                        new[]
                        {
                            new CargoRule(
                                Copper,
                                CargoOperation.Unload,
                                100)
                        })
                },
                new DockingRegistry());

            service.Tick(1);

            Assert.That(port.Inventory.GetQuantity(Copper), Is.EqualTo(1000));
            Assert.That(vessel.Cargo.GetQuantity(Copper), Is.Zero);
        }

        [Test]
        public void PortService_MatchesUpdatedRouteByDefinitionId()
        {
            var tile = new GridPosition(0, 0);
            var original_route = new RouteDefinition(
                "route",
                "Original",
                new[] { tile, new GridPosition(1, 0) });
            var updated_route = new RouteDefinition(
                "route",
                "Updated",
                new[] { tile, new GridPosition(0, 1) });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 50),
                updated_route);
            var port = new PortState("port-1", tile, new Inventory(100));
            port.Inventory.Add(Copper, 10);
            var service = new PortServiceSystem(
                new[] { vessel },
                new[]
                {
                    new RoutePortCall(
                        original_route,
                        port,
                        new[]
                        {
                            new CargoRule(
                                Copper,
                                CargoOperation.Load,
                                10)
                        })
                },
                new DockingRegistry());

            service.Tick(1);

            Assert.That(vessel.Cargo.GetQuantity(Copper), Is.EqualTo(10));
        }

        [Test]
        public void PortService_SkipsPortsWhileVesselApproachesRoute()
        {
            var original = new RouteDefinition(
                "original",
                "Original",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0)
                });
            var target = new RouteDefinition(
                "target",
                "Target",
                new[]
                {
                    new GridPosition(2, 0),
                    new GridPosition(3, 0)
                });
            var vessel = new VesselState(
                "vessel-1",
                new VesselDefinition("barge", 1f, 10),
                original);
            vessel.BeginRouteChange(
                target,
                0,
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0),
                    new GridPosition(2, 0)
                });
            var port_inventory = new Inventory(10);
            port_inventory.Add(Copper, 5);
            var service = new PortServiceSystem(
                new[] { vessel },
                new[]
                {
                    new RoutePortCall(
                        target,
                        new PortState(
                            "port",
                            new GridPosition(0, 0),
                            port_inventory),
                        new[]
                        {
                            new CargoRule(
                                Copper,
                                CargoOperation.Load,
                                5)
                        })
                },
                new DockingRegistry());

            service.Tick(1);

            Assert.That(vessel.Cargo.GetQuantity(Copper), Is.Zero);
        }
    }
}
