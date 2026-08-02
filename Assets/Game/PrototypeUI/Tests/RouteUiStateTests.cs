using Canel.Game.Commands;
using Canel.Game.Exports;
using Canel.Game.GridMap;
using Canel.Game.Logistics;
using Canel.Game.Production;
using Canel.Game.Prototype;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Canel.Game.PrototypeUI.Tests
{
    public sealed class RouteUiStateTests
    {
        [Test]
        public void TutorialFlow_AdvancesImmediatelyAfterPanAndZoom()
        {
            var world = PrototypeWorldFactory.Create();
            var state = new PrototypeUiState();
            using var tutorial = new PrototypeTutorialFlow(world, state);

            Assert.That(tutorial.Step, Is.EqualTo(PrototypeTutorialStep.Welcome));
            tutorial.Acknowledge();
            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.CameraControls));

            Assert.That(tutorial.CanAcknowledgeCameraControls, Is.False);

            tutorial.NotifyCameraNavigationUsed(true, false);
            Assert.That(tutorial.CanAcknowledgeCameraControls, Is.False);
            tutorial.NotifyCameraNavigationUsed(false, true);
            Assert.That(tutorial.CanAcknowledgeCameraControls, Is.True);
            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.GoalCardIntroduction));
        }

        [Test]
        public void TutorialFlow_AllowsCameraGuideToBeSkippedAfterTimeout()
        {
            var world = PrototypeWorldFactory.Create();
            var state = new PrototypeUiState();
            using var tutorial = new PrototypeTutorialFlow(world, state);
            tutorial.Acknowledge();

            tutorial.AcknowledgeCameraControlsAfterTimeout();

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.GoalCardIntroduction));
        }

        [Test]
        public void TutorialFlow_SkipsEarlierActionsWhenResearchIsReady()
        {
            var world = PrototypeWorldFactory.Create();
            var state = new PrototypeUiState();
            using var tutorial = new PrototypeTutorialFlow(world, state);

            CompleteOpeningTutorial(tutorial);

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.OpenEditMode));
            Assert.That(tutorial.CopperTargets, Has.Count.EqualTo(2));

            world.PlayerInventory.Add(new DefinitionId("copper_ore"), 1000);

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.ResearchWarehouse));

            world.Research.Research(
                PrototypeCampaignProgression.WarehouseResearchId);

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.WarehouseExplanation));
        }

        [Test]
        public void TutorialFlow_IntroducesExportsAfterSmelterResearch()
        {
            var world = PrototypeWorldFactory.Create();
            var state = new PrototypeUiState();
            using var tutorial = new PrototypeTutorialFlow(world, state);
            CompleteOpeningTutorial(tutorial);

            foreach (var item in world.Items)
                world.PlayerInventory.Add(item.Id, 1000);

            Assert.That(
                world.Research.Research(
                    PrototypeCampaignProgression.WarehouseResearchId)
                    .Succeeded,
                Is.True);
            tutorial.Acknowledge();
            tutorial.NotifyResearchScreenClosed();
            Assert.That(
                world.Research.Research(
                    PrototypeCampaignProgression.SmelterResearchId)
                    .Succeeded,
                Is.True);
            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.FirstExportIntroduction));
            string celebration = null;
            tutorial.GoalCelebrationRequested += message =>
                celebration = message;

            tutorial.NotifyResearchScreenClosed();

            Assert.That(celebration, Is.EqualTo("연구 완료"));
            tutorial.Acknowledge();
            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.Finished));
        }

        [Test]
        public void TutorialFlow_CelebratesWarehouseResearchCloseOnlyOnce()
        {
            var world = PrototypeWorldFactory.Create();
            var state = new PrototypeUiState();
            using var tutorial = new PrototypeTutorialFlow(world, state);
            CompleteOpeningTutorial(tutorial);

            foreach (var item in world.Items)
                world.PlayerInventory.Add(item.Id, 1000);

            Assert.That(
                world.Research.Research(
                    PrototypeCampaignProgression.WarehouseResearchId)
                    .Succeeded,
                Is.True);
            tutorial.Acknowledge();
            var celebration_count = 0;
            tutorial.GoalCelebrationRequested += _ => celebration_count++;

            tutorial.NotifyResearchScreenClosed();
            tutorial.NotifyResearchScreenClosed();

            Assert.That(celebration_count, Is.EqualTo(1));
        }

        [Test]
        public void TutorialFlow_ExplainsFirstThreeShipmentStreakAdvance()
        {
            var world = PrototypeWorldFactory.Create();
            var state = new PrototypeUiState();
            using var tutorial = new PrototypeTutorialFlow(world, state);
            CompleteOpeningTutorial(tutorial);

            foreach (var item in world.Items)
                world.PlayerInventory.Add(item.Id, 1000);

            world.Research.Research(
                PrototypeCampaignProgression.WarehouseResearchId);
            tutorial.Acknowledge();
            tutorial.NotifyResearchScreenClosed();
            world.Research.Research(
                PrototypeCampaignProgression.SmelterResearchId);
            tutorial.NotifyResearchScreenClosed();
            tutorial.Acknowledge();

            var shipment_ticks =
                world.Exports.CurrentOrder.ShipmentIntervalTicks
                * ExportSystem.RequiredSuccessStreak;

            for (var tick = 1; tick <= shipment_ticks; tick++)
                world.Exports.Tick(tick);

            tutorial.Refresh();

            Assert.That(
                tutorial.Step,
                Is.EqualTo(
                    PrototypeTutorialStep.FirstExportRoundAdvance));
            tutorial.Acknowledge();
            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.Finished));
        }

        [Test]
        public void TutorialFlow_FollowsEditModeAndMineSelectionState()
        {
            var world = PrototypeWorldFactory.Create();
            var state = new PrototypeUiState();
            using var tutorial = new PrototypeTutorialFlow(world, state);

            CompleteOpeningTutorial(tutorial);
            state.SetMode(PrototypeUiMode.Edit);

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.SelectResourceTab));

            state.SetEditTab(PrototypeEditTab.Resource);

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.SelectMine));

            foreach (var definition in world.GameState.BuildingDefinitions)
            {
                if (definition.Id.Value == "mine")
                    state.SelectBuilding(definition);
            }

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.BuildCopperMine));
        }

        [Test]
        public void TutorialFlow_AdvancesAfterOneMineAndOpeningRoutesTab()
        {
            var world = PrototypeWorldFactory.Create();
            var state = new PrototypeUiState();
            using var tutorial = new PrototypeTutorialFlow(world, state);
            CompleteOpeningTutorial(tutorial);
            state.SetMode(PrototypeUiMode.Edit);
            state.SetEditTab(PrototypeEditTab.Resource);
            var copper = new DefinitionId("copper_ore");
            var origin = tutorial.CopperTargets[0];
            var mine = AddTutorialBuilding(
                world,
                "mine-one",
                "mine",
                origin,
                copper,
                false);
            world.Map.SetResource(mine.Origin, copper);

            tutorial.Refresh();

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.SelectMine));

            state.SetEditTab(PrototypeEditTab.Routes);

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.CreateCopperRoute));
            Assert.That(tutorial.CopperRouteGuidePorts, Has.Count.EqualTo(2));
            Assert.That(
                tutorial.CopperRouteGuidePorts[0],
                Is.EqualTo(world.GameState.Buildings[0].Ports[0].DockingTile));
            Assert.That(
                tutorial.CopperRouteGuidePorts[1],
                Is.EqualTo(mine.Ports[0].DockingTile));
        }

        [Test]
        public void TutorialFlow_AdvancesAfterTwoCopperMines()
        {
            var world = PrototypeWorldFactory.Create();
            var state = new PrototypeUiState();
            using var tutorial = new PrototypeTutorialFlow(world, state);
            CompleteOpeningTutorial(tutorial);
            state.SetMode(PrototypeUiMode.Edit);
            state.SetEditTab(PrototypeEditTab.Resource);
            var copper = new DefinitionId("copper_ore");
            var targets = new[]
            {
                tutorial.CopperTargets[0],
                tutorial.CopperTargets[1]
            };
            var mines = new PlacedBuilding[targets.Length];

            for (var index = 0; index < targets.Length; index++)
            {
                var mine = AddTutorialBuilding(
                    world,
                    $"mine-{index + 1}",
                    "mine",
                    targets[index],
                    copper,
                    false);
                world.Map.SetResource(mine.Origin, copper);
                mines[index] = mine;
            }

            tutorial.Refresh();

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.CreateCopperRoute));
            Assert.That(tutorial.CopperRouteGuidePorts, Has.Count.EqualTo(3));
            Assert.That(
                tutorial.CopperRouteGuidePorts,
                Does.Contain(mines[0].Ports[0].DockingTile));
            Assert.That(
                tutorial.CopperRouteGuidePorts,
                Does.Contain(mines[1].Ports[0].DockingTile));
        }

        [Test]
        public void TutorialRouteGuide_DrawsWhiteCircleForEveryPort()
        {
            var world_object = new GameObject("Tutorial Route Guide World");
            var world_view = world_object.AddComponent<PrototypeWorldView>();
            world_view.Initialize(PrototypeWorldFactory.Create());
            var highlight_object = new GameObject("Route Guide Highlights");
            var highlight =
                highlight_object.AddComponent<TutorialWorldHighlightView>();
            highlight.Initialize(world_view);

            highlight.ShowCircles(new[]
            {
                new GridPosition(1, 1),
                new GridPosition(4, 1),
                new GridPosition(7, 1)
            });

            var renderer = highlight_object.GetComponent<MeshRenderer>();
            var mesh = highlight_object.GetComponent<MeshFilter>().sharedMesh;
            var pulse = typeof(TutorialWorldHighlightView).GetMethod(
                "UpdateRouteGuidePulse",
                System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.NonPublic);
            Assert.That(highlight_object.activeSelf, Is.True);
            Assert.That(mesh.name, Is.EqualTo("Tutorial Route Port Highlights"));
            Assert.That(mesh.vertexCount, Is.GreaterThan(0));
            Assert.That(renderer.sharedMaterial.color.r, Is.EqualTo(1f));
            Assert.That(renderer.sharedMaterial.color.g, Is.EqualTo(1f));
            Assert.That(renderer.sharedMaterial.color.b, Is.EqualTo(1f));

            pulse.Invoke(highlight, new object[] { Mathf.PI / 10f });
            var maximum_size = mesh.bounds.size.y;
            var maximum_alpha = renderer.sharedMaterial.color.a;
            pulse.Invoke(highlight, new object[] { 3f * Mathf.PI / 10f });

            Assert.That(mesh.bounds.size.y, Is.LessThan(maximum_size));
            Assert.That(renderer.sharedMaterial.color.a, Is.LessThan(maximum_alpha));

            Object.DestroyImmediate(highlight_object);
            Object.DestroyImmediate(world_object);
        }

        [Test]
        public void TutorialFlow_PromptsWarehouseUnloadAfterSecondCoalVisit()
        {
            var world = PrototypeWorldFactory.Create();
            var state = new PrototypeUiState();
            using var tutorial = new PrototypeTutorialFlow(world, state);
            CompleteOpeningTutorial(tutorial);

            foreach (var item in world.Items)
                world.PlayerInventory.Add(item.Id, 1000);

            world.Research.Research(
                PrototypeCampaignProgression.WarehouseResearchId);
            tutorial.Acknowledge();
            tutorial.NotifyResearchScreenClosed();

            var coal = new DefinitionId("coal");
            var warehouse = AddTutorialBuilding(
                world,
                "warehouse-tutorial",
                "warehouse",
                new GridPosition(4, 4),
                coal,
                true);
            var mine = AddTutorialBuilding(
                world,
                "mine-tutorial",
                "mine",
                new GridPosition(8, 4),
                coal,
                false);
            world.Map.SetResource(mine.Origin, coal);
            var route = new RouteDefinition(
                "coal-tutorial",
                "석탄 튜토리얼",
                new[]
                {
                    warehouse.Ports[0].DockingTile,
                    mine.Ports[0].DockingTile
                });
            world.GameState.SetRoute(route);
            var warehouse_call = new RoutePortCall(
                route,
                warehouse.Ports[0],
                new[]
                {
                    CargoRule.AllItems(CargoOperation.Load, 50)
                });
            world.GameState.AddPortCall(warehouse_call);
            world.GameState.AddPortCall(new RoutePortCall(
                route,
                mine.Ports[0],
                new[]
                {
                    new CargoRule(coal, CargoOperation.Load, 50)
                }));
            Assert.That(
                world.Application.Execute(new AddVesselCommand(
                    route.Id.Value,
                    world.GameState.VesselPurchases[0].Id.Value,
                    warehouse.Ports[0].DockingTile)).Succeeded,
                Is.True);
            var vessel = world.Vessels[0];
            vessel.Cargo.Add(coal, 5);

            world.PortService.Tick(1);
            vessel.AssignRoute(route, 1);
            world.PortService.Tick(2);
            world.PortService.Tick(3);
            world.PortService.Tick(4);
            vessel.AssignRoute(route, 0);
            world.PortService.Tick(5);

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.EditWarehousePort));
            Assert.That(tutorial.TargetWarehousePort, Is.SameAs(warehouse_call));

            tutorial.Refresh();

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.EditWarehousePort));

            warehouse_call.SetCargoRules(new[]
            {
                CargoRule.AllItems(CargoOperation.Unload, 50)
            });
            state.NotifyCargoRulesChanged();

            Assert.That(
                tutorial.Step,
                Is.EqualTo(PrototypeTutorialStep.Finished));
        }
        [Test]
        public void LeavingEditMode_ClearsSelectedRoute()
        {
            var state = new PrototypeUiState();
            var route = Route("alpha", new GridPosition(1, 1));
            state.SetMode(PrototypeUiMode.Edit);
            state.SelectRoute(route);

            state.SetMode(PrototypeUiMode.Basic);

            Assert.That(state.SelectedRoute, Is.Null);
        }

        [Test]
        public void RepeatedTileSelection_CyclesNewestRouteFirst()
        {
            var tile = new GridPosition(2, 3);
            var first = Route("alpha", tile);
            var second = Route("beta", tile);
            var selection = new RouteTileSelection();
            var routes = new[] { second, first };

            Assert.That(selection.SelectNext(routes, tile), Is.SameAs(second));
            Assert.That(selection.SelectNext(routes, tile), Is.SameAs(first));
            Assert.That(selection.SelectNext(routes, tile), Is.SameAs(second));
        }

        [Test]
        public void VesselClickPriority_OpensVesselBeforeUnderlyingRoute()
        {
            var priority = new VesselClickPriority();

            Assert.That(priority.ShouldOpenVessel("vessel-a"), Is.True);
            Assert.That(priority.ShouldOpenVessel("vessel-a"), Is.False);
            Assert.That(priority.ShouldOpenVessel("vessel-a"), Is.False);
            Assert.That(priority.ShouldOpenVessel("vessel-b"), Is.True);
            Assert.That(priority.ShouldOpenVessel(null), Is.False);
            Assert.That(priority.ShouldOpenVessel("vessel-a"), Is.True);
        }

        [Test]
        public void RouteTileSnap_UsesClosestPathTile()
        {
            var route = new RouteDefinition(
                "route",
                "Route",
                new[]
                {
                    new GridPosition(1, 1),
                    new GridPosition(4, 1),
                    new GridPosition(4, 4)
                });

            var snapped = RouteTileSnap.FindNearest(
                route,
                new Vector2(3.8f, 2.2f));

            Assert.That(snapped, Is.EqualTo(new GridPosition(4, 1)));
        }

        [Test]
        public void RouteIdSequence_DoesNotReuseDeletedRouteOrdinal()
        {
            var state = new GameState(
                new GridMapState(1, 1),
                new BuildingPlacementDefinition[0],
                new RouteDefinition[0],
                new VesselState[0]);
            var sequence = new RouteIdSequence(7);

            var first = sequence.Next(state);
            var second = sequence.Next(state);

            Assert.That(first.Value, Is.EqualTo("player_route_7"));
            Assert.That(second.Value, Is.EqualTo("player_route_8"));
        }

        [Test]
        public void RouteColor_IsStableForDefinitionId()
        {
            var route = Route("central_loop", new GridPosition(0, 0));

            Assert.That(
                RouteColorProvider.Get(route.Id),
                Is.EqualTo(RouteColorProvider.Get(route.Id)));
        }

        [Test]
        public void RoutePathTopology_MarksRepeatedEdgesAsOverlapping()
        {
            var topology = new RoutePathTopology(new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0),
                new GridPosition(2, 0),
                new GridPosition(1, 0)
            });

            for (var index = 0; index < topology.SegmentCount; index++)
                Assert.That(topology.IsOverlapping(index), Is.True);
        }

        [Test]
        public void RoutePathTopology_LeavesUniqueEdgesOneWay()
        {
            var topology = new RoutePathTopology(new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0),
                new GridPosition(1, 1),
                new GridPosition(0, 1)
            });

            for (var index = 0; index < topology.SegmentCount; index++)
                Assert.That(topology.IsOverlapping(index), Is.False);
        }

        [Test]
        public void OpenDraftTopology_OnlyMarksActuallyRepeatedEdges()
        {
            var topology = new RoutePathTopology(
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0),
                    new GridPosition(2, 0),
                    new GridPosition(1, 0)
                },
                false);

            Assert.That(topology.SegmentCount, Is.EqualTo(3));
            Assert.That(topology.IsOverlapping(0), Is.False);
            Assert.That(topology.IsOverlapping(1), Is.True);
            Assert.That(topology.IsOverlapping(2), Is.True);
            Assert.That(topology.SharesEdge(1, 2), Is.True);
            Assert.That(topology.SharesEdge(0, 1), Is.False);
        }

        [Test]
        public void RouteDraftDrag_AdvancesOneAdjacentTilePerFrame()
        {
            var current = new GridPosition(0, 0);
            var target = new GridPosition(3, 2);

            current = RouteDraftDrag.StepToward(current, target);
            Assert.That(current, Is.EqualTo(new GridPosition(1, 0)));
            current = RouteDraftDrag.StepToward(current, target);
            Assert.That(current, Is.EqualTo(new GridPosition(2, 0)));
            current = RouteDraftDrag.StepToward(current, target);
            Assert.That(current, Is.EqualTo(new GridPosition(2, 1)));

            Assert.That(
                Mathf.Abs(current.X - 2) + Mathf.Abs(current.Y - 0),
                Is.EqualTo(1));
        }

        [Test]
        public void OpenRoundedPath_DoesNotConnectLastPointBackToFirst()
        {
            var path = new RoundedRoutePath(
                new[]
                {
                    Vector3.zero,
                    Vector3.right,
                    new Vector3(1f, 1f)
                },
                0.28f,
                false);

            Assert.That(path.Segments.Count, Is.EqualTo(2));
        }

        [Test]
        public void RouteDraft_AllowsOverlapAndRemovesLastEncounteredPortOnUndo()
        {
            var map = new GridMapState(3, 1);

            foreach (var position in map.Positions)
                map.SetSurface(position, SurfaceType.Water);

            var inventory = new Inventory(100);
            var first = new PortState(
                "first",
                new GridPosition(1, 0),
                inventory);
            var second = new PortState(
                "second",
                new GridPosition(2, 0),
                inventory);
            var draft = new RouteDraftSession(
                map,
                new[]
                {
                    second,
                    first
                });

            Assert.That(
                draft.TryAdd(new GridPosition(0, 0), out _),
                Is.True);
            Assert.That(
                draft.TryAdd(new GridPosition(1, 0), out _),
                Is.True);
            Assert.That(
                draft.TryAdd(new GridPosition(2, 0), out _),
                Is.True);
            Assert.That(
                draft.EncounteredPorts[0].InstanceId,
                Is.EqualTo("first"));
            Assert.That(
                draft.EncounteredPorts[1].InstanceId,
                Is.EqualTo("second"));

            Assert.That(draft.Undo(), Is.True);
            Assert.That(draft.EncounteredPorts, Has.Count.EqualTo(1));
            Assert.That(
                draft.TryAdd(new GridPosition(2, 0), out _),
                Is.True);
            Assert.That(
                draft.TryAdd(new GridPosition(1, 0), out _),
                Is.True);
            Assert.That(draft.Tiles, Has.Count.EqualTo(4));
        }

        [Test]
        public void RouteDraft_ClickingFirstTileClosesWithoutDuplicatingIt()
        {
            var map = new GridMapState(3, 3);

            foreach (var position in map.Positions)
                map.SetSurface(position, SurfaceType.Water);

            var draft = new RouteDraftSession(
                map,
                new PortState[0]);
            var first = new GridPosition(0, 0);
            draft.TryAdd(first, out _);
            draft.TryAdd(new GridPosition(1, 0), out _);
            draft.TryAdd(new GridPosition(1, 1), out _);
            draft.TryAdd(new GridPosition(0, 1), out _);

            var closed = draft.TryAdd(first, out var error);

            Assert.That(closed, Is.True, error);
            Assert.That(draft.IsClosed, Is.True);
            Assert.That(draft.Tiles, Has.Count.EqualTo(4));
            Assert.That(draft.Tiles[0], Is.EqualTo(first));
            Assert.That(draft.Tiles[3], Is.EqualTo(new GridPosition(0, 1)));

            var state = new GameState(
                map,
                new BuildingPlacementDefinition[0],
                new RouteDefinition[0],
                new VesselState[0]);
            var result = new GameApplication(state).Execute(
                new CreateRouteCommand(
                    "closed-draft",
                    "폐쇄 초안",
                    draft.Tiles,
                    new string[0]));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(draft.Undo(), Is.True);
            Assert.That(draft.IsClosed, Is.False);
            Assert.That(draft.Tiles, Has.Count.EqualTo(4));
        }

        [Test]
        public void RouteDraft_CountsReturnArrivalAndRejectsLengthOverflow()
        {
            var map = new GridMapState(5, 1);

            foreach (var position in map.Positions)
                map.SetSurface(position, SurfaceType.Water);

            var draft = new RouteDraftSession(
                map,
                System.Array.Empty<PortState>(),
                9);
            var path = new[]
            {
                0, 1, 2, 3, 4, 3, 2, 1
            };

            foreach (var x in path)
            {
                Assert.That(
                    draft.TryAdd(new GridPosition(x, 0), out var error),
                    Is.True,
                    error);
            }

            Assert.That(draft.TravelLength, Is.EqualTo(8));
            Assert.That(
                draft.TryAdd(new GridPosition(0, 0), out var close_error),
                Is.True,
                close_error);
            Assert.That(draft.TravelLength, Is.EqualTo(9));
            Assert.That(draft.Undo(), Is.True);
            Assert.That(
                draft.TryAdd(new GridPosition(2, 0), out _),
                Is.True);
            Assert.That(
                draft.TryAdd(new GridPosition(3, 0), out var overflow_error),
                Is.False);
            Assert.That(overflow_error, Does.Contain("최대 9칸"));
        }

        [Test]
        public void RouteDraft_ExplainsThatOpenPathMustReturnToStart()
        {
            var map = new GridMapState(2, 2);

            foreach (var position in map.Positions)
                map.SetSurface(position, SurfaceType.Water);

            var draft = new RouteDraftSession(
                map,
                System.Array.Empty<PortState>(),
                9);
            draft.TryAdd(new GridPosition(0, 0), out _);
            draft.TryAdd(new GridPosition(1, 0), out _);

            Assert.That(
                draft.TryValidateCompletion(out var open_error),
                Is.False);
            Assert.That(open_error, Does.Contain("시작점으로 되돌아가"));

            draft.TryAdd(new GridPosition(1, 1), out _);
            draft.TryAdd(new GridPosition(0, 1), out _);
            draft.TryAdd(new GridPosition(0, 0), out _);

            Assert.That(
                draft.TryValidateCompletion(out var closed_error),
                Is.True,
                closed_error);
        }

        [Test]
        public void RoutePathMesh_UsesApprovedCanalRatios()
        {
            Assert.That(RoutePathMeshBuilder.RouteWidthRatio, Is.EqualTo(0.3f));
            Assert.That(
                RoutePathMeshBuilder.OverlapLineWidthRatio,
                Is.EqualTo(0.1f));
            Assert.That(
                RoutePathMeshBuilder.TriangleWidthRatio,
                Is.EqualTo(0.2f));
            Assert.That(
                RoutePathMeshBuilder.TriangleSpacingRatio,
                Is.EqualTo(0.6f));
            Assert.That(
                RoutePathMeshBuilder.CornerRadiusRatio,
                Is.EqualTo(0.28f));
        }

        [Test]
        public void GrowingOverlap_RevealsOnlyTheNewRepeatedSegment()
        {
            var tiles = new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0),
                new GridPosition(2, 0),
                new GridPosition(1, 0)
            };
            var topology = new RoutePathTopology(tiles, false);

            Assert.That(
                topology.IsOverlapVisible(1, 2),
                Is.False);
            Assert.That(
                topology.IsOverlapVisible(2, 2),
                Is.True);
            Assert.That(topology.IsOverlapVisible(1), Is.True);
            Assert.That(topology.IsOverlapVisible(2), Is.True);
        }

        [Test]
        public void MixedRoute_ContainsOverlappingAndOneWaySegments()
        {
            var route = new RouteDefinition(
                "mixed-route",
                "중첩 혼합 검증선",
                new[]
                {
                    new GridPosition(0, 0),
                    new GridPosition(1, 0),
                    new GridPosition(2, 0),
                    new GridPosition(2, 1),
                    new GridPosition(1, 1),
                    new GridPosition(1, 0),
                    new GridPosition(0, 0)
                });
            var topology = new RoutePathTopology(route.Tiles);
            var has_overlap = false;
            var has_one_way = false;

            for (var index = 0; index < topology.SegmentCount; index++)
            {
                has_overlap |= topology.IsOverlapping(index);
                has_one_way |= !topology.IsOverlapping(index);
            }

            Assert.That(has_overlap, Is.True);
            Assert.That(has_one_way, Is.True);
        }

        [Test]
        public void RoutePaths_UseRequestedStyleBelowVessels()
        {
            Assert.That(
                RouteOverlayView.RouteAlpha,
                Is.EqualTo(1f));
            Assert.That(
                RouteOverlayView.IdleRouteBrightness,
                Is.EqualTo(0.75f));
            Assert.That(
                RouteOverlayView.UnselectedRouteBrightness,
                Is.EqualTo(0.45f));
            Assert.That(
                RouteOverlayView.RouteSortingOrder,
                Is.LessThan(PrototypeWorldView.VesselFillSortingOrder));
            Assert.That(
                RouteOverlayView.CreationGridSortingOrder,
                Is.LessThan(RouteOverlayView.RouteSortingOrder));
            Assert.That(
                RouteOverlayView.GetRouteSortingOrder(1),
                Is.GreaterThan(
                    RouteOverlayView.GetRouteSortingOrder(0)));
            Assert.That(
                RouteOverlayView.GetRouteSortingOrder(100000),
                Is.LessThan(RouteOverlayView.SelectedRouteSortingOrder));
            Assert.That(
                RouteOverlayView.SelectedRouteSortingOrder,
                Is.GreaterThan(
                    RouteOverlayView.GetRouteSortingOrder(100000)));
            Assert.That(
                RouteOverlayView.SelectedRouteSortingOrder,
                Is.LessThan(RouteOverlayView.DraftRouteSortingOrder));
            Assert.That(
                RouteOverlayView.DraftRouteSortingOrder,
                Is.GreaterThan(
                    RouteOverlayView.SelectedRouteSortingOrder));
            Assert.That(
                RouteOverlayView.DraftRouteSortingOrder,
                Is.LessThan(RouteOverlayView.PortMarkerSortingOrder));
            Assert.That(
                RouteOverlayView.PortMarkerSortingOrder,
                Is.LessThan(PrototypeWorldView.VesselGroupSortingOrder));
            Assert.That(
                RouteOverlayView.PortMarkerSortingOrder,
                Is.GreaterThan(PrototypeWorldView.BuildingPortSortingOrder));
            Assert.That(
                RouteOverlayView.PortMarkerSortingOrder,
                Is.LessThan(VesselPlacementGhostView.SortingOrder));
            Assert.That(
                PrototypeWorldView.VesselOutlineSortingOrder,
                Is.LessThan(PrototypeWorldView.VesselGroupSortingOrder));
            Assert.That(
                PrototypeWorldView.VesselFillSortingOrder,
                Is.LessThan(PrototypeWorldView.VesselCargoSortingOrder));
            Assert.That(
                PrototypeWorldView.VesselCargoSortingOrder,
                Is.LessThan(PrototypeWorldView.VesselOutlineSortingOrder));
            Assert.That(
                RouteOverlayView.PortMarkerAnimationDuration,
                Is.EqualTo(0.24f));
            Assert.That(
                RouteOverlayView.DraftPathAnimationDuration,
                Is.EqualTo(0.2f));
            Assert.That(
                PrototypeHudController.RouteCreationVesselAlpha,
                Is.EqualTo(0.5f));
            Assert.That(
                PrototypeHudController.VesselPlacementWorldAlpha,
                Is.EqualTo(0.5f));
            Assert.That(
                VesselPlacementGhostView.SortingOrder,
                Is.GreaterThan(
                    PrototypeWorldView.VesselGroupSortingOrder));
            Assert.That(
                VesselPlacementGhostView.SortingOrder,
                Is.LessThanOrEqualTo(short.MaxValue));
        }

        [Test]
        public void RouteCreationGrid_CoversMapWithThinTransparentLines()
        {
            var mesh = RouteCreationGridMeshBuilder.Build(3, 2, 1f);

            Assert.That(
                RouteCreationGridMeshBuilder.LineWidthRatio,
                Is.EqualTo(0.02f));
            Assert.That(mesh.vertexCount, Is.EqualTo(28));
            Assert.That(mesh.bounds.min.x, Is.EqualTo(-0.5f).Within(0.001f));
            Assert.That(mesh.bounds.min.y, Is.EqualTo(-0.5f).Within(0.001f));
            Assert.That(mesh.bounds.max.x, Is.EqualTo(2.5f).Within(0.001f));
            Assert.That(mesh.bounds.max.y, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(
                mesh.colors32[0].a,
                Is.EqualTo(RouteCreationGridMeshBuilder.LineColor.a));
            Assert.That(mesh.colors32[0].a, Is.LessThan(byte.MaxValue));

            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void RoutePortMarker_UsesApprovedDiameterAndOutline()
        {
            var mesh = RoutePortMarkerMeshBuilder.Build(
                1f,
                Color.red);

            Assert.That(
                RoutePortMarkerMeshBuilder.DiameterRatio,
                Is.EqualTo(0.5f));
            Assert.That(
                RoutePortMarkerMeshBuilder.OutlineThicknessRatio,
                Is.EqualTo(0.1f));
            Assert.That(mesh.bounds.size.x, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(mesh.bounds.size.y, Is.EqualTo(0.5f).Within(0.001f));

            Assert.That(
                mesh.colors32,
                Does.Contain((Color32)Color.white));
            Assert.That(
                mesh.colors32,
                Does.Contain((Color32)Color.red));

            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void WorldHoverPolicy_BlocksExclusiveInteractionStates()
        {
            Assert.That(
                WorldHoverPolicy.IsBlocked(
                    false,
                    false,
                    false,
                    false,
                    false,
                    false,
                    false),
                Is.False);
            AssertBlocked(0);
            AssertBlocked(1);
            AssertBlocked(2);
            AssertBlocked(3);
            AssertBlocked(4);
            AssertBlocked(5);
            AssertBlocked(6);
        }

        static void AssertBlocked(int active_index)
        {
            var states = new bool[7];
            states[active_index] = true;
            Assert.That(
                WorldHoverPolicy.IsBlocked(
                    states[0],
                    states[1],
                    states[2],
                    states[3],
                    states[4],
                    states[5],
                    states[6]),
                Is.True);
        }

        [Test]
        public void RoutePathMesh_RoundsReversalEndpoints()
        {
            var points = new[]
            {
                new Vector3(0f, 0f),
                new Vector3(1f, 0f),
                new Vector3(2f, 0f),
                new Vector3(1f, 0f)
            };
            var topology = new RoutePathTopology(new[]
            {
                new GridPosition(0, 0),
                new GridPosition(1, 0),
                new GridPosition(2, 0),
                new GridPosition(1, 0)
            });
            var mesh = RoutePathMeshBuilder.Build(
                points,
                topology,
                1f,
                Color.red);

            Assert.That(mesh.bounds.min.x, Is.EqualTo(-0.15f).Within(0.001f));
            Assert.That(mesh.bounds.max.x, Is.EqualTo(2.15f).Within(0.001f));

            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void OpenRoutePath_RendersOneTileAsRoundSegment()
        {
            var mesh = RoutePathMeshBuilder.Build(
                new[] { Vector3.zero },
                new RoutePathTopology(
                    new[] { new GridPosition(0, 0) },
                    false),
                1f,
                Color.red,
                false);

            Assert.That(mesh.vertexCount, Is.GreaterThan(0));
            Assert.That(
                mesh.bounds.size.x,
                Is.EqualTo(RoutePathMeshBuilder.RouteWidthRatio)
                    .Within(0.001f));
            Assert.That(
                mesh.bounds.size.y,
                Is.EqualTo(RoutePathMeshBuilder.RouteWidthRatio)
                    .Within(0.001f));

            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void OpenRoutePath_RoundsBothUnconnectedEnds()
        {
            var mesh = RoutePathMeshBuilder.Build(
                new[]
                {
                    Vector3.zero,
                    Vector3.right
                },
                new RoutePathTopology(
                    new[]
                    {
                        new GridPosition(0, 0),
                        new GridPosition(1, 0)
                    },
                    false),
                1f,
                Color.red,
                false);

            Assert.That(mesh.bounds.min.x, Is.EqualTo(-0.15f).Within(0.001f));
            Assert.That(mesh.bounds.max.x, Is.EqualTo(1.15f).Within(0.001f));
            Assert.That(mesh.bounds.size.y, Is.EqualTo(0.3f).Within(0.001f));

            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void LeavingEditMode_ClearsSelectedBuilding()
        {
            var state = new PrototypeUiState();
            var building = new BuildingPlacementDefinition(
                "mine",
                "채굴장",
                BuildingCategory.Resource,
                1,
                1,
                SurfaceType.Land);
            state.SetMode(PrototypeUiMode.Edit);
            state.SetEditTab(PrototypeEditTab.Resource);
            state.SelectBuilding(building);

            state.SetMode(PrototypeUiMode.Basic);

            Assert.That(state.SelectedBuilding, Is.Null);
        }

        [Test]
        public void SwitchingToBuildingTab_ClearsSelectedRoute()
        {
            var state = new PrototypeUiState();
            var route = Route("alpha", new GridPosition(1, 1));
            state.SetMode(PrototypeUiMode.Edit);
            state.SelectRoute(route);

            state.SetEditTab(PrototypeEditTab.Resource);

            Assert.That(state.SelectedRoute, Is.Null);
            Assert.That(state.IsBuildingTab, Is.True);
        }

        [Test]
        public void SwitchingToRoutesTab_ClearsSelectedBuilding()
        {
            var state = new PrototypeUiState();
            var building = new BuildingPlacementDefinition(
                "mine",
                "채굴장",
                BuildingCategory.Resource,
                1,
                1,
                SurfaceType.Land);
            state.SetMode(PrototypeUiMode.Edit);
            state.SetEditTab(PrototypeEditTab.Resource);
            state.SelectBuilding(building);

            state.SetEditTab(PrototypeEditTab.Routes);

            Assert.That(state.SelectedBuilding, Is.Null);
            Assert.That(state.IsBuildingTab, Is.False);
        }

        [Test]
        public void BuildingGhost_RotatesFootprintAndShowsInvalidTint()
        {
            var world_root = new GameObject("Building Ghost World");
            var world_view =
                world_root.AddComponent<PrototypeWorldView>();
            var world = PrototypeWorldFactory.Create();
            world_view.Initialize(world);
            var ghost_object = new GameObject(
                "Building Ghost",
                typeof(BuildingGhostView));
            var ghost = ghost_object.GetComponent<BuildingGhostView>();
            ghost.Initialize(world_view);
            BuildingPlacementDefinition warehouse = null;

            foreach (var definition in world.GameState.BuildingDefinitions)
            {
                if (definition.Id.Value == "warehouse")
                {
                    warehouse = definition;
                    break;
                }
            }

            ghost.Show(
                warehouse,
                new GridPosition(15, 13),
                BuildingRotation.Clockwise90,
                false);

            var cell = ghost.transform.Find("Visuals/Cell 0 0")
                .GetComponent<SpriteRenderer>();
            var port = ghost.transform.Find("Visuals/Port 1")
                .GetComponent<SpriteRenderer>();

            Assert.That(ghost.IsVisible, Is.True);
            Assert.That(ghost.IsValid, Is.False);
            Assert.That(ghost.CellCount, Is.EqualTo(1));
            Assert.That(ghost.PortCount, Is.EqualTo(4));
            Assert.That(cell.color.r, Is.EqualTo(1f));
            Assert.That(cell.color.g, Is.LessThan(0.2f));
            Assert.That(cell.color.b, Is.LessThan(0.2f));
            Assert.That(
                cell.transform.localRotation.eulerAngles.z,
                Is.EqualTo(270f).Within(0.01f));
            Assert.That(port.color.r, Is.Zero);
            Assert.That(port.color.g, Is.Zero);
            Assert.That(port.color.b, Is.Zero);

            Object.DestroyImmediate(ghost_object);
            Object.DestroyImmediate(world_root);
        }

        [Test]
        public void BuildingGhost_HidesInactivePortMarkers()
        {
            var world_root = new GameObject("Building Ghost Port World");
            var world_view =
                world_root.AddComponent<PrototypeWorldView>();
            var world = PrototypeWorldFactory.Create();
            world_view.Initialize(world);
            var ghost_object = new GameObject(
                "Building Ghost",
                typeof(BuildingGhostView));
            var ghost = ghost_object.GetComponent<BuildingGhostView>();
            ghost.Initialize(world_view);
            BuildingPlacementDefinition warehouse = null;

            foreach (var definition in world.GameState.BuildingDefinitions)
            {
                if (definition.Id.Value == "warehouse")
                {
                    warehouse = definition;
                    break;
                }
            }

            ghost.Show(
                warehouse,
                new GridPosition(15, 13),
                BuildingRotation.Degrees0,
                true,
                new[] { warehouse.Ports[1] });

            Assert.That(ghost.PortCount, Is.EqualTo(4));
            Assert.That(ghost.VisiblePortCount, Is.EqualTo(1));
            Assert.That(
                ghost.transform.Find("Visuals/Port 1").gameObject.activeSelf,
                Is.False);
            Assert.That(
                ghost.transform.Find("Visuals/Port 2").gameObject.activeSelf,
                Is.True);

            Object.DestroyImmediate(ghost_object);
            Object.DestroyImmediate(world_root);
        }

        static PlacedBuilding AddTutorialBuilding(
            PrototypeWorld world,
            string instance_id,
            string definition_id,
            GridPosition origin,
            DefinitionId item_id,
            bool all_items_default)
        {
            var policy = new PortCargoPolicy(
                item_id,
                all_items_default
                    ? CargoOperationAvailability.Load
                        | CargoOperationAvailability.Unload
                    : CargoOperationAvailability.Load,
                CargoOperation.Load);
            var port = new BuildingPortDefinition(
                new GridPosition(0, 0),
                BuildingPortDirection.East,
                false,
                new[] { policy },
                false,
                all_items_default,
                CargoOperation.Load);
            var definition = new BuildingPlacementDefinition(
                definition_id,
                definition_id,
                all_items_default
                    ? BuildingCategory.Logistics
                    : BuildingCategory.Resource,
                1,
                1,
                SurfaceType.Land,
                new[] { port });
            var building = new PlacedBuilding(
                instance_id,
                definition,
                origin);
            world.GameState.AddBuilding(building);
            return building;
        }

        static void CompleteOpeningTutorial(PrototypeTutorialFlow tutorial)
        {
            tutorial.Acknowledge();
            tutorial.NotifyCameraNavigationUsed(true, true);
            tutorial.Acknowledge();
            tutorial.Acknowledge();
        }

        static RouteDefinition Route(string id, params GridPosition[] tiles)
        {
            return new RouteDefinition(id, id, tiles);
        }
    }
}
