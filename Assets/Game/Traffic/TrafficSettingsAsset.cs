using UnityEngine;

namespace Canel.Game.Traffic
{
    [CreateAssetMenu(
        fileName = "TrafficSettings",
        menuName = "Canel/Traffic Settings")]
    public sealed class TrafficSettingsAsset : ScriptableObject
    {
        [SerializeField]
        bool enable_route_spacing;
        [SerializeField, Range(0.01f, 1f)]
        float opposing_speed_multiplier = 0.1f;
        [SerializeField, Min(0f)]
        float spacing_response_per_tile = 0.025f;
        [SerializeField, Range(0.01f, 1f)]
        float minimum_spacing_speed_multiplier = 0.92f;
        [SerializeField, Min(1f)]
        float maximum_spacing_speed_multiplier = 1.08f;

        public TrafficSettings ToSettings()
        {
            return new TrafficSettings(
                opposing_speed_multiplier,
                spacing_response_per_tile,
                minimum_spacing_speed_multiplier,
                maximum_spacing_speed_multiplier,
                enable_route_spacing);
        }
    }
}
