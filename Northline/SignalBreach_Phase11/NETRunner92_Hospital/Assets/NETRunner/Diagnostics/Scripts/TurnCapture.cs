using System;
using System.Collections;
using System.IO;
using NetRunner.Core;
using NetRunner.Menu;
using NetRunner.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NetRunner.Diagnostics
{
    /// <summary>
    /// The smearing check (#36, 2026-11-29), started with
    /// <c>-net92-turn-check</c> in a standalone player. In each of the
    /// benchmark's five views it turns the camera steadily into the view and
    /// saves the frame that arrives while still turning
    /// (<c>Reception-turning.png</c>), then stands still at the same heading
    /// until the temporal upscaler or antialiasing has settled and saves that
    /// frame (<c>Reception-still.png</c>). Where the two differ, the turn
    /// smeared the picture. Every frame turns the same angle at a 60 FPS
    /// limit, so runs of two builds can be compared. Pictures go to the
    /// folder named by <c>-net92-output</c>; the quality comes from
    /// <c>-net92-quality</c>, as for the benchmark.
    /// </summary>
    public sealed class TurnCapture : MonoBehaviour
    {
        private const string TurnCheckOption = "-net92-turn-check";
        private const string OutputOption = "-net92-output";
        private const string DefaultFolder = "turn-check";
        private const int FailedExitCode = 2;
        private const int FrameLimit = 60;
        private const float FirstWarmupSeconds = 8f;
        private const float WarmupSeconds = 3f;

        // A brisk mouse turn: 60 degrees in half a second, 2 degrees a frame.
        private const float SweepDegrees = 60f;
        private const float DegreesPerSecond = 120f;

        // Long enough for STP's and TAA's history to settle on a still view.
        private const int StillFrames = 120;

        private FirstPersonController player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Attach()
        {
            if (!LaunchArguments.Has(Environment.GetCommandLineArgs(), TurnCheckOption))
            {
                return;
            }

            // The game pauses in the background; an unattended check must not.
            Application.runInBackground = true;
            var host = new GameObject("Transient turn capture");
            DontDestroyOnLoad(host);
            host.AddComponent<TurnCapture>();
        }

        private IEnumerator Start()
        {
            if (SceneManager.GetActiveScene().name != HospitalRun.HospitalScene)
            {
                if (!Application.CanStreamedLevelBeLoaded(HospitalRun.HospitalScene))
                {
                    Fail($"Scene '{HospitalRun.HospitalScene}' is missing from the build.");
                    yield break;
                }

                yield return SceneManager.LoadSceneAsync(HospitalRun.HospitalScene, LoadSceneMode.Single);
            }

            // PreferencesRuntime applies the scene's quality and pacing on its first frame.
            yield return null;
            yield return null;
            player = FindAnyObjectByType<FirstPersonController>();
            if (!player || !player.Eyes || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Fail("The hospital needs a player camera and an active graphics device.");
                yield break;
            }

            player.PauseInput(true);
            player.CaptureCursor(false);
            string folder;
            try
            {
                folder = Path.GetFullPath(LaunchArguments.ValueAfter(Environment.GetCommandLineArgs(), OutputOption)
                    ?? Path.Combine(Application.persistentDataPath, DefaultFolder));
                Directory.CreateDirectory(folder);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                Fail($"Could not create the picture folder: {error.Message}");
                yield break;
            }

            for (int i = 0; i < BenchmarkViews.All.Length; i++)
            {
                var (label, position, yaw) = BenchmarkViews.All[i];
                float start = yaw - SweepDegrees;
                yield return Hold(position, start, i == 0 ? FirstWarmupSeconds : WarmupSeconds);

                // Turn frame by frame; the frame that reaches the view's heading is the one saved.
                for (int frame = 1; ; frame++)
                {
                    float heading = (float)TurnSweep.Yaw(start, yaw, DegreesPerSecond, (double)frame / FrameLimit);
                    Face(position, heading);
                    if (Mathf.Approximately(heading, yaw))
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(folder, PictureName(label, "turning")));
                        yield return null;
                        break;
                    }

                    yield return null;
                }

                for (int frame = 0; frame < StillFrames; frame++)
                {
                    Face(position, yaw);
                    yield return null;
                }

                Face(position, yaw);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, PictureName(label, "still")));
                yield return null;
            }

            yield return null;
            Debug.Log("NET92 TURN CHECK COMPLETE | " + folder);
            Application.Quit();
        }

        // Stands at the view's position facing the heading for a while, so the
        // first turn starts from a settled picture.
        private IEnumerator Hold(Vector3 position, float heading, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
            {
                Face(position, heading);
                yield return null;
            }
        }

        // Places the player every frame, so nothing else (gravity, the
        // controller) moves the camera between the turning and the still frame.
        private void Face(Vector3 position, float heading)
        {
            HoldPacing();
            player.Warp(position, Quaternion.Euler(0f, heading, 0f));
            Physics.SyncTransforms();
        }

        // No VSync and a fixed limit, so every frame turns the same angle.
        private static void HoldPacing()
        {
            if (QualitySettings.vSyncCount != 0)
            {
                QualitySettings.vSyncCount = 0;
            }

            if (Application.targetFrameRate != FrameLimit)
            {
                Application.targetFrameRate = FrameLimit;
            }
        }

        private static string PictureName(string label, string moment)
        {
            return $"{label.Replace(' ', '-')}-{moment}.png";
        }

        private static void Fail(string message)
        {
            Debug.LogError("NET92 TURN CHECK FAILED | " + message);
            Application.Quit(FailedExitCode);
        }
    }
}
