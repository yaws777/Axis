using UnityEngine;

namespace FlagQuiz
{
    /// <summary>Fades and scales a panel in each time it is shown.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class PanelIntro : MonoBehaviour
    {
        public float seconds = 0.25f;

        private CanvasGroup group;
        private float time;

        private void OnEnable()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            time = 0f;
            Apply(0f);
        }

        private void Update()
        {
            if (time >= seconds) return;

            time += Time.unscaledDeltaTime;
            Apply(Mathf.Clamp01(time / seconds));
        }

        private void Apply(float t)
        {
            float eased = 1f - (1f - t) * (1f - t);
            group.alpha = eased;
            float scale = Mathf.Lerp(0.96f, 1f, eased);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
