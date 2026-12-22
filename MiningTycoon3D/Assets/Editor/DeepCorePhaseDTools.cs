using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DeepCore.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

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

        [MenuItem("DeepCore/Audit All 4 Scenes (Assets & URP)")]
        public static string AuditAll4Scenes()
        {
            string[] scenes = {
                "Assets/Scenes/01_MainMenu_Hub.unity",
                "Assets/Scenes/02_TrainingOutpost.unity",
                "Assets/Scenes/03_DeepCore_OpenWorld.unity",
                "Assets/Scenes/04_CoreSanctuary_Victory.unity"
            };
            int totalIssues = 0;
            var sb = new System.Text.StringBuilder();

            foreach (var path in scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int defMat = 0, nonUrp = 0, dupCols = 0, badCam = 0, volumes = 0;

                foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || m.name == "Default-Material") { defMat++; sb.AppendLine($"  [{scene.name}] Default-Material on {r.name}"); }
                        else if (m.shader == null || (!m.shader.name.Contains("Universal Render Pipeline") && !m.shader.name.Contains("TextMeshPro")))
                        {
                            nonUrp++;
                            sb.AppendLine($"  [{scene.name}] Non-URP shader '{m.shader?.name}' on {r.name}");
                        }
                    }
                }

                foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
                {
                    var cols = go.GetComponents<Collider>();
                    if (cols.Length > 1)
                    {
                        var sigs = new HashSet<string>();
                        foreach (var c in cols)
                        {
                            string sig = $"{c.GetType().Name}:{c.isTrigger}:{c.bounds.center}:{c.bounds.size}";
                            if (!sigs.Add(sig)) { dupCols++; sb.AppendLine($"  [{scene.name}] Duplicate collider on {go.name}"); }
                        }
                    }
                }

                foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
                {
                    var uac = cam.GetComponent<UniversalAdditionalCameraData>();
                    if (uac == null || !uac.renderPostProcessing) { badCam++; sb.AppendLine($"  [{scene.name}] renderPostProcessing=false on {cam.name}"); }
                }

                volumes = UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include).Length;
                if (volumes == 0) { badCam++; sb.AppendLine($"  [{scene.name}] Missing Global Volume"); }

                int issues = defMat + nonUrp + dupCols + badCam;
                totalIssues += issues;
                sb.AppendLine($"{scene.name}: DefMat={defMat}, NonURP={nonUrp}, DupCol={dupCols}, BadCam={badCam}, Volumes={volumes}");
            }

            return $"AuditTotalIssues={totalIssues}\n{sb}";
        }

        [MenuItem("DeepCore/Audit Zero Z-Fighting All 4 Scenes")]
        public static string AuditZeroZFightingAllScenes()
        {
            string[] scenes = {
                "Assets/Scenes/01_MainMenu_Hub.unity",
                "Assets/Scenes/02_TrainingOutpost.unity",
                "Assets/Scenes/03_DeepCore_OpenWorld.unity",
                "Assets/Scenes/04_CoreSanctuary_Victory.unity"
            };
            string[] keywords = {
                "Floor", "Wall", "Ceiling", "Ramp", "Rail", "PenFloor", "PenRail", "PenPost", "MagmaChannel",
                "Walkway", "CentralDais", "Conveyor", "Coupler", "Cliff", "Grass",
                "Pad", "Deck", "Alcove", "Pocket",
                "Bridge", "Lake", "Moat", "Fortress", "Ring", "Altar", "Steps", "Canopy", "Gate"
            };

            int totalCandidates = 0;
            var sb = new System.Text.StringBuilder();

            foreach (var path in scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var items = new List<(Renderer r, Bounds localBounds, string label)>();

                foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
                {
                    if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                    string parentName = mr.transform.parent != null ? mr.transform.parent.name : "";
                    bool match = keywords.Any(k => mr.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)
                        || parentName.StartsWith("EnergyPylon", StringComparison.OrdinalIgnoreCase)
                        || parentName.StartsWith("Machine_Conveyor", StringComparison.OrdinalIgnoreCase)
                        || parentName.StartsWith("Env_Cliff", StringComparison.OrdinalIgnoreCase);
                    if (!match)
                        continue;

                    var mf = mr.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    items.Add((mr, mf.sharedMesh.bounds, mr.name));
                }

                int sceneCandidates = 0;
                for (int i = 0; i < items.Count; i++)
                {
                    for (int j = i + 1; j < items.Count; j++)
                    {
                        var a = items[i];
                        var b = items[j];
                        if (a.r.transform.IsChildOf(b.r.transform) || b.r.transform.IsChildOf(a.r.transform))
                            continue;

                        // Fast broad-phase world AABB reject
                        Bounds wa = a.r.bounds;
                        Bounds wb = b.r.bounds;
                        wa.Expand(0.02f);
                        if (!wa.Intersects(wb)) continue;

                        if (HasCoplanarFaceOverlap(a.r.transform, a.localBounds, b.r.transform, b.localBounds, out string detail))
                        {
                            sceneCandidates++;
                            sb.AppendLine($"  [{scene.name}] {a.label} vs {b.label} ({detail})");
                        }
                    }
                }

                totalCandidates += sceneCandidates;
                sb.AppendLine($"{scene.name}: Checked={items.Count}, ZFightingCandidates={sceneCandidates}");
            }

            return $"ZFightingCandidates={totalCandidates}\n{sb}";
        }

        private static bool HasCoplanarFaceOverlap(Transform ta, Bounds la, Transform tb, Bounds lb, out string detail)
        {
            detail = "";
            Vector3[] axesA = { ta.right.normalized, ta.up.normalized, ta.forward.normalized };
            Vector3[] axesB = { tb.right.normalized, tb.up.normalized, tb.forward.normalized };

            Vector3 extA = Vector3.Scale(la.extents, AbsVec(ta.lossyScale));
            Vector3 extB = Vector3.Scale(lb.extents, AbsVec(tb.lossyScale));
            Vector3 centerA = ta.TransformPoint(la.center);
            Vector3 centerB = tb.TransformPoint(lb.center);

            for (int ax = 0; ax < 3; ax++)
            {
                Vector3 nA = axesA[ax];
                for (int bx = 0; bx < 3; bx++)
                {
                    Vector3 nB = axesB[bx];
                    float dot = Vector3.Dot(nA, nB);
                    if (Mathf.Abs(dot) < 0.995f) continue;

                    // Test same-direction normals (both + or both -) for true Z-fighting
                    for (int sA = -1; sA <= 1; sA += 2)
                    {
                        Vector3 faceNormalA = nA * sA;
                        Vector3 facePointA = centerA + faceNormalA * extA[ax];

                        for (int sB = -1; sB <= 1; sB += 2)
                        {
                            Vector3 faceNormalB = nB * sB;
                            if (Vector3.Dot(faceNormalA, faceNormalB) < 0.995f) continue;

                            Vector3 facePointB = centerB + faceNormalB * extB[bx];
                            float planeDelta = Mathf.Abs(Vector3.Dot(facePointB - facePointA, faceNormalA));
                            if (planeDelta >= 0.005f) continue;

                            // Project both face rectangles onto A's two tangent axes
                            int uIdx = (ax + 1) % 3;
                            int vIdx = (ax + 2) % 3;
                            Vector3 uAxis = axesA[uIdx];
                            Vector3 vAxis = axesA[vIdx];

                            float aU = extA[uIdx];
                            float aV = extA[vIdx];

                            int bUIdx = (bx + 1) % 3;
                            int bVIdx = (bx + 2) % 3;
                            float bU = Mathf.Abs(Vector3.Dot(axesB[bUIdx], uAxis)) * extB[bUIdx] + Mathf.Abs(Vector3.Dot(axesB[bVIdx], uAxis)) * extB[bVIdx];
                            float bV = Mathf.Abs(Vector3.Dot(axesB[bUIdx], vAxis)) * extB[bUIdx] + Mathf.Abs(Vector3.Dot(axesB[bVIdx], vAxis)) * extB[bVIdx];

                            float dU = Vector3.Dot(centerB - centerA, uAxis);
                            float dV = Vector3.Dot(centerB - centerA, vAxis);

                            float overlapU = Mathf.Min(aU, dU + bU) - Mathf.Max(-aU, dU - bU);
                            float overlapV = Mathf.Min(aV, dV + bV) - Mathf.Max(-aV, dV - bV);

                            if (overlapU > 0.01f && overlapV > 0.01f && (overlapU * overlapV) > 0.05f)
                            {
                                detail = $"delta={planeDelta:F4}m, area={overlapU * overlapV:F2}m2";
                                return true;
                            }
                        }
                    }
                }
            }
            return false;
        }

        private static Vector3 AbsVec(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        public static string AuditWalkabilityAndBarriers()
        {
            string[] scenes = {
                "Assets/Scenes/01_MainMenu_Hub.unity",
                "Assets/Scenes/02_TrainingOutpost.unity",
                "Assets/Scenes/03_DeepCore_OpenWorld.unity",
                "Assets/Scenes/04_CoreSanctuary_Victory.unity"
            };
            var sb = new System.Text.StringBuilder();
            int totalBloated = 0;
            int totalBlocked = 0;

            foreach (var sp in scenes)
            {
                var sc = EditorSceneManager.OpenScene(sp, OpenSceneMode.Single);
                Physics.SyncTransforms();

                // 1. Scan for oversized / invisible dome / solid-air colliders
                int bloated = 0;
                foreach (var col in UnityEngine.Object.FindObjectsByType<Collider>())
                {
                    if (col.isTrigger || col is TerrainCollider || col.name.Contains("ForemanMoro")) continue;
                    var mr = col.GetComponent<MeshRenderer>();
                    if (mr == null) continue;
                    Bounds cb = col.bounds;
                    Bounds rb = mr.bounds;
                    float extraY = cb.size.y - rb.size.y;
                    float extraXZ = Mathf.Max(cb.size.x - rb.size.x, cb.size.z - rb.size.z);
                    if (extraY > 0.35f || extraXZ > 0.60f)
                    {
                        bloated++;
                        sb.AppendLine($"  [BLOAT:{sc.name}] {col.name} ({col.GetType().Name}) colSize={cb.size:F2} vs meshSize={rb.size:F2}");
                    }
                    if (col is BoxCollider && (col.name.Contains("Bridge") || col.name.Contains("Arch") || col.name.Contains("Canopy"))
                        && !col.name.StartsWith("BridgeDeck") && !col.name.StartsWith("BridgeRail"))
                    {
                        bloated++;
                        sb.AppendLine($"  [SOLID_PASSAGE:{sc.name}] {col.name} has BoxCollider size={cb.size:F2} center={cb.center:F2}");
                    }
                }
                totalBloated += bloated;

                // Disable PlayerRig during static route raycasts so player's own capsule doesn't intercept downward ground rays
                var rig = GameObject.Find("PlayerRig");
                if (rig != null) rig.SetActive(false);
                Physics.SyncTransforms();

                // 2. Step-by-step physics capsule walkthrough on playable routes
                if (sc.name == "02_TrainingOutpost")
                {
                    totalBlocked += WalkRoute(sc.name, "S2_TrainingLoop", new[]
                    {
                        new Vector3(0f, 0f, -10.5f), new Vector3(1.4f, 0f, -6.5f),
                        new Vector3(0.8f, 0f, 1.5f), new Vector3(-2.6f, 0f, 1.5f),
                        new Vector3(0.8f, 0f, 1.5f), new Vector3(0f, 0f, 12.5f)
                    }, sb);
                }
                else if (sc.name == "03_DeepCore_OpenWorld")
                {
                    // Disable intentional breakable barriers temporarily so we test post-breach walkthrough!
                    var breakables = UnityEngine.Object.FindObjectsByType<DeepCore.World.BreakableRockBlock>();
                    foreach (var br in breakables) br.gameObject.SetActive(false);
                    var monsters = UnityEngine.Object.FindObjectsByType<DeepCore.World.CaveMonsterAI>();
                    foreach (var m in monsters) m.gameObject.SetActive(false);
                    Physics.SyncTransforms();

                    totalBlocked += WalkRoute(sc.name, "Ch1_SurfaceToMineArch", new[]
                    {
                        new Vector3(5.2f, 0f, -16.5f), new Vector3(8.0f, 0f, -12.4f),
                        new Vector3(6.2f, 0f, -7.0f), new Vector3(6.2f, 0f, 9.5f),
                        new Vector3(0f, 0f, 18.5f), new Vector3(0f, 0f, 22.0f)
                    }, sb);

                    totalBlocked += WalkRoute(sc.name, "Ch3_Ramp1_Depth1_Pocket_Ramp2", new[]
                    {
                        new Vector3(0f, 0f, 22.0f), new Vector3(0f, -18f, 78.0f),
                        new Vector3(0f, -18f, 87.0f), new Vector3(-19.5f, -18f, 90.0f),
                        new Vector3(0f, -18f, 87.0f), new Vector3(12f, -18f, 87.0f),
                        new Vector3(48f, -30f, 87.0f)
                    }, sb);

                    totalBlocked += WalkRoute(sc.name, "Ch4_Depth2_Secret_FrozenGate_Ramp2B_Lake_Altar", new[]
                    {
                        new Vector3(48f, -30f, 87.0f), new Vector3(69f, -30f, 89.5f),
                        new Vector3(69f, -30f, 114.0f), new Vector3(69f, -30f, 89.5f),
                        new Vector3(90f, -30f, 87.0f), new Vector3(112f, -36f, 87.0f),
                        new Vector3(130f, -36f, 87.0f), // Frozen Lake Boss Center!
                        new Vector3(121.5f, -36f, 104.5f), // ShrineRecallPad
                        new Vector3(130f, -36f, 114.0f) // FallenForgeAltar approach
                    }, sb);

                    totalBlocked += WalkRoute(sc.name, "Ch5_Depth2_Ramp3_CalderaRing_4Bridges_Boss", new[]
                    {
                        new Vector3(68f, -30f, 89.5f), new Vector3(68f, -30f, 65.0f),
                        new Vector3(68f, -56f, -13.0f), new Vector3(68f, -56f, -16.5f),
                        // North Bridge -> RecallPad -> Boss Fortress Center!
                        new Vector3(68f, -56f, -25.0f), new Vector3(68f, -56f, -28.0f),
                        new Vector3(68f, -56f, -41.0f),
                        // East Bridge -> Outer Ring East -> South Bridge -> Center
                        new Vector3(84f, -56f, -41.0f), new Vector3(89.5f, -56f, -41.0f),
                        new Vector3(89.5f, -56f, -62.5f), new Vector3(68f, -56f, -62.5f),
                        new Vector3(68f, -56f, -57.0f), new Vector3(68f, -56f, -41.0f),
                        // West Bridge -> Outer Ring West -> North Ring
                        new Vector3(52f, -56f, -41.0f), new Vector3(46.5f, -56f, -41.0f),
                        new Vector3(46.5f, -56f, -19.2f), new Vector3(68f, -56f, -19.2f)
                    }, sb);
                }
                else if (sc.name == "04_CoreSanctuary_Victory")
                {
                    totalBlocked += WalkRoute(sc.name, "S4_SanctuaryWalkway_Dais_Pedestals", new[]
                    {
                        new Vector3(0f, 0f, -14.0f), new Vector3(0f, 0f, -2.5f),
                        new Vector3(0f, 0.3f, -0.4f), new Vector3(-6.0f, 0f, -5.0f),
                        new Vector3(6.0f, 0f, -5.0f)
                    }, sb);
                }
            }

            EditorSceneManager.OpenScene("Assets/Scenes/01_MainMenu_Hub.unity", OpenSceneMode.Single);
            return $"BloatedColliders={totalBloated}, BlockedRouteSteps={totalBlocked}\n{sb}";
        }

        private static int WalkRoute(string sceneName, string routeName, Vector3[] pts, System.Text.StringBuilder sb)
        {
            int blocked = 0;
            const float radius = 0.38f;
            const float stepDist = 0.65f;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 a = pts[i];
                Vector3 b = pts[i + 1];
                float dist = Vector3.Distance(a, b);
                int steps = Mathf.Max(1, Mathf.CeilToInt(dist / stepDist));
                float prevFloorY = a.y;

                for (int s = 0; s <= steps; s++)
                {
                    Vector3 wp = Vector3.Lerp(a, b, s / (float)steps);
                    // 1. Check solid ground beneath player feet
                    if (!Physics.Raycast(new Vector3(wp.x, wp.y + 2.2f, wp.z), Vector3.down, out RaycastHit groundHit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        blocked++;
                        sb.AppendLine($"  [NO_GROUND:{sceneName}:{routeName}] seg {i} at ({wp.x:F1},{wp.y:F1},{wp.z:F1})");
                        break;
                    }
                    float floorY = groundHit.point.y;
                    if (s > 0 && Mathf.Abs(floorY - prevFloorY) > 0.72f)
                    {
                        blocked++;
                        sb.AppendLine($"  [STEP_JUMP:{sceneName}:{routeName}] seg {i} at ({wp.x:F1},{floorY:F2},{wp.z:F1}) deltaY={floorY - prevFloorY:F2} hit={groundHit.collider.name}");
                        break;
                    }
                    prevFloorY = floorY;

                    // 2. Check player capsule clearance (head & torso above floorY + 0.55m .. floorY + 1.55m)
                    Vector3 p1 = new Vector3(wp.x, floorY + 0.65f, wp.z);
                    Vector3 p2 = new Vector3(wp.x, floorY + 1.48f, wp.z);
                    var hits = Physics.OverlapCapsule(p1, p2, radius, ~0, QueryTriggerInteraction.Ignore);
                    foreach (var h in hits)
                    {
                        if (h.name.Contains("PlayerRig")) continue;
                        // Ignore ground collider itself if sloping slightly near lower sphere
                        if (h == groundHit.collider && h.bounds.max.y <= floorY + 0.35f) continue;
                        blocked++;
                        sb.AppendLine($"  [BLOCKED:{sceneName}:{routeName}] seg {i} at ({wp.x:F1},{floorY:F2},{wp.z:F1}) hit={h.name} ({h.GetType().Name}, bounds={h.bounds})");
                        goto NextSeg;
                    }
                }
                NextSeg:;
            }
            return blocked;
        }

        public static string RunLivePlaythrough()
        {
            if (!EditorApplication.isPlaying)
                return "ERROR: Must be in Play Mode";

            var sb = new System.Text.StringBuilder();
            var gm = DeepCore.Core.GameManager.EnsureExists();
            var qm = DeepCore.Core.QuestManager.EnsureExists();
            var player = UnityEngine.Object.FindAnyObjectByType<DeepCore.Player.PlayerFPSController>();
            var cc = player.GetComponent<CharacterController>();

            gm.ResetProgressForNewRun(keepPrestige: false);
            gm.SetGameState(DeepCore.Core.GameState.Playing);

            bool WalkCC(string label, Vector3 from, Vector3 to)
            {
                player.TeleportTo(from + Vector3.up * 0.15f);
                Physics.SyncTransforms();
                int steps = Mathf.Max(20, Mathf.CeilToInt(Vector3.Distance(from, to) / 0.25f) + 25);
                for (int i = 0; i < steps; i++)
                {
                    Vector3 cur = player.transform.position;
                    Vector3 flat = new Vector3(to.x - cur.x, 0f, to.z - cur.z);
                    if (flat.magnitude < 0.70f && Mathf.Abs(cur.y - to.y) < 1.3f)
                    {
                        sb.AppendLine($"WALK_OK {label} end={cur:F2}");
                        return true;
                    }
                    Vector3 step = flat.normalized * Mathf.Min(0.28f, flat.magnitude) + Vector3.down * 0.35f;
                    cc.Move(step);
                }
                sb.AppendLine($"WALK_FAIL {label} stuckAt={player.transform.position:F2} target={to:F2}");
                return false;
            }

            // Temporarily disable breakables & monsters during pure physical traversal checks
            var breakables = UnityEngine.Object.FindObjectsByType<DeepCore.World.BreakableRockBlock>();
            var monsters = UnityEngine.Object.FindObjectsByType<DeepCore.World.CaveMonsterAI>();
            foreach (var b in breakables) b.gameObject.SetActive(false);
            foreach (var m in monsters) m.gameObject.SetActive(false);

            bool wOk = true;
            wOk &= WalkCC("Ramp1_Down", new Vector3(0f, 0f, 22f), new Vector3(0f, -18f, 78f));
            wOk &= WalkCC("Ramp1_Up", new Vector3(0f, -18f, 78f), new Vector3(0f, 0f, 22f));
            wOk &= WalkCC("Ramp2_Down", new Vector3(11.5f, -18f, 87f), new Vector3(48.5f, -30f, 87f));
            wOk &= WalkCC("Ramp2_Up", new Vector3(48.5f, -30f, 87f), new Vector3(11.5f, -18f, 87f));
            wOk &= WalkCC("Ramp2B_Down", new Vector3(89.5f, -30f, 87f), new Vector3(112.5f, -36f, 87f));
            wOk &= WalkCC("Ramp2B_Up", new Vector3(112.5f, -36f, 87f), new Vector3(89.5f, -30f, 87f));
            wOk &= WalkCC("IceBoss_LakeCenter", new Vector3(113f, -36f, 87f), new Vector3(130f, -36f, 87f));
            wOk &= WalkCC("IceBoss_ToAltar", new Vector3(130f, -36f, 87f), new Vector3(130f, -36f, 114f));
            wOk &= WalkCC("Ramp3_Down", new Vector3(68f, -30f, 65.5f), new Vector3(68f, -56f, -13.5f));
            wOk &= WalkCC("Ramp3_Up", new Vector3(68f, -56f, -13.5f), new Vector3(68f, -30f, 65.5f));
            wOk &= WalkCC("Caldera_NorthBridge_ToBoss", new Vector3(68f, -56f, -17f), new Vector3(68f, -56f, -41f));
            wOk &= WalkCC("Caldera_EastBridge_Out", new Vector3(68f, -56f, -41f), new Vector3(90f, -56f, -41f));
            wOk &= WalkCC("Caldera_SouthBridge_In", new Vector3(68f, -56f, -62.5f), new Vector3(68f, -56f, -41f));
            wOk &= WalkCC("Caldera_WestBridge_Out", new Vector3(68f, -56f, -41f), new Vector3(46f, -56f, -41f));

            foreach (var b in breakables) b.gameObject.SetActive(true);
            foreach (var m in monsters) m.gameObject.SetActive(true);

            // === FULL FOREMAN-GATED STEP-BY-STEP QUEST PLAYTHROUGH CH.1 -> CH.5 ===
            var moro = UnityEngine.Object.FindAnyObjectByType<DeepCore.World.NPCGuideForeman>();
            int preAccepted = qm.AcceptedChapterCount;
            bool preHasOffer = qm.HasQuestOfferForForeman;
            string preHud = qm.GetQuestChecklistRichText().Replace("\n", " | ");

            // Talk to Foreman Moro -> Accept Ch.1 ONLY
            if (moro != null) moro.Interact();
            int afterAccept1 = qm.AcceptedChapterCount;
            int mined = 0;
            foreach (var o in UnityEngine.Object.FindObjectsByType<DeepCore.World.OreNode>())
            {
                if (o.Type == DeepCore.Core.OreType.Tin && mined < 3)
                {
                    o.ApplyDamage(999f, o.transform.position, false);
                    mined++;
                }
            }
            gm.TryAddOre(DeepCore.Core.OreType.Tin);
            gm.TryAddOre(DeepCore.Core.OreType.Tin);
            DeepCore.Tycoon.RefineryMachine hopper = null;
            foreach (var rm in UnityEngine.Object.FindObjectsByType<DeepCore.Tycoon.RefineryMachine>())
                if (rm.name.Contains("Hopper")) { hopper = rm; break; }
            if (hopper != null) hopper.InteractHopper();
            bool ch1WaitingMoro = qm.ActiveChapterIndex == 0 && qm.HasQuestOfferForForeman;
            sb.AppendLine($"CH1: PreAcc={preAccepted} PreOffer={preHasOffer} AfterAcc1={afterAccept1} Mined={mined} WaitingMoro={ch1WaitingMoro}");

            // Return to Foreman Moro -> Accept Ch.2 -> Build Washer, BlastSmelter, ForgePress + Earn $400
            if (moro != null) moro.Interact();
            gm.AddCash(3500);
            var buildMgr = UnityEngine.Object.FindAnyObjectByType<DeepCore.Tycoon.FactoryBuildManager>();
            var sockets = UnityEngine.Object.FindObjectsByType<DeepCore.Tycoon.FactoryBuildSocket>();
            System.Array.Sort(sockets, (a, b) => string.CompareOrdinal(a.name, b.name));
            var chain = new[]
            {
                DeepCore.Core.BuildableMachineType.OreWasher,
                DeepCore.Core.BuildableMachineType.BlastSmelter,
                DeepCore.Core.BuildableMachineType.ForgePress
            };
            int built = 0;
            foreach (var s in sockets)
            {
                if (built < 3 && s.AcceptsMachine(chain[built]))
                {
                    if (s.TryBuildOrReplace(chain[built], buildMgr)) built++;
                }
            }
            bool ch2WaitingMoro = qm.ActiveChapterIndex == 1 && qm.HasQuestOfferForForeman;
            sb.AppendLine($"CH2: ActiveCh={qm.ActiveChapterIndex} Built={built} WaitingMoro={ch2WaitingMoro}");

            // Return to Foreman Moro -> Accept Ch.3 -> Enter Crystal Cavern + check Armor & defeat Crystal Crawler
            if (moro != null) moro.Interact();
            qm.RecordZoneEntered("Crystal Cavern");
            DeepCore.World.CaveMonsterAI crawler = null, magmaGolem = null, iceGolem = null, forgeQueen = null;
            foreach (var m in monsters)
            {
                if (m.name.Contains("Crawler")) crawler = m;
                else if (m.name.Contains("Magma")) magmaGolem = m;
                else if (m.name.Contains("IceGolem")) iceGolem = m;
                else if (m.name.Contains("ForgeQueen")) forgeQueen = m;
            }
            float crawlerBaseHp = crawler != null ? crawler.MaxHP : 0f;
            float crawlerArmoredT1Dmg = -1f;
            if (crawler != null)
            {
                float hp0 = crawler.CurrentHP;
                crawler.TakeDamage(14f, Vector3.forward, 0f, false, false, crawler.transform.position + Vector3.up, attackerPickaxeTier: 1);
                crawlerArmoredT1Dmg = hp0 - crawler.CurrentHP;
                crawler.TakeDamage(9999f, Vector3.forward, 0f, attackerPickaxeTier: 2);
            }
            bool ch3WaitingMoro = qm.ActiveChapterIndex == 2 && qm.HasQuestOfferForForeman;
            sb.AppendLine($"CH3: ActiveCh={qm.ActiveChapterIndex} CrawlerDefeated={crawler != null && crawler.IsDefeated} WaitingMoro={ch3WaitingMoro}");

            // Check Layer 1 Gate: Frozen Gate is blast-proof & requires T3 Cobalt Pickaxe (Power 40)
            var frozenSeal = GameObject.Find("FrozenGate_SealBlock")?.GetComponent<DeepCore.World.BreakableRockBlock>();
            bool gateBlockedBomb = false;
            bool gateBlockedT2 = true;
            bool gateAllowsT3 = false;
            if (frozenSeal != null)
            {
                bool bombBroke = frozenSeal.ApplyDamage(999f, frozenSeal.transform.position, fromExplosion: true);
                gateBlockedBomb = !bombBroke && !frozenSeal.IsBroken;
                gateBlockedT2 = !frozenSeal.CanBreakWithPickaxe(22);
                gateAllowsT3 = frozenSeal.CanBreakWithPickaxe(40);
            }

            // Return to Foreman Moro -> Accept Ch.4 -> Enter Frostspire + defeat Ice Golem (+3 Essence)
            if (moro != null) moro.Interact();
            qm.RecordZoneEntered("Frostspire Vault");
            float iceBaseHp = iceGolem != null ? iceGolem.MaxHP : 0f;
            if (iceGolem != null) iceGolem.TakeDamage(9999f, Vector3.forward, 0f, attackerPickaxeTier: 4);
            var altar = UnityEngine.Object.FindAnyObjectByType<DeepCore.World.FallenForgeAltar>();
            // Verify Layer 2 Gate: Altar rejects T6 awakening before owning T5 Pickaxe
            if (altar != null) altar.Interact();
            bool altarBlockedWithoutT5 = !gm.UnlockedRelicPickaxe;
            gm.AddCash(40000);
            for (int t = gm.PickaxeTier; t < 5; t++) gm.TryBuyNextPickaxeTier();
            if (altar != null) altar.Interact();
            bool ch4WaitingMoro = qm.ActiveChapterIndex == 3 && qm.HasQuestOfferForForeman;
            sb.AppendLine($"CH4: FrozenGateBlockedBomb={gateBlockedBomb} BlockedT2={gateBlockedT2} AllowsT3={gateAllowsT3} AltarBlockedWithoutT5={altarBlockedWithoutT5} IceDefeated={iceGolem != null && iceGolem.IsDefeated} PickTier={gm.PickaxeTier} UnlockedT6={gm.UnlockedRelicPickaxe} WaitingMoro={ch4WaitingMoro}");

            // Return to Foreman Moro -> Accept Ch.5 -> Enter Caldera + defeat Forge Queen (+5 Essence) + Build Core Extractor
            if (moro != null) moro.Interact();
            qm.RecordZoneEntered("Abyssal Caldera");
            float queenBaseHp = forgeQueen != null ? forgeQueen.MaxHP : 0f;
            if (forgeQueen != null) forgeQueen.TakeDamage(9999f, Vector3.forward, 0f, attackerPickaxeTier: 5);
            gm.AddCash(40000);
            bool builtCore = false;
            foreach (var s in sockets)
            {
                if (s.BuiltType == DeepCore.Core.BuildableMachineType.None && s.AcceptsMachine(DeepCore.Core.BuildableMachineType.CoreExtractor))
                {
                    builtCore = s.TryBuildOrReplace(DeepCore.Core.BuildableMachineType.CoreExtractor, buildMgr);
                    break;
                }
            }
            int coreBaseCost = gm.GetScaledMachineCost(DeepCore.Core.BuildableMachineType.CoreExtractor);
            int coreBaseEss = gm.GetScaledMachineEssenceCost(DeepCore.Core.BuildableMachineType.CoreExtractor);

            // Auto-Miner early-zone check even with DeepestUnlockedZone == 3
            gm.UnlockZone(3);
            var probeMiner = new GameObject("_AutoMinerProbe").AddComponent<DeepCore.Tycoon.RefineryMachine>();
            bool autoMinerEarlyOnly = true;
            for (int i = 0; i < 12; i++)
            {
                var ore = probeMiner.PickZoneAutoMinerOre();
                if (ore != DeepCore.Core.OreType.Tin && ore != DeepCore.Core.OreType.Copper && ore != DeepCore.Core.OreType.Iron)
                {
                    autoMinerEarlyOnly = false;
                    break;
                }
            }
            UnityEngine.Object.Destroy(probeMiner.gameObject);

            int drillSocketsCount = 0;
            bool beltRejectsDrill = true;
            foreach (var s in sockets)
            {
                if (s.AcceptsMachine(DeepCore.Core.BuildableMachineType.BiomeAutoMiner))
                {
                    drillSocketsCount++;
                    if (!s.name.Contains("AutoMiner")) beltRejectsDrill = false;
                }
            }

            // Simulate Prestige 1: No-Quest Freeplay + Core-Only Price Scaling
            var pfField = typeof(DeepCore.Core.GameManager).GetProperty("PrestigeCount");
            pfField?.SetValue(gm, 1);
            gm.ResetProgressForNewRun(keepPrestige: true);
            qm.RefreshWaypointTarget();
            bool prestigeNoQuest = qm.IsQuestsSuppressed && !qm.HasQuestOfferForForeman && !qm.HasWaypoint && string.IsNullOrEmpty(qm.GetQuestChecklistRichText());
            int p1CoreCost = gm.GetScaledMachineCost(DeepCore.Core.BuildableMachineType.CoreExtractor);
            int p1CoreEss = gm.GetScaledMachineEssenceCost(DeepCore.Core.BuildableMachineType.CoreExtractor);
            int p1T5Cost = gm.GetScaledPickaxeCost(5);
            int p1WasherCost = gm.GetScaledMachineCost(DeepCore.Core.BuildableMachineType.OreWasher);
            float p1HpMult = gm.PrestigeMonsterHpMultiplier;
            float p1DmgMult = gm.PrestigeMonsterDamageMultiplier;
            gm.ResetProgressForNewRun(keepPrestige: false);

            // HCI QA: 3-Slot Save Isolation, Quest Persistence, FOV Settings, Reset Defaults & [F1] Help Modal
            int savedEvents = 0;
            void HandleSaved(int s, string ts) { savedEvents++; }
            gm.OnGameSaved += HandleSaved;
            gm.ResetProgressForNewRun(keepPrestige: false);
            gm.AddCash(3000);
            gm.TryBuyPickaxeT2();
            gm.TryBuyPickaxeT3();
            gm.SaveGameToSlot(2);
            var sum2 = gm.GetSaveSlotSummary(2);
            int recentSlot = gm.GetMostRecentSaveSlot();
            gm.DeleteSaveSlot(2);
            var sum2AfterDel = gm.GetSaveSlotSummary(2);
            gm.OnGameSaved -= HandleSaved;
            gm.UpdateSettings(1.2f, 0.5f, 0.6f, true, true, 85f);
            float fov85 = gm.FieldOfView;
            gm.ResetSettingsToDefaults();
            float fovDef = gm.FieldOfView;
            float sensDef = gm.MouseSensitivity;
            bool helpOk = false;
            var hud = DeepCore.UI.HUDController.Instance;
            if (hud != null)
            {
                hud.ToggleHelpOverlay();
                bool opened = hud.IsHelpOpen;
                hud.ToggleHelpOverlay();
                bool closed = !hud.IsHelpOpen;
                helpOk = opened && closed;
            }
            gm.ResetProgressForNewRun(keepPrestige: false);
            gm.DeleteSaveSlot(1);

            sb.AppendLine($"CH5: ActiveCh={qm.ActiveChapterIndex} AcceptedTotal={qm.AcceptedChapterCount} QueenDefeated={forgeQueen != null && forgeQueen.IsDefeated} Essence={gm.ForgeEssence} BuiltCore={builtCore} WalkAllOK={wOk}");
            sb.AppendLine($"BALANCE_QA: CrawlerHP={crawlerBaseHp} CrawlerT1Dmg={crawlerArmoredT1Dmg:F1} IceHP={iceBaseHp} QueenHP={queenBaseHp} AutoMinerEarlyOnly={autoMinerEarlyOnly} DrillSocketsCount={drillSocketsCount} BeltRejectsDrill={beltRejectsDrill} CoreBase={coreBaseCost}+{coreBaseEss}E PrestigeNoQuest={prestigeNoQuest} P1Core={p1CoreCost}+{p1CoreEss}E P1T5={p1T5Cost} P1Washer={p1WasherCost} P1HpMult={p1HpMult:F2} P1DmgMult={p1DmgMult:F2}");
            sb.AppendLine($"HCI_QA: Slot2Ok={sum2.Exists && sum2.PickaxeTier == 3} RecentSlot={recentSlot} DelSlot2Ok={!sum2AfterDel.Exists} SavedEvents={savedEvents} Fov85={fov85:F0} FovDef={fovDef:F0} SensDef={sensDef:F1} HelpToggleOk={helpOk}");
            sb.AppendLine($"PreHUD={preHud}");
            return sb.ToString();
        }
    }
}
