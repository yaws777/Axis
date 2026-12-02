using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlagQuiz
{
    /// <summary>Sound settings window. The game is paused while it is open.</summary>
    public class SettingsMenu : MonoBehaviour
    {
        public Button openButton;
        public Image openIcon; // Speaker picture on the open button.
        public Button closeButton;
        public GameObject overlay;
        public Slider musicSlider;
        public Slider sfxSlider;
        public TMP_Text musicLabel;
        public TMP_Text sfxLabel;

        private float nextPreviewTime;

        public bool IsOpen => overlay.activeSelf;

        private void Start()
        {
            overlay.SetActive(false);

            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                musicSlider.SetValueWithoutNotify(audio.MusicVolume);
                sfxSlider.SetValueWithoutNotify(audio.SfxVolume);
            }
            RefreshLabels();

            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }

        private void OnDestroy() => Time.timeScale = 1f;

        public void Open()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
            overlay.SetActive(true);
            Time.timeScale = 0f; // Stops the question timer.
        }

        public void Close()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
            overlay.SetActive(false);
            Time.timeScale = 1f;
            PlayerPrefs.Save();
        }

        private void OnMusicChanged(float value)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(value);
            RefreshLabels();
        }

        private void OnSfxChanged(float value)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                audio.SetSfxVolume(value);
                // A sample click, so the new level can be heard. Throttled while dragging.
                if (Time.unscaledTime >= nextPreviewTime)
                {
                    audio.PlayClick();
                    nextPreviewTime = Time.unscaledTime + 0.15f;
                }
            }
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            // Crossed-out speaker when both volumes are zero.
            bool muted = musicSlider.value <= 0f && sfxSlider.value <= 0f;
            openIcon.sprite = muted ? QuizSprites.SpeakerMuted : QuizSprites.Speaker;

            musicLabel.text = $"Music  {Mathf.RoundToInt(musicSlider.value * 100f)}%";
            sfxLabel.text = $"Sound effects  {Mathf.RoundToInt(sfxSlider.value * 100f)}%";
        }
    }
}
