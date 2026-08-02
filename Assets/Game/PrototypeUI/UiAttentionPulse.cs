using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class UiAttentionPulse : MonoBehaviour
    {
        Vector3 resting_scale;
        bool pulsing;

        public void SetPulsing(bool value)
        {
            if (pulsing == value)
                return;

            pulsing = value;
            resting_scale = Vector3.one;

            if (!pulsing)
                transform.localScale = resting_scale;
        }

        void Update()
        {
            if (!pulsing)
                return;

            var wave = (Mathf.Sin(Time.unscaledTime * 7f) + 1f) * 0.5f;
            transform.localScale = resting_scale * Mathf.Lerp(1f, 1.09f, wave);
        }

        void OnDisable()
        {
            transform.localScale = Vector3.one;
        }
    }
}
