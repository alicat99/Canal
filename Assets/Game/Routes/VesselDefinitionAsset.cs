using UnityEngine;

namespace Canel.Game.Routes
{
    [CreateAssetMenu(fileName = "Vessel", menuName = "Canel/Routes/Vessel")]
    public sealed class VesselDefinitionAsset : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField, Min(0.01f)] float tiles_per_tick = 1f;
        [SerializeField, Min(1)] int cargo_capacity = 50;

        public VesselDefinition ToDefinition()
        {
            return new VesselDefinition(id, tiles_per_tick, cargo_capacity);
        }
    }
}
