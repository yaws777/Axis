using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace FlagQuiz.EditorTools
{
    /// <summary>Creates the whole quiz scene and wires every reference.</summary>
    public static class QuizSceneBuilder
    {
        private const string ScenePath = "Assets/FlagQuiz/FlagQuiz.unity";
        private const string TmpPackage =
            "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        private const string GameTitle = "Axis";

        private static readonly Color Background = new Color(0.015f, 0.035f, 0.09f);
        private static readonly Color ButtonColor = new Color(0.05f, 0.33f, 0.47f, 0.94f);
        private static readonly Color PlateColor = new Color(0.01f, 0.03f, 0.08f, 0.72f);

        [MenuItem("Tools/Flag Quiz/Build Scene")]
        private static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Flag Quiz",
                    "FlagQuiz.unity already exists. Replace it? Your changes to it will be lost.",
                    "Replace", "Cancel"))
            {
                return;
            }

            Build();
        }

        public static void Build()
        {
            if (Resources.Load("TMP Settings") == null)
            {
                AssetDatabase.ImportPackage(TmpPackage, false);
                Debug.LogWarning("[FlagQuiz] Importing TMP Essential Resources. " +
                                 "Run Tools > Flag Quiz > Build Scene again when the import ends.");
                return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            CreateEventSystem();
            new GameObject("AudioManager", typeof(AudioManager));
            var game = new GameObject("GameManager").AddComponent<GameManager>();

            RectTransform canvas = CreateCanvas();
            game.background = ImageBox("EarthBackground", canvas, Background, 0f, 0f, 1f, 1f)
                .gameObject.AddComponent<EarthBackground>();
            BuildTitle(canvas, game);
            BuildSlots(canvas, game);
            BuildMainMenu(canvas, game);
            BuildStageSelect(canvas, game);
            BuildGameplay(canvas, game);
            BuildTutorial((RectTransform)game.gameplayPanel.transform, game);
            BuildSummary(canvas, game);
            BuildSettings(canvas, game); // Last, so it draws over every panel.

            game.slotMenu.gameObject.SetActive(false);
            game.tutorial.gameObject.SetActive(false);
            game.mainMenuPanel.SetActive(false);
            game.stageSelectPanel.SetActive(false);
            game.gameplayPanel.SetActive(false);
            game.summaryPanel.SetActive(false);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(game.gameObject.scene, ScenePath);
            AddToBuildSettings();
            PlayerSettings.productName = GameTitle; // Window and app name in builds.
            Debug.Log("[FlagQuiz] Scene built: " + ScenePath + ". Press Play.");
        }

        // ---------- Panels ----------

        private static void BuildTitle(RectTransform canvas, GameManager game)
        {
            RectTransform panel = Panel("TitlePanel", canvas);
            game.titlePanel = panel.gameObject;
            Heading(panel);

            game.newGameButton = TextButton("NewGameButton", panel, "New Game",
                0.34f, 0.52f, 0.66f, 0.64f, out _);
            game.loadGameButton = TextButton("LoadGameButton", panel, "Load Game",
                0.34f, 0.37f, 0.66f, 0.49f, out _);
            game.howToPlayButton = TextButton("TutorialButton", panel, "Tutorial",
                0.34f, 0.22f, 0.66f, 0.34f, out _);
        }

        private static void BuildSlots(RectTransform canvas, GameManager game)
        {
            RectTransform panel = Panel("SlotPanel", canvas);
            var menu = panel.gameObject.AddComponent<SlotMenu>();
            game.slotMenu = menu;
            menu.titleText = Label("Title", panel, "Load Game", 72, 0.05f, 0.82f, 0.95f, 0.95f);

            menu.slotButtons = new Button[SaveSystem.SlotCount];
            menu.slotLabels = new TMP_Text[SaveSystem.SlotCount];
            menu.deleteButtons = new Button[SaveSystem.SlotCount];
            for (int i = 0; i < SaveSystem.SlotCount; i++)
            {
                float top = 0.76f - i * 0.19f;
                menu.slotButtons[i] = TextButton("Slot" + i, panel, "Slot " + (i + 1),
                    0.2f, top - 0.16f, 0.8f, top, out TMP_Text label);
                menu.slotLabels[i] = label;
                menu.slotButtons[i].GetComponent<UIFeel>().shakeWhenDisabled = true;

                menu.deleteButtons[i] = TextButton("Delete" + i, panel, "Delete",
                    0.815f, top - 0.13f, 0.915f, top - 0.03f, out _);
                menu.deleteButtons[i].image.color = new Color(0.55f, 0.13f, 0.13f, 0.96f);
            }

            menu.backButton = TextButton("BackButton", panel, "Back",
                0.4f, 0.05f, 0.6f, 0.14f, out _);

            // The dim layer also blocks clicks on the slots behind.
            RectTransform confirm = ImageBox("Confirm", panel, new Color(0f, 0.01f, 0.04f, 0.96f),
                0f, 0f, 1f, 1f).rectTransform;
            menu.confirmOverlay = confirm.gameObject;
            menu.confirmText = Label("Question", confirm, "Overwrite?", 72,
                0.15f, 0.5f, 0.85f, 0.75f);
            menu.confirmYesButton = TextButton("YesButton", confirm, "Overwrite",
                0.26f, 0.28f, 0.48f, 0.4f, out TMP_Text yesLabel);
            menu.confirmYesLabel = yesLabel;
            menu.confirmNoButton = TextButton("NoButton", confirm, "Cancel",
                0.52f, 0.28f, 0.74f, 0.4f, out _);
            confirm.gameObject.SetActive(false);

            BuildNameEntry(panel, menu);
        }

        /// <summary>Box that asks for the save's name when a new game starts.</summary>
        public static void BuildNameEntry(RectTransform slotPanel, SlotMenu menu)
        {
            RectTransform overlay = ImageBox("NameEntry", slotPanel,
                new Color(0f, 0.01f, 0.04f, 0.96f), 0f, 0f, 1f, 1f).rectTransform;
            menu.nameOverlay = overlay.gameObject;
            Label("Question", overlay, "Name your save", 72, 0.15f, 0.6f, 0.85f, 0.75f);

            var resources = new TMP_DefaultControls.Resources
            {
                inputField = Builtin("UI/Skin/InputFieldBackground.psd")
            };
            GameObject go = TMP_DefaultControls.CreateInputField(resources);
            go.name = "NameInput";
            var rect = (RectTransform)go.transform;
            rect.SetParent(overlay, false);
            rect.anchorMin = new Vector2(0.3f, 0.44f);
            rect.anchorMax = new Vector2(0.7f, 0.56f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            menu.nameInput = go.GetComponent<TMP_InputField>();
            menu.nameInput.characterLimit = 16;
            menu.nameInput.richText = false; // Typed tags show as plain text.
            menu.nameInput.pointSize = 52f;
            menu.nameInput.textComponent.alignment = TextAlignmentOptions.Center;
            var placeholder = (TMP_Text)menu.nameInput.placeholder;
            placeholder.text = "Type a name...";
            placeholder.alignment = TextAlignmentOptions.Center;

            menu.nameStartButton = TextButton("StartButton", overlay, "Start",
                0.26f, 0.28f, 0.48f, 0.4f, out _);
            menu.nameCancelButton = TextButton("CancelButton", overlay, "Cancel",
                0.52f, 0.28f, 0.74f, 0.4f, out _);
            overlay.gameObject.SetActive(false);
        }

        // Coach box left of the board. It leaves the prompt and the answers clear.
        private static void BuildTutorial(RectTransform gameplay, GameManager game)
        {
            Image box = ImageBox("Coach", gameplay, new Color(0.02f, 0.09f, 0.16f, 0.97f),
                0.012f, 0.465f, 0.288f, 0.86f);
            var coach = box.gameObject.AddComponent<TutorialScreen>();
            game.tutorial = coach;

            RectTransform root = box.rectTransform;
            coach.titleText = Label("Title", root, "How to play", 44, 0.05f, 0.84f, 0.95f, 0.98f);
            coach.titleText.fontStyle = FontStyles.Bold;
            coach.titleText.color = new Color(0.55f, 0.92f, 0.65f);
            coach.bodyText = Label("Body", root, "", 32, 0.06f, 0.22f, 0.94f, 0.82f);

            coach.skipButton = TextButton("SkipButton", root, "Skip",
                0.05f, 0.04f, 0.4f, 0.18f, out _);
            coach.nextButton = TextButton("NextButton", root, "Next",
                0.45f, 0.04f, 0.95f, 0.18f, out TMP_Text nextLabel);
            coach.nextLabel = nextLabel;
            box.gameObject.SetActive(false);
        }

        // Game name on the title screen and the mode menu.
        private static void Heading(RectTransform panel)
        {
            ImageBox("TitlePlate", panel, PlateColor, 0.24f, 0.75f, 0.76f, 0.97f)
                .raycastTarget = false;
            TMP_Text title = Label("Title", panel, GameTitle, 130, 0.25f, 0.81f, 0.75f, 0.97f);
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(0.55f, 0.92f, 0.65f);
            Label("Subtitle", panel, "Flags, Countries & Capitals", 40, 0.25f, 0.755f, 0.75f, 0.815f);
        }

        private static void BuildMainMenu(RectTransform canvas, GameManager game)
        {
            RectTransform panel = Panel("MainMenuPanel", canvas);
            game.mainMenuPanel = panel.gameObject;

            Heading(panel);
            game.slotText = Label("SlotName", panel, "Save slot 1", 34, 0.4f, 0.235f, 0.6f, 0.29f);
            game.menuBackButton = TextButton("TitleButton", panel, "",
                0.02f, 0.9f, 0.12f, 0.97f, out TMP_Text homeText);
            UnityEngine.Object.DestroyImmediate(homeText.gameObject);
            game.menuBackIcon = ImageBox("Icon", (RectTransform)game.menuBackButton.transform,
                Color.white, 0.14f, 0.12f, 0.86f, 0.88f);
            game.menuBackIcon.preserveAspect = true; // Sprite is set at run time by GameManager.
            game.menuBackIcon.raycastTarget = false;
            Label("ModeHeader", panel, "Choose a mode", 44, 0.2f, 0.66f, 0.8f, 0.73f);
            Label("Hint", panel, "Drag the planet to spin it  |  Keys 1-4 answer  |  Esc goes back",
                30, 0.1f, 0.02f, 0.9f, 0.07f);

            string[] modes = { "Guess the Flag", "Guess the Country", "Guess the Capital" };
            game.modeButtons = new Button[modes.Length];
            for (int i = 0; i < modes.Length; i++)
            {
                float top = 0.64f - i * 0.12f;
                game.modeButtons[i] = TextButton("Mode" + i, panel, modes[i],
                    0.32f, top - 0.1f, 0.68f, top, out _);
            }

            game.playButton = TextButton("PlayButton", panel, "Play",
                0.38f, 0.1f, 0.62f, 0.23f, out _);
        }

        private static void BuildStageSelect(RectTransform canvas, GameManager game)
        {
            RectTransform panel = Panel("StageSelectPanel", canvas);
            game.stageSelectPanel = panel.gameObject;
            game.stageSelectTitle = Label("Title", panel, "Select Stage", 64,
                0.05f, 0.85f, 0.95f, 0.97f);

            var continents = (Continent[])Enum.GetValues(typeof(Continent));
            game.stageButtons = new GameManager.StageButtonUI[continents.Length];

            for (int i = 0; i < continents.Length; i++)
            {
                // Two columns for the six continents; World Mix spans the bottom row.
                bool isWorld = continents[i] == Continent.WorldMix;
                float x = isWorld ? 0.15f : (i % 2 == 0 ? 0.15f : 0.51f);
                float width = isWorld ? 0.7f : 0.34f;
                float top = 0.82f - (i / 2) * 0.165f;

                Button button = TextButton("Stage_" + continents[i], panel,
                    ContinentNames.Display(continents[i]),
                    x, top - 0.145f, x + width, top, out TMP_Text label);

                button.GetComponent<UIFeel>().shakeWhenDisabled = true;

                game.stageButtons[i] = new GameManager.StageButtonUI
                {
                    continent = continents[i],
                    button = button,
                    label = label
                };
            }

            game.stageBackButton = TextButton("BackButton", panel, "Back",
                0.4f, 0.03f, 0.6f, 0.12f, out _);
        }

        private static void BuildGameplay(RectTransform canvas, GameManager game)
        {
            RectTransform panel = Panel("GameplayPanel", canvas);
            game.gameplayPanel = panel.gameObject;

            // Top HUD.
            game.continentText = Label("ContinentName", panel, "Asia", 40,
                0.02f, 0.91f, 0.26f, 0.98f);
            game.questionCounterText = Label("QuestionCounter", panel, "1/10", 40,
                0.28f, 0.91f, 0.4f, 0.98f);
            game.scoreText = Label("Score", panel, "Score 0", 40, 0.42f, 0.91f, 0.62f, 0.98f);
            game.streakText = Label("Streak", panel, "Streak 0  x1", 40,
                0.63f, 0.91f, 0.86f, 0.98f);
            game.quitButton = TextButton("QuitButton", panel, "Quit",
                0.88f, 0.915f, 0.98f, 0.975f, out _);

            RectTransform bar = ImageBox("TimerBar", panel, new Color(0.2f, 0.22f, 0.3f),
                0.02f, 0.875f, 0.98f, 0.895f).rectTransform;
            Image fill = ImageBox("Fill", bar, Color.green, 0f, 0f, 1f, 1f);
            game.timerFill = fill.rectTransform;
            game.timerFillImage = fill;

            // Center display.
            game.instructionText = Label("Instruction", panel, "Pick the flag of", 40,
                0.1f, 0.79f, 0.9f, 0.86f);
            game.promptText = Label("PromptText", panel, "Country", 100,
                0.1f, 0.5f, 0.9f, 0.78f);
            game.promptFlagImage = ImageBox("PromptFlag", panel, Color.white,
                0.3f, 0.49f, 0.7f, 0.78f);
            game.promptFlagImage.preserveAspect = true;
            game.promptFlagImage.raycastTarget = false;
            AddFeel(game.promptFlagImage, game.promptText, game.scoreText, game.streakText);
            game.promptFlagLabel = Label("PlaceholderLabel", game.promptFlagImage.rectTransform,
                "", 48, 0.02f, 0.02f, 0.98f, 0.98f);

            // 2 x 2 answer grid.
            game.answerButtons = new GameManager.AnswerButtonUI[4];
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? 0.1f : 0.51f;
                float top = i < 2 ? 0.45f : 0.235f;

                Button button = TextButton("Answer" + i, panel, "Answer",
                    x, top - 0.2f, x + 0.39f, top, out TMP_Text label);

                Image flag = ImageBox("Flag", (RectTransform)button.transform, Color.white,
                    0.05f, 0.07f, 0.95f, 0.93f);
                flag.preserveAspect = true;
                flag.raycastTarget = false;
                label.transform.SetAsLastSibling(); // Text draws over the flag.

                game.answerButtons[i] = new GameManager.AnswerButtonUI
                {
                    button = button,
                    background = button.image,
                    flagImage = flag,
                    label = label
                };
            }

            // Last child, so it draws over everything else.
            TMP_Text popup = Label("PointsPopup", panel, "+100", 72, 0.3f, 0.45f, 0.7f, 0.53f);
            popup.fontStyle = FontStyles.Bold;
            game.pointsPopup = popup.gameObject.AddComponent<FloatingText>();
            popup.gameObject.SetActive(false);
        }

        private static void BuildSummary(RectTransform canvas, GameManager game)
        {
            RectTransform panel = Panel("SummaryPanel", canvas);
            game.summaryPanel = panel.gameObject;

            game.summaryTitleText = Label("Title", panel, "Stage Complete!", 90,
                0.05f, 0.78f, 0.95f, 0.94f);

            game.starImages = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float x = 0.32f + i * 0.13f;
                Image star = ImageBox("Star" + i, panel, Color.white, x, 0.58f, x + 0.1f, 0.76f);
                star.preserveAspect = true;
                AddFeel(star);
                game.starImages[i] = star;
            }

            game.finalScoreText = Label("FinalScore", panel, "Score: 0", 56,
                0.1f, 0.46f, 0.9f, 0.55f);
            AddFeel(game.finalScoreText);
            game.accuracyText = Label("Accuracy", panel, "Accuracy: 0%", 48,
                0.1f, 0.37f, 0.9f, 0.45f);

            game.nextStageButton = TextButton("NextStageButton", panel, "Next Stage",
                0.2f, 0.17f, 0.48f, 0.3f, out game.nextStageLabel);
            game.mainMenuButton = TextButton("MainMenuButton", panel, "Main Menu",
                0.52f, 0.17f, 0.8f, 0.3f, out _);
        }

        private static void BuildSettings(RectTransform canvas, GameManager game)
        {
            RectTransform root = Rect("Settings", canvas, 0f, 0f, 1f, 1f);
            var menu = root.gameObject.AddComponent<SettingsMenu>();
            game.settings = menu;

            // Square speaker button: an icon instead of a word.
            menu.openButton = TextButton("SoundButton", root, "",
                0.935f, 0.015f, 0.985f, 0.104f, out TMP_Text unused);
            UnityEngine.Object.DestroyImmediate(unused.gameObject);
            menu.openIcon = ImageBox("Icon", (RectTransform)menu.openButton.transform, Color.white,
                0.14f, 0.14f, 0.86f, 0.86f);
            menu.openIcon.sprite = null; // Set at run time by SettingsMenu.
            menu.openIcon.preserveAspect = true;
            menu.openIcon.raycastTarget = false;

            // The dim layer also blocks clicks on the screen behind.
            RectTransform overlay = ImageBox("Overlay", root, new Color(0f, 0.01f, 0.04f, 0.88f),
                0f, 0f, 1f, 1f).rectTransform;
            overlay.gameObject.AddComponent<PanelIntro>();
            menu.overlay = overlay.gameObject;

            ImageBox("Window", overlay, new Color(0.03f, 0.12f, 0.2f), 0.25f, 0.18f, 0.75f, 0.82f);
            Label("Title", overlay, "Sound Settings", 72, 0.27f, 0.68f, 0.73f, 0.8f);

            menu.musicLabel = Label("MusicLabel", overlay, "Music", 44, 0.3f, 0.58f, 0.7f, 0.65f);
            menu.musicSlider = VolumeSlider("MusicSlider", overlay, 0.32f, 0.51f, 0.68f, 0.56f);
            menu.sfxLabel = Label("SfxLabel", overlay, "Sound effects", 44,
                0.3f, 0.41f, 0.7f, 0.48f);
            menu.sfxSlider = VolumeSlider("SfxSlider", overlay, 0.32f, 0.34f, 0.68f, 0.39f);

            menu.closeButton = TextButton("CloseButton", overlay, "Done",
                0.41f, 0.21f, 0.59f, 0.3f, out _);
            overlay.gameObject.SetActive(false);
        }

        private static Slider VolumeSlider(string name, RectTransform parent,
            float x0, float y0, float x1, float y1)
        {
            var resources = new DefaultControls.Resources
            {
                standard = Builtin("UI/Skin/UISprite.psd"),
                background = Builtin("UI/Skin/Background.psd"),
                knob = Builtin("UI/Skin/Knob.psd")
            };

            GameObject go = DefaultControls.CreateSlider(resources);
            go.name = name;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var slider = go.GetComponent<Slider>();
            slider.fillRect.GetComponent<Image>().color = new Color(0.25f, 0.75f, 0.45f);
            slider.handleRect.sizeDelta = new Vector2(54f, 0f);
            return slider;
        }

        private static Sprite Builtin(string path) =>
            AssetDatabase.GetBuiltinExtraResource<Sprite>(path);

        // ---------- Scene objects ----------

        private static void CreateCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);
            var camera = go.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
        }

        private static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        private static RectTransform CreateCanvas()
        {
            var go = new GameObject("Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        private static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------- UI helpers (positions are anchor fractions of the parent) ----------

        private static RectTransform Rect(string name, RectTransform parent,
            float x0, float y0, float x1, float y1)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image ImageBox(string name, RectTransform parent, Color color,
            float x0, float y0, float x1, float y1)
        {
            var image = Rect(name, parent, x0, y0, x1, y1).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        // Panels are see-through, so the planet shows and can be dragged behind them.
        private static RectTransform Panel(string name, RectTransform parent)
        {
            RectTransform panel = Rect(name, parent, 0f, 0f, 1f, 1f);
            panel.gameObject.AddComponent<PanelIntro>(); // Adds its CanvasGroup too.
            return panel;
        }

        private static void AddFeel(params Component[] targets)
        {
            foreach (Component target in targets) target.gameObject.AddComponent<UIFeel>();
        }

        private static TMP_Text Label(string name, RectTransform parent, string text, float size,
            float x0, float y0, float x1, float y1)
        {
            var label = Rect(name, parent, x0, y0, x1, y1)
                .gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        private static Button TextButton(string name, RectTransform parent, string text,
            float x0, float y0, float x1, float y1, out TMP_Text label)
        {
            Image image = ImageBox(name, parent, ButtonColor, x0, y0, x1, y1);
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            // Keep disabled buttons at full color so green/red feedback stays bright.
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.85f, 0.9f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            button.colors = colors;
            AddFeel(button);

            label = Label("Label", image.rectTransform, text, 52, 0.04f, 0.08f, 0.96f, 0.92f);
            return button;
        }
    }

    /// <summary>Imports every image dropped into Resources/Flags as a single sprite.</summary>
    public class FlagImportSettings : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Flags/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 512;
        }
    }
}
