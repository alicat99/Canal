using Canel.Game.Simulation;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public static class RouteColorProvider
    {
        static readonly Color[] Colors =
        {
            new Color32(0x24, 0x9D, 0x8F, 0xFF),
            new Color32(0xE7, 0x6F, 0x51, 0xFF),
            new Color32(0xE9, 0xC4, 0x6A, 0xFF),
            new Color32(0x5E, 0x8F, 0xC9, 0xFF),
            new Color32(0x9A, 0x73, 0xB5, 0xFF),
            new Color32(0x74, 0xA5, 0x6A, 0xFF)
        };

        public static Color Get(DefinitionId route_id)
        {
            var hash = 17;

            foreach (var character in route_id.Value)
                hash = hash * 31 + character;

            return Colors[(hash & int.MaxValue) % Colors.Length];
        }
    }
}
