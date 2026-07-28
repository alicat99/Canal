using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class UiProgressBar : MonoBehaviour
    {
        [SerializeField] Image fill;

        public float Progress => fill.fillAmount;

        public void SetProgress(float progress)
        {
            fill.fillAmount = Mathf.Clamp01(progress);
        }
    }
}
