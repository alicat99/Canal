using System.Collections.Generic;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public sealed class VesselMotionPath
    {
        const float MinimumDuration = 0.0001f;

        readonly RoundedRoutePath route;
        readonly Queue<MotionInterval> intervals = new();
        readonly float route_offset;
        readonly int interpolation_delay_intervals;
        readonly Vector3 stationary_position;

        MotionInterval active_interval;
        bool has_active_interval;
        bool playback_started;
        float active_elapsed;
        float last_enqueued_distance;

        public VesselMotionPath(
            IReadOnlyList<Vector3> route_points,
            int route_index,
            float travel_progress,
            float total_travel_distance,
            float corner_radius,
            int interpolation_delay_intervals = 0,
            bool closed = true)
        {
            if (route_points.Count < 2)
            {
                stationary_position = route_points[0];
                this.interpolation_delay_intervals = 0;
                last_enqueued_distance = total_travel_distance;
                Position = stationary_position;
                Direction = Vector3.zero;
                return;
            }

            route = new RoundedRoutePath(
                route_points,
                corner_radius,
                closed);
            route_offset =
                route.ToUniformDistance(route_index + travel_progress)
                - total_travel_distance;
            this.interpolation_delay_intervals =
                Mathf.Max(0, interpolation_delay_intervals);
            last_enqueued_distance = total_travel_distance;
            ApplyPose(total_travel_distance);
        }

        public Vector3 Position { get; private set; }
        public Vector3 Direction { get; private set; }
        public float LastEnqueuedDistance => last_enqueued_distance;
        public int PendingIntervalCount =>
            intervals.Count + (has_active_interval ? 1 : 0);

        public void Enqueue(
            float total_travel_distance,
            float tick_seconds)
        {
            intervals.Enqueue(new MotionInterval(
                last_enqueued_distance,
                total_travel_distance,
                Mathf.Max(tick_seconds, MinimumDuration)));
            last_enqueued_distance = total_travel_distance;
        }

        public void Advance(float simulation_seconds)
        {
            if (!playback_started)
            {
                if (PendingIntervalCount
                    <= interpolation_delay_intervals)
                {
                    return;
                }

                playback_started = true;
            }

            var remaining = simulation_seconds;

            while (remaining > 0f)
            {
                if (!has_active_interval && !StartNextInterval())
                    return;

                var available =
                    active_interval.Duration - active_elapsed;
                var elapsed = Mathf.Min(remaining, available);
                active_elapsed += elapsed;
                remaining -= elapsed;
                var progress =
                    active_elapsed / active_interval.Duration;
                ApplyPose(Mathf.Lerp(
                    active_interval.StartDistance,
                    active_interval.EndDistance,
                    progress));

                if (active_elapsed
                    < active_interval.Duration - MinimumDuration)
                {
                    return;
                }

                ApplyPose(active_interval.EndDistance);
                has_active_interval = false;
                active_elapsed = 0f;
            }
        }

        bool StartNextInterval()
        {
            if (intervals.Count == 0)
                return false;

            active_interval = intervals.Dequeue();
            has_active_interval = true;
            active_elapsed = 0f;
            return true;
        }

        void ApplyPose(float travel_distance)
        {
            if (route == null)
            {
                Position = stationary_position;
                Direction = Vector3.zero;
                return;
            }

            var pose = route.Sample(route_offset + travel_distance);
            Position = pose.Position;
            Direction = pose.Direction;
        }

        readonly struct MotionInterval
        {
            public MotionInterval(
                float start_distance,
                float end_distance,
                float duration)
            {
                StartDistance = start_distance;
                EndDistance = end_distance;
                Duration = duration;
            }

            public float StartDistance { get; }
            public float EndDistance { get; }
            public float Duration { get; }
        }
    }
}
