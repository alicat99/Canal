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
            var first_step = motion.Position.x;
            motion.Advance(0.05f);
            var second_step = motion.Position.x - first_step;
            motion.Advance(0.05f);
            var third_step = motion.Position.x
                - first_step
                - second_step;

            Assert.That(
                second_step,
                Is.EqualTo(first_step).Within(0.001f));
            Assert.That(
                third_step,
                Is.EqualTo(first_step).Within(0.001f));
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
        public void RoundedRoutePath_ExposesSharedLineAndArcGeometry()
        {
            var path = new RoundedRoutePath(
                new[]
                {
                    new Vector3(0f, 0f),
                    new Vector3(1f, 0f),
                    new Vector3(1f, 1f),
                    new Vector3(0f, 1f)
                },
                0.28f);

            Assert.That(path.Segments.Count, Is.EqualTo(4));
            Assert.That(path.TotalLength, Is.GreaterThan(0f));

            foreach (var segment in path.Segments)
            {
                var has_arc = false;

                foreach (var element in segment.Elements)
                    has_arc |= element.IsArc;

                Assert.That(segment.Elements.Count, Is.GreaterThan(0));
                Assert.That(has_arc, Is.True);
            }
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
        public void SinglePointPath_RemainsStationary()
        {
            var position = new Vector3(3f, 4f);
            var motion = new VesselMotionPath(
                new[] { position },
                0,
                0f,
                0f,
                0.28f);
            motion.Enqueue(1f, 0.1f);

            motion.Advance(0.1f);

            Assert.That(motion.Position, Is.EqualTo(position));
            Assert.That(motion.Direction, Is.EqualTo(Vector3.zero));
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
            var first_step = motion.Position.x;
            motion.Advance(0.05f);
            var second_step = motion.Position.x - first_step;

            Assert.That(first_step, Is.GreaterThan(0f));
            Assert.That(
                second_step,
                Is.EqualTo(first_step).Within(0.001f));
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
        public void RoundedLoop_MaintainsConstantWorldSpeed()
        {
            var points = new[]
            {
                new Vector3(0f, 0f),
                new Vector3(0f, 1f),
                new Vector3(0f, 2f),
                new Vector3(1f, 2f),
                new Vector3(2f, 2f),
                new Vector3(2f, 1f),
                new Vector3(2f, 0f),
                new Vector3(1f, 0f)
            };
            var motion = new VesselMotionPath(
                points,
                0,
                0f,
                0f,
                0.28f);
            motion.Enqueue(points.Length, points.Length);
            var previous = motion.Position;
            var first_step_distance = 0f;

            for (var step = 0; step < points.Length * 100; step++)
            {
                motion.Advance(0.01f);
                var step_distance =
                    Vector3.Distance(previous, motion.Position);

                if (step == 0)
                    first_step_distance = step_distance;
                else
                    Assert.That(
                        step_distance,
                        Is.EqualTo(first_step_distance).Within(0.0001f),
                        $"Step {step}");

                previous = motion.Position;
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
        public void OpposingTraffic_FlashesBetweenWhiteAndOrange()
        {
            var orange = VesselAppearance.ResolveFillColor(
                TrafficStatus.OpposingTraffic,
                0f);
            var white = VesselAppearance.ResolveFillColor(
                TrafficStatus.OpposingTraffic,
                0.2f);

            Assert.That(orange, Is.Not.EqualTo(Color.white));
            Assert.That(white, Is.EqualTo(Color.white));
            Assert.That(
                VesselAppearance.ResolveFillColor(
                    TrafficStatus.Moving,
                    0f),
                Is.EqualTo(Color.white));
        }

        [Test]
        public void UnreachableRoute_FlashesBetweenWhiteAndRed()
        {
            var red = VesselAppearance.ResolveFillColor(
                TrafficStatus.RouteUnreachable,
                0f);
            var white = VesselAppearance.ResolveFillColor(
                TrafficStatus.RouteUnreachable,
                0.2f);

            Assert.That(red, Is.Not.EqualTo(Color.white));
            Assert.That(red, Is.Not.EqualTo(
                VesselAppearance.ResolveFillColor(
                    TrafficStatus.OpposingTraffic,
                    0f)));
            Assert.That(white, Is.EqualTo(Color.white));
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
