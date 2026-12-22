using System.Collections.Generic;
using System.IO;
using DeepCore.Core;
using UnityEditor;
using UnityEngine;

namespace DeepCore.Editor
{
    /// <summary>
    /// Unity 6 URP Native Terrain Builder inspired by UGuruz's Terrain workflow:
    /// 3-pass heightmap valley & mountain ring, Terrain.SetHoles for seamless mine shaft entry,
    /// 4-layer PBR splatmapping (Lush Grass / Winding Dirt Path / Slope-Auto Cliff Rock / Quarry Stone),
    /// instanced Paint Trees (2 stylized conifer prefabs), and GPU-instanced 3D Grass + Wildflower Details + WindZone.
    /// </summary>
    public static class DeepCoreTerrainBuilder
    {
        public enum ValleyPreset
        {
            Scene1MainMenu,
            Scene2TrainingOutpost,
            Scene3OpenWorld
        }

        private const float TerrainSize = 180f;
        private const float TerrainMaxHeight = 44f;
        private const float BaseElevation = 10f; // Local Y=10m => World Y=0.0m (allows carving depressions + 34m peaks)
        private const int HeightRes = 257;
        private const int AlphaRes = 256;
        private const int DetailRes = 256;

        public static Terrain BuildValleyTerrain(Transform parent, string sceneKey, ValleyPreset preset)
        {
            EnsureFolders();
            EnsureTerrainNormalMaps();

            Material terrainMat = GetOrCreateUrpTerrainMaterial();
            TerrainLayer[] layers = CreateOrUpdateTerrainLayers();
            TreePrototype[] treeProtos = CreateTreePrototypes();
            DetailPrototype[] detailProtos = CreateDetailPrototypes();

            string dataPath = $"Assets/Terrain/Terrain_{sceneKey}.asset";
            var existingData = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
            if (existingData != null)
                AssetDatabase.DeleteAsset(dataPath);

            var data = new TerrainData
            {
                heightmapResolution = HeightRes,
                alphamapResolution = AlphaRes,
                baseMapResolution = 256,
                size = new Vector3(TerrainSize, TerrainMaxHeight, TerrainSize)
            };
            // Create TerrainData asset FIRST so internal SplatAlpha/Hole sub-assets persist cleanly!
            AssetDatabase.CreateAsset(data, dataPath);

            data.SetDetailResolution(DetailRes, 16);
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            data.terrainLayers = layers;
            data.treePrototypes = treeProtos;
            data.detailPrototypes = detailProtos;

            // 1. 3-Pass Heightmap Sculpting
            float[,] heights = BuildHeights(preset);
            data.SetHeights(0, 0, heights);

            // 2. Terrain Holes (seamless mine mouth opening in Scene 3!)
            if (preset == ValleyPreset.Scene3OpenWorld)
                ApplyMineMouthHole(data);

            // 3. 4-Layer PBR Splatmapping (Grass / Winding Dirt Path / Auto-Slope Rock / Quarry Stone)
            float[,,] alphas = BuildAlphamaps(data, preset);
            data.SetAlphamaps(0, 0, alphas);

            // 4. Instanced Conifer Trees (Paint Trees w/ random height, yaw & color variation)
            data.treeInstances = BuildTreeInstances(data, alphas, preset);

            // 5. GPU-Instanced 3D Grass & Wildflower Mesh Details (Paint Details)
            BuildDetailLayers(data, alphas, preset);

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            var go = new GameObject($"ValleyTerrain_{sceneKey}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-TerrainSize * 0.5f, -BaseElevation, -TerrainSize * 0.5f);

            var terrain = go.AddComponent<Terrain>();
            terrain.terrainData = data;
            terrain.materialTemplate = terrainMat;
            terrain.heightmapPixelError = 4f;
            terrain.drawInstanced = true;
            terrain.drawTreesAndFoliage = true;
            terrain.detailObjectDistance = 95f;
            terrain.detailObjectDensity = 1.0f;
            terrain.treeDistance = 165f;
            terrain.treeBillboardDistance = 120f;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;

            var col = go.AddComponent<TerrainCollider>();
            col.terrainData = data;

            // Gentle directional wind for swaying 3D grass & conifer canopies
            var windGo = new GameObject("ValleyWindZone");
            windGo.transform.SetParent(go.transform, false);
            windGo.transform.rotation = Quaternion.Euler(0f, 38f, 0f);
            var wind = windGo.AddComponent<WindZone>();
            wind.mode = WindZoneMode.Directional;
            wind.windMain = 0.32f;
            wind.windTurbulence = 0.24f;
            wind.windPulseMagnitude = 0.18f;
            wind.windPulseFrequency = 0.12f;

            return terrain;
        }

        public static float SampleWorldHeight(Terrain terrain, float worldX, float worldZ)
        {
            if (terrain == null) return 0f;
            return terrain.SampleHeight(new Vector3(worldX, 0f, worldZ)) + terrain.transform.position.y;
        }

        public static string CaptureTerrainQAViews()
        {
            Directory.CreateDirectory("Temp/terrain_qa");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/01_MainMenu_Hub.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            CaptureCameraView(new Vector3(16f, 9.0f, -22f), new Vector3(-1f, 2.0f, 4f), "Temp/terrain_qa/01_mainmenu_terrain.png");

            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/03_DeepCore_OpenWorld.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            var ter = Object.FindAnyObjectByType<Terrain>();
            int trees = ter != null ? ter.terrainData.treeInstanceCount : 0;
            if (ter != null) ter.Flush();
            CaptureCameraView(new Vector3(11.5f, 2.6f, -21.5f), new Vector3(0f, 1.8f, 14f), "Temp/terrain_qa/02_surface_trail_grass.png");
            CaptureCameraView(new Vector3(0f, 2.2f, 10.5f), new Vector3(0f, 0.2f, 34f), "Temp/terrain_qa/03_mine_arch_hole.png");
            CaptureCameraView(new Vector3(9.0f, 2.0f, -18.5f), new Vector3(14f, 2.4f, 12f), "Temp/terrain_qa/04_hills_3d_grass.png");

            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/01_MainMenu_Hub.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            return $"Captured 4 terrain QA views; Scene3Trees={trees}";
        }

        private static void CaptureCameraView(Vector3 pos, Vector3 lookAt, string path)
        {
            var go = new GameObject("TmpTerrainCap");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.farClipPlane = 260f;
            go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            go.transform.position = pos;
            go.transform.LookAt(lookAt);

            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render(); // Warm up URP terrain GPU-instanced detail buffers
            cam.Render();
            RenderTexture.active = rt;
            var tx = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tx.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tx.Apply();
            File.WriteAllBytes(path, tx.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tx);
            Object.DestroyImmediate(go);
        }

        // =====================================================================
        // 1. 3-PASS HEIGHTMAP SCULPT
        // =====================================================================
        private static float[,] BuildHeights(ValleyPreset preset)
        {
            var heights = new float[HeightRes, HeightRes];
            float seedOffX = preset == ValleyPreset.Scene3OpenWorld ? 13.7f : (preset == ValleyPreset.Scene2TrainingOutpost ? 41.3f : 77.1f);
            float seedOffZ = preset == ValleyPreset.Scene3OpenWorld ? 29.4f : (preset == ValleyPreset.Scene2TrainingOutpost ? 63.8f : 11.9f);

            for (int iz = 0; iz < HeightRes; iz++)
            {
                float worldZ = (iz / (float)(HeightRes - 1)) * TerrainSize - TerrainSize * 0.5f;
                for (int ix = 0; ix < HeightRes; ix++)
                {
                    float worldX = (ix / (float)(HeightRes - 1)) * TerrainSize - TerrainSize * 0.5f;

                    float flatMask = ComputeFlatPlayableMask(worldX, worldZ, preset); // 1 = flat Y=0, 0 = sculpted hills/mountains
                    float distCenter = Mathf.Sqrt(worldX * worldX + worldZ * worldZ);

                    // Pass 1: Macro valley bowl rising into natural enclosing mountains (replaces boxy cliff blocks!)
                    float valleyEdge = preset == ValleyPreset.Scene2TrainingOutpost ? 19f : (preset == ValleyPreset.Scene1MainMenu ? 22f : 26f);
                    float foothillT = Smoothstep(valleyEdge, valleyEdge + 18f, distCenter);
                    float mountainT = Smoothstep(valleyEdge + 10f, 68f, distCenter);

                    // Pass 2: Layered organic Perlin foothills + dramatic faceted ridge mountains
                    float n1 = Mathf.PerlinNoise((worldX + seedOffX) * 0.024f + 100f, (worldZ + seedOffZ) * 0.024f + 100f);
                    float n2 = Mathf.PerlinNoise((worldX - seedOffX) * 0.058f + 200f, (worldZ + seedOffZ) * 0.058f + 200f);
                    float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise((worldX + seedOffX) * 0.036f + 300f, (worldZ - seedOffZ) * 0.036f + 300f) * 2f - 1f);
                    ridge = ridge * ridge;

                    float foothillH = foothillT * (3.2f + n1 * 6.2f + n2 * 1.6f);
                    float mountainH = mountainT * (18.0f + ridge * 14.5f + n1 * 5.0f);

                    // Gentle rolling meadow undulation even near the outer valley edges
                    float microH = (n2 - 0.45f) * 1.25f * Smoothstep(valleyEdge - 6f, valleyEdge + 6f, distCenter);

                    float worldY = (foothillH + mountainH + microH) * (1f - flatMask);

                    // Pass 3: Dramatic mountain massif framing behind the North Mine Mouth in Scene 3
                    if (preset == ValleyPreset.Scene3OpenWorld)
                    {
                        // Flat approach corridor ONLY up to the mine arch threshold (Z <= 22.8)
                        float archApproach = RectMask(worldX, worldZ, -6.0f, 6.0f, 13.5f, 22.8f, 3.0f);
                        worldY *= (1f - archApproach);

                        // Steep mountain cliff rising immediately over the tunnel behind Z=23.2 so at Z>=28.6
                        // the terrain is Y>=10.5m (strictly ABOVE Ramp 1's ceiling Y=5.4m — zero terrain inside tunnel!)
                        float northMassif = Smoothstep(22.8f, 28.4f, worldZ) * (1f - Smoothstep(18f, 44f, Mathf.Abs(worldX)));
                        float backRidge = Smoothstep(28.0f, 52.0f, worldZ) * (1f - Smoothstep(22f, 56f, Mathf.Abs(worldX)));
                        worldY = Mathf.Max(worldY, northMassif * (11.5f + ridge * 6.5f) + backRidge * (10.0f + ridge * 6.0f));
                    }

                    float hNorm = Mathf.Clamp01((BaseElevation + worldY) / TerrainMaxHeight);
                    heights[iz, ix] = hNorm;
                }
            }
            return heights;
        }

