using UnityEngine;

namespace Canel.Game.Simulation
{
    [CreateAssetMenu(fileName = "SimulationSettings", menuName = "Canel/Simulation Settings")]
    public sealed class SimulationSettings : ScriptableObject
    {
        [SerializeField, Min(0.01f)] float tick_seconds = 0.1f;
        [SerializeField, Min(0.01f)] float normal_speed = 1f;
        [SerializeField, Min(0.01f)] float fast_speed = 4f;

        public float TickSeconds => tick_seconds;
        public float NormalSpeed => normal_speed;
        public float FastSpeed => fast_speed;
    }
}
