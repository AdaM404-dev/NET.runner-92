using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NetRunner.Core;
using NetRunner.Menu;
using NetRunner.Player;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace NetRunner.Diagnostics
{
    /// <summary>
    /// Measures five stationary views of the hospital in a standalone player,
    /// with the features that <see cref="RenderFeatureSwitch"/> switches off
    /// for the run (<c>-net92-without</c>, <c>-net92-upscaler</c>). With
    /// <c>-net92-screenshots</c> it saves a picture of each view next to the
    /// results, for comparing how a change looks. It runs without a frame
    /// limit unless <c>-net92-frame-limit 30</c> gives one; each view's
    /// <c>GpuBusyPct</c> then shows how busy the graphics card stays at that
    /// limit, as Task Manager would (#36 round 4). <c>CpuMainMs</c> and
    /// <c>CpuRenderMs</c> are the processor's active work per frame on the
    /// main and render threads, without the time either waits for the frame
    /// limit, VSync or the other thread (Unity's frame timing counters).
    /// </summary>
    public sealed class PerformanceCapture : MonoBehaviour
    {
        // The processor's work per frame in one view, written as "main;render" in ms.
        private sealed class ProcessorTimes
        {
            public List<double> Main { get; } = new List<double>();

            public List<double> Render { get; } = new List<double>();

            public override string ToString()
            {
                return FormattableString.Invariant($"{MeanOrNotMeasured(Main):F2};{MeanOrNotMeasured(Render):F2}");
            }

            private static double MeanOrNotMeasured(List<double> times)
            {
                return times.Count == 0 ? NotMeasured : SampleStatistics.Mean(times);
            }
        }

        private const string BenchmarkOption = "-net92-benchmark";
        private const string OutputOption = "-net92-output";
        private const string ScreenshotsOption = "-net92-screenshots";
        private const string FrameLimitOption = "-net92-frame-limit";
        private const string DefaultFile = "performance.csv";
        private const int FailedExitCode = 2;
        private const int Uncapped = -1;
        private const int TargetDepth = 24;
        private const double MillisecondsPerSecond = 1000.0;
        private const double Percentile = .95;
        private const float WindowRenderTimeout = 2f;
        private const float FirstWarmupSeconds = 8f;
        private const float WarmupSeconds = 5f;
        private const float SampleSeconds = 4.5f;
        private const string PausedLabel = "Paused";
        private const int NotMeasured = -1;

        private static readonly (string Label, Vector3 Position, float Yaw)[] Zones =
        {
            ("South checkpoint", new Vector3(0f, .05f, -36.4f), 0f),
            ("Reception", new Vector3(-1f, .05f, -13.4f), 337f),
            ("Ward", new Vector3(-24f, 4.24f, 0f), 90f),
            ("Surgery", new Vector3(7f, 8.44f, 0f), 270f),
            ("Research", new Vector3(6f, 12.64f, 0f), 90f)
        };

        private Camera eyes;
        private int frameLimit = Uncapped;
        private int renderedFrames;
        private RenderTexture target;
        private RenderPipeline.StandardRequest renderRequest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Attach()
        {
            if (!LaunchArguments.Has(Environment.GetCommandLineArgs(), BenchmarkOption))
            {
                return;
            }

            // The game pauses in the background; an unattended benchmark must not.
            Application.runInBackground = true;
            var host = new GameObject("Transient performance capture");
            DontDestroyOnLoad(host);
            host.AddComponent<PerformanceCapture>();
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
            var player = FindAnyObjectByType<FirstPersonController>();
            if (!player || !player.Eyes || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Fail("The hospital needs a player camera and an active graphics device.");
                yield break;
            }

            player.PauseInput(true);
            player.CaptureCursor(false);
            eyes = player.Eyes;
            frameLimit = LaunchArguments.PositiveCountAfter(Environment.GetCommandLineArgs(), FrameLimitOption) ?? Uncapped;
            string switches = RenderFeatureSwitch.ApplyFromLaunchOptions(eyes);
            RenderPipelineManager.endCameraRendering += CountCameraRender;
            HoldPacing();
            float deadline = Time.realtimeSinceStartup + WindowRenderTimeout;
            while (renderedFrames == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            // A hidden window can keep running game updates without rendering.
            if (renderedFrames == 0 && !SetUpOffscreenRender())
            {
                Fail("The hospital camera did not render, and its pipeline cannot render offscreen.");
                yield break;
            }

            string mode = renderRequest == null ? "Window" : "Offscreen";
            int width = target ? target.width : Screen.width;
            int height = target ? target.height : Screen.height;
            string quality = QualitySettings.names[QualitySettings.GetQualityLevel()];
            string limit = frameLimit == Uncapped ? "none" : frameLimit.ToString(CultureInfo.InvariantCulture);
            var results = new List<string>
            {
                $"{SystemInfo.graphicsDeviceName}; {SystemInfo.graphicsDeviceType}; {width}x{height}; {quality}; {mode}; {switches}; limit: {limit}",
                "Zone;Samples;AvgFPS;P95FrameMs;P95GPUms;MeanDrawCalls;MeanTriangles;GpuBusyPct;CpuMainMs;CpuRenderMs"
            };
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var timings = new FrameTiming[1];

            for (int i = 0; i < Zones.Length; i++)
            {
                var (label, position, yaw) = Zones[i];
                player.Warp(position, Quaternion.Euler(0f, yaw, 0f));
                Physics.SyncTransforms();
                float warmUntil = Time.realtimeSinceStartup + (i == 0 ? FirstWarmupSeconds : WarmupSeconds);
                while (Time.realtimeSinceStartup < warmUntil)
                {
                    HoldPacing();
                    RenderOffscreen();
                    yield return null;
                }

                var frame = new List<double>();
                var gpu = new List<double>();
                var cpu = new ProcessorTimes();
                var draw = new List<double>();
                var tris = new List<double>();
                float start = Time.realtimeSinceStartup;
                float end = start + SampleSeconds;
                while (Time.realtimeSinceStartup < end)
                {
                    int before = renderedFrames;
                    HoldPacing();
                    FrameTimingManager.CaptureFrameTimings();
                    RenderOffscreen();
                    yield return null;
                    if (renderedFrames == before)
                    {
                        continue;
                    }

                    frame.Add(Time.unscaledDeltaTime * MillisecondsPerSecond);
                    if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
                    {
                        AddTimes(timings[0], gpu, cpu);
                    }

                    if (draws.Valid && draws.LastValue > 0)
                    {
                        draw.Add(draws.LastValue);
                    }

                    if (triangles.Valid && triangles.LastValue > 0)
                    {
                        tris.Add(triangles.LastValue);
                    }
                }

                if (frame.Count == 0)
                {
                    Fail($"The hospital camera produced no rendered frames in {label}.");
                    yield break;
                }

                double busy = GpuBusyPercent(gpu, frame.Count, Time.realtimeSinceStartup - start);
                results.Add(FormattableString.Invariant(
                    $"{label};{frame.Count};{MillisecondsPerSecond / SampleStatistics.Mean(frame):F1};{SampleStatistics.Percentile(frame, Percentile):F2};{SampleStatistics.Percentile(gpu, Percentile):F2};{SampleStatistics.Mean(draw):F0};{SampleStatistics.Mean(tris):F0};{busy:F1};{cpu}"));
                if (renderRequest == null && LaunchArguments.Has(Environment.GetCommandLineArgs(), ScreenshotsOption))
                {
                    // Taken at the end of this frame, before the next view moves the player.
                    ScreenCapture.CaptureScreenshot(PicturePath(label));
                    yield return null;
                }
            }

            // Offscreen runs draw the camera by request, which a frozen view would stop.
            if (renderRequest == null)
            {
                yield return MeasurePaused(results);
            }

            WriteResults(results);
        }

        private void OnDestroy()
        {
            RenderPipelineManager.endCameraRendering -= CountCameraRender;
            if (target)
            {
                target.Release();
                Destroy(target);
            }
        }

        // The pause menu's frozen frame at the last view (#36, round 3). The player
        // camera is off then, so every frame counts, not only the camera's.
        private IEnumerator MeasurePaused(List<string> results)
        {
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            var view = new GameObject("Benchmark paused view").AddComponent<PausedView>();
            view.Configure(eyes, panel);
            view.Freeze();
            float warmUntil = Time.realtimeSinceStartup + WarmupSeconds;
            while (Time.realtimeSinceStartup < warmUntil)
            {
                HoldPacing();
                yield return null;
            }

            var frame = new List<double>();
            var gpu = new List<double>();
            var cpu = new ProcessorTimes();
            var timings = new FrameTiming[1];
            float start = Time.realtimeSinceStartup;
            float end = start + SampleSeconds;
            while (Time.realtimeSinceStartup < end)
            {
                HoldPacing();
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                frame.Add(Time.unscaledDeltaTime * MillisecondsPerSecond);
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
                {
                    AddTimes(timings[0], gpu, cpu);
                }
            }

            double busy = GpuBusyPercent(gpu, frame.Count, Time.realtimeSinceStartup - start);
            view.Thaw();
            Destroy(view.gameObject);
            Destroy(panel);
            results.Add(FormattableString.Invariant(
                $"{PausedLabel};{frame.Count};{MillisecondsPerSecond / SampleStatistics.Mean(frame):F1};{SampleStatistics.Percentile(frame, Percentile):F2};{SampleStatistics.Percentile(gpu, Percentile):F2};{NotMeasured};{NotMeasured};{busy:F1};{cpu}"));
        }

        private void CountCameraRender(ScriptableRenderContext context, Camera camera)
        {
            if (camera == eyes)
            {
                renderedFrames++;
            }
        }

        private bool SetUpOffscreenRender()
        {
            target = new RenderTexture(Screen.width, Screen.height, TargetDepth, RenderTextureFormat.ARGB32)
            {
                name = "Hospital benchmark",
                useDynamicScale = true,
            };
            renderRequest = new RenderPipeline.StandardRequest { destination = target };
            if (!RenderPipeline.SupportsRenderRequest(eyes, renderRequest) || !target.Create())
            {
                return false;
            }

            eyes.enabled = false;
            return true;
        }

        private void RenderOffscreen()
        {
            if (renderRequest != null)
            {
                RenderPipeline.SubmitRenderRequest(eyes, renderRequest);
            }
        }

        // No VSync and the run's frame limit: none unless -net92-frame-limit gives one.
        private void HoldPacing()
        {
            // A display refresh change can cause PreferencesRuntime to reapply pacing.
            if (QualitySettings.vSyncCount != 0)
            {
                QualitySettings.vSyncCount = 0;
            }

            if (Application.targetFrameRate != frameLimit)
            {
                Application.targetFrameRate = frameLimit;
            }
        }

        // A counter the platform does not report stays at 0 and is left out.
        private static void AddTimes(FrameTiming timing, List<double> gpu, ProcessorTimes cpu)
        {
            if (timing.gpuFrameTime > 0)
            {
                gpu.Add(timing.gpuFrameTime);
            }

            if (timing.cpuMainThreadFrameTime > 0)
            {
                cpu.Main.Add(timing.cpuMainThreadFrameTime);
            }

            if (timing.cpuRenderThreadFrameTime > 0)
            {
                cpu.Render.Add(timing.cpuRenderThreadFrameTime);
            }
        }

        // Frames without a GPU timing count at the mean of those with one.
        private static double GpuBusyPercent(List<double> gpu, int frames, double seconds)
        {
            return gpu.Count == 0 ? NotMeasured : GpuLoad.BusyPercent(SampleStatistics.Mean(gpu) * frames, seconds);
        }

        // Beside the results file: views-low.csv gives views-low-Reception.png.
        private static string PicturePath(string label)
        {
            string results = Path.GetFullPath(ResultsPath());
            string folder = Path.GetDirectoryName(results);
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(results)}-{label.Replace(' ', '-')}.png");
        }

        private static string ResultsPath()
        {
            return LaunchArguments.ValueAfter(Environment.GetCommandLineArgs(), OutputOption)
                ?? Path.Combine(Application.persistentDataPath, DefaultFile);
        }

        private static void WriteResults(List<string> results)
        {
            string path = ResultsPath();
            try
            {
                path = Path.GetFullPath(path);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(path, results);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                Fail($"Could not write the CSV to '{path}': {error.Message}");
                return;
            }

            Debug.Log("NET92 BENCHMARK COMPLETE | " + path);
            Application.Quit();
        }

        private static void Fail(string message)
        {
            Debug.LogError("NET92 BENCHMARK FAILED | " + message);
            Application.Quit(FailedExitCode);
        }
    }
}

