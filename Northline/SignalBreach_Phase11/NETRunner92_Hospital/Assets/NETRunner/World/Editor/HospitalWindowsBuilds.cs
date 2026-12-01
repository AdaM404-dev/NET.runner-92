using System;
using System.IO;
using NetRunner.Menu.Editor;
using NetRunner.SceneBuilding.Editor;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace NetRunner.World.Editor
{
    /// <summary>
    /// The Windows builds of the Phase 11 hospital, into <c>../Builds/</c>
    /// next to this project: the development builds Northline's phases used,
    /// each after its own installation step, the release build that
    /// starts in the main menu, and its Direct3D 12 comparison build (#97).
    /// </summary>
    public static class HospitalWindowsBuilds
    {
        private const string Folder = "../Builds/";
        private const string Executable = "/NETRunner92_Hospital.exe";
        private const string MenuPhase = "Phase_11_Frame_Pacing";
        private const string FontLicence = HospitalAssets.Ui + "/RobotoMono-LICENSE.txt";
        private const string FontLicenceFile = "RobotoMono-LICENSE.txt";
        private const string Direct3D12Phase = "Phase_11_Direct3D12";

        // Direct3D 11 first, so the comparison build starts like the normal one;
        // -force-d3d12 picks the second.
        private static readonly GraphicsDeviceType[] ComparisonApis = { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12 };

        /// <summary>Builds the scene as it is (Phase 05, optimised).</summary>
        public static void Optimized()
        {
            Build("Phase_05_Optimized");
        }

        /// <summary>Optimises the scene, then builds it (Phase 05, traversal).</summary>
        public static void Traversal()
        {
            HospitalOptimization.Optimize();
            Build("Phase_05_Traversal");
        }

        /// <summary>Installs the hospital's systems, then builds (Phase 05, interactive).</summary>
        public static void Interactive()
        {
            HospitalSystemsBuilder.Install();
            Build("Phase_05_Interactive");
        }

        /// <summary>Installs LATCH-07, then builds (Phase 06).</summary>
        public static void Latch07()
        {
            HospitalLatchInstaller.Install();
            Build("Phase_06_Latch07");
        }

        /// <summary>Installs the CCTV, then builds (Phase 07).</summary>
        public static void Cctv()
        {
            HospitalCctvInstaller.Install();
            Build("Phase_07_CCTV");
        }

        /// <summary>Builds the scene with its HUD as it is (Phase 08).</summary>
        public static void Hud()
        {
            Build("Phase_08_HUD_Reference");
        }

        /// <summary>
        /// Builds the release game: the studio intro, the main menu, then the
        /// hospital, creating the menu scene when it is missing, with the
        /// interface font's licence.
        /// </summary>
        [MenuItem("NET.runner-92/Main Menu/Build Windows player")]
        public static void MainMenu()
        {
            BuildRelease(MenuPhase);
        }

        /// <summary>
        /// Builds the release game for the Direct3D 12 comparison (#97 step 1)
        /// into <c>../Builds/Phase_11_Direct3D12/</c>. The player carries
        /// Direct3D 11 and 12: it starts on Direct3D 11 like the normal build,
        /// and on Direct3D 12 with <c>-force-d3d12</c>, where HDRP has hardware
        /// dynamic resolution and so STP on Low and Medium. The project's own
        /// API list (Direct3D 11 only) is restored afterwards, so the project
        /// settings do not change. Runs headless with
        /// <c>-executeMethod NetRunner.World.Editor.HospitalWindowsBuilds.MainMenuWithDirect3D12</c>.
        /// </summary>
        [MenuItem("NET.runner-92/Main Menu/Build Windows player (Direct3D 11 and 12 comparison)")]
        public static void MainMenuWithDirect3D12()
        {
            GraphicsDeviceType[] apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
            bool automatic = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64);
            try
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, ComparisonApis);
                BuildRelease(Direct3D12Phase);
            }
            finally
            {
                PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, apis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, automatic);
            }
        }

        private static void BuildRelease(string phase)
        {
            if (!File.Exists(HospitalAssets.MainMenuPath))
            {
                MainMenuBuilder.Create();
            }

            string file = Build(phase, SceneParts.StartOrder(), BuildOptions.None);
            File.Copy(FontLicence, Path.Combine(Path.GetDirectoryName(file), FontLicenceFile), true);
        }

        private static string Build(string phase, string[] scenes = null, BuildOptions options = BuildOptions.Development)
        {
            PlayerSettings.enableFrameTimingStats = true;
            string file = Path.GetFullPath(Folder + phase + Executable);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            BuildReport result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes ?? new[] { HospitalAssets.ScenePath },
                locationPathName = file,
                target = BuildTarget.StandaloneWindows64,
                options = options,
            });
            if (result.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(result.summary.result.ToString());
            }

            Debug.Log("NET92 WINDOWS BUILD | " + file + " | " + result.summary.totalSize);
            return file;
        }
    }
}