        private static float ComputeFlatPlayableMask(float x, float z, ValleyPreset preset)
        {
            if (preset == ValleyPreset.Scene3OpenWorld)
            {
                float m = 0f;
                // Factory Pad + West AutoMiners + Walkway apron
                m = Mathf.Max(m, RectMask(x, z, -14.8f, 8.8f, -13.2f, 14.5f, 4.5f));
                // Spawn + East Timber Forge Canopy Plaza + Foreman Moro
                m = Mathf.Max(m, RectMask(x, z, -3.5f, 16.5f, -20.0f, -8.5f, 4.2f));
                // East Ore Meadow (kept mostly flat w/ gentle outer roll)
                m = Mathf.Max(m, RectMask(x, z, 7.5f, 20.5f, -11.5f, 13.5f, 5.0f));
                // North Mine Arch Approach Corridor (stops cleanly at arch Z=22.6 so hillside climbs over tunnel!)
                m = Mathf.Max(m, RectMask(x, z, -6.0f, 6.0f, 12.0f, 22.6f, 3.2f));
                return m;
            }
            if (preset == ValleyPreset.Scene2TrainingOutpost)
            {
                return RectMask(x, z, -12.5f, 12.5f, -13.5f, 16.5f, 4.5f);
            }
            // Scene 1 Main Menu Hub diorama center
            return RectMask(x, z, -13.5f, 13.5f, -13.5f, 14.5f, 5.5f);
        }

