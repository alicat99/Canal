using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public static class PrototypeUiPalette
    {
        public static Color Cream => Color32(0xFD, 0xF0, 0xD5);
        public static Color Coral => Color32(0xE7, 0x6F, 0x51);
        public static Color Danger => Color32(0xC8, 0x46, 0x3D);
        public static Color Gold => Color32(0xE9, 0xC4, 0x6A);
        public static Color Teal => Color32(0x24, 0x9D, 0x8F);
        public static Color TealLight => Color32(0xD2, 0xEA, 0xE3);
        public static Color TealInk => Color32(0x17, 0x68, 0x5F);
        public static Color Ink => Color32(0x31, 0x44, 0x3F);
        public static Color MutedInk => Color32(0x6F, 0x7B, 0x75);
        public static Color Surface => Color32(0xFF, 0xFA, 0xF0);
        public static Color SurfaceRaised => Color32(0xF7, 0xE3, 0xBD);
        public static Color SurfaceStrong => Color32(0xEF, 0xD1, 0x9B);
        public static Color Line => Color32(0xD4, 0xB9, 0x8C);
        public static Color LineStrong => Color32(0xAA, 0x89, 0x65);
        public static Color Track => Color32(0xEA, 0xD8, 0xB6);

        static Color Color32(byte red, byte green, byte blue)
        {
            return new Color32(red, green, blue, 0xFF);
        }
    }
}
