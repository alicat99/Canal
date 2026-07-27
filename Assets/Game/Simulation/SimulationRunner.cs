using System;
using System.Collections.Generic;
using UnityEngine;

namespace Canel.Game.Simulation
{
    public sealed class SimulationRunner : MonoBehaviour
    {
        [SerializeField] SimulationSettings settings;

        SimulationClock clock;

        public SimulationClock Clock => clock;

        public event Action<long> Ticked;

        public void Initialize(IReadOnlyList<ISimulationSystem> systems)
        {
            clock = new SimulationClock(settings.TickSeconds, systems);
        }

        public void SetPaused(bool is_paused)
        {
            clock.SetPaused(is_paused);
        }

        public void SetFastMode(bool is_fast)
        {
            clock.SetSpeed(is_fast ? settings.FastSpeed : settings.NormalSpeed);
        }

        void Awake()
        {
            if (clock == null)
                Initialize(Array.Empty<ISimulationSystem>());
        }

        void Update()
        {
            var previous_tick = clock.TickCount;
            clock.Advance(Time.unscaledDeltaTime);

            for (var tick = previous_tick + 1; tick <= clock.TickCount; tick++)
                Ticked?.Invoke(tick);
        }
    }
}
