using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public static class PrototypeUiPalette
    {
        public static Color Cream => Color32(0xFD, 0xF0, 0xD5);
        public static Color Coral => Color32(0xE7, 0x6F, 0x51);
        public static Color Gold => Color32(0xE9, 0xC4, 0x6A);
        public static Color Teal => Color32(0x24, 0x9D, 0x8F);
        public static Color Ink => Color32(0x33, 0x45, 0x45);
        public static Color MutedInk => Color32(0x70, 0x7E, 0x79);
        public static Color Surface => Color32(0xFF, 0xFB, 0xF2);
        public static Color Track => Color32(0xE8, 0xDF, 0xCA);

        static Color Color32(byte red, byte green, byte blue)
        {
            return new Color32(red, green, blue, 0xFF);
        }
    }
}
