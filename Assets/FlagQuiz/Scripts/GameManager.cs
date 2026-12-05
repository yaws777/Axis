using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FlagQuiz
{
    /// <summary>Game state, scoring, timer, stage unlocking and UI panel flow.</summary>
    public partial class GameManager : MonoBehaviour
    {
        [Serializable]
        public class AnswerButtonUI
        {
            public Button button;
            public Image background;
            public Image flagImage;
            public TMP_Text label;
        }

        [Serializable]
        public class StageButtonUI
        {
            public Continent continent;
            public Button button;
            public TMP_Text label;
        }

        [Header("Rules")]
        [Tooltip("Questions in World Mix.")]
        [Min(1)] public int questionsPerStage = 10;
        [Min(1)] public int questionsPerContinent = 5;
        [Tooltip("Answer time for level 1, 2, ... Less time makes later levels harder.")]
        public float[] secondsPerLevel = { 20f, 17f, 15f, 13f, 11f, 10f, 8f };
        [Min(0f)] public float feedbackSeconds = 1.4f;
        public int basePoints = 100;
        public int maxTimeBonus = 100;
        public float streakStep = 0.25f;
        public float maxMultiplier = 2f;

        [Header("Colors")]
        public Color buttonColor = new Color(0.05f, 0.33f, 0.47f, 0.94f);
        public Color selectedColor = new Color(0.17f, 0.55f, 0.3f);
        public Color lockedColor = new Color(0.17f, 0.2f, 0.27f, 0.92f);
        public Color correctColor = new Color(0.18f, 0.7f, 0.32f);
        public Color wrongColor = new Color(0.83f, 0.22f, 0.22f);
        public Color starOnColor = new Color(1f, 0.82f, 0.2f);
        public Color starOffColor = new Color(0.3f, 0.33f, 0.4f);

        [Header("Panels")]
        public GameObject titlePanel;
        public SlotMenu slotMenu;
        public TutorialScreen tutorial; // Coach box on the gameplay panel.
        public GameObject mainMenuPanel;
        public GameObject stageSelectPanel;
        public GameObject gameplayPanel;
        public GameObject summaryPanel;

        [Header("Title Screen")]
        public Button newGameButton;
        public Button loadGameButton;
        public Button howToPlayButton;

        [Header("Main Menu")]
        [Tooltip("Order: Guess the Flag, Guess the Country, Guess the Capital")]
        public Button[] modeButtons; // The Globe Challenge button is added at run time.
        public Button menuBackButton;
        public Image menuBackIcon; // House picture on the title screen button.
        public TMP_Text slotText;

        [Header("Stage Select")]
        public TMP_Text stageSelectTitle;
        public StageButtonUI[] stageButtons;
        public Button stageBackButton;

        [Header("Gameplay HUD")]
        public TMP_Text continentText;
        public TMP_Text questionCounterText;
        public TMP_Text scoreText;
        public TMP_Text streakText;
        public RectTransform timerFill;
        public Image timerFillImage;
        public Button quitButton;

        [Header("Gameplay Center and Answers")]
        public TMP_Text instructionText;
        public TMP_Text promptText;
        public Image promptFlagImage;
        public TMP_Text promptFlagLabel;
        public AnswerButtonUI[] answerButtons;

        [Header("Summary")]
        public TMP_Text summaryTitleText;
        public TMP_Text finalScoreText;
        public TMP_Text accuracyText;
        public Image[] starImages;
        public Button nextStageButton;
        public TMP_Text nextStageLabel;
        public Button mainMenuButton;

        [Header("Effects (optional)")]
        public EarthBackground background;
        public FloatingText pointsPopup;
        public SettingsMenu settings;

        private const float HurrySeconds = 5f;
        private const float CreditsDelaySeconds = 3.5f; // Time to enjoy the last summary.

        private CreditsScreen credits;

        private float shownScore;
        private float questionSeconds = 15f; // Set from secondsPerLevel when a stage starts.
        private readonly QuizDatabaseLoader loader = new QuizDatabaseLoader();
        private List<QuizQuestion> questions;
        private GameMode mode = GameMode.GuessFlag;
        private Continent continent;
        private Continent nextContinent;
        private int questionIndex;
        private int score;
        private int streak;
        private int correctCount;
        private float timeLeft;
        private bool awaitingAnswer;
        private bool loaded;
        private int slot = -1; // Save slot in use, -1 on the title screen.

        private void Start()
        {
            loaded = loader.Load();
            SaveSystem.MigrateOldProgress();
            SetUpModeMenu(); // Before wiring and the theme, so the new button gets both.
            SetUpGlobe();
            PlaceSoundButton();
            WireButtons();
            CreateCredits();
            slotMenu.CreateRenameButtons(); // Before the theme, so they get styled too.
            StarWarsTheme.Apply(this, titlePanel.transform.parent, credits);

            foreach (Image starImage in starImages) starImage.sprite = QuizSprites.Star;

            ShowTitle();
        }

        private void Update()
        {
            HandleKeyboard();
            CountUpScore();

            if (!awaitingAnswer || (practice && !PracticeTimed)) return;

            timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);
            UpdateTimerBar();

            if (timeLeft <= 0f) Resolve(-1); // -1 = timed out.
        }

        // Keys 1-4 pick an answer. Esc goes back.
        private void HandleKeyboard()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            // With the settings window open, only Esc works, and it closes the window.
            if (settings != null && settings.IsOpen)
            {
                if (keyboard.escapeKey.wasPressedThisFrame) settings.Close();
                return;
            }

            // The credits cover the game, so no other key reaches it.
            if (credits.IsOpen)
            {
                if (keyboard.escapeKey.wasPressedThisFrame) credits.Close();
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (practice) EndPractice(); // Same as Skip.
                else if (gameplayPanel.activeSelf) QuitStage();
                else if (stageSelectPanel.activeSelf || summaryPanel.activeSelf) ShowPanel(mainMenuPanel);
                else if (mainMenuPanel.activeSelf) ShowTitle();
                else if (slotMenu.gameObject.activeSelf) slotMenu.GoBack();
                return;
            }

            if (!awaitingAnswer) return;

            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) PressAnswer(0);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) PressAnswer(1);
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) PressAnswer(2);
            else if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) PressAnswer(3);
