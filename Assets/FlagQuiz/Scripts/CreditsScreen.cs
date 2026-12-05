using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FlagQuiz
{
    /// <summary>
    /// Star Wars style credits: an opening line, the logo flying away, then a text crawl.
    /// Hold to speed up, drag or scroll to move through it, click for a burst of stars.
    /// Everything is made in code, so the scene does not need to be rebuilt.
    /// </summary>
    public class CreditsScreen : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        private const float LogoStart = 3f;
        private const float CrawlStart = 6f;
        private const float CrawlSpeed = 110f;  // Canvas units per second, at the bottom edge.
        private const float FadeFrom = 1.2f;    // Distances up the crawl, in screen heights.
        private const float FadeTo = 2.3f;
        private const float FastForward = 5f;
        private const float HoldDelay = 0.2f;   // A shorter press is a click.
        private const int StarCount = 140;
        private const int SparkCount = 12;

        private const string Crawl =
            "<size=44>EPISODE I</size>\n" +
            "<size=76><b>THE AXIS TEAM</b></size>\n\n" +
            "Every flag has been raised and every capital found. " +
            "This is the crew that charted the world.\n\n\n" +
            "<size=68><b>Yahweh D. Bernardo</b></size>\nDeveloper\n\n\n" +
            "<size=68><b>Clark Ken D. Marcelo</b></size>\nDocumentation, Researcher, Q/A Tester\n\n\n" +
            "<size=68><b>Albert Legollas M. Siason</b></size>\nDocumentation, Researcher\n\n\n" +
            "<size=68><b>Wilson D. Sulit</b></size>\nDocumentation, Researcher\n\n\n" +
            "<size=60><b>Thank you for playing!</b></size>";

        private static readonly Color CrawlColor = new Color(1f, 0.82f, 0.2f);
        private static readonly Color IntroColor = new Color(0.35f, 0.75f, 1f);

        private TMP_Text intro, logo, crawl, thanks;
        private Button skipButton, replayButton, backButton;
        private RectTransform starField;
        private Image[] stars;
        private float[] starPhase;
        private Image[] sparks;
        private Vector2[] sparkVelocity;
        private float sparkTime = 1f;

        // Flat copy of the crawl mesh. The tilted version is rebuilt from it each frame.
        private Vector3[][] flatVertices;
        private Color32[][] flatColors;
        private Vector2 cachedSize;
        private float textDepth;

        private float clock;
        private float heldTime;
        private bool held, dragging, ended;

        public bool IsOpen => gameObject.activeSelf;
        public Button SkipButton => skipButton;

        /// <summary>Builds the hidden screen. New buttons are copies of the template.</summary>
        public static CreditsScreen Create(Transform canvas, Button template)
        {
            var go = new GameObject("CreditsScreen", typeof(RectTransform), typeof(Image),
                typeof(PanelIntro));
            go.SetActive(false);
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvas, false);
            Stretch(rect, 0f, 0f, 1f, 1f);
            go.GetComponent<Image>().color = new Color(0f, 0f, 0.015f, 1f);

            var screen = go.AddComponent<CreditsScreen>();
            screen.Build(template);
            return screen;
        }

        /// <summary>Copy of a menu button, with its own text and place.</summary>
        public static Button CopyButton(Button template, Transform parent, string text,
            float x0, float y0, float x1, float y1)
        {
            Button button = Instantiate(template, parent);
            button.name = text + "Button";
            button.interactable = true;
            button.gameObject.SetActive(true);
            Stretch((RectTransform)button.transform, x0, y0, x1, y1);
            button.GetComponentInChildren<TMP_Text>().text = text;
            return button;
        }

        public void Open()
        {
            gameObject.SetActive(true);
            Restart();
        }

        public void Close() => gameObject.SetActive(false);

        private void Restart()
        {
            clock = 0f;
            held = dragging = ended = false;
            sparkTime = 1f;
            foreach (Image spark in sparks) spark.color = Color.clear;
            ShowEnd(false);
            Apply();
        }

        private void Update()
        {
            float dt = Time.deltaTime; // Zero while the sound settings window is open.

            bool fast = false;
            if (held && !dragging)
            {
                heldTime += Time.unscaledDeltaTime;
                fast = heldTime > HoldDelay;
            }
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) fast = true;
#endif
            if (!dragging) clock += dt * (fast ? FastForward : 1f);

            Apply();
            AnimateStars(dt * (fast ? FastForward : 1f));
            AnimateSparks(dt);
        }

        // Everything on screen follows from the clock, so scrubbing works both ways.
        private void Apply()
        {
            float introAlpha = Mathf.Clamp01(Mathf.Min(clock / 0.8f, LogoStart - clock));
            intro.alpha = introAlpha;

            float logoTime = Mathf.Clamp01((clock - LogoStart) / (CrawlStart - LogoStart + 1f));
            logo.alpha = clock < LogoStart ? 0f : Mathf.Clamp01((1f - logoTime) * 2.5f);
            float size = Mathf.Lerp(3f, 0.15f, 1f - (1f - logoTime) * (1f - logoTime));
            logo.rectTransform.localScale = new Vector3(size, size, 1f);

            TiltCrawl(Mathf.Max(0f, clock - CrawlStart) * CrawlSpeed);
        }

        // Perspective: the farther up the text is, the smaller and closer to the horizon.
        private void TiltCrawl(float scroll)
        {
            Rect area = crawl.rectTransform.rect;
            if (flatVertices == null || area.size != cachedSize) CacheCrawl();

            float depth = area.height;
            TMP_TextInfo info = crawl.textInfo;
            for (int m = 0; m < flatVertices.Length; m++)
            {
                Vector3[] vertices = info.meshInfo[m].vertices;
                Color32[] colors = info.meshInfo[m].colors32;
                for (int i = 0; i < flatVertices[m].Length; i++)
                {
                    Vector3 flat = flatVertices[m][i];
                    float v = Mathf.Max(-0.45f * depth, scroll - (area.yMax - flat.y));
                    float shrink = depth / (depth + v);
                    vertices[i] = new Vector3(
                        area.center.x + (flat.x - area.center.x) * shrink,
                        area.yMin + area.height * (1f - shrink),
                        0f);

                    Color32 color = flatColors[m][i];
                    float fade = 1f - Mathf.InverseLerp(FadeFrom * depth, FadeTo * depth, v);
                    color.a = (byte)(color.a * (clock < CrawlStart ? 0f : fade));
                    colors[i] = color;
                }
            }
            crawl.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices |
                                   TMP_VertexDataUpdateFlags.Colors32);

            bool finished = scroll > textDepth + FadeTo * depth;
            if (finished) clock = CrawlStart + (textDepth + FadeTo * depth) / CrawlSpeed;
            // A little slack, so the clamp above does not flicker the end card.
            bool atEnd = scroll >= textDepth + FadeTo * depth - 1f;
            if (atEnd != ended) ShowEnd(atEnd);
        }

        private void CacheCrawl()
        {
            Rect area = crawl.rectTransform.rect;
            cachedSize = area.size;
            float side = Mathf.Max(40f, (area.width - 1000f) / 2f);
            crawl.margin = new Vector4(side, 0f, side, 0f);
            crawl.ForceMeshUpdate();

            TMP_TextInfo info = crawl.textInfo;
            flatVertices = new Vector3[info.meshInfo.Length][];
            flatColors = new Color32[info.meshInfo.Length][];
            float lowest = area.yMax;
            for (int m = 0; m < info.meshInfo.Length; m++)
            {
                flatVertices[m] = (Vector3[])info.meshInfo[m].vertices.Clone();
                flatColors[m] = (Color32[])info.meshInfo[m].colors32.Clone();
            }
            for (int i = 0; i < info.characterCount; i++)
            {
                if (info.characterInfo[i].isVisible)
                {
                    lowest = Mathf.Min(lowest, info.characterInfo[i].bottomLeft.y);
                }
            }
            textDepth = area.yMax - lowest;
        }

        private void ShowEnd(bool show)
        {
            ended = show;
            thanks.gameObject.SetActive(show);
            replayButton.gameObject.SetActive(show);
            backButton.gameObject.SetActive(show);
            skipButton.gameObject.SetActive(!show);
            if (!show) return;

            if (replayButton.TryGetComponent(out UIFeel replay)) replay.PopIn(0.1f);
            if (backButton.TryGetComponent(out UIFeel back)) back.PopIn(0.2f);
        }

        // ---------- Effects ----------

        // Stars twinkle, drift outwards faster while skipping ahead, and lean from the pointer.
        private void AnimateStars(float dt)
        {
            for (int i = 0; i < stars.Length; i++)
            {
                RectTransform star = stars[i].rectTransform;
                Vector2 from = star.anchorMin - Vector2.one * 0.5f;
                Vector2 next = star.anchorMin + from * (dt * 0.012f);
                if (next.x < 0f || next.x > 1f || next.y < 0f || next.y > 1f)
                {
                    next = Vector2.one * 0.5f + from * 0.15f;
                }
                star.anchorMin = star.anchorMax = next;

                float a = 0.45f + 0.4f * Mathf.Sin(Time.unscaledTime * 2f + starPhase[i]);
                stars[i].color = new Color(1f, 1f, 1f, a);
            }

#if ENABLE_INPUT_SYSTEM
            if (Pointer.current == null) return;
            Vector2 pointer = Pointer.current.position.ReadValue();
            var offset = new Vector2(pointer.x / Mathf.Max(1, Screen.width) - 0.5f,
                pointer.y / Mathf.Max(1, Screen.height) - 0.5f);
            starField.anchoredPosition = Vector2.Lerp(starField.anchoredPosition, -offset * 40f,
                1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
#endif
        }

        private void Burst(Vector2 at)
        {
            for (int i = 0; i < sparks.Length; i++)
            {
                float angle = (i + Random.value * 0.5f) * Mathf.PI * 2f / sparks.Length;
                sparks[i].rectTransform.anchoredPosition = at;
                sparkVelocity[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) *
                                   Random.Range(180f, 360f);
            }
            sparkTime = 0f;
        }

        private void AnimateSparks(float dt)
        {
            if (sparkTime >= 1f) return;

            sparkTime += dt * 1.6f;
            float fade = 1f - Mathf.Clamp01(sparkTime);
            for (int i = 0; i < sparks.Length; i++)
            {
                RectTransform spark = sparks[i].rectTransform;
                spark.anchoredPosition += sparkVelocity[i] * (dt * fade);
                spark.localEulerAngles = new Vector3(0f, 0f, sparkTime * 220f);
                sparks[i].color = new Color(CrawlColor.r, CrawlColor.g, CrawlColor.b, fade);
            }
        }

        // ---------- Input ----------

        public void OnPointerDown(PointerEventData eventData)
        {
            held = true;
            heldTime = 0f;
        }

        public void OnPointerUp(PointerEventData eventData) => held = false;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.dragging || heldTime > HoldDelay) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                    eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                Burst(local);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
            }
        }

        public void OnBeginDrag(PointerEventData eventData) => dragging = true;

        public void OnDrag(PointerEventData eventData)
        {
            float scaleFactor = GetComponentInParent<Canvas>().scaleFactor;
            Scrub(eventData.delta.y / Mathf.Max(0.01f, scaleFactor) / CrawlSpeed);
        }

        public void OnEndDrag(PointerEventData eventData) => dragging = false;

        // One wheel notch is about a second. The step size differs between input systems.
        public void OnScroll(PointerEventData eventData) =>
            Scrub(-Mathf.Clamp(eventData.scrollDelta.y, -1f, 1f));

        private void Scrub(float seconds) => clock = Mathf.Max(0f, clock + seconds);

        // ---------- Screen pieces ----------

        private void Build(Button template)
        {
            CreateStars();

            intro = Text("Intro", "A long time ago, on a planet not so far away....", 54,
                IntroColor, 0.15f, 0.4f, 0.85f, 0.6f);
            logo = Text("Logo", "<b>AXIS</b>", 150, CrawlColor, 0.2f, 0.35f, 0.8f, 0.65f);

            crawl = Text("Crawl", Crawl, 48, CrawlColor, 0f, 0f, 1f, 1f);
            crawl.enableAutoSizing = false;
            crawl.fontSize = 48f;
            crawl.alignment = TextAlignmentOptions.Top;
            crawl.overflowMode = TextOverflowModes.Overflow;
            crawl.textWrappingMode = TextWrappingModes.Normal;

            sparks = new Image[SparkCount];
            sparkVelocity = new Vector2[SparkCount];
            for (int i = 0; i < SparkCount; i++)
            {
                sparks[i] = Dot("Spark", transform, 34f);
                sparks[i].sprite = QuizSprites.Star;
                sparks[i].color = Color.clear;
            }

            thanks = Text("Thanks", "<b>Thank you for playing!</b>", 80, CrawlColor,
                0.15f, 0.5f, 0.85f, 0.68f);
            Text("Hint", "Hold or Space: faster  |  Drag or wheel: move  |  Click: stars  |  Esc: close",
                26, new Color(1f, 1f, 1f, 0.55f), 0.02f, 0.93f, 0.8f, 0.98f);

            skipButton = CopyButton(template, transform, "Skip", 0.8f, 0.91f, 0.92f, 0.975f); // Left of the speaker.
            replayButton = CopyButton(template, transform, "Replay", 0.28f, 0.3f, 0.48f, 0.42f);
            backButton = CopyButton(template, transform, "Back", 0.52f, 0.3f, 0.72f, 0.42f);

            AddClick(skipButton, Close);
            AddClick(replayButton, Restart);
            AddClick(backButton, Close);
        }

        private static void AddClick(Button button, System.Action action)
        {
            button.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
                action();
            });
        }

        private void CreateStars()
        {
            var field = new GameObject("Stars", typeof(RectTransform));
            starField = (RectTransform)field.transform;
            starField.SetParent(transform, false);
            Stretch(starField, 0f, 0f, 1f, 1f);

            stars = new Image[StarCount];
            starPhase = new float[StarCount];
            var random = new System.Random(11);
            for (int i = 0; i < StarCount; i++)
            {
                stars[i] = Dot("Star", starField, 2f + (float)random.NextDouble() * 3f);
                var anchor = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
                stars[i].rectTransform.anchorMin = stars[i].rectTransform.anchorMax = anchor;
                starPhase[i] = (float)random.NextDouble() * Mathf.PI * 2f;
            }
        }

        private static Image Dot(string name, Transform parent, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = Vector2.one * size;
            var image = go.GetComponent<Image>();
            image.raycastTarget = false; // Clicks and drags go to the screen itself.
            return image;
        }

        private TMP_Text Text(string name, string content, float size, Color color,
            float x0, float y0, float x1, float y1)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            Stretch(rect, x0, y0, x1, y1);

            var label = go.AddComponent<TextMeshProUGUI>();
            label.text = content;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = size;
            label.fontSize = size;
            label.raycastTarget = false;
            return label;
        }

        private static void Stretch(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
