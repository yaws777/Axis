using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FlagQuiz
{
    /// <summary>
    /// Globe Challenge: the globe spins, stops on a highlighted country and asks its name.
    /// Also holds the screen changes made at run time, so the scene needs no rebuild.
    /// </summary>
    public partial class GameManager
    {
        private const int ChallengePerContinent = 3; // 6 continents = 18 questions.

        [Header("Globe Challenge")]
        [Min(1f)] public float challengeSeconds = 15f;

        private readonly GlobeData globeData = new GlobeData();
        private GlobeView globe;
        private Vector4[] answerAnchors; // Normal places of the answer buttons.

        // Adds the fourth mode and drops the Play button of older scenes.
        private void SetUpModeMenu()
        {
            Transform menu = mainMenuPanel.transform;
            Transform play = menu.Find("PlayButton");
            if (play != null)
            {
                play.gameObject.SetActive(false);
                Destroy(play.gameObject);
            }

            var buttons = new List<Button>(modeButtons);
            buttons.Add(CreditsScreen.CopyButton(buttons[buttons.Count - 1], menu,
                "Globe Challenge", 0.32f, 0.2f, 0.68f, 0.3f));
            modeButtons = buttons.ToArray();

            for (int i = 0; i < modeButtons.Length; i++)
            {
                float top = 0.65f - i * 0.11f;
                Place((RectTransform)modeButtons[i].transform, 0.32f, top - 0.095f, 0.68f, top);
            }
            Place(slotText.rectTransform, 0.4f, 0.12f, 0.6f, 0.18f);
        }

        // Moves the speaker to the top right and makes room for it in the gameplay HUD.
        private void PlaceSoundButton()
        {
            if (settings == null) return;
            Place((RectTransform)settings.openButton.transform, 0.935f, 0.896f, 0.985f, 0.985f);
            Place(streakText.rectTransform, 0.63f, 0.91f, 0.81f, 0.98f);
            Place((RectTransform)quitButton.transform, 0.82f, 0.915f, 0.92f, 0.975f);
        }

        private void SetUpGlobe()
        {
            answerAnchors = new Vector4[answerButtons.Length];
            for (int i = 0; i < answerButtons.Length; i++)
            {
                var rect = (RectTransform)answerButtons[i].button.transform;
                answerAnchors[i] = new Vector4(rect.anchorMin.x, rect.anchorMin.y,
                    rect.anchorMax.x, rect.anchorMax.y);
            }

            if (!globeData.Load()) return;
            globe = GlobeView.Create(gameplayPanel.transform, globeData);
            // Under the answers, the points popup and the coach box.
            globe.transform.SetSiblingIndex(promptFlagImage.transform.GetSiblingIndex());
        }

        // The globe needs height, so its answers sit lower and flatter.
        private void SetGlobeLayout(bool onGlobe)
        {
            if (globe != null) globe.gameObject.SetActive(onGlobe);

            for (int i = 0; i < answerButtons.Length; i++)
            {
                Vector4 a = answerAnchors[i];
                if (onGlobe)
                {
                    a.y = i < 2 ? 0.165f : 0.025f;
                    a.w = a.y + 0.125f;
                }
                Place((RectTransform)answerButtons[i].button.transform, a.x, a.y, a.z, a.w);
            }
        }

        private void StartChallenge()
        {
            if (globe == null) return;

            List<QuizQuestion> built = loader.BuildChallenge(globeData, ChallengePerContinent);
            if (built.Count == 0) return;

            questions = built;
            continent = Continent.WorldMix; // Where its stars and best score are saved.
            ResetRound();
            continentText.text = "Globe Challenge";
            questionSeconds = challengeSeconds;
            ShowPanel(gameplayPanel);
            ShowQuestion();
        }

        private IEnumerator SpinThenAsk(QuizQuestion question)
        {
            instructionText.text = "Spinning the globe...";
            foreach (AnswerButtonUI ui in answerButtons) ui.button.gameObject.SetActive(false);

            yield return globe.Spin(question.correct);

            instructionText.text = "Which country is highlighted?";
            for (int i = 0; i < question.options.Count; i++)
            {
                answerButtons[i].button.gameObject.SetActive(true);
                PopIn(answerButtons[i].button, i * 0.05f);
            }
            awaitingAnswer = true;
        }

        private static void Place(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
        }
    }
}