#endif
        }

        private void PressAnswer(int index)
        {
            if (index < answerButtons.Length && answerButtons[index].button.gameObject.activeSelf)
            {
                Resolve(index);
            }
        }

        // The HUD score rolls up instead of jumping.
        private void CountUpScore()
        {
            if (Mathf.Approximately(shownScore, score)) return;

            float step = Mathf.Max(200f, Mathf.Abs(score - shownScore) * 4f) * Time.deltaTime;
            shownScore = Mathf.MoveTowards(shownScore, score, step);
            scoreText.text = $"Score {Mathf.RoundToInt(shownScore)}";
        }

        // Effects are optional: elements without a UIFeel are left alone.
        private static void Pop(Component target, float strength = 0.12f)
        {
            if (target != null && target.TryGetComponent(out UIFeel feel)) feel.Pop(strength);
        }

        private static void PopIn(Component target, float delay)
        {
            if (target != null && target.TryGetComponent(out UIFeel feel)) feel.PopIn(delay);
        }

        private static void Shake(Component target)
        {
            if (target != null && target.TryGetComponent(out UIFeel feel)) feel.Shake();
        }

        // ---------- Setup and navigation ----------

        private void WireButtons()
        {
            for (int i = 0; i < modeButtons.Length; i++)
            {
                var chosen = (GameMode)i; // Local copy for the closure.
                OnClick(modeButtons[i], () => OpenMode(chosen));
            }

            OnClick(newGameButton, () => ShowSlots(true));
            OnClick(loadGameButton, () => ShowSlots(false));
            OnClick(howToPlayButton, () => StartPractice(ShowTitle));
            OnClick(menuBackButton, ShowTitle);
            menuBackIcon.sprite = QuizSprites.Home;

            OnClick(stageBackButton, () => ShowPanel(mainMenuPanel));

            foreach (StageButtonUI stage in stageButtons)
            {
                Continent chosen = stage.continent;
                OnClick(stage.button, () => StartStage(chosen));
            }

            for (int i = 0; i < answerButtons.Length; i++)
            {
                int index = i;
                // No click sound here: the correct/wrong sound plays instead.
                answerButtons[i].button.onClick.AddListener(() => Resolve(index));
            }

            OnClick(quitButton, QuitStage);
            OnClick(nextStageButton, () =>
            {
                if (mode == GameMode.GuessGlobe) StartChallenge();
                else StartStage(nextContinent);
            });
            OnClick(mainMenuButton, () => ShowPanel(mainMenuPanel));
        }

        // Built at run time: the title screen button and the screen itself.
        private void CreateCredits()
        {
            Button open = CreditsScreen.CopyButton(howToPlayButton, titlePanel.transform,
                "Credits", 0.34f, 0.07f, 0.66f, 0.19f);
            credits = CreditsScreen.Create(titlePanel.transform.parent, howToPlayButton);
            // Under the sound settings, so its button stays usable.
            if (settings != null)
            {
                credits.transform.SetSiblingIndex(settings.transform.GetSiblingIndex());
            }
            OnClick(open, credits.Open);
        }

        private static void OnClick(Button button, Action action)
        {
            button.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
                action();
            });
        }

        private void ShowTitle()
        {
            slot = -1;
            loadGameButton.interactable = SaveSystem.AnyExists();
            ShowPanel(titlePanel);
        }

        private void ShowSlots(bool newGame)
        {
            ShowPanel(slotMenu.gameObject);
            slotMenu.Open(newGame, StartGame, ShowTitle);
        }

        // A new game starts with the tutorial. So does a save that never finished it.
        private void StartGame(int chosenSlot, bool newGame, string saveName)
        {
            if (newGame)
            {
                SaveSystem.Create(chosenSlot);
                SaveSystem.SetName(chosenSlot, saveName);
            }
            slot = chosenSlot;

            if (SaveSystem.TutorialDone(slot))
            {
                ShowModeMenu();
                return;
            }

            StartPractice(() =>
            {
                SaveSystem.SetTutorialDone(slot);
                ShowModeMenu();
            });
        }

        private void ShowModeMenu()
        {
            ShowPanel(mainMenuPanel);
            string saveName = SaveSystem.Name(slot);
            slotText.text = saveName.Length > 0 ? saveName : $"Save slot {slot + 1}";
            foreach (Button button in modeButtons) button.interactable = loaded;
            SelectMode(SaveSystem.LastMode(slot));
        }

        private void ShowPanel(GameObject panel)
        {
            titlePanel.SetActive(panel == titlePanel);
            slotMenu.gameObject.SetActive(panel == slotMenu.gameObject);
            tutorial.gameObject.SetActive(false); // StartPractice turns it on again.
            mainMenuPanel.SetActive(panel == mainMenuPanel);
            stageSelectPanel.SetActive(panel == stageSelectPanel);
            gameplayPanel.SetActive(panel == gameplayPanel);
            summaryPanel.SetActive(panel == summaryPanel);
            if (background != null)
            {
                background.SetDimmed(panel != titlePanel && panel != mainMenuPanel);
            }
        }

        private void SelectMode(GameMode chosen)
        {
            mode = chosen;
            if (slot >= 0) SaveSystem.SetLastMode(slot, mode);
            for (int i = 0; i < modeButtons.Length; i++)
            {
                if (modeButtons[i].TryGetComponent(out HoloButton holo))
                {
                    holo.selected = i == (int)mode;
                }
            }
            Pop(modeButtons[(int)mode]);
        }

        // One click on a mode enters it.
        private void OpenMode(GameMode chosen)
        {
            SelectMode(chosen);
            if (chosen == GameMode.GuessGlobe) StartChallenge();
            else ShowStageSelect();
        }

        private void ShowStageSelect()
        {
            stageSelectTitle.text = "Select Stage - " + ModeTitle(mode);

            foreach (StageButtonUI stage in stageButtons)
            {
                int questionCount =
                    Mathf.Min(QuestionsFor(stage.continent), loader.MaxQuestions(stage.continent));
                bool hasCountries = questionCount > 0;
                bool unlocked = IsUnlocked(stage.continent);
                stage.button.interactable = unlocked && hasCountries;
                stage.button.image.color = stage.button.interactable ? buttonColor : lockedColor;

                string detail;
                if (!hasCountries) detail = "Not enough countries";
                else if (!unlocked) detail = "Locked";
                else detail = $"Stars {GetStars(stage.continent)}/3   Best {GetBest(stage.continent)}";

                stage.label.text =
                    $"Level {(int)stage.continent + 1}: {ContinentNames.Display(stage.continent)}\n" +
                    $"<size=60%>{detail}   |   {questionCount} questions, " +
                    $"{SecondsFor(stage.continent):0}s each</size>";
            }

            ShowPanel(stageSelectPanel);
            for (int i = 0; i < stageButtons.Length; i++) PopIn(stageButtons[i].button, i * 0.04f);
        }

        // ---------- Round flow ----------

        private void StartStage(Continent chosen)
        {
            questions = loader.BuildQuiz(chosen, QuestionsFor(chosen));
            if (questions.Count == 0)
            {
                Debug.LogWarning($"[FlagQuiz] No countries for {chosen}.");
                return;
            }

            continent = chosen;
            ResetRound();

            continentText.text = $"Lv {(int)continent + 1}  {ContinentNames.Display(continent)}";
            questionSeconds = SecondsFor(continent);
            ShowPanel(gameplayPanel);
            ShowQuestion();
        }

        private void ResetRound()
        {
            questionIndex = 0;
            score = 0;
            shownScore = 0f;
            streak = 0;
            correctCount = 0;
        }

        private int QuestionsFor(Continent c) =>
            c == Continent.WorldMix ? questionsPerStage : questionsPerContinent;

        private void QuitStage()
        {
            awaitingAnswer = false;
            StopAllCoroutines();
            if (mode == GameMode.GuessGlobe) ShowPanel(mainMenuPanel); // It has no stages.
            else ShowStageSelect();
        }

        private void ShowQuestion()
        {
            StopAllCoroutines(); // Stops color fades from the previous question.

            QuizQuestion question = questions[questionIndex];
            bool flagIsPrompt = mode == GameMode.GuessCountry;
            bool flagIsAnswer = mode == GameMode.GuessFlag;
            bool onGlobe = mode == GameMode.GuessGlobe;
            SetGlobeLayout(onGlobe);

            questionCounterText.text = $"{questionIndex + 1}/{questions.Count}";
            UpdateScoreHud();

            // Center display: a flag, or a country name.
            promptFlagImage.gameObject.SetActive(flagIsPrompt);
            promptText.gameObject.SetActive(!flagIsPrompt && !onGlobe);
            if (flagIsPrompt)
            {
                instructionText.text = "Which country has this flag?";
                ShowFlag(promptFlagImage, promptFlagLabel, question.correct);
            }
            else if (!onGlobe)
            {
                instructionText.text = flagIsAnswer ? "Pick the flag of" : "What is the capital of";
                promptText.text = question.correct.countryName;
            }

            // Answer grid.
            for (int i = 0; i < answerButtons.Length; i++)
            {
                AnswerButtonUI ui = answerButtons[i];
                bool used = i < question.options.Count;
                ui.button.gameObject.SetActive(used);
                if (!used) continue;

                CountryData option = question.options[i];
                ui.button.interactable = true;
                ui.background.color = buttonColor;
                ui.flagImage.gameObject.SetActive(flagIsAnswer);

                if (flagIsAnswer)
                {
                    // The label is shown only on placeholders, to tell them apart.
                    ShowFlag(ui.flagImage, ui.label, option);
                }
                else
                {
                    ui.label.gameObject.SetActive(true);
                    ui.label.text = mode == GameMode.GuessCapital
                        ? option.capitalName
                        : option.countryName;
                }
            }

            if (pointsPopup != null) pointsPopup.gameObject.SetActive(false);
            PopIn(flagIsPrompt ? (Component)promptFlagImage : promptText, 0f);
            for (int i = 0; i < answerButtons.Length; i++) PopIn(answerButtons[i].button, i * 0.05f);

            timeLeft = questionSeconds;
            UpdateTimerBar();
            awaitingAnswer = !onGlobe;
            if (onGlobe) StartCoroutine(SpinThenAsk(question)); // Answers open when it stops.
        }

        private void ShowFlag(Image image, TMP_Text label, CountryData country)
        {
            image.sprite = loader.LoadFlag(country, out bool isPlaceholder);
            image.preserveAspect = true;
            label.gameObject.SetActive(isPlaceholder);
            if (isPlaceholder)
            {
                label.text = $"{country.countryName}\n<size=60%>missing: {country.flagSpriteName}</size>";
            }
        }

        /// <summary>Scores the chosen option (-1 on time out) and shows the feedback.</summary>
        private void Resolve(int chosenIndex)
        {
            if (!awaitingAnswer) return; // Ignores double clicks.
            awaitingAnswer = false;

            QuizQuestion question = questions[questionIndex];
            int correctIndex = question.options.IndexOf(question.correct);
            bool isCorrect = chosenIndex == correctIndex;

            if (isCorrect)
            {
                streak++;
                correctCount++;
                int timeBonus = Mathf.RoundToInt(maxTimeBonus * (timeLeft / questionSeconds));
                int points = Mathf.RoundToInt((basePoints + timeBonus) * Multiplier(streak));
                score += points;

                if (pointsPopup != null) pointsPopup.Show($"+{points}", starOnColor);
                Pop(scoreText, 0.25f);
                if (streak > 1) Pop(streakText, 0.3f);
            }
            else
            {
                streak = 0;
            }

            if (AudioManager.Instance != null)
            {
                if (isCorrect) AudioManager.Instance.PlayCorrect();
                else AudioManager.Instance.PlayWrong();
            }

            foreach (AnswerButtonUI ui in answerButtons) ui.button.interactable = false;
            StartCoroutine(FadeColor(answerButtons[correctIndex].background, correctColor));
            if (!isCorrect && chosenIndex >= 0)
            {
                StartCoroutine(FadeColor(answerButtons[chosenIndex].background, wrongColor));
            }
            if (chosenIndex < 0) instructionText.text = "Time's up!";

            Pop(answerButtons[correctIndex].button, 0.1f);
            if (!isCorrect && chosenIndex >= 0) Shake(answerButtons[chosenIndex].button);
            timerFill.parent.localScale = Vector3.one;

            UpdateScoreHud();
            if (practice) ReviewAnswer(isCorrect, chosenIndex < 0); // Waits for Next.
            else StartCoroutine(AdvanceAfterDelay());
        }

        private IEnumerator AdvanceAfterDelay()
        {
            yield return new WaitForSeconds(feedbackSeconds);

            questionIndex++;
            if (questionIndex < questions.Count) ShowQuestion();
            else FinishStage();
        }

        private IEnumerator FadeColor(Image image, Color target)
        {
            const float duration = 0.15f;
            Color start = image.color;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                image.color = Color.Lerp(start, target, t / duration);
                yield return null;
            }
            image.color = target;
        }

        private void FinishStage()
        {
            float accuracy = (float)correctCount / questions.Count;
            int stars = StarsFor(accuracy);
            bool newBest = score > GetBest(continent);
            bool onGlobe = mode == GameMode.GuessGlobe;

            if (newBest) SaveSystem.SetBest(slot, mode, continent, score);
            if (stars > GetStars(continent)) SaveSystem.SetStars(slot, mode, continent, stars);
            SaveSystem.Touch(slot);

            string what = onGlobe ? "Challenge" : "Stage";
            summaryTitleText.text = stars > 0 ? $"{what} Complete!" : $"{what} Failed";
            accuracyText.text =
                $"Accuracy: {Mathf.RoundToInt(accuracy * 100f)}%  ({correctCount}/{questions.Count})";

            for (int i = 0; i < starImages.Length; i++)
            {
                starImages[i].color = i < stars ? starOnColor : starOffColor;
            }

            // "Next Stage" turns into "Retry" if there is no unlocked next stage.
            var candidate = (Continent)((int)continent + 1);
            bool hasNext = continent != Continent.WorldMix
                           && IsUnlocked(candidate)
                           && loader.MaxQuestions(candidate) > 0;
            nextContinent = hasNext ? candidate : continent;
            nextStageLabel.text = onGlobe ? "Play Again" : hasNext ? "Next Stage" : "Retry";

            if (stars > 0 && AudioManager.Instance != null) AudioManager.Instance.PlayStageClear();
            ShowPanel(summaryPanel);
            for (int i = 0; i < starImages.Length; i++) PopIn(starImages[i], 0.25f + i * 0.2f);
            StartCoroutine(CountUpFinalScore(newBest));

            // Clearing the last level ends the game.
            // The challenge saves its stars under World Mix but is not the last level.
            if (stars > 0 && !onGlobe && continent == Continent.WorldMix) StartCoroutine(RollEndCredits());
        }

        private IEnumerator RollEndCredits()
        {
            yield return new WaitForSeconds(CreditsDelaySeconds);
            if (summaryPanel.activeSelf) credits.Open(); // Not if the player already left.
        }

        private IEnumerator CountUpFinalScore(bool newBest)
        {
            const float duration = 0.9f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                finalScoreText.text = $"Score: {Mathf.RoundToInt(score * (t / duration))}";
                yield return null;
            }
            finalScoreText.text = $"Score: {score}" + (newBest ? "  (New best!)" : "");
            Pop(finalScoreText, 0.15f);
        }

        // ---------- Scoring, HUD and progress ----------

        private float Multiplier(int currentStreak) =>
            Mathf.Min(maxMultiplier, 1f + streakStep * Mathf.Max(0, currentStreak - 1));

        private static int StarsFor(float accuracy)
        {
            if (accuracy >= 0.9f) return 3;
            if (accuracy >= 0.7f) return 2;
            if (accuracy >= 0.5f) return 1;
            return 0;
        }

        private void UpdateScoreHud()
        {
            scoreText.text = $"Score {Mathf.RoundToInt(shownScore)}";
            streakText.text = $"Streak {streak}  x{Multiplier(streak):0.##}";
        }

        private void UpdateTimerBar()
        {
            float fraction = timeLeft / questionSeconds;
            timerFill.anchorMax = new Vector2(fraction, 1f);
            timerFillImage.color = Color.Lerp(wrongColor, correctColor, fraction);

            // The bar throbs during the last seconds.
            bool hurry = timeLeft > 0f && timeLeft < HurrySeconds && timeLeft < questionSeconds;
            float thickness = hurry ? 1f + 0.8f * Mathf.Abs(Mathf.Sin(timeLeft * Mathf.PI * 2f)) : 1f;
            timerFill.parent.localScale = new Vector3(1f, thickness, 1f);
        }

        // Progress is tracked per save slot and per game mode.
        private int GetStars(Continent c) => SaveSystem.Stars(slot, mode, c);
        private int GetBest(Continent c) => SaveSystem.Best(slot, mode, c);

        /// <summary>A level opens when every earlier level has at least 1 star.</summary>
        private bool IsUnlocked(Continent c)
        {
            for (var earlier = (Continent)0; earlier < c; earlier++)
            {
                if (GetStars(earlier) == 0) return false;
            }
            return true;
        }

        private float SecondsFor(Continent c)
        {
            if (secondsPerLevel == null || secondsPerLevel.Length == 0) return 15f;
            return Mathf.Max(1f, secondsPerLevel[Mathf.Min((int)c, secondsPerLevel.Length - 1)]);
        }

        private static string ModeTitle(GameMode m)
        {
            switch (m)
            {
                case GameMode.GuessFlag: return "Guess the Flag";
                case GameMode.GuessCountry: return "Guess the Country";
                case GameMode.GuessGlobe: return "Globe Challenge";
                default: return "Guess the Capital";
            }
        }

        /// <summary>Right-click the component header in the Inspector to run this.</summary>
        [ContextMenu("Reset Progress")]
        private void ResetProgress()
        {
            SaveSystem.DeleteAll();
            Debug.Log("[FlagQuiz] Progress reset.");
        }
    }
}
