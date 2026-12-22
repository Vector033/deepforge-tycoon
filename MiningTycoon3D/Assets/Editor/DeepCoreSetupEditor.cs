using System.Collections.Generic;
using DeepCore.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeepCore.Editor
{
    /// <summary>
    /// Idempotent Phase B0 setup tool: Active Input Handling, URP Asset + Global Volume Profile,
    /// TMP Essential Resources, and Palette-driven URP Lit / Emissive / Particle materials.
    /// </summary>
    public static class DeepCoreSetupEditor
    {
        private const string SettingsDir = "Assets/Settings";
        private const string MaterialsDir = "Assets/Materials";
        private const string PbrTexturesDir = "Assets/Textures/PBR";
        private const string RendererPath = SettingsDir + "/DeepCore_Renderer.asset";
        private const string UrpAssetPath = SettingsDir + "/DeepCore_URPAsset.asset";
        private const string VolumeProfilePath = SettingsDir + "/GlobalVolumeProfile.asset";

        [MenuItem("DeepCore/Run Phase B0 Setup")]
        public static string RunPhaseB0Setup()
        {
            EnsureFolder("Assets", "Settings");
            EnsureFolder("Assets", "Materials");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets", "Scenes");

            SetActiveInputHandlerBoth();
            var urpAsset = EnsureUrpAsset();
            var volumeReport = EnsureGlobalVolumeProfile();
            var tmpReport = EnsureTmpEssentials();
            var matReport = GeneratePaletteMaterials();
            var fbxReport = RemapAllFbxMaterials();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"[Phase B0 Complete]\n" +
                   $"- ActiveInputHandler: 2 (Both)\n" +
                   $"- URP Asset: {AssetDatabase.GetAssetPath(urpAsset)} (HDR={urpAsset.supportsHDR}, ShadowDist={urpAsset.shadowDistance}m)\n" +
                   $"- Global Volume: {volumeReport}\n" +
                   $"- TMP Essentials: {tmpReport}\n" +
                   $"- Materials: {matReport}\n" +
                   $"- FBX Remap: {fbxReport}";
        }

        [MenuItem("DeepCore/Remap FBX Materials to URP Palette")]
        public static string RemapAllFbxMaterials()
        {
            string[] fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models" });
            int remappedModels = 0;
            int remappedSlots = 0;

            foreach (string guid in fbxGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;

                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                importer.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.RecursiveUp);

                var objects = AssetDatabase.LoadAllAssetsAtPath(path);
                foreach (var obj in objects)
                {
                    if (obj is Material embeddedMat)
                    {
                        string targetPath = $"{MaterialsDir}/{embeddedMat.name}.mat";
                        var paletteMat = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
                        if (paletteMat != null)
                        {
                            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embeddedMat.name), paletteMat);
                            remappedSlots++;
                        }
                    }
                }

                importer.SaveAndReimport();
                remappedModels++;
            }

            return $"{remappedModels} FBX models, {remappedSlots} material slots remapped";
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, folderName);
        }

        private static void SetActiveInputHandlerBoth()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets != null && assets.Length > 0)
            {
                var so = new SerializedObject(assets[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop != null && prop.intValue != 2)
                {
                    prop.intValue = 2;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static UniversalRenderPipelineAsset EnsureUrpAsset()
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                var ppData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                if (ppData != null)
                    rendererData.postProcessData = ppData;
                AssetDatabase.CreateAsset(rendererData, RendererPath);
                ResourceReloader.ReloadAllNullIn(rendererData, UniversalRenderPipelineAsset.packagePath);
                EditorUtility.SetDirty(rendererData);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
            }

            urpAsset.supportsHDR = true;
            urpAsset.shadowDistance = 60f;
            urpAsset.shadowCascadeCount = 2;
            EditorUtility.SetDirty(urpAsset);

            GraphicsSettings.defaultRenderPipeline = urpAsset;

            int originalQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            QualitySettings.SetQualityLevel(originalQuality, false);

            return urpAsset;
        }

        private static string EnsureGlobalVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile != null)
                AssetDatabase.DeleteAsset(VolumeProfilePath);

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;
            AssetDatabase.AddObjectToAsset(tonemapping, profile);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.1f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.35f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;
            AssetDatabase.AddObjectToAsset(bloom, profile);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 8f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 5f;
            AssetDatabase.AddObjectToAsset(colorAdj, profile);

            EditorUtility.SetDirty(tonemapping);
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(colorAdj);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var reloaded = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            int validCount = 0;
            if (reloaded != null)
            {
                foreach (var c in reloaded.components)
                    if (c != null) validCount++;
            }
            return $"{VolumeProfilePath} ({validCount} persistent overrides)";
        }

        private static string EnsureTmpEssentials()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro/Resources"))
                return "Already imported";

            TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
            return "Imported TMP Essentials";
        }

        private struct MatSpec
        {
            public string Name;
            public Color BaseColor;
            public float Smoothness;
            public float Metallic;
            public float EmissionIntensity;
            public bool ForceEmissionKeyword;
            public bool Transparent;
            public float Alpha;

            public MatSpec(string name, Color color, float roughness, float metallic, float emission,
                bool forceEmissionKeyword = false, bool transparent = false, float alpha = 1f)
            {
                Name = name;
                BaseColor = color;
                Smoothness = Mathf.Clamp01(1f - roughness);
                Metallic = metallic;
                EmissionIntensity = emission;
                ForceEmissionKeyword = forceEmissionKeyword;
                Transparent = transparent;
                Alpha = alpha;
            }
        }

        [MenuItem("DeepCore/Generate V3 Palette Materials")]
        public static string GeneratePaletteMaterials()
        {
            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null)
                throw new System.Exception("Shader 'Universal Render Pipeline/Lit' not found.");

            var particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null)
                throw new System.Exception("Shader 'Universal Render Pipeline/Particles/Unlit' not found.");

            var specs = new List<MatSpec>
            {
                // Matches Blender asset_utils.py PALETTE_SPECS 1:1
                new MatSpec("Mat_Sandstone", Palette.Sandstone, 0.88f, 0.00f, 0f),
                new MatSpec("Mat_Grass", Palette.Grass, 0.85f, 0.00f, 0f),
                new MatSpec("Mat_Timber", Palette.Timber, 0.80f, 0.00f, 0f),
                new MatSpec("Mat_PineNeedles", Palette.PineNeedles, 0.82f, 0.00f, 0f),
                new MatSpec("Mat_Steel", Palette.Steel, 0.42f, 0.80f, 0f),
                new MatSpec("Mat_ReinforcedSteel", Palette.ReinforcedSteel, 0.38f, 0.85f, 0f),
                new MatSpec("Mat_DeepSlate", Palette.DeepSlate, 0.85f, 0.05f, 0f),
                new MatSpec("Mat_Basalt", Palette.Basalt, 0.88f, 0.05f, 0f),
                new MatSpec("Mat_Titanium", Palette.Titanium, 0.32f, 0.90f, 0f),
                new MatSpec("Mat_DarkBelt", Palette.DarkBelt, 0.75f, 0.10f, 0f),
                new MatSpec("Mat_IronOre", Palette.Iron, 0.45f, 0.65f, 0f, forceEmissionKeyword: true),
                new MatSpec("Mat_TinOre", Palette.Tin, 0.35f, 0.85f, 0f, forceEmissionKeyword: true),
                new MatSpec("Mat_OreChunkBase", Palette.PureWhite, 0.32f, 0.35f, 0f, forceEmissionKeyword: true),
                new MatSpec("Mat_AmberTrim", Palette.Amber, 0.40f, 0.30f, 0.6f),
                new MatSpec("Mat_CobaltEmissive", Palette.Cobalt, 0.25f, 0.20f, 2.2f),
                new MatSpec("Mat_CrystalEmissive", Palette.Crystal, 0.18f, 0.10f, 2.4f),
                new MatSpec("Mat_MagmaEmissive", Palette.Magma, 0.30f, 0.10f, 2.8f),
                new MatSpec("Mat_UraniumEmissive", Palette.Uranium, 0.25f, 0.15f, 2.5f),
                new MatSpec("Mat_UnobtainiumEmissive", Palette.Unobtainium, 0.18f, 0.20f, 2.8f),
                new MatSpec("Mat_EmeraldScreen", Palette.Affordable, 0.20f, 0.10f, 2.0f),
                new MatSpec("Mat_CrimsonDynamite", Palette.Unaffordable, 0.55f, 0.05f, 0f),
                new MatSpec("Mat_PadSlate", Palette.Locked, 0.50f, 0.40f, 0f),
                // Gameplay & Pad Semantic Materials
                new MatSpec("Mat_PadAffordable", Palette.Affordable, 0.25f, 0.15f, 1.8f),
                new MatSpec("Mat_PadUnaffordable", Palette.Unaffordable, 0.25f, 0.15f, 1.6f),
                new MatSpec("Mat_PadLocked", Palette.Locked, 0.45f, 0.20f, 0.35f),
                new MatSpec("Mat_ScannerPulse", Palette.Cobalt, 0.15f, 0.10f, 1.8f, transparent: true, alpha: 0.30f),
                new MatSpec("Mat_DynamiteFuse", Palette.Magma, 0.20f, 0.10f, 2.0f, transparent: true, alpha: 0.36f),
                // V3 'The Forge' Obsidian, Bronze, Rarity & Wayfinding Materials
                new MatSpec("Mat_ObsidianUI", Palette.ObsidianCard, 0.85f, 0.10f, 0f),
                new MatSpec("Mat_BronzeGold", Palette.BronzeGold, 0.35f, 0.75f, 0f),
                new MatSpec("Mat_RarityRare", Palette.RarityRare, 0.22f, 0.15f, 2.0f),
                new MatSpec("Mat_RarityEpic", Palette.RarityEpic, 0.22f, 0.15f, 2.2f),
                new MatSpec("Mat_RarityLegendary", Palette.RarityLegendary, 0.20f, 0.20f, 2.4f),
                new MatSpec("Mat_RarityMythic", Palette.RarityMythic, 0.18f, 0.20f, 2.6f),
                new MatSpec("Mat_FloorChevronGlow", Palette.FloorChevronGlow, 0.20f, 0.10f, 2.6f),
                // V3.1 Rare Ore Materials
                new MatSpec("Mat_CopperOre", Palette.Copper, 0.42f, 0.70f, 0f, forceEmissionKeyword: true),
                new MatSpec("Mat_FrostStar", Palette.FrostStar, 0.16f, 0.10f, 2.2f),
                new MatSpec("Mat_CelestialPrismatic", Palette.CelestialPrismatic, 0.14f, 0.20f, 2.8f),
            };

            foreach (var s in specs)
            {
                string path = $"{MaterialsDir}/{s.Name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(litShader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else
                {
                    mat.shader = litShader;
                }

                Color baseCol = s.Transparent ? Palette.WithAlpha(s.BaseColor, s.Alpha) : s.BaseColor;
                mat.SetColor("_BaseColor", baseCol);
                mat.SetFloat("_Smoothness", s.Smoothness);
                mat.SetFloat("_Metallic", s.Metallic);

                if (s.Transparent)
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetFloat("_ZWrite", 0f);
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
                else
                {
                    mat.SetFloat("_Surface", 0f);
                    mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                    mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                    mat.SetFloat("_ZWrite", 1f);
                    mat.SetOverrideTag("RenderType", "Opaque");
                    mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = -1;
                }

                if (s.EmissionIntensity > 0f)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Palette.Hdr(s.BaseColor, s.EmissionIntensity));
                }
                else if (s.ForceEmissionKeyword)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Palette.Clear);
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Palette.Clear);
                }

                EditorUtility.SetDirty(mat);
            }

            // URP Particle Unlit Material (uses ParticleSystem startColor / vertex color)
            string particleMatPath = $"{MaterialsDir}/Mat_ParticleChips.mat";
            var pMat = AssetDatabase.LoadAssetAtPath<Material>(particleMatPath);
            if (pMat == null)
            {
                pMat = new Material(particleShader);
                AssetDatabase.CreateAsset(pMat, particleMatPath);
            }
            else
            {
                pMat.shader = particleShader;
            }
            pMat.SetColor("_BaseColor", Palette.PureWhite);
            pMat.SetFloat("_Surface", 0f); // Opaque crisp low-poly chips
            EditorUtility.SetDirty(pMat);

            // V3 URP Particles/Unlit Additive/Transparent Shockwave Ring Material
            string shockMatPath = $"{MaterialsDir}/Mat_ShockwaveRing.mat";
            var shockMat = AssetDatabase.LoadAssetAtPath<Material>(shockMatPath);
            if (shockMat == null)
            {
                shockMat = new Material(particleShader);
                AssetDatabase.CreateAsset(shockMat, shockMatPath);
            }
            else
            {
                shockMat.shader = particleShader;
            }
            shockMat.SetColor("_BaseColor", Palette.WithAlpha(Palette.ShockwaveOrange, 0.78f));
            shockMat.SetFloat("_Surface", 1f); // Transparent
            shockMat.SetFloat("_Blend", 2f);   // Additive
            shockMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            shockMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            shockMat.SetFloat("_ZWrite", 0f);
            shockMat.SetOverrideTag("RenderType", "Transparent");
            shockMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            shockMat.EnableKeyword("_EMISSION");
            shockMat.SetColor("_EmissionColor", Palette.Hdr(Palette.ShockwaveOrange, 2.2f));
            shockMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(shockMat);

            // V3.1 URP Particles/Unlit Additive Smear Arc Material
            string smearMatPath = $"{MaterialsDir}/Mat_SmearArc.mat";
            var smearMat = AssetDatabase.LoadAssetAtPath<Material>(smearMatPath);
            if (smearMat == null)
            {
                smearMat = new Material(particleShader);
                AssetDatabase.CreateAsset(smearMat, smearMatPath);
            }
            else
            {
                smearMat.shader = particleShader;
            }
            smearMat.SetColor("_BaseColor", Palette.WithAlpha(Palette.PureWhite, 0.85f));
            smearMat.SetFloat("_Surface", 1f); // Transparent
            smearMat.SetFloat("_Blend", 2f);   // Additive
            smearMat.SetFloat("_Cull", 0f);    // Double-sided
            smearMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            smearMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            smearMat.SetFloat("_ZWrite", 0f);
            smearMat.SetOverrideTag("RenderType", "Transparent");
            smearMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            smearMat.EnableKeyword("_EMISSION");
            smearMat.SetColor("_EmissionColor", Palette.Hdr(Palette.PureWhite, 1.8f));
            smearMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(smearMat);

            // V3.1 Procedural 1024px PBR Texture Importers + 8 URP Lit PBR Materials
            int texConfigured = ConfigurePbrTextureImporters();
            int pbrWired = WirePbrTextureMaterials(litShader);

            return $"{specs.Count} URP Lit/Emissive + {pbrWired} PBR Texture Mats ({texConfigured} tex) + 3 URP Particles/Unlit in {MaterialsDir}";
        }

        [MenuItem("DeepCore/Configure V3.1 PBR Textures & Materials")]
        public static string SetupV31PbrMaterialsAndRemap()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string matReport = GeneratePaletteMaterials();
            string fbxReport = RemapAllFbxMaterials();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"{matReport} | {fbxReport}";
        }

        [MenuItem("DeepCore/Verify V3.1 PBR, FBXs & Glyphs")]
        public static string VerifyV31PbrAndGlyphs()
        {
            if (EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;

            string setupReport = SetupV31PbrMaterialsAndRemap();
            string[] fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models" });
            int totalFbx = 0, totalSlots = 0, nullSlots = 0, defMat = 0, nonUrp = 0, noUv = 0, badChildRot = 0;
            var badDetails = new List<string>();

            foreach (string g in fbxGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go == null) continue;
                totalFbx++;

                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null || mf.sharedMesh.uv == null || mf.sharedMesh.uv.Length == 0)
                    {
                        noUv++;
                        badDetails.Add("NoUV:" + p + "/" + mf.name);
                    }
                }

                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        totalSlots++;
                        if (m == null) { nullSlots++; badDetails.Add("Null:" + p); }
                        else if (m.name == "Default-Material" || m.name == "Lit") { defMat++; badDetails.Add("Def:" + p + "->" + m.name); }
                        else if (m.shader == null || !m.shader.name.StartsWith("Universal Render Pipeline/")) { nonUrp++; badDetails.Add("NonURP:" + p + "->" + (m.shader ? m.shader.name : "null")); }
                    }
                }

                foreach (Transform child in go.transform)
                {
                    if (Quaternion.Angle(child.localRotation, Quaternion.identity) > 0.1f)
                    {
                        badChildRot++;
                        badDetails.Add("ChildRot:" + p + "/" + child.name + "=" + child.localEulerAngles);
                    }
                }
            }

            // Verify 8 PBR Materials + Mat_SmearArc + NormalMap TextureImporterType
            string[] pbrNames = { "SandstoneGrass", "WeatheredTimber", "HammeredSteel", "DeepSlate", "GlacialIce", "VolcanicBasalt", "BioCrystal", "ArcaneRuneMetal" };
            int pbrOk = 0, normalMapOk = 0;
            foreach (string pbr in pbrNames)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_{pbr}.mat");
                if (mat != null && mat.GetTexture("_BaseMap") != null && mat.GetTexture("_BumpMap") != null && mat.GetTexture("_MetallicGlossMap") != null)
                    pbrOk++;
                var nrmImp = AssetImporter.GetAtPath($"{PbrTexturesDir}/{pbr}_Normal.png") as TextureImporter;
                if (nrmImp != null && nrmImp.textureType == TextureImporterType.NormalMap)
                    normalMapOk++;
            }
            var smearMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_SmearArc.mat");
            bool smearOk = smearMat != null && smearMat.shader != null && smearMat.shader.name == "Universal Render Pipeline/Particles/Unlit";

            // Verify SegoeUISymbol_Fallback renders all 5 rarity glyphs + check/cross
            var fbFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/SegoeUISymbol_Fallback.asset");
            const string glyphChars = "\u25CB\u25C6\u25B2\u2605\u2726\u2713\u2715"; // ○ ◆ ▲ ★ ✦ ✓ ✕
            List<char> missing = null;
            bool glyphsOk = fbFont != null && fbFont.HasCharacters(glyphChars, out missing);
            string glyphNote = fbFont == null ? "NO_FONT" : (glyphsOk ? "ALL_7_OK" : $"Missing={string.Join(",", missing)}");
            if (fbFont != null && !glyphsOk)
            {
                fbFont.TryAddCharacters(glyphChars, out string failChars);
                EditorUtility.SetDirty(fbFont);
                AssetDatabase.SaveAssets();
                glyphsOk = fbFont.HasCharacters(glyphChars, out missing);
                glyphNote = glyphsOk ? "ADDED_7_OK" : $"STILL_MISSING:{failChars}";
            }

            return $"{setupReport}\n" +
                   $"FBX={totalFbx} Slots={totalSlots} Null={nullSlots} DefMat={defMat} NonURP={nonUrp} NoUV={noUv} BadChildRot={badChildRot}\n" +
                   $"PBRMats={pbrOk}/8 NormalMaps={normalMapOk}/8 SmearArc={smearOk}\n" +
                   $"GlyphsOK={glyphsOk} ({glyphNote})" +
                   (badDetails.Count > 0 ? "\nBad=" + string.Join("; ", badDetails) : "");
        }

        private static int ConfigurePbrTextureImporters()
        {
            if (!AssetDatabase.IsValidFolder(PbrTexturesDir))
                return 0;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { PbrTexturesDir });
            int count = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool isNormal = path.EndsWith("_Normal.png", System.StringComparison.OrdinalIgnoreCase);
                bool isMetallic = path.EndsWith("_MetallicSmoothness.png", System.StringComparison.OrdinalIgnoreCase);

                bool dirty = false;
                var wantType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (importer.textureType != wantType) { importer.textureType = wantType; dirty = true; }
                bool wantSrgb = !(isNormal || isMetallic);
                if (importer.sRGBTexture != wantSrgb) { importer.sRGBTexture = wantSrgb; dirty = true; }
                if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; dirty = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
                if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; dirty = true; }

                if (dirty)
                    importer.SaveAndReimport();
                count++;
            }
            return count;
        }

        private struct PbrMatDef
        {
            public string MatName;
            public string TexPrefix;
            public float EmissionIntensity;

            public PbrMatDef(string matName, string texPrefix, float emissionIntensity = 0f)
            {
                MatName = matName;
                TexPrefix = texPrefix;
                EmissionIntensity = emissionIntensity;
            }
        }

        private static int WirePbrTextureMaterials(Shader litShader)
        {
            var pbrDefs = new[]
            {
                new PbrMatDef("Mat_SandstoneGrass", "SandstoneGrass", 0f),
                new PbrMatDef("Mat_WeatheredTimber", "WeatheredTimber", 0f),
                new PbrMatDef("Mat_HammeredSteel", "HammeredSteel", 0f),
                new PbrMatDef("Mat_DeepSlate", "DeepSlate", 0f),
                new PbrMatDef("Mat_GlacialIce", "GlacialIce", 0.6f),
                new PbrMatDef("Mat_VolcanicBasalt", "VolcanicBasalt", 2.8f),
                new PbrMatDef("Mat_BioCrystal", "BioCrystal", 2.4f),
                new PbrMatDef("Mat_ArcaneRuneMetal", "ArcaneRuneMetal", 2.6f),
            };

            int wired = 0;
            foreach (var def in pbrDefs)
            {
                string path = $"{MaterialsDir}/{def.MatName}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(litShader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else
                {
                    mat.shader = litShader;
                }

                var alb = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesDir}/{def.TexPrefix}_Albedo.png");
                var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesDir}/{def.TexPrefix}_Normal.png");
                var ms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesDir}/{def.TexPrefix}_MetallicSmoothness.png");
                var em = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesDir}/{def.TexPrefix}_Emission.png");

                mat.SetColor("_BaseColor", Palette.PureWhite);
                mat.SetTexture("_BaseMap", alb);
                mat.SetTexture("_BumpMap", nrm);
                mat.SetFloat("_BumpScale", 1.0f);
                if (nrm != null) mat.EnableKeyword("_NORMALMAP");

                mat.SetTexture("_MetallicGlossMap", ms);
                mat.SetFloat("_Metallic", 1.0f);
                mat.SetFloat("_Smoothness", 1.0f);
                if (ms != null) mat.EnableKeyword("_METALLICSPECGLOSSMAP");

                if (em != null && def.EmissionIntensity > 0f)
                {
                    mat.SetTexture("_EmissionMap", em);
                    mat.SetColor("_EmissionColor", Palette.Hdr(Palette.PureWhite, def.EmissionIntensity));
                    mat.EnableKeyword("_EMISSION");
                }
                else
                {
                    mat.SetTexture("_EmissionMap", null);
                    mat.SetColor("_EmissionColor", Palette.Clear);
                    mat.DisableKeyword("_EMISSION");
                }

                EditorUtility.SetDirty(mat);
                wired++;
            }

            // Also apply tactile normal maps onto legacy solid materials while keeping their exact Palette tint
            var normalLinks = new (string matName, string texPrefix)[]
            {
                ("Mat_Sandstone", "SandstoneGrass"),
                ("Mat_Timber", "WeatheredTimber"),
                ("Mat_Steel", "HammeredSteel"),
                ("Mat_ReinforcedSteel", "HammeredSteel"),
                ("Mat_Basalt", "DeepSlate"),
                ("Mat_Titanium", "ArcaneRuneMetal"),
            };
            foreach (var (matName, texPrefix) in normalLinks)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/{matName}.mat");
                var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PbrTexturesDir}/{texPrefix}_Normal.png");
                if (mat != null && nrm != null)
                {
                    mat.SetTexture("_BumpMap", nrm);
                    mat.SetFloat("_BumpScale", 0.75f);
                    mat.EnableKeyword("_NORMALMAP");
                    EditorUtility.SetDirty(mat);
                }
            }

            return wired;
        }
    }
}
