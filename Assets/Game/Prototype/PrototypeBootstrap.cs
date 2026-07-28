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
            var runner = GetComponent<SimulationRunner>();
            runner.Initialize(World.Systems);

            var world_view = GetComponent<PrototypeWorldView>();
            world_view.Initialize(World, runner);
            Camera.main.GetComponent<PrototypeMapCameraController>().Initialize(
                world_view.WorldBounds,
                world_view.FocusPoint);
        }
    }
}