        private static void ApplyMineMouthHole(TerrainData data)
        {
            int hr = data.holesResolution;
            var holes = new bool[hr, hr];
            for (int iz = 0; iz < hr; iz++)
                for (int ix = 0; ix < hr; ix++)
                    holes[iz, ix] = true; // true = solid terrain, false = hole

            // Carve hole strictly behind Env_TunnelArch (X: -4.85..+4.85, Z: +21.8..+27.1) where mountain climbs above Ramp 1 ceiling!
            for (int iz = 0; iz < hr; iz++)
            {
                float worldZ = ((iz + 0.5f) / hr) * TerrainSize - TerrainSize * 0.5f;
                if (worldZ < 21.8f || worldZ > 27.1f) continue;
                for (int ix = 0; ix < hr; ix++)
                {
                    float worldX = ((ix + 0.5f) / hr) * TerrainSize - TerrainSize * 0.5f;
                    if (worldX >= -4.85f && worldX <= 4.85f)
                        holes[iz, ix] = false;
                }
            }
            data.SetHoles(0, 0, holes);
        }

        // =====================================================================
        // 2. 4-LAYER PBR SPLATMAPPING (Grass / Dirt Path / Cliff Rock / Sandstone)
        // =====================================================================
        private static float[,,] BuildAlphamaps(TerrainData data, ValleyPreset preset)
        {
            var alphas = new float[AlphaRes, AlphaRes, 4];

            for (int iz = 0; iz < AlphaRes; iz++)
            {
                float nz = iz / (float)(AlphaRes - 1);
                float worldZ = nz * TerrainSize - TerrainSize * 0.5f;
                for (int ix = 0; ix < AlphaRes; ix++)
                {
                    float nx = ix / (float)(AlphaRes - 1);
                    float worldX = nx * TerrainSize - TerrainSize * 0.5f;

                    float slopeDeg = data.GetSteepness(nx, nz);
                    float worldY = data.GetInterpolatedHeight(nx, nz) - BaseElevation;
                    float noise = Mathf.PerlinNoise(worldX * 0.08f + 50f, worldZ * 0.08f + 50f);

                    // Layer 2: Auto-blended Steep Cliff Rock Strata (exposed cliffs > 24 deg + high alpine ridges > 11m)
                    float rockWeight = Mathf.Max(
                        Smoothstep(23f, 34f, slopeDeg + (noise - 0.5f) * 6.0f),
                        Smoothstep(10.5f, 19.5f, worldY + (noise - 0.5f) * 3.5f) * 0.85f);

                    // Layer 1: Winding Dirt/Gravel Trail (UGuruz PaintTexture technique!)
                    float trailWeight = ComputeTrailWeight(worldX, worldZ, preset, noise);

                    // Layer 3: Warm Sandstone Quarry Apron under Factory Pad, Ore Clusters & Mine Mouth
                    float quarryWeight = ComputeQuarryApronWeight(worldX, worldZ, preset);

                    // Layer 0: Lush Meadow Grass fills everywhere else
                    float nonGrass = Mathf.Clamp01(rockWeight + trailWeight + quarryWeight);
                    float grassWeight = Mathf.Max(0f, 1f - nonGrass);

                    // Priority blend: Steep Rock > Trail > Quarry Apron > Grass
                    float wRock = rockWeight;
                    float rem = 1f - wRock;
                    float wTrail = Mathf.Min(rem, trailWeight);
                    rem -= wTrail;
                    float wQuarry = Mathf.Min(rem, quarryWeight);
                    rem -= wQuarry;
                    float wGrass = Mathf.Max(0f, rem + grassWeight * 0.001f);

                    float sum = wGrass + wTrail + wRock + wQuarry;
                    if (sum < 0.0001f) { wGrass = 1f; sum = 1f; }

                    alphas[iz, ix, 0] = wGrass / sum;
                    alphas[iz, ix, 1] = wTrail / sum;
                    alphas[iz, ix, 2] = wRock / sum;
                    alphas[iz, ix, 3] = wQuarry / sum;
                }
            }
            return alphas;
        }

