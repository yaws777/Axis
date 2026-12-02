using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlagQuiz
{
    /// <summary>
    /// Restyles the built scene at run time: yellow small capitals, black panels and
    /// buttons without boxes. The scene does not need to be rebuilt.
    /// </summary>
    public static class StarWarsTheme
    {
        public static readonly Color Yellow = new Color(1f, 0.82f, 0.2f);
        public static readonly Color Blue = new Color(0.55f, 0.85f, 1f);
        public static readonly Color Saber = new Color(0.3f, 0.72f, 1f);
        public static readonly Color Dim = new Color(0.45f, 0.43f, 0.36f);
        private static readonly Color Danger = new Color(1f, 0.4f, 0.3f);
        private static readonly Color Shade = new Color(0f, 0f, 0.01f, 0.995f);

        public static void Apply(GameManager game, Transform canvas, CreditsScreen credits)
        {
            // The game recolors button images with these, so they must stay clear.
            game.buttonColor = game.selectedColor = game.lockedColor = Color.clear;

            StyleTexts(game, canvas, credits);
            StylePanels(game);
            StyleButtons(game, canvas, credits);
        }

        private static void StyleTexts(GameManager game, Transform canvas, CreditsScreen credits)
        {
            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                // The credits crawl already has its own style. Its buttons do not.
                if (text.transform.IsChildOf(credits.transform) &&
                    text.GetComponentInParent<Button>(true) == null) continue;

                text.color = Yellow;
                text.fontStyle |= FontStyles.SmallCaps | FontStyles.Bold;
                text.characterSpacing = 4f;
            }

            // Reading text is plain blue, like the opening line of the films.
            Body(game.instructionText);
            Body(game.accuracyText);
            Body(game.tutorial.bodyText);
            Body(Find<TMP_Text>(game.titlePanel, "Subtitle"));
            Body(Find<TMP_Text>(game.mainMenuPanel, "Subtitle"));
            Body(Find<TMP_Text>(game.mainMenuPanel, "Hint"));

            Logo(Find<TMP_Text>(game.titlePanel, "Title"));
            Logo(Find<TMP_Text>(game.mainMenuPanel, "Title"));

            TMP_Text creditsHint = Find<TMP_Text>(credits.gameObject, "Hint");
            Body(creditsHint);
            if (creditsHint != null) creditsHint.fontStyle |= FontStyles.SmallCaps;

            UseStarWarsFont(game, canvas, credits);
        }

        // Drop the font at Assets/Resources/Fonts/StarJedi-DGRW.ttf. Without it, nothing changes.
        private static void UseStarWarsFont(GameManager game, Transform canvas,
            CreditsScreen credits)
        {
            Font file = Resources.Load<Font>("Fonts/StarJedi-DGRW");
            if (file == null) return;
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(file);
            if (font == null) return;
            // Characters the font lacks come from the normal font.
            font.fallbackFontAssetTable =
                new System.Collections.Generic.List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };

            var symbols = new SymbolsFromNormalFont(TMP_Settings.defaultFontAsset);
            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                // Long reading text, typed names and the credits crawl keep the normal font.
                if (text == game.tutorial.bodyText) continue;
                if (text.GetComponentInParent<TMP_InputField>(true) != null) continue;
                if (text.transform.IsChildOf(credits.transform) &&
                    text.GetComponentInParent<Button>(true) == null) continue;

                text.font = font;
                text.textPreprocessor = symbols;
                // This font draws its capitals as logo shapes, so use small letters.
                text.fontStyle = FontStyles.LowerCase;
                text.characterSpacing = 2f;
            }

            // This font is wide. Level details shrink to fit instead of wrapping.
            foreach (GameManager.StageButtonUI stage in game.stageButtons)
            {
                stage.label.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private static void Body(TMP_Text text)
        {
            if (text == null) return;
            text.color = Blue;
            text.fontStyle &= ~FontStyles.Bold;
            text.characterSpacing = 2f;
        }

        private static void Logo(TMP_Text text)
        {
            if (text == null) return;
            text.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            text.characterSpacing = 24f;
        }

        // A dark sheet over the planet, so that text stands out. The ripple stays bright.
        private static void Veil(Transform background)
        {
            var go = new GameObject("Veil", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(background, false);
            rect.SetSiblingIndex(Mathf.Max(0, background.childCount - 2));
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = go.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0.02f, 0.65f);
            image.raycastTarget = false; // Drags and clicks still reach the planet.
        }

        private static void StylePanels(GameManager game)
        {
            if (game.background != null) Veil(game.background.transform);

            Hide(Find<Image>(game.titlePanel, "TitlePlate"));
            Hide(Find<Image>(game.mainMenuPanel, "TitlePlate"));
            Paint(game.tutorial.GetComponent<Image>(), new Color(0f, 0f, 0.01f, 0.86f));
            Paint(game.slotMenu.confirmOverlay.GetComponent<Image>(), Shade);
            Paint(game.slotMenu.nameOverlay.GetComponent<Image>(), Shade);

            TMP_InputField input = game.slotMenu.nameInput;
            input.image.color = new Color(1f, 0.82f, 0.2f, 0.12f);
            input.customCaretColor = true;
            input.caretColor = Yellow;
            if (input.placeholder is TMP_Text placeholder) placeholder.color = Dim;

            SettingsMenu settings = game.settings;
            if (settings == null) return;

            Paint(settings.overlay.GetComponent<Image>(), Shade);
            Hide(Find<Image>(settings.overlay, "Window"));
            Slider(settings.musicSlider);
            Slider(settings.sfxSlider);
        }

        private static void Slider(Slider slider)
        {
            Paint(Find<Image>(slider.gameObject, "Background"), new Color(0.22f, 0.21f, 0.18f));
            Paint(slider.fillRect.GetComponent<Image>(), Yellow);
            Paint(slider.handleRect.GetComponent<Image>(), Yellow);
        }

        private static void StyleButtons(GameManager game, Transform canvas, CreditsScreen credits)
        {
            // These two show a picture instead of a word.
            SettingsMenu settings = game.settings;
            if (settings != null) Holo(settings.openButton, settings.openIcon);
            Holo(game.menuBackButton, game.menuBackIcon);

            IconOnly(credits.SkipButton, QuizSprites.Skip);
            IconOnly(game.tutorial.skipButton, QuizSprites.Skip);

            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
            {
                if (button.TryGetComponent(out HoloButton _)) continue;
                Holo(button, button.GetComponentInChildren<TMP_Text>(true));
            }

            foreach (Button delete in game.slotMenu.deleteButtons)
            {
                delete.GetComponent<HoloButton>().idleColor = Danger;
            }
        }

        private static void Holo(Button button, Graphic content)
        {
            button.gameObject.AddComponent<HoloButton>().Setup(content);
        }

        // Swaps the button's word for a picture.
        private static void IconOnly(Button button, Sprite sprite)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.gameObject.SetActive(false);

            var go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(button.transform, false);
            rect.anchorMin = new Vector2(0.1f, 0.14f);
            rect.anchorMax = new Vector2(0.9f, 0.86f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var icon = go.GetComponent<Image>();
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Holo(button, icon);
        }

        private static T Find<T>(GameObject parent, string child) where T : Component
        {
            Transform found = parent.transform.Find(child);
            return found != null ? found.GetComponent<T>() : null;
        }

        private static void Paint(Image image, Color color)
        {
            if (image != null) image.color = color;
        }

        private static void Hide(Image image)
        {
            if (image != null) image.enabled = false;
        }
    }
}
