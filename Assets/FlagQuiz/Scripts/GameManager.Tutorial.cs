using System;
using System.Collections.Generic;

namespace FlagQuiz
{
    /// <summary>
    /// The tutorial: a practice game on the real board, one question per mode.
    /// Nothing from it is saved.
    /// </summary>
    public partial class GameManager
    {
        // Mode, right answer, then the three wrong options.
        private static readonly (GameMode mode, string[] countries)[] PracticeSet =
        {
            (GameMode.GuessFlag, new[] { "Japan", "South Korea", "Vietnam", "Thailand" }),
            (GameMode.GuessCountry, new[] { "Canada", "Mexico", "Cuba", "Jamaica" }),
            (GameMode.GuessCapital, new[] { "France", "Italy", "Spain", "Germany" })
        };

        private bool practice;
        private GameMode modeBeforePractice;
        private Action afterPractice;

        // Only the last practice question counts down.
        private bool PracticeTimed => questionIndex == PracticeSet.Length - 1;

        private void StartPractice(Action done)
        {
            var built = new List<QuizQuestion>();
            foreach (var step in PracticeSet) built.Add(PracticeQuestion(step.countries));
            if (built.Contains(null))
            {
                done(); // No countries loaded: nothing to practise with.
                return;
            }

            practice = true;
            afterPractice = done;
            modeBeforePractice = mode;
            questions = built;
            questionIndex = 0;
            score = 0;
            shownScore = 0f;
            streak = 0;
            correctCount = 0;
            questionSeconds = SecondsFor((Continent)0);

            ShowPanel(gameplayPanel);
            quitButton.gameObject.SetActive(false); // The coach box has Skip.
            continentText.text = "Practice";
            tutorial.Open(EndPractice);

            ShowPracticeQuestion();
            SetAnswersOpen(false);
            tutorial.Say("How to play",
                "This is the game screen.\n\nThe top shows the question number, your score and " +
                "your streak.\n\nLet's play 3 practice questions.",
                "Next", () =>
                {
                    SetAnswersOpen(true);
                    ExplainQuestion();
                });
        }

        // Falls back to a random question if countries.json no longer has these names.
        private QuizQuestion PracticeQuestion(string[] names)
        {
            var question = new QuizQuestion();
            foreach (string name in names)
            {
                CountryData country = loader.GetStage(Continent.WorldMix).countries
                    .Find(c => c.countryName == name);
                if (country != null) question.options.Add(country);
            }

            if (question.options.Count < names.Length)
            {
                List<QuizQuestion> random = loader.BuildQuiz(Continent.WorldMix, 1);
                return random.Count > 0 ? random[0] : null;
            }

            question.correct = question.options[0];
            // Move the right answer away from the first button.
            question.options.RemoveAt(0);
            question.options.Insert(UnityEngine.Random.Range(1, 4), question.correct);
            return question;
        }

        private void ShowPracticeQuestion()
        {
            mode = PracticeSet[questionIndex].mode; // Restored when the practice ends.
            ShowQuestion();
        }

        private void SetAnswersOpen(bool open)
        {
            awaitingAnswer = open;
            foreach (AnswerButtonUI ui in answerButtons) ui.button.interactable = open;
        }

        private void ExplainQuestion()
        {
            string name = questions[questionIndex].correct.countryName;
            switch (mode)
            {
                case GameMode.GuessFlag:
                    tutorial.Say("1. Guess the Flag",
                        $"Read the country name in the middle.\n\n<b>Click the flag of {name}.</b>");
                    break;
                case GameMode.GuessCountry:
                    tutorial.Say("2. Guess the Country",
                        "Now a flag is shown.\n\n<b>Click its country</b>, or press keys " +
                        "<b>1</b> to <b>4</b>\n(top left, top right, bottom left, bottom right).");
                    break;
                default:
                    tutorial.Say("3. Guess the Capital",
                        "The bar at the top is your time. A fast answer earns a bonus.\n\n" +
                        $"<b>Click the capital of {name}</b> before the bar is empty.");
                    break;
            }
        }

        private void ReviewAnswer(bool isCorrect, bool timedOut)
        {
            string result;
            if (isCorrect)
            {
                result = "The button turned <color=#4CD964>green</color> and you scored points. " +
                         "Right answers in a row raise your streak multiplier.";
            }
            else
            {
                result = (timedOut ? "Time ran out. " : "Your pick turned <color=#FF6259>red</color>. ") +
                         "The <color=#4CD964>green</color> button is the right answer. " +
                         "A miss resets your streak.";
            }

            tutorial.Say(isCorrect ? "Correct!" : "Not quite", result, "Next", NextPracticeStep);
        }

        private void NextPracticeStep()
        {
            questionIndex++;
            if (questionIndex < questions.Count)
            {
                ShowPracticeQuestion();
                ExplainQuestion();
                return;
            }

            questionIndex = questions.Count - 1;
            tutorial.Say("You're ready!",
                "Click a mode, then pick a level. <b>Globe Challenge</b> starts at once.\n\n" +
                "50% right = 1 star and opens the next level. 70% = 2 stars, 90% = 3.\n\n" +
                "Speaker icon: volume. <b>Esc</b>: back.",
                "Start playing", EndPractice);
        }

        // Also used by Skip and Esc.
        private void EndPractice()
        {
            StopAllCoroutines();
            practice = false;
            awaitingAnswer = false;
            mode = modeBeforePractice;
            timerFill.parent.localScale = UnityEngine.Vector3.one;
            quitButton.gameObject.SetActive(true);
            tutorial.gameObject.SetActive(false);
            afterPractice();
        }
    }
}
