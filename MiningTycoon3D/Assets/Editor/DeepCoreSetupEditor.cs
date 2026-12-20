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

        private static string GeneratePaletteMaterials()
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

            return $"{specs.Count} URP Lit/Emissive + 1 URP Particles/Unlit in {MaterialsDir}";
        }
    }
}
