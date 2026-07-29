using System;
using System.Collections.Generic;

namespace Canel.Game.Simulation
{
    public sealed class SimulationClock
    {
        readonly IReadOnlyList<ISimulationSystem> systems;
        readonly float tick_seconds;
        float accumulated_seconds;

        public SimulationClock(float tick_seconds, IReadOnlyList<ISimulationSystem> systems)
        {
            this.tick_seconds = tick_seconds;
            this.systems = systems;
        }

        public long TickCount { get; private set; }
        public bool IsPaused { get; private set; }
        public float Speed { get; private set; } = 1f;
        public float ElapsedSeconds { get; private set; }
        public float TickSeconds => tick_seconds;

        public event Action<long> Ticked;

        public int Advance(float real_seconds)
        {
            if (IsPaused)
                return 0;

            var elapsed_seconds = real_seconds * Speed;
            ElapsedSeconds += elapsed_seconds;
            accumulated_seconds += elapsed_seconds;
            var advanced_ticks = 0;

            while (accumulated_seconds >= tick_seconds)
            {
                accumulated_seconds -= tick_seconds;
                TickCount++;
                advanced_ticks++;

                foreach (var system in systems)
                    system.Tick(TickCount);

                Ticked?.Invoke(TickCount);
            }

            return advanced_ticks;
        }

        public void SetPaused(bool is_paused)
        {
            IsPaused = is_paused;
        }

        public void SetSpeed(float speed)
        {
            Speed = speed;
        }
    }
}
