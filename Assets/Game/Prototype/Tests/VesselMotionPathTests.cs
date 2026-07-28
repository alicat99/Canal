using Canel.Game.Traffic;
using NUnit.Framework;
using UnityEngine;

namespace Canel.Game.Prototype.Tests
{
    public sealed class VesselMotionPathTests
    {
        [Test]
        public void Advance_ConsumesEveryTickIntervalAtConstantRate()
        {
            var motion = StraightMotion();
            motion.Enqueue(0.25f, 0.1f);
            motion.Enqueue(0.5f, 0.1f);

            motion.Advance(0.05f);

            Assert.That(motion.Position.x, Is.EqualTo(0.125f).Within(0.001f));
            Assert.That(motion.PendingIntervalCount, Is.EqualTo(2));

            motion.Advance(0.1f);

            Assert.That(motion.Position.x, Is.EqualTo(0.375f).Within(0.001f));
            Assert.That(motion.Direction, Is.EqualTo(Vector3.right));
            Assert.That(motion.PendingIntervalCount, Is.EqualTo(1));
        }

        [Test]
        public void RoundedCorner_UsesArcPositionAndTangent()
        {
            var motion = new VesselMotionPath(
                new[]
                {
                    new Vector3(0f, 0f),
                    new Vector3(1f, 0f),
                    new Vector3(1f, 1f),
                    new Vector3(0f, 1f)
                },
                0,
                0f,
                0f,
                0.28f);
            motion.Enqueue(1f, 1f);

            motion.Advance(1f);

            Assert.That(motion.Position.x, Is.LessThan(1f));
            Assert.That(motion.Position.y, Is.GreaterThan(0f));
            Assert.That(motion.Direction.x, Is.GreaterThan(0f));
            Assert.That(motion.Direction.y, Is.GreaterThan(0f));
        }

        [Test]
        public void Reversal_ChangesDirectionImmediatelyWithoutArc()
        {
            var motion = ReversingMotion();
            motion.Enqueue(1f, 1f);

            motion.Advance(1f);

            Assert.That(motion.Position, Is.EqualTo(Vector3.right));
            Assert.That(motion.Direction, Is.EqualTo(Vector3.left));
        }

        [Test]
        public void IdleTick_PreservesPositionForItsFullDuration()
        {
            var motion = StraightMotion();
            motion.Enqueue(0f, 0.1f);

            motion.Advance(0.1f);

            Assert.That(motion.Position, Is.EqualTo(Vector3.zero));
            Assert.That(motion.PendingIntervalCount, Is.Zero);
        }

        [Test]
        public void InterpolationDelay_WaitsForOneFutureTick()
        {
            var motion = StraightMotion(1);
            motion.Enqueue(0.25f, 0.1f);

            motion.Advance(0.1f);

            Assert.That(motion.Position, Is.EqualTo(Vector3.zero));

            motion.Enqueue(0.5f, 0.1f);
            motion.Advance(0.05f);

            Assert.That(motion.Position.x, Is.EqualTo(0.125f).Within(0.001f));
        }

        [Test]
        public void BufferedPlayback_DoesNotPauseAtTickBoundary()
        {
            var motion = StraightMotion(1);
            motion.Enqueue(0.25f, 0.1f);
            motion.Enqueue(0.5f, 0.1f);
            var previous_x = motion.Position.x;

            for (var frame = 0; frame < 12; frame++)
            {
                if (frame == 6)
                    motion.Enqueue(0.75f, 0.1f);

                motion.Advance(1f / 60f);

                Assert.That(
                    motion.Position.x,
                    Is.GreaterThan(previous_x),
                    $"Frame {frame}");
                previous_x = motion.Position.x;
            }
        }

        [Test]
        public void Reversal_DeceleratesToStopThenAccelerates()
        {
            var motion = ReversingMotion();
            motion.Enqueue(1.2f, 1.2f);

            motion.Advance(0.8f);
            var before_deceleration = motion.Position.x;
            motion.Advance(0.1f);
            var near_reversal = motion.Position.x;
            motion.Advance(0.1f);
            var at_reversal = motion.Position.x;
            motion.Advance(0.1f);
            var after_reversal = motion.Position.x;
            motion.Advance(0.1f);
            var after_acceleration = motion.Position.x;

            Assert.That(
                at_reversal - near_reversal,
                Is.LessThan(near_reversal - before_deceleration));
            Assert.That(
                at_reversal - after_reversal,
                Is.LessThan(after_reversal - after_acceleration));
            Assert.That(at_reversal, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void OpposingTraffic_FlashesBetweenRouteColorAndOrange()
        {
            Color route_color =
                new Color32(0x24, 0x9D, 0x8F, 0xFF);

            var orange = VesselAppearance.ResolveFillColor(
                route_color,
                TrafficStatus.OpposingTraffic,
                0f);
            var route = VesselAppearance.ResolveFillColor(
                route_color,
                TrafficStatus.OpposingTraffic,
                0.2f);

            Assert.That(orange, Is.Not.EqualTo(route_color));
            Assert.That(route, Is.EqualTo(route_color));
            Assert.That(
                VesselAppearance.ResolveFillColor(
                    route_color,
                    TrafficStatus.Moving,
                    0f),
                Is.EqualTo(route_color));
        }

        static VesselMotionPath StraightMotion(
            int interpolation_delay_intervals = 0)
        {
            return new VesselMotionPath(
                new[]
                {
                    Vector3.left,
                    Vector3.zero,
                    Vector3.right,
                    new Vector3(2f, 0f),
                    new Vector3(2f, 1f),
                    new Vector3(-1f, 1f)
                },
                1,
                0f,
                0f,
                0.28f,
                interpolation_delay_intervals);
        }

        static VesselMotionPath ReversingMotion()
        {
            return new VesselMotionPath(
                new[] { Vector3.zero, Vector3.right },
                0,
                0f,
                0f,
                0.28f);
        }
    }
}
