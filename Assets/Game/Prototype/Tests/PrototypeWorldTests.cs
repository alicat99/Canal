using Canel.Game.Exports;
using Canel.Game.GridMap;
using Canel.Game.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Canel.Game.Prototype.Tests
{
    public sealed class PrototypeWorldTests
    {
        [Test]
        public void IntegratedWorld_CompletesExportCampaign()
        {
            var world = PrototypeWorldFactory.Create();
            var clock = new SimulationClock(1f, world.Systems);

            for (var tick = 0;
                 tick < 1500 && world.Exports.Status == ExportCampaignStatus.Running;
                 tick++)
            {
                clock.Advance(1f);
            }

            Assert.That(world.Routes.Count, Is.EqualTo(4));
            Assert.That(world.Vessels.Count, Is.EqualTo(7));
            Assert.That(world.Exports.CompletedOrderCount, Is.EqualTo(3));
            Assert.That(world.Exports.Status, Is.EqualTo(ExportCampaignStatus.Succeeded));
        }

        [Test]
        public void WorldView_CreatesMapAndVesselGameObjects()
        {
            var root = new GameObject("World View Test");
            var view = root.AddComponent<PrototypeWorldView>();

            view.Initialize(PrototypeWorldFactory.Create());

            Assert.That(
                view.SurfaceObjectCount,
                Is.EqualTo(PrototypeMapFactory.Width * PrototypeMapFactory.Height));
            Assert.That(view.VesselObjectCount, Is.EqualTo(7));
            Assert.That(
                root.GetComponentsInChildren<SpriteRenderer>().Length,
                Is.GreaterThan(view.SurfaceObjectCount));
            Assert.That(view.WorldBounds.size.x, Is.EqualTo(PrototypeMapFactory.Width));
            Assert.That(view.WorldBounds.size.y, Is.EqualTo(PrototypeMapFactory.Height));

            Object.DestroyImmediate(root);
        }
    }
}
