using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public static class PrototypeUiFont
    {
        static Font font;

        public static void ApplyTo(GameObject root)
        {
            if (font == null)
            {
                font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Malgun Gothic", "Arial" },
                    24);

                if (font == null)
                    font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            foreach (var text in root.GetComponentsInChildren<Text>(true))
                text.font = font;
        }
    }
}
