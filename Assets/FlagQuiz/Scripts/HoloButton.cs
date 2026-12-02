using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FlagQuiz
{
    /// <summary>
    /// Star Wars style button with no box: yellow text or icon over a lightsaber line.
    /// The line ignites on hover and stays lit on the selected choice.
    /// The button's own image stays clear, except for the right and wrong answer colors.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class HoloButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Color idleColor = StarWarsTheme.Yellow;
        public bool selected;

        private Button button;
        private Image box;
        private Graphic ink; // The label or the icon.
        private Image beam;
        private bool hovered;
        private float length;

        public void Setup(Graphic content)
        {
            button = GetComponent<Button>();
            box = button.image;
            box.color = Color.clear; // Still catches clicks.
            ink = content;

            var go = new GameObject("Beam", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            beam = go.GetComponent<Image>();
            beam.raycastTarget = false;
            Apply(1f);
        }

        private void OnDisable() => hovered = false;

        private void LateUpdate()
        {
            if (button != null) Apply(1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        }

        private void Apply(float step)
        {
            bool usable = button.interactable;
            bool lit = selected || (usable && hovered);
            bool flash = box.color.a > 0.35f; // Showing a right or wrong answer.

            if (flash) ink.color = Color.white;
            else if (lit) ink.color = Color.white;
            else ink.color = usable ? idleColor : StarWarsTheme.Dim;

            float target = lit ? 0.8f : usable ? 0.22f : 0f;
            length = Mathf.Lerp(length, target, step);

            var rect = beam.rectTransform;
            rect.anchorMin = new Vector2(0.5f - length / 2f, 0f);
            rect.anchorMax = new Vector2(0.5f + length / 2f, 0f);
            rect.sizeDelta = new Vector2(0f, lit ? 6f : 3f);

            Color glow = StarWarsTheme.Saber;
            glow.a = lit ? 1f : 0.55f;
            beam.color = glow;
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) => hovered = false;
    }
}
