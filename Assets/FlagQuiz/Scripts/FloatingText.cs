using TMPro;
using UnityEngine;

namespace FlagQuiz
{
    /// <summary>A short message that rises and fades, for example "+196".</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class FloatingText : MonoBehaviour
    {
        public float seconds = 0.9f;
        public float rise = 90f;

        private TMP_Text label;
        private float time;

        public void Show(string message, Color color)
        {
            if (label == null) label = GetComponent<TMP_Text>();
            label.text = message;
            label.color = color;
            time = 0f;
            gameObject.SetActive(true);
            Apply(0f);
        }

        private void Update()
        {
            time += Time.unscaledDeltaTime;
            if (time >= seconds)
            {
                gameObject.SetActive(false);
                return;
            }
            Apply(time / seconds);
        }

        private void Apply(float t)
        {
            ((RectTransform)transform).anchoredPosition = new Vector2(0f, rise * t);
            label.alpha = 1f - t * t;
        }
    }
}
