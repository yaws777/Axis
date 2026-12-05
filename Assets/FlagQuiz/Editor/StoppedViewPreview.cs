using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FlagQuiz.EditorTools
{
    /// <summary>
    /// The game's look is built when it runs, so the stopped Game view would show the plain
    /// saved scene. This takes a picture of the title screen on every Play and shows it over
    /// the scene while the game is stopped. Nothing is saved in the scene or put in builds.
    /// Turn it off to edit the title screen: Tools > Flag Quiz > Show Latest Look When Stopped.
    /// </summary>
    [InitializeOnLoad]
    public static class StoppedViewPreview
    {
        private const string MenuPath = "Tools/Flag Quiz/Show Latest Look When Stopped";
        private const string OnKey = "FlagQuiz.StoppedViewPreview";
        private const string ScenePath = "Assets/FlagQuiz/FlagQuiz.unity";
        private const string PicturePath = "Library/FlagQuizTitle.png"; // Not part of the project.
        private const string ObjectName = "FlagQuizStoppedViewPreview";
        private const float SettleSeconds = 2f; // Lets the title screen finish appearing.

        private static float titleSince = -1f;
        private static bool captured;

        private static bool On => EditorPrefs.GetBool(OnKey, true);

        static StoppedViewPreview()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += CaptureTitle;
            EditorSceneManager.activeSceneChangedInEditMode += (before, after) => Refresh();
            AssemblyReloadEvents.beforeAssemblyReload += Remove;
            EditorApplication.delayCall += Refresh;
        }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            EditorPrefs.SetBool(OnKey, !On);
            Refresh();
        }

        [MenuItem(MenuPath, true)]
        private static bool ShowToggleState()
        {
            Menu.SetChecked(MenuPath, On);
            return true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
            {
                Remove(); // The running game must not be covered.
                titleSince = -1f;
                captured = false;
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                Refresh();
            }
        }

        // One picture per Play, as soon as the title screen has settled.
        private static void CaptureTitle()
        {
            if (captured || !EditorApplication.isPlaying) return;

            var game = Object.FindAnyObjectByType<GameManager>();
            bool onTitle = game != null && game.titlePanel.activeInHierarchy &&
                           Object.FindAnyObjectByType<CreditsScreen>() == null &&
                           (game.settings == null || !game.settings.IsOpen);
            if (!onTitle)
            {
                titleSince = -1f;
                return;
            }

            if (titleSince < 0f) titleSince = Time.realtimeSinceStartup;
            if (Time.realtimeSinceStartup - titleSince < SettleSeconds) return;

            ScreenCapture.CaptureScreenshot(Path.GetFullPath(PicturePath));
            captured = true;
        }

        private static void Refresh()
        {
            Remove();
            if (!On || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != ScenePath || !File.Exists(PicturePath)) return;

            var picture = new Texture2D(2, 2) { hideFlags = HideFlags.HideAndDontSave };
            picture.LoadImage(File.ReadAllBytes(PicturePath));

            var cover = new GameObject(ObjectName, typeof(Canvas))
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            var canvas = cover.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue; // Over the saved scene.

            var child = new GameObject("Picture", typeof(RawImage), typeof(AspectRatioFitter))
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            child.transform.SetParent(cover.transform, false);
            child.GetComponent<RawImage>().texture = picture;
            var fitter = child.GetComponent<AspectRatioFitter>();
            fitter.aspectRatio = (float)picture.width / picture.height;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

            EditorApplication.QueuePlayerLoopUpdate();
        }

        private static void Remove()
        {
            // Hidden objects survive script reloads, so look for them instead of keeping one.
            foreach (Canvas canvas in Resources.FindObjectsOfTypeAll<Canvas>())
            {
                if (canvas == null || canvas.name != ObjectName) continue;

                var image = canvas.GetComponentInChildren<RawImage>(true);
                if (image != null && image.texture != null) Object.DestroyImmediate(image.texture);
                Object.DestroyImmediate(canvas.gameObject);
            }
            EditorApplication.QueuePlayerLoopUpdate();
        }
    }
}
