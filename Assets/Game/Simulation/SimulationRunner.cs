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
            if (clock != null)
                clock.Ticked -= OnTicked;

            clock = new SimulationClock(settings.TickSeconds, systems);
            clock.Ticked += OnTicked;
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

        void OnDestroy()
        {
            if (clock != null)
                clock.Ticked -= OnTicked;
        }

        void Update()
        {
            clock.Advance(Time.unscaledDeltaTime);
        }

        void OnTicked(long tick)
        {
            Ticked?.Invoke(tick);
        }
    }
}