        private static float ComputeTrailWeight(float x, float z, ValleyPreset preset, float noise)
        {
            float d = 999f;
            Vector2 p = new Vector2(x, z);
            if (preset == ValleyPreset.Scene3OpenWorld)
            {
                // Winding dirt path: Spawn -> Foreman Moro Plaza -> East Walkway -> Mine Arch + Factory south approach
                d = Mathf.Min(d, DistToSegment(p, new Vector2(5.2f, -16.5f), new Vector2(10.0f, -12.6f)));
                d = Mathf.Min(d, DistToSegment(p, new Vector2(5.2f, -16.5f), new Vector2(7.0f, -6.0f)));
                d = Mathf.Min(d, DistToSegment(p, new Vector2(7.0f, -6.0f), new Vector2(7.2f, 8.0f)));
                d = Mathf.Min(d, DistToSegment(p, new Vector2(7.2f, 8.0f), new Vector2(0.0f, 22.0f)));
                d = Mathf.Min(d, DistToSegment(p, new Vector2(-7.5f, -11.5f), new Vector2(5.2f, -14.0f)));
                d = Mathf.Min(d, DistToSegment(p, new Vector2(7.2f, -1.0f), new Vector2(15.5f, -1.5f)));
            }
            else if (preset == ValleyPreset.Scene2TrainingOutpost)
            {
                d = Mathf.Min(d, DistToSegment(p, new Vector2(0f, -10.5f), new Vector2(-2.2f, -6.5f)));
                d = Mathf.Min(d, DistToSegment(p, new Vector2(0f, -10.5f), new Vector2(0.5f, 1.5f)));
                d = Mathf.Min(d, DistToSegment(p, new Vector2(0.5f, 1.5f), new Vector2(0f, 14.5f)));
                d = Mathf.Min(d, DistToSegment(p, new Vector2(0.5f, 2.5f), new Vector2(7.5f, 6.0f)));
            }
            else
            {
                d = Mathf.Min(d, DistToSegment(p, new Vector2(-4f, -12f), new Vector2(5.5f, -6f)));
                d = Mathf.Min(d, DistToSegment(p, new Vector2(5.5f, -6f), new Vector2(5.5f, 12f)));
            }

            float width = 2.75f + (noise - 0.5f) * 1.0f;
            return 1f - Smoothstep(width * 0.62f, width * 1.38f, d);
        }

