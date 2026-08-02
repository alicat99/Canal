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
            var camera_focus = PrototypeMapFactory.OverridesInitialCamera
                ? PrototypeMapFactory.InitialCameraPosition
                    * world_view.CellSize
                : world_view.FocusPoint;
            float? camera_size = PrototypeMapFactory.OverridesInitialCamera
                ? PrototypeMapFactory.InitialCameraOrthographicSize
                    * world_view.CellSize
                : null;
            Camera.main.GetComponent<PrototypeMapCameraController>().Initialize(
                world_view.WorldBounds,
                camera_focus,
                camera_size);
        }
    }
}
