using UnityEngine;

namespace FlagQuiz
{
    /// <summary>
    /// Music and sound effect singleton with saved volumes.
    /// Empty clip fields are filled with sounds made in code.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const string MusicKey = "GeoMaster.MusicVolume";
        private const string SfxKey = "GeoMaster.SfxVolume";

        [Header("Optional: drag your own clips here")]
        public AudioClip buttonClick;
        public AudioClip correct;
        public AudioClip wrong;
        public AudioClip stageClear;
        public AudioClip music;

        [Header("Volumes on first launch")]
        [Range(0f, 1f)] public float defaultMusicVolume = 0.5f;
        [Range(0f, 1f)] public float defaultSfxVolume = 0.8f;

        public float MusicVolume { get; private set; }
        public float SfxVolume { get; private set; }

        private AudioSource sfxSource;
        private AudioSource musicSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            sfxSource = GetComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            if (buttonClick == null) buttonClick = SynthSounds.Click();
            if (correct == null) correct = SynthSounds.Correct();
            if (wrong == null) wrong = SynthSounds.Wrong();
            if (stageClear == null) stageClear = SynthSounds.StageClear();
            if (music == null) music = SynthSounds.Music();

            MusicVolume = PlayerPrefs.GetFloat(MusicKey, defaultMusicVolume);
            SfxVolume = PlayerPrefs.GetFloat(SfxKey, defaultSfxVolume);

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.clip = music;
            musicSource.loop = true;
            musicSource.volume = MusicVolume;
            musicSource.Play();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            if (musicSource != null) musicSource.volume = MusicVolume;
            PlayerPrefs.SetFloat(MusicKey, MusicVolume);
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxKey, SfxVolume);
        }

        public void PlayClick() => Play(buttonClick);
        public void PlayCorrect() => Play(correct);
        public void PlayWrong() => Play(wrong);
        public void PlayStageClear() => Play(stageClear);

        private void Play(AudioClip clip)
        {
            if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip, SfxVolume);
        }
    }
}
