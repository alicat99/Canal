using NUnit.Framework;
using UnityEngine;

namespace Canel.Game.Prototype.Tests
{
    public sealed class VesselMotionPathTests
    {
        [Test]
        public void Advance_FollowsEveryQueuedCorner()
        {
            var motion = new VesselMotionPath(Vector3.zero);
            motion.Enqueue(new Vector3(1f, 0f));
            motion.Enqueue(new Vector3(1f, 1f));
            motion.Enqueue(new Vector3(2f, 1f));

            motion.Advance(2.5f);

            Assert.That(motion.Position, Is.EqualTo(new Vector3(1.5f, 1f)));
            Assert.That(motion.Direction, Is.EqualTo(Vector3.right));
            Assert.That(motion.PendingWaypointCount, Is.EqualTo(1));
        }

        [Test]
        public void Enqueue_IgnoresRepeatedPosition()
        {
            var motion = new VesselMotionPath(Vector3.zero);

            motion.Enqueue(Vector3.zero);
            motion.Enqueue(Vector3.right);
            motion.Enqueue(Vector3.right);

            Assert.That(motion.PendingWaypointCount, Is.EqualTo(1));
        }
    }
}
