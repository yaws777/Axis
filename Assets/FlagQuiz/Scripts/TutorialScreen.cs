using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlagQuiz
{
    /// <summary>
    /// Coach box shown beside the game board during the practice game.
    /// The steps themselves are in GameManager.Tutorial.cs.
    /// </summary>
    public class TutorialScreen : MonoBehaviour
    {
        public TMP_Text titleText;
        public TMP_Text bodyText;
        public Button nextButton;
        public TMP_Text nextLabel;
        public Button skipButton;

        private Action onNext;
        private Action onSkip;
        private bool wired;

        public void Open(Action skip)
        {
            Wire();
            onSkip = skip;
            gameObject.SetActive(true);
        }

        /// <summary>Shows a message. With no button text, the player must act on the board.</summary>
        public void Say(string title, string body, string buttonText = null, Action next = null)
        {
            titleText.text = title;
            bodyText.text = body;
            onNext = next;
            nextButton.gameObject.SetActive(buttonText != null);
            nextLabel.text = buttonText ?? "";
        }

        public void Skip() => onSkip?.Invoke();

        private void Wire()
        {
            if (wired) return;
            wired = true;

            nextButton.onClick.AddListener(() => { Click(); onNext?.Invoke(); });
            skipButton.onClick.AddListener(() => { Click(); Skip(); });
        }

        private static void Click()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }
    }
}
