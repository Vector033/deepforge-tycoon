using System;
using System.IO;
using System.Linq;
using DeepCore.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DeepCore.Editor
{
    /// <summary>
    /// Phase D Editor utilities: GameView 1920x1080 enforcement, machine palette/render audit,
    /// multi-panel HCI screenshot composition (Shot 15 & Shot 16), and Windows/WebGL builds.
    /// </summary>
    public static class DeepCorePhaseDTools
    {
        public static string BuildWindowsStandalone()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play Mode before building.");

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string repoRoot = Directory.GetParent(projectRoot).FullName;
            string outDir = Path.Combine(repoRoot, "Builds", "Windows");
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "DeepCoreTycoon.exe");

            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;
            long sizeBytes = File.Exists(exePath) ? new FileInfo(exePath).Length : 0;
            return $"Result={summary.result}, Errors={summary.totalErrors}, Warnings={summary.totalWarnings}, Exe={exePath}, Size={sizeBytes} bytes, Time={summary.totalTime.TotalSeconds:F1}s";
        }

        public static string BuildWebGLIfSupported()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play Mode before building.");

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                return "WebGL module not installed/supported.";

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string repoRoot = Directory.GetParent(projectRoot).FullName;
            string outDir = Path.Combine(repoRoot, "Builds", "WebGL");
            Directory.CreateDirectory(outDir);

            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;
            bool indexExists = File.Exists(Path.Combine(outDir, "index.html"));
            return $"Result={summary.result}, Errors={summary.totalErrors}, Warnings={summary.totalWarnings}, Dir={outDir}, IndexExists={indexExists}, Time={summary.totalTime.TotalSeconds:F1}s";
        }

        /// <summary>
        /// Composites 2 or 3 full 16:9 captures cleanly inside a 1920x1080 canvas with zero HUD cropping.
        /// </summary>
        public static string ComposeHorizontalPanels(string[] inputPaths, string outputPath)
        {
            const int outW = 1920;
            const int outH = 1080;

            var outTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
            var bgPixels = new Color32[outW * outH];
            Color32 bgCol = (Color32)Palette.DarkInk;
            for (int i = 0; i < bgPixels.Length; i++) bgPixels[i] = bgCol;
            outTex.SetPixels32(bgPixels);

            if (inputPaths.Length == 2)
            {
                const int pw = 940;
                const int ph = 529;
                int y = (outH - ph) / 2;
                BlitScaled(outTex, inputPaths[0], 15, y, pw, ph);
                BlitScaled(outTex, inputPaths[1], 965, y, pw, ph);
            }
            else if (inputPaths.Length == 3)
            {
                const int pw = 930;
                const int ph = 523;
                BlitScaled(outTex, inputPaths[0], 20, 545, pw, ph);
                BlitScaled(outTex, inputPaths[1], 970, 545, pw, ph);
                BlitScaled(outTex, inputPaths[2], 495, 12, pw, ph);
            }

            outTex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            File.WriteAllBytes(outputPath, outTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(outTex);
            return $"Composed {inputPaths.Length} uncropped 16:9 panels -> {outputPath} ({outW}x{outH})";
        }

        private static void BlitScaled(Texture2D dst, string srcPath, int dstX, int dstY, int dstW, int dstH)
        {
            byte[] bytes = File.ReadAllBytes(srcPath);
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(bytes);

            var pixels = new Color[dstW * dstH];
            for (int y = 0; y < dstH; y++)
            {
                float v = y / (float)(dstH - 1);
                for (int x = 0; x < dstW; x++)
                {
                    float u = x / (float)(dstW - 1);
                    pixels[y * dstW + x] = src.GetPixelBilinear(u, v);
                }
            }
            dst.SetPixels(dstX, dstY, dstW, dstH, pixels);
            UnityEngine.Object.DestroyImmediate(src);
        }
    }
}
