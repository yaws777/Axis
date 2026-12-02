using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FlagQuiz
{
    /// <summary>
    /// Micro-interactions for one UI element: hover and press scaling, pop, shake and pop-in.
    /// This component is the only writer of the element's scale, so effects never fight.
    /// </summary>
    public class UIFeel : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
        IPointerClickHandler
    {
        public float hoverScale = 1.04f;
        public float pressScale = 0.95f;
        [Tooltip("Shake when a disabled button is clicked, for example a locked stage.")]
        public bool shakeWhenDisabled;

        private const float PopSeconds = 0.3f;
        private const float ShakeSeconds = 0.35f;
        private const float PopInSeconds = 0.35f;

        private RectTransform rect;
        private Button button;
        private bool hovered, pressed;
        private float scale = 1f;
        private float popTime = PopSeconds;
        private float popStrength;
        private float shakeTime = ShakeSeconds;
        private Vector2 restPosition;
        private float popInTime = PopInSeconds;

        private void Awake() => Cache();

        private void Cache()
        {
            if (rect != null) return;
            rect = (RectTransform)transform;
            button = GetComponent<Button>();
        }

        private void OnDisable()
        {
            Cache();
            if (shakeTime < ShakeSeconds) rect.anchoredPosition = restPosition;
            hovered = pressed = false;
            scale = 1f;
            popTime = PopSeconds;
            shakeTime = ShakeSeconds;
            popInTime = PopInSeconds;
            rect.localScale = Vector3.one;
        }

        public void Pop(float strength = 0.12f)
        {
            popStrength = strength;
            popTime = 0f;
        }

        public void Shake()
        {
            Cache();
            if (shakeTime >= ShakeSeconds) restPosition = rect.anchoredPosition;
            shakeTime = 0f;
        }

        /// <summary>Grows from nothing, with a small overshoot, after a delay.</summary>
        public void PopIn(float delay = 0f)
        {
            Cache();
            popInTime = -delay;
            rect.localScale = Vector3.zero;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool isButton = button != null && button.interactable;

            float target = 1f;
            if (isButton && pressed) target = pressScale;
            else if (isButton && hovered) target = hoverScale;
            scale = Mathf.Lerp(scale, target, 1f - Mathf.Exp(-20f * dt));

            float result = scale;

            if (popTime < PopSeconds)
            {
                popTime += dt;
                result *= 1f + popStrength * Mathf.Sin(Mathf.Clamp01(popTime / PopSeconds) * Mathf.PI);
            }

            if (popInTime < PopInSeconds)
            {
                popInTime += dt;
                float t = Mathf.Clamp01(popInTime / PopInSeconds) - 1f;
                result *= 1f + 2.7f * t * t * t + 1.7f * t * t; // Ease-out-back.
            }

            rect.localScale = new Vector3(result, result, 1f);

            if (shakeTime < ShakeSeconds)
            {
                shakeTime += dt;
                float fade = 1f - Mathf.Clamp01(shakeTime / ShakeSeconds);
                float offset = Mathf.Sin(shakeTime * 60f) * 18f * fade;
                rect.anchoredPosition = restPosition + new Vector2(offset, 0f);
            }
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) => hovered = pressed = false;
        public void OnPointerDown(PointerEventData eventData) => pressed = true;
        public void OnPointerUp(PointerEventData eventData) => pressed = false;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (shakeWhenDisabled && button != null && !button.interactable) Shake();
        }
    }
}
