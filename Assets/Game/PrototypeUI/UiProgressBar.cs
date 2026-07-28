using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class UiProgressBar : MonoBehaviour
    {
        [SerializeField] Image fill;
        [SerializeField, Min(0.01f)] float animation_duration = 0.25f;

        float displayed_progress;
        float target_progress;
        bool initialized;

        public float Progress => target_progress;

        public void SetProgress(float progress, bool animated = true)
        {
            target_progress = Mathf.Clamp01(progress);

            if (initialized && animated)
                return;

            displayed_progress = target_progress;
            initialized = true;
            ApplyProgress();
        }

        void Update()
        {
            if (Mathf.Approximately(displayed_progress, target_progress))
                return;

            displayed_progress = Mathf.MoveTowards(
                displayed_progress,
                target_progress,
                Time.unscaledDeltaTime / animation_duration);
            ApplyProgress();
        }

        void ApplyProgress()
        {
            var rect = fill.rectTransform;
            rect.anchorMax = new Vector2(displayed_progress, 1f);
        }
    }
}