        private static float ComputeQuarryApronWeight(float x, float z, ValleyPreset preset)
        {
            if (preset == ValleyPreset.Scene3OpenWorld)
            {
                float a = RectMask(x, z, -13.5f, 6.8f, -11.5f, 13.0f, 2.4f); // Under Central Factory
                float b = RectMask(x, z, -5.5f, 5.5f, 17.5f, 25.5f, 2.5f);   // Mine Arch apron
                return Mathf.Max(a * 0.9f, b * 0.85f);
            }
            if (preset == ValleyPreset.Scene2TrainingOutpost)
                return RectMask(x, z, -8.5f, -1.5f, -7.2f, 9.2f, 2.2f) * 0.9f;

            return RectMask(x, z, -7.2f, 7.2f, -8.2f, 11.2f, 2.5f) * 0.85f;
        }

        // =====================================================================
        // 3. PAINT TREES (Instanced Stylized Conifers w/ Height/Yaw/Color Variation)
        // =====================================================================
        private static TreeInstance[] BuildTreeInstances(TerrainData data, float[,,] alphas, ValleyPreset preset)
        {
            var list = new List<TreeInstance>();
            var rng = new System.Random(preset == ValleyPreset.Scene3OpenWorld ? 3031 : (preset == ValleyPreset.Scene2TrainingOutpost ? 2021 : 1011));
            int targetCount = preset == ValleyPreset.Scene3OpenWorld ? 230 : (preset == ValleyPreset.Scene2TrainingOutpost ? 150 : 180);
            int attempts = targetCount * 8;

            var placed = new List<Vector2>(targetCount);
            float minTreeSpacing = 4.2f;

            for (int i = 0; i < attempts && list.Count < targetCount; i++)
            {
                float wx = (float)(rng.NextDouble() * 144.0 - 72.0);
                float wz = (float)(rng.NextDouble() * 144.0 - 72.0);

                if (IsExcludedFromFoliage(wx, wz, preset, extraPadding: 3.0f)) continue;

                float nx = (wx + TerrainSize * 0.5f) / TerrainSize;
                float nz = (wz + TerrainSize * 0.5f) / TerrainSize;
                if (nx < 0.06f || nx > 0.94f || nz < 0.06f || nz > 0.94f) continue;

                float slope = data.GetSteepness(nx, nz);
                if (slope > 34f) continue;

                // Prefer grassy meadows & wooded slopes (avoid barren high rock peaks)
                int ax = Mathf.Clamp(Mathf.RoundToInt(nx * (AlphaRes - 1)), 0, AlphaRes - 1);
                int az = Mathf.Clamp(Mathf.RoundToInt(nz * (AlphaRes - 1)), 0, AlphaRes - 1);
                if (alphas[az, ax, 0] < 0.16f) continue;

                Vector2 p2 = new Vector2(wx, wz);
                bool tooClose = false;
                for (int k = 0; k < placed.Count; k++)
                {
                    if ((placed[k] - p2).sqrMagnitude < minTreeSpacing * minTreeSpacing)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;
                placed.Add(p2);

                float hNorm = data.GetInterpolatedHeight(nx, nz) / TerrainMaxHeight;
                float scale = Mathf.Lerp(0.88f, 1.58f, (float)rng.NextDouble());
                float tint = Mathf.Lerp(0.82f, 1.04f, (float)rng.NextDouble());
                Color32 c = new Color32(
                    (byte)Mathf.RoundToInt(255f * tint),
                    (byte)Mathf.RoundToInt(255f * Mathf.Min(1f, tint + 0.04f)),
                    (byte)Mathf.RoundToInt(255f * tint),
                    255);

                list.Add(new TreeInstance
                {
                    prototypeIndex = rng.NextDouble() < 0.62 ? 0 : 1,
                    position = new Vector3(nx, hNorm, nz),
                    widthScale = scale * Mathf.Lerp(0.92f, 1.08f, (float)rng.NextDouble()),
                    heightScale = scale,
                    rotation = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                    color = c,
                    lightmapColor = Palette.PureWhite
                });
            }

            return list.ToArray();
        }

        // =====================================================================
        // 4. PAINT DETAILS (3D Grass Mesh Instancing + Wildflowers)
        // =====================================================================
        private static void BuildDetailLayers(TerrainData data, float[,,] alphas, ValleyPreset preset)
        {
            var medLayer = new int[DetailRes, DetailRes];
            var tallLayer = new int[DetailRes, DetailRes];
            var flowerLayer = new int[DetailRes, DetailRes];

            for (int iz = 0; iz < DetailRes; iz++)
            {
                float nz = (iz + 0.5f) / DetailRes;
                float wz = nz * TerrainSize - TerrainSize * 0.5f;
                int az = Mathf.Clamp(Mathf.RoundToInt(nz * (AlphaRes - 1)), 0, AlphaRes - 1);

                for (int ix = 0; ix < DetailRes; ix++)
                {
                    float nx = (ix + 0.5f) / DetailRes;
                    float wx = nx * TerrainSize - TerrainSize * 0.5f;

                    // Keep lush 3D grass concentrated in the scenic inner 128m valley (high FPS + crisp framing!)
                    if (Mathf.Abs(wx) > 64f || Mathf.Abs(wz) > 64f) continue;
                    if (IsExcludedFromFoliage(wx, wz, preset, extraPadding: 1.0f)) continue;

                    int ax = Mathf.Clamp(Mathf.RoundToInt(nx * (AlphaRes - 1)), 0, AlphaRes - 1);
                    float grassW = alphas[az, ax, 0];
                    if (grassW < 0.52f) continue;

                    float slope = data.GetSteepness(nx, nz);
                    if (slope > 28f) continue;

                    float nClump = Mathf.PerlinNoise(wx * 0.14f + 17f, wz * 0.14f + 31f);
                    float nFlower = Mathf.PerlinNoise(wx * 0.24f + 88f, wz * 0.24f + 19f);

                    // Lush layered 3D grass tufts & golden wildflowers (UGuruz 15:01 3D grass comparison!)
                    if (nClump > 0.24f)
                        medLayer[iz, ix] = grassW > 0.70f ? 3 : 2;
                    if (nClump > 0.52f && grassW > 0.66f)
                        tallLayer[iz, ix] = grassW > 0.82f ? 2 : 1;
                    if (nFlower > 0.66f && grassW > 0.68f && ((ix * 7 + iz * 13) % 3 == 0))
                        flowerLayer[iz, ix] = 1;
                }
            }

            data.SetDetailLayer(0, 0, 0, medLayer);
            data.SetDetailLayer(0, 0, 1, tallLayer);
            data.SetDetailLayer(0, 0, 2, flowerLayer);
        }

        private static bool IsExcludedFromFoliage(float x, float z, ValleyPreset preset, float extraPadding)
        {
            if (preset == ValleyPreset.Scene3OpenWorld)
            {
                // Factory Pad + AutoMiners
                if (x >= -13.8f - extraPadding && x <= 7.2f + extraPadding && z >= -12.0f - extraPadding && z <= 13.5f + extraPadding)
                    return true;
                // Spawn + East Forge Canopy Plaza
                if (x >= 1.5f - extraPadding && x <= 14.5f + extraPadding && z >= -18.5f - extraPadding && z <= -9.5f + extraPadding)
                    return true;
                // Mine Mouth Corridor + Hole
                if (x >= -6.2f - extraPadding && x <= 6.2f + extraPadding && z >= 14.5f - extraPadding && z <= 29.0f + extraPadding)
                    return true;
                // East Ore Meadow core (allow grass around edges, keep trees clear of ore nodes!)
                if (extraPadding > 1.5f && x >= 8.0f && x <= 20.5f && z >= -11.0f && z <= 13.5f)
                    return true;
                return false;
            }
            if (preset == ValleyPreset.Scene2TrainingOutpost)
            {
                return x >= -11.5f - extraPadding && x <= 11.8f + extraPadding && z >= -12.8f - extraPadding && z <= 16.5f + extraPadding;
            }
            // Scene 1 Main Menu Diorama clear center + clear sightline cone from camera (16, 9, -22)
            if (x >= 3.5f && x <= 23.0f && z >= -28.0f && z <= -8.0f) return true;
            return x >= -10.5f - extraPadding && x <= 10.5f + extraPadding && z >= -10.5f - extraPadding && z <= 13.5f + extraPadding;
        }

        // =====================================================================
        // ASSETS, LAYERS & PROTOTYPE PREFABS
        // =====================================================================
        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Terrain"))
                AssetDatabase.CreateFolder("Assets", "Terrain");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Terrain"))
                AssetDatabase.CreateFolder("Assets/Prefabs", "Terrain");
        }

