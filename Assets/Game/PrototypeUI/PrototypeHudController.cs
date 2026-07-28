using Canel.Game.Prototype;
using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class PrototypeHudController : MonoBehaviour
    {
        [SerializeField] ExportGoalCardView export_goal_card;

        void Start()
        {
            var bootstrap = FindFirstObjectByType<PrototypeBootstrap>();
            var runner = bootstrap.GetComponent<SimulationRunner>();

            export_goal_card.Initialize(bootstrap.World, runner);
        }
    }
}
