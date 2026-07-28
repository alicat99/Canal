using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public static class PrototypeUiFont
    {
        const string ResourcePath = "Fonts/Cafe24PROSlimFit SDF";

        static TMP_FontAsset font;

        public static TMP_FontAsset Font =>
            font != null ? font : font = Resources.Load<TMP_FontAsset>(ResourcePath);

        public static void ApplyTo(GameObject root)
        {
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                text.font = Font;
        }
    }
}