        private static void EnsureTerrainNormalMaps()
        {
            string[] normals =
            {
                "Assets/Textures/PBR/TerrainGrass_Normal.png",
                "Assets/Textures/PBR/TerrainDirtPath_Normal.png",
                "Assets/Textures/PBR/DeepSlate_Normal.png",
                "Assets/Textures/PBR/SandstoneGrass_Normal.png"
            };
            foreach (var p in normals)
            {
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    imp.wrapMode = TextureWrapMode.Repeat;
                    imp.SaveAndReimport();
                }
            }
        }

        private static Material GetOrCreateUrpTerrainMaterial()
        {
            const string path = "Assets/Materials/Mat_DeepCoreTerrainURP.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(sh) { name = "Mat_DeepCoreTerrainURP" };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (sh != null && mat.shader != sh)
            {
                mat.shader = sh;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static TerrainLayer[] CreateOrUpdateTerrainLayers()
        {
            return new[]
            {
                CreateOrUpdateLayer("TL_ValleyGrass", "TerrainGrass_Albedo", "TerrainGrass_Normal", 6.5f, 0.14f, 0.0f),
                CreateOrUpdateLayer("TL_QuarryDirtPath", "TerrainDirtPath_Albedo", "TerrainDirtPath_Normal", 5.5f, 0.12f, 0.0f),
                CreateOrUpdateLayer("TL_CliffRockStrata", "DeepSlate_Albedo", "DeepSlate_Normal", 9.0f, 0.16f, 0.05f),
                CreateOrUpdateLayer("TL_QuarrySandstone", "SandstoneGrass_Albedo", "SandstoneGrass_Normal", 7.0f, 0.14f, 0.0f)
            };
        }

        private static TerrainLayer CreateOrUpdateLayer(string layerName, string albedoName, string normalName, float tileMeters, float smoothness, float metallic)
        {
            string path = $"Assets/Terrain/{layerName}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/PBR/{albedoName}.png");
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/PBR/{normalName}.png");
            layer.normalScale = 0.85f;
            layer.tileSize = new Vector2(tileMeters, tileMeters);
            layer.tileOffset = Vector2.zero;
            layer.smoothness = smoothness;
            layer.metallic = metallic;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static TreePrototype[] CreateTreePrototypes()
        {
            var foliageMat = GetOrCreateFoliageMaterial("Mat_PineFoliage", Palette.Hex("#2C6B32"), 0.14f, doubleSided: false, tex: null);
            var barkTex = GetOrCreatePineBarkTexture();
            var barkMat = GetOrCreateFoliageMaterial("Mat_PineBark", Palette.PureWhite, 0.10f, doubleSided: false, tex: barkTex);
            var treeMats = new[] { foliageMat, barkMat };

            var tallPrefab = BuildTerrainPropPrefab("Env_PineTree_Tall", "Assets/Prefabs/Terrain/Tree_PineTall.prefab", addTrunkCollider: true, overrideMaterials: treeMats);
            var broadPrefab = BuildTerrainPropPrefab("Env_PineTree_Broad", "Assets/Prefabs/Terrain/Tree_PineBroad.prefab", addTrunkCollider: true, overrideMaterials: treeMats);
            return new[]
            {
                new TreePrototype { prefab = tallPrefab, bendFactor = 0.25f },
                new TreePrototype { prefab = broadPrefab, bendFactor = 0.20f }
            };
        }

        private static DetailPrototype[] CreateDetailPrototypes()
        {
            var grassBladeMat = GetOrCreateFoliageMaterial("Mat_LushGrassBlade", Palette.Hex("#3E8831"), 0.12f, doubleSided: true, tex: null);
            var flowerTex = GetOrCreateWildflowerTexture();
            var wildflowerMat = GetOrCreateFoliageMaterial("Mat_WildflowerTuft", Palette.PureWhite, 0.14f, doubleSided: true, tex: flowerTex);

            var medPrefab = BuildTerrainPropPrefab("Foliage_GrassClump_Med", "Assets/Prefabs/Terrain/Detail_GrassMed.prefab", addTrunkCollider: false, overrideMaterials: new[] { grassBladeMat });
            var tallPrefab = BuildTerrainPropPrefab("Foliage_GrassClump_Tall", "Assets/Prefabs/Terrain/Detail_GrassTall.prefab", addTrunkCollider: false, overrideMaterials: new[] { grassBladeMat });
            var flowerPrefab = BuildTerrainPropPrefab("Foliage_WildflowerClump", "Assets/Prefabs/Terrain/Detail_Wildflower.prefab", addTrunkCollider: false, overrideMaterials: new[] { wildflowerMat });

            return new[]
            {
                new DetailPrototype
                {
                    prototype = medPrefab,
                    usePrototypeMesh = true,
                    renderMode = DetailRenderMode.VertexLit,
                    useInstancing = true,
                    density = 1.0f,
                    alignToGround = 0.25f,
                    positionJitter = 0.85f,
                    minWidth = 1.00f, maxWidth = 1.55f,
                    minHeight = 0.90f, maxHeight = 1.45f,
                    healthyColor = Palette.Hex("#68B844"),
                    dryColor = Palette.Hex("#8AA846"),
                    noiseSpread = 0.22f
                },
                new DetailPrototype
                {
                    prototype = tallPrefab,
                    usePrototypeMesh = true,
                    renderMode = DetailRenderMode.VertexLit,
                    useInstancing = true,
                    density = 1.0f,
                    alignToGround = 0.25f,
                    positionJitter = 0.85f,
                    minWidth = 1.05f, maxWidth = 1.60f,
                    minHeight = 0.95f, maxHeight = 1.50f,
                    healthyColor = Palette.Hex("#529E3B"),
                    dryColor = Palette.Hex("#7C9C42"),
                    noiseSpread = 0.18f
                },
                new DetailPrototype
                {
                    prototype = flowerPrefab,
                    usePrototypeMesh = true,
                    renderMode = DetailRenderMode.VertexLit,
                    useInstancing = true,
                    density = 1.0f,
                    alignToGround = 0.20f,
                    positionJitter = 0.90f,
                    minWidth = 1.05f, maxWidth = 1.45f,
                    minHeight = 1.00f, maxHeight = 1.40f,
                    healthyColor = Palette.PureWhite,
                    dryColor = Palette.Hex("#F5E8C4"),
                    noiseSpread = 0.30f
                }
            };
        }

        private static Material GetOrCreateFoliageMaterial(string matName, Color baseColor, float smoothness, bool doubleSided, Texture2D tex)
        {
            string path = $"Assets/Materials/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(sh) { name = matName };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (sh != null && mat.shader != sh)
            {
                mat.shader = sh;
            }
            mat.SetColor("_BaseColor", baseColor);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Cull", doubleSided ? 0f : 2f); // 0 = Off (Double-Sided grass blades), 2 = Back
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D GetOrCreatePineBarkTexture()
        {
            const string path = "Assets/Terrain/Tex_PineBark.png";
            var tex = new Texture2D(64, 64, TextureFormat.RGB24, false);
            Color dark = Palette.Hex("#422818");
            Color mid = Palette.Hex("#5E3B24");
            Color hi = Palette.Hex("#784E32");
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float stripe = Mathf.PerlinNoise(x * 0.35f + 3f, y * 0.06f + 7f);
                    float grain = Mathf.PerlinNoise(x * 0.18f + 19f, y * 0.25f + 23f);
                    Color c = Color.Lerp(dark, mid, stripe);
                    c = Color.Lerp(c, hi, Mathf.Clamp01((grain - 0.55f) * 2.2f) * 0.45f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D GetOrCreateWildflowerTexture()
        {
            const string path = "Assets/Terrain/Tex_WildflowerTuft.png";
            var tex = new Texture2D(64, 64, TextureFormat.RGB24, false);
            Color stemBase = Palette.Hex("#2D6B24");
            Color stemTop = Palette.Hex("#479636");
            Color petalGold = Palette.Hex("#F7CB46");
            Color petalTip = Palette.Hex("#FFF3B8");
            for (int y = 0; y < 64; y++)
            {
                float v = y / 63f;
                Color row = v < 0.74f
                    ? Color.Lerp(stemBase, stemTop, v / 0.74f)
                    : Color.Lerp(petalGold, petalTip, (v - 0.74f) / 0.26f);
                for (int x = 0; x < 64; x++)
                    tex.SetPixel(x, y, row);
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null && imp.wrapMode != TextureWrapMode.Clamp)
            {
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static GameObject BuildTerrainPropPrefab(string modelName, string prefabPath, bool addTrunkCollider, Material[] overrideMaterials = null)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{modelName}.fbx");
            if (model == null)
                throw new System.Exception($"Missing terrain model Assets/Models/{modelName}.fbx");

            // Extract mesh & materials onto a clean single-object prefab (Unity DetailPrototype requires MeshRenderer on root!)
            var mfSrc = model.GetComponentInChildren<MeshFilter>(true);
            var mrSrc = model.GetComponentInChildren<MeshRenderer>(true);
            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = mfSrc.sharedMesh;
            var mr = root.AddComponent<MeshRenderer>();

            var mats = overrideMaterials != null ? overrideMaterials : mrSrc.sharedMaterials;
            // Match subMeshCount safely (for single-material grass/wildflower details vs 2-material pine trees)
            int subCount = Mathf.Max(1, mf.sharedMesh.subMeshCount);
            if (mats.Length != subCount)
            {
                var matched = new Material[subCount];
                for (int i = 0; i < subCount; i++)
                    matched[i] = mats[Mathf.Min(i, mats.Length - 1)];
                mats = matched;
            }
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && !mats[i].enableInstancing)
                {
                    mats[i].enableInstancing = true;
                    EditorUtility.SetDirty(mats[i]);
                }
            }
            mr.sharedMaterials = mats;

            if (addTrunkCollider)
            {
                var cap = root.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 1.5f, 0f);
                cap.radius = 0.36f;
                cap.height = 3.2f;
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // =====================================================================
        // MATH HELPERS
        // =====================================================================
        private static float Smoothstep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / Mathf.Max(0.0001f, e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private static float RectMask(float x, float z, float minX, float maxX, float minZ, float maxZ, float feather)
        {
            float dx = Mathf.Max(minX - x, Mathf.Max(0f, x - maxX));
            float dz = Mathf.Max(minZ - z, Mathf.Max(0f, z - maxZ));
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            return 1f - Smoothstep(0f, feather, d);
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
