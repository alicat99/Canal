using Canel.Game.Commands;
using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public sealed class PrototypeBootstrap : MonoBehaviour
    {
        public PrototypeWorld World { get; private set; }

        void Awake()
        {
            World = PrototypeWorldFactory.Create();
            GetComponent<SimulationRunner>().Initialize(World.Systems);
            GetComponent<PrototypeCommandPanel>().Initialize(World.Application);
            GetComponent<PrototypeFeedbackView>().Initialize(
                World,
                GetComponent<SimulationRunner>());
        }
    }
}
