using Canel.Game.Prototype;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class VesselVisualPreviewView : MonoBehaviour
    {
        [SerializeField] Image fill;
        [SerializeField] Image outline;

        public void Bind()
        {
            fill.sprite = VesselAppearance.FillSprite;
            fill.color = Color.white;
            fill.preserveAspect = true;
            outline.sprite = VesselAppearance.OutlineSprite;
            outline.color = Color.black;
            outline.preserveAspect = true;
        }
    }
}
