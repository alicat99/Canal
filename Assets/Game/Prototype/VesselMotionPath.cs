using System.Collections.Generic;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public sealed class VesselMotionPath
    {
        readonly Queue<Vector3> waypoints = new();

        Vector3 last_target;

        public VesselMotionPath(Vector3 initial_position)
        {
            Position = initial_position;
            last_target = initial_position;
        }

        public Vector3 Position { get; private set; }
        public Vector3 Direction { get; private set; }
        public int PendingWaypointCount => waypoints.Count;

        public void Enqueue(Vector3 target)
        {
            if ((target - last_target).sqrMagnitude <= 0.0001f)
                return;

            waypoints.Enqueue(target);
            last_target = target;
        }

        public void Advance(float distance)
        {
            while (distance > 0f && waypoints.Count > 0)
            {
                var movement = waypoints.Peek() - Position;
                var segment_distance = movement.magnitude;

                if (segment_distance <= 0.0001f)
                {
                    Position = waypoints.Dequeue();
                    continue;
                }

                Direction = movement / segment_distance;

                if (distance < segment_distance)
                {
                    Position += Direction * distance;
                    return;
                }

                Position = waypoints.Dequeue();
                distance -= segment_distance;
            }
        }
    }
}
