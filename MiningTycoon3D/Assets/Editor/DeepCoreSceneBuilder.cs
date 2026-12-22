using System.Collections.Generic;
using DeepCore.Core;
using DeepCore.Player;
using DeepCore.Tycoon;
using DeepCore.UI;
using DeepCore.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeepCore.Editor
{
    /// <summary>
    /// V3.1-C Zero-Z-Fighting 5-Zone Open-World Scene & Prefab Builder:
    /// builds PlayerRig (6 Pickaxes), GameplayUICanvas, Staged Forge build prefabs, and all 4 V3.1 PBR scenes:
    /// 01_MainMenu_Hub, 02_TrainingOutpost, 03_DeepCore_OpenWorld (Layers 0..2B..3), 04_CoreSanctuary_Victory.
    /// </summary>
    public static class DeepCoreSceneBuilder
    {
        private const string PlayerRigPrefabPath = "Assets/Prefabs/PlayerRig.prefab";
        private const string ThrownDynPrefabPath = "Assets/Prefabs/ThrownDynamiteVisual.prefab";
        private const string BuildTurboPrefabPath = "Assets/Prefabs/Build_TurboBoost.prefab";
        private const string BuildCorePrefabPath = "Assets/Prefabs/Build_CoreExtractor.prefab";
        private const string VolumeProfilePath = "Assets/Settings/GlobalVolumeProfile.asset";

        [MenuItem("DeepCore/Build All 4 V3.1 Scenes (V3.1-C)")]
        public static string BuildAllScenes()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Stop Play Mode before building scenes.");

            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets", "Scenes");

            CreateThrownDynamitePrefab();
            var playerPrefab = CreatePlayerRigPrefab();
            var uiPrefab = DeepCoreUIBuilder.CreateOrUpdateGameplayCanvasPrefab();
            var turboPrefab = CreateTurboBoostPrefab();
            var coreBuildPrefab = CreateCoreExtractorBuildPrefab();

            BuildScene1MainMenu();
            BuildScene2TrainingOutpost(playerPrefab, uiPrefab, turboPrefab, coreBuildPrefab);
            BuildScene3DeepCoreOpenWorld(playerPrefab, uiPrefab, turboPrefab, coreBuildPrefab);
            BuildScene4CoreSanctuaryVictory(playerPrefab, uiPrefab);

            RegisterBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene("Assets/Scenes/01_MainMenu_Hub.unity", OpenSceneMode.Single);
            return "[V3.1-C Build Complete] Built 6-Pickaxe PlayerRig, 8-Machine Staged Forge prefabs & 4 Zero-Z-Fighting 5-Zone PBR scenes.";
        }

        // =====================================================================
        // PREFABS
        // =====================================================================
        private static GameObject CreateThrownDynamitePrefab()
        {
            var model = LoadModel("Tool_DynamiteBundle");
            var root = new GameObject("ThrownDynamiteVisual");
            var vis = Object.Instantiate(model, root.transform);
            vis.name = "Mesh";
            StripColliders(vis);
            vis.transform.localScale = Vector3.one * 1.15f;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ThrownDynPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateTurboBoostPrefab()
        {
            var model = LoadModel("Machine_TurboRoller");
            var root = Object.Instantiate(model);
            root.name = "Build_TurboBoost";
            StripColliders(root);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, BuildTurboPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateCoreExtractorBuildPrefab()
        {
            var model = LoadModel("Prop_CoreReactorHall");
            var root = Object.Instantiate(model);
            root.name = "Build_CoreExtractor";
            StripColliders(root);
            root.transform.localScale = Vector3.one * 0.48f;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, BuildCorePrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreatePlayerRigPrefab()
        {
            var root = new GameObject("PlayerArmature");
            root.tag = "Player";
            root.layer = LayerMask.NameToLayer("Ignore Raycast");

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.36f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 50f;

            var fps = root.AddComponent<PlayerFPSController>();
            var tools = root.AddComponent<MiningToolController>();

            var camRoot = new GameObject("PlayerCameraRoot");
            camRoot.transform.SetParent(root.transform, false);
            camRoot.transform.localPosition = new Vector3(0f, 1.6f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camRoot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 68f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 260f;
            camGo.AddComponent<AudioListener>();
            var uac = camGo.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;

            var swingWrapper = new GameObject("ToolSwingWrapper");
            swingWrapper.transform.SetParent(camRoot.transform, false);
            swingWrapper.transform.localPosition = new Vector3(0.36f, -0.30f, 0.54f);
            swingWrapper.transform.localRotation = Quaternion.Euler(4f, -8f, 0f);

            var p1 = InstantiateViewModel("Tool_Pickaxe_T1_Iron", swingWrapper.transform, new Vector3(0f, -0.24f, 0.06f), new Vector3(6f, -8f, 6f), 0.9f);
            var p2 = InstantiateViewModel("Tool_Pickaxe_T2_Stonewake", swingWrapper.transform, new Vector3(0f, -0.24f, 0.06f), new Vector3(6f, -8f, 6f), 0.9f);
            var p3 = InstantiateViewModel("Tool_Pickaxe_T3_CobaltCrystal", swingWrapper.transform, new Vector3(0f, -0.24f, 0.06f), new Vector3(6f, -8f, 6f), 0.9f);
            var p4 = InstantiateViewModel("Tool_Pickaxe_T4_Frostspire", swingWrapper.transform, new Vector3(0f, -0.24f, 0.06f), new Vector3(6f, -8f, 6f), 0.9f);
            var p5 = InstantiateViewModel("Tool_Pickaxe_T5_AbyssalDragon", swingWrapper.transform, new Vector3(0f, -0.24f, 0.06f), new Vector3(6f, -8f, 6f), 0.9f);
            var p6 = InstantiateViewModel("Tool_Pickaxe_T6_HeavenlyRelic", swingWrapper.transform, new Vector3(0f, -0.24f, 0.06f), new Vector3(6f, -8f, 6f), 0.9f);
            var dyn = InstantiateViewModel("Tool_DynamiteBundle", swingWrapper.transform, new Vector3(0f, -0.05f, 0.05f), new Vector3(15f, -20f, 12f), 1.0f);
            var scan = InstantiateViewModel("Tool_OreScanner", swingWrapper.transform, new Vector3(0f, -0.08f, 0.05f), new Vector3(-8f, 168f, 0f), 1.0f);

            p2.SetActive(false);
            p3.SetActive(false);
            p4.SetActive(false);
            p5.SetActive(false);
            p6.SetActive(false);
            dyn.SetActive(false);
            scan.SetActive(false);

            var soFps = new SerializedObject(fps);
            soFps.FindProperty("cameraRoot").objectReferenceValue = camRoot.transform;
            soFps.FindProperty("cameraTransform").objectReferenceValue = camGo.transform;
            soFps.ApplyModifiedPropertiesWithoutUndo();

            var soTools = new SerializedObject(tools);
            soTools.FindProperty("playerCamera").objectReferenceValue = cam;
            soTools.FindProperty("fpsController").objectReferenceValue = fps;
            soTools.FindProperty("toolSwingWrapper").objectReferenceValue = swingWrapper.transform;
            soTools.FindProperty("pickaxeT1Model").objectReferenceValue = p1;
            soTools.FindProperty("pickaxeT2Model").objectReferenceValue = p2;
            soTools.FindProperty("pickaxeT3Model").objectReferenceValue = p3;
            soTools.FindProperty("pickaxeT4Model").objectReferenceValue = p4;
            soTools.FindProperty("pickaxeT5Model").objectReferenceValue = p5;
            soTools.FindProperty("pickaxeT6Model").objectReferenceValue = p6;
            soTools.FindProperty("dynamiteHandModel").objectReferenceValue = dyn;
            soTools.FindProperty("scannerHandModel").objectReferenceValue = scan;
            soTools.FindProperty("dynamiteProjectileVisualPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ThrownDynPrefabPath);
            soTools.FindProperty("particleChipsMaterial").objectReferenceValue = LoadMat("Mat_ParticleChips");
            soTools.FindProperty("scannerPulseMaterial").objectReferenceValue = LoadMat("Mat_ScannerPulse");
            soTools.FindProperty("dynamiteFuseMaterial").objectReferenceValue = LoadMat("Mat_DynamiteFuse");
            soTools.FindProperty("smearArcMaterial").objectReferenceValue = LoadMat("Mat_SmearArc");
            soTools.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerRigPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject InstantiateViewModel(string modelName, Transform parent, Vector3 localPos, Vector3 localEuler, float scale)
        {
            var model = LoadModel(modelName);
            var go = Object.Instantiate(model, parent);
            go.name = modelName;
            StripColliders(go);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        // =====================================================================
        // SCENE 1: 01_MainMenu_Hub
        // =====================================================================
        private static void BuildScene1MainMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureAtmosphere(
                sunColor: Palette.SurfaceSun, sunIntensity: 1.25f, sunEuler: new Vector3(40f, -34f, 0f),
                skyAmbient: Palette.Hex("#B8D4EE"), eqAmbient: Palette.Hex("#C9BAA6"), groundAmbient: Palette.Hex("#5C4938"),
                fogColor: Palette.SurfaceFog, fogDensity: 0.002f, useDaylightSkybox: true);

            new GameObject("GameManager").AddComponent<GameManager>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 260f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            var pivot = new GameObject("DioramaPivot");
            pivot.transform.position = new Vector3(-2.0f, 0.8f, 0f);
            camGo.transform.position = pivot.transform.position + new Vector3(0f, 8.2f, 18f);
            camGo.transform.LookAt(pivot.transform.position + Vector3.up * 1.5f);

            var world = new GameObject("OpenWorldValleyPanorama");
            var menuTerrain = DeepCoreTerrainBuilder.BuildValleyTerrain(
                world.transform, "01_MainMenu", DeepCoreTerrainBuilder.ValleyPreset.Scene1MainMenu);
            CreatePrimitive("RefineryDeck", world.transform, PrimitiveType.Cube,
                new Vector3(-1.0f, 0.12f, 1.5f), Vector3.zero, new Vector3(13f, 0.15f, 23f), LoadMat("Mat_HammeredSteel"), false);

            // Central Staged Forge Showcase (Z1: 3.02m pitch + coupler strips)
            float deckY = 0.205f;
            SpawnFbxProp("Machine_RefineryHopper", world.transform, new Vector3(-1.5f, deckY, -8.32f), Quaternion.identity, Vector3.one);
            for (int i = 0; i < 6; i++)
            {
                float segZ = -5.62f + i * 3.02f;
                SpawnFbxProp("Machine_ConveyorSegment", world.transform, new Vector3(-1.5f, deckY, segZ), Quaternion.identity, Vector3.one);
                if (i < 5)
                    CreateConveyorCoupler(world.transform, new Vector3(-1.5f, deckY, segZ + 1.51f), Quaternion.identity);
            }
            SpawnFbxProp("Machine_OreWasher", world.transform, new Vector3(-1.5f, deckY, -5.62f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Machine_BlastSmelter", world.transform, new Vector3(-1.5f, deckY, -2.60f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Machine_ForgePress", world.transform, new Vector3(-1.5f, deckY, 0.42f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Machine_CryoRuneInfuser", world.transform, new Vector3(-1.5f, deckY, 3.44f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Machine_QuantumDuplicator", world.transform, new Vector3(-1.5f, deckY, 6.46f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Machine_SellerTerminal", world.transform, new Vector3(-1.5f, deckY, 12.08f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Machine_AutoMiner", world.transform, new Vector3(-5.0f, deckY, -1.5f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            SpawnFbxProp("Prop_BuildSocket", world.transform, new Vector3(2.8f, deckY, -0.5f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Prop_BuildSocket", world.transform, new Vector3(2.8f, deckY, 3.2f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Env_TunnelArch", world.transform, new Vector3(5.5f, 0.12f, 14.5f), Quaternion.Euler(0f, -25f, 0f), Vector3.one * 1.15f);

            // East Timber Forge Canopy + Foreman Moro + Forge Anvil beside the Refinery Deck
            SpawnFbxProp("Env_TimberForgeCanopy", world.transform, new Vector3(8.5f, 0.08f, -4.5f), Quaternion.Euler(0f, -25f, 0f), Vector3.one);
            SpawnForemanAndAnvil(world.transform, new Vector3(7.6f, 0.12f, -4.2f), Quaternion.Euler(0f, 145f, 0f),
                new Vector3(8.4f, 0.12f, -4.9f), Quaternion.Euler(0f, 35f, 0f), addCollider: false);
            CreatePointLight("Light_MenuForgeCanopy", world.transform, new Vector3(8.5f, 2.8f, -4.5f), Palette.Amber, 24f, 14f);

            // Swaying Lantern Posts framing the valley sightline to Mine Arch
            SpawnLanternPost(world.transform, "Lantern_Menu_1", new Vector3(-5.5f, deckY, -7.2f), Quaternion.Euler(0f, 90f, 0f), Palette.Amber, 18f, 12f);
            SpawnLanternPost(world.transform, "Lantern_Menu_2", new Vector3(4.8f, 0.12f, -1.5f), Quaternion.Euler(0f, -70f, 0f), Palette.Amber, 18f, 12f);
            SpawnLanternPost(world.transform, "Lantern_Menu_3", new Vector3(4.8f, 0.12f, 6.2f), Quaternion.Euler(0f, -110f, 0f), Palette.Amber, 18f, 12f);
            SpawnLanternPost(world.transform, "Lantern_Menu_4", new Vector3(1.2f, 0.12f, 11.8f), Quaternion.Euler(0f, 45f, 0f), Palette.Amber, 18f, 12f);

            // V3.1 PBR Rocks showcase (snapped onto Unity Native Terrain height)
            SpawnFbxProp("Rock_PebbleCluster", world.transform, new Vector3(6.8f, DeepCoreTerrainBuilder.SampleWorldHeight(menuTerrain, 6.8f, -9.2f), -9.2f), Quaternion.Euler(0f, 15f, 0f), Vector3.one * 1.25f);
            SpawnFbxProp("Rock_IronBoulder", world.transform, new Vector3(11.6f, DeepCoreTerrainBuilder.SampleWorldHeight(menuTerrain, 11.6f, -1.8f), -1.8f), Quaternion.Euler(0f, 20f, 0f), Vector3.one * 1.3f);
            SpawnFbxProp("Rock_BasaltColumn", world.transform, new Vector3(-7.6f, DeepCoreTerrainBuilder.SampleWorldHeight(menuTerrain, -7.6f, 2.8f), 2.8f), Quaternion.Euler(0f, -35f, 0f), Vector3.one * 1.25f);
            SpawnFbxProp("Rock_CrystalSpire", world.transform, new Vector3(8.5f, DeepCoreTerrainBuilder.SampleWorldHeight(menuTerrain, 8.5f, 5.2f), 5.2f), Quaternion.Euler(0f, 70f, 0f), Vector3.one * 1.15f);
            SpawnFbxProp("Rock_FrostStarCluster", world.transform, new Vector3(10.8f, DeepCoreTerrainBuilder.SampleWorldHeight(menuTerrain, 10.8f, 8.8f), 8.8f), Quaternion.Euler(0f, -45f, 0f), Vector3.one * 1.15f);

            Vector3[] boulderPositions = {
                new Vector3(-9f, 0f, -11f), new Vector3(10f, 0f, -12f), new Vector3(16f, 0f, 14f)
            };
            for (int i = 0; i < boulderPositions.Length; i++)
            {
                Vector3 bp = boulderPositions[i];
                bp.y = DeepCoreTerrainBuilder.SampleWorldHeight(menuTerrain, bp.x, bp.z) - 0.08f;
                SpawnKitProp("Env_QuarryBoulder", world.transform, bp, Quaternion.Euler(0f, i * 65f, 0f), Vector3.one * 2.0f);
            }

            DeepCoreUIBuilder.EnsureEventSystem();
            DeepCoreUIBuilder.BuildMainMenuCanvas(camGo.transform, pivot.transform);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/01_MainMenu_Hub.unity");
        }

        // =====================================================================
        // SCENE 2: 02_TrainingOutpost
        // =====================================================================
        private static void BuildScene2TrainingOutpost(GameObject playerPrefab, GameObject uiPrefab, GameObject turboPrefab, GameObject coreBuildPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureAtmosphere(
                sunColor: Palette.SurfaceSun, sunIntensity: 1.25f, sunEuler: new Vector3(44f, -38f, 0f),
                skyAmbient: Palette.Hex("#B8D4EE"), eqAmbient: Palette.Hex("#C9BAA6"), groundAmbient: Palette.Hex("#5C4938"),
                fogColor: Palette.SurfaceFog, fogDensity: 0.002f, useDaylightSkybox: true);

            new GameObject("GameManager").AddComponent<GameManager>();
            DeepCoreUIBuilder.EnsureEventSystem();
            PrefabUtility.InstantiatePrefab(uiPrefab);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(0f, 0.1f, -10.5f);
            player.transform.rotation = Quaternion.identity;

            var baseSpawn = new GameObject("TrainingSpawnPoint");
            baseSpawn.transform.position = new Vector3(0f, 0.15f, -10.5f);
            var collapseMgr = new GameObject("MineCollapseManager").AddComponent<MineCollapseManager>();
            collapseMgr.ConfigureBaseSpawn(baseSpawn.transform, 0f, timerEnabled: false);
            CreateWayfindingChevronPath();

            // Compact 60-Second PBR Quarry Arena on Unity Native Terrain (3-pass valley + 3D grass + instanced pines)
            var env = new GameObject("Environment");
            DeepCoreTerrainBuilder.BuildValleyTerrain(
                env.transform, "02_TrainingOutpost", DeepCoreTerrainBuilder.ValleyPreset.Scene2TrainingOutpost);

            // Foreman Moro + Forge Anvil + Timber Canopy right at spawn
            SpawnFbxProp("Env_TimberForgeCanopy", env.transform, new Vector3(-1.9f, -0.03f, -7.5f), Quaternion.Euler(0f, 15f, 0f), new Vector3(0.85f, 0.9f, 0.85f));
            SpawnForemanAndAnvil(env.transform, new Vector3(-2.3f, 0f, -7.2f), Quaternion.Euler(0f, 142f, 0f),
                new Vector3(-1.55f, 0f, -7.95f), Quaternion.Euler(0f, 30f, 0f), addCollider: true);

            // Lantern Posts guiding from Spawn -> Staged Forge -> Express Mine Portal
            SpawnLanternPost(env.transform, "Lantern_Outpost_1", new Vector3(-3.4f, 0f, -9.2f), Quaternion.Euler(0f, 65f, 0f), Palette.Amber, 18f, 12f);
            SpawnLanternPost(env.transform, "Lantern_Outpost_2", new Vector3(2.8f, 0f, -7.8f), Quaternion.Euler(0f, -95f, 0f), Palette.Amber, 18f, 12f);
            SpawnLanternPost(env.transform, "Lantern_Outpost_3", new Vector3(-2.8f, 0f, 9.6f), Quaternion.Euler(0f, 90f, 0f), Palette.Amber, 18f, 12f);
            SpawnLanternPost(env.transform, "Lantern_Outpost_4", new Vector3(2.8f, 0f, 11.4f), Quaternion.Euler(0f, -90f, 0f), Palette.Cobalt, 22f, 13f);

            // 1. Staged Forge Training Line: Hopper -> Washer -> Smelter -> Forge Press -> Seller (Z1: 3.02m pitch)
            var tycoon = new GameObject("TrainingFactoryPlot");
            CreatePrimitive("RefineryPad", tycoon.transform, PrimitiveType.Cube,
                new Vector3(-5.0f, 0.010f, 0.9f), Vector3.zero, new Vector3(6.5f, 0.040f, 19.6f), LoadMat("Mat_HammeredSteel"), true);

            const float trainSockY = 0.036f;
            const float trainBeltY = 0.038f;
            var spine = BuildConveyorSpine(tycoon.transform, new[]
            {
                new Vector3(-5.0f, 0.688f, -5.8f),
                new Vector3(-5.0f, 0.688f, 1.02f),
                new Vector3(-5.0f, 0.688f, 7.6f)
            }, segmentPositions: new[]
            {
                new Vector3(-5.0f, trainBeltY, -3.51f),
                new Vector3(-5.0f, trainBeltY, -0.49f),
                new Vector3(-5.0f, trainBeltY, 2.53f),
                new Vector3(-5.0f, trainBeltY, 5.55f)
            }, segmentRotations: new[]
            {
                Quaternion.identity, Quaternion.identity, Quaternion.identity, Quaternion.identity
            }, couplerPositions: new[]
            {
                new Vector3(-5.0f, trainBeltY, -2.00f),
                new Vector3(-5.0f, trainBeltY, 1.02f),
                new Vector3(-5.0f, trainBeltY, 4.04f)
            }, couplerRotations: new[]
            {
                Quaternion.identity, Quaternion.identity, Quaternion.identity
            });

            SpawnStationMachine("RefineryHopper", "Machine_RefineryHopper", tycoon.transform,
                new Vector3(-5.0f, trainSockY, -6.21f), Quaternion.identity, MachineRole.Hopper, spine, 1f);
            SpawnStationMachine("SellerTerminal", "Machine_SellerTerminal", tycoon.transform,
                new Vector3(-5.0f, trainSockY, 8.15f), Quaternion.identity, MachineRole.Seller, spine, 1f);

            CreateBuildSocket(tycoon.transform, "Train_Socket_01", new Vector3(-5.0f, trainSockY, -3.51f), Quaternion.identity, spine);
            CreateBuildSocket(tycoon.transform, "Train_Socket_02", new Vector3(-5.0f, trainSockY, -0.49f), Quaternion.identity, spine);
            CreateBuildSocket(tycoon.transform, "Train_Socket_03", new Vector3(-5.0f, trainSockY, 2.53f), Quaternion.identity, spine);
            CreateWorldSign("BuildTutorialSign", tycoon.transform, new Vector3(-5.0f, 2.75f, -0.49f),
                "STEP 2: PRESS [B] FOR STAGED FORGE\n[1] WASHER -> [2] SMELTER -> [3] PRESS", Palette.Cobalt, fontSize: 1.05f);

            var buildMgrGo = new GameObject("FactoryBuildManager");
            var buildMgr = buildMgrGo.AddComponent<FactoryBuildManager>();
            buildMgr.ConfigurePrefabs(
                tycoon.transform,
                LoadModel("Machine_OreWasher"),
                LoadModel("Machine_BlastSmelter"),
                LoadModel("Machine_QuantumDuplicator"),
                turboPrefab,
                LoadModel("Machine_AutoMiner"),
                coreBuildPrefab,
                LoadMat("Mat_ParticleChips"),
                LoadModel("Machine_ForgePress"),
                LoadModel("Machine_CryoRuneInfuser"));

            // 3 Pebble Cluster nodes right next to spawn for Ch.1 "Mine 3 Rocks" + Combo / [Q] Dash sign
            CreateOreNode("OreNode_Pebble_Training_1", env.transform, new Vector3(-0.6f, 0f, -4.2f), OreType.Tin, 20f, RockArchetype.Pebble);
            CreateOreNode("OreNode_Pebble_Training_2", env.transform, new Vector3(1.6f, 0f, -5.0f), OreType.Copper, 20f, RockArchetype.Pebble);
            CreateOreNode("OreNode_Pebble_Training_3", env.transform, new Vector3(-0.6f, 0f, -1.5f), OreType.Tin, 20f, RockArchetype.Pebble);
            CreateWorldSign("MineTutorialSign", env.transform, new Vector3(-0.6f, 2.75f, -4.2f),
                "STEP 1: CLICK [1] 3-HIT COMBO + [Q] DASH\nDEPOSIT AT HOPPER [E]", Palette.Amber, fontSize: 0.95f);

            // 2. Breakable Rock Block ([2] Dynamite Sign) guarding IronBoulder
            CreatePrimitive("AlcoveSideL", env.transform, PrimitiveType.Cube,
                new Vector3(5.0f, 1.48f, 8.5f), Vector3.zero, new Vector3(1.5f, 3.04f, 5.0f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("AlcoveSideR", env.transform, PrimitiveType.Cube,
                new Vector3(10.5f, 1.48f, 8.5f), Vector3.zero, new Vector3(1.5f, 3.04f, 5.0f), LoadMat("Mat_DeepSlate"), true);
            CreateBreakableRock("BreakableRock_Training", env.transform, new Vector3(7.75f, 0f, 6.2f), Quaternion.identity,
                "Cracked Outpost Rock", 45f, 25, true, "STEP 3: THROW DYNAMITE [2]\nTO BREACH ROCK BARRIER");
            CreateOreNode("OreNode_Reward_Iron", env.transform, new Vector3(7.75f, 0f, 9.5f), OreType.Iron, 45f, RockArchetype.IronBoulder);

            // 3. Docile Monster_CrystalCrawler Telegraph Pen (Z3: zero-Z-fighting rails + 1.15m corner posts)
            CreatePrimitive("PenFloor", env.transform, PrimitiveType.Cube,
                new Vector3(6.8f, 0.035f, -3.5f), Vector3.zero, new Vector3(6.0f, 0.09f, 6.0f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("PenRailFront", env.transform, PrimitiveType.Cube,
                new Vector3(6.8f, 0.52f, -6.4f), Vector3.zero, new Vector3(5.42f, 0.88f, 0.24f), LoadMat("Mat_Timber"), true);
            CreatePrimitive("PenRailBack", env.transform, PrimitiveType.Cube,
                new Vector3(6.8f, 0.52f, -0.6f), Vector3.zero, new Vector3(5.42f, 0.88f, 0.24f), LoadMat("Mat_Timber"), true);
            CreatePrimitive("PenRailLeft", env.transform, PrimitiveType.Cube,
                new Vector3(3.9f, 0.52f, -3.5f), Vector3.zero, new Vector3(0.24f, 0.88f, 5.42f), LoadMat("Mat_Timber"), true);
            CreatePrimitive("PenRailRight", env.transform, PrimitiveType.Cube,
                new Vector3(9.7f, 0.52f, -3.5f), Vector3.zero, new Vector3(0.24f, 0.88f, 5.42f), LoadMat("Mat_Timber"), true);
            Vector3[] penPostPos = {
                new Vector3(3.9f, 0.555f, -6.4f), new Vector3(9.7f, 0.555f, -6.4f),
                new Vector3(3.9f, 0.555f, -0.6f), new Vector3(9.7f, 0.555f, -0.6f)
            };
            for (int i = 0; i < penPostPos.Length; i++)
                CreatePrimitive($"PenPost_{i + 1}", env.transform, PrimitiveType.Cube,
                    penPostPos[i], Vector3.zero, new Vector3(0.36f, 1.15f, 0.36f), LoadMat("Mat_ReinforcedSteel"), true);

            CreateCaveMonster("Dummy_CrystalCrawler", env.transform, new Vector3(6.8f, 0.08f, -3.5f),
                Quaternion.Euler(0f, 180f, 0f), MonsterArchetype.CrystalCrawler, trainingDummy: true);
            CreateWorldSign("MonsterTutorialSign", env.transform, new Vector3(6.8f, 2.65f, -3.5f),
                "TELEGRAPH TRAINING PEN\nRED RING = ATTACK WARNING", Palette.TelegraphRed, fontSize: 1.15f);

            // 4. Express Mine Portal -> 03_DeepCore_OpenWorld
            var portal = CreatePortal("ExpressMinePortal", "Env_TunnelArch", "", env.transform,
                new Vector3(0f, 0f, 14.5f), Quaternion.identity,
                GameManager.SceneDeepCoreOpenWorld, "Express Mine Portal -> DeepCore Open World", "", "");
            CreatePrimitive("ExpressPortalGlow", portal.transform, PrimitiveType.Cube,
                new Vector3(0f, 2.0f, 0.3f), Vector3.zero, new Vector3(3.6f, 3.8f, 0.25f), LoadMat("Mat_ScannerPulse"), false);
            CreatePointLight("Light_ExpressPortal", portal.transform, new Vector3(0f, 3.2f, -1.5f), Palette.Cobalt, 65f, 18f);
            CreateWorldSign("ExpressPortalSign", portal.transform, new Vector3(0f, 4.9f, -0.8f),
                "EXPRESS MINE PORTAL [E]\nENTER DEEPCORE OPEN WORLD", Palette.Affordable, fontSize: 1.35f);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/02_TrainingOutpost.unity");
        }

        // =====================================================================
        // SCENE 3: 03_DeepCore_OpenWorld (Seamless Surface -> -56m Core)
        // =====================================================================
        private static void BuildScene3DeepCoreOpenWorld(GameObject playerPrefab, GameObject uiPrefab, GameObject turboPrefab, GameObject coreBuildPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureAtmosphere(
                sunColor: Palette.SurfaceSun, sunIntensity: 1.25f, sunEuler: new Vector3(44f, -38f, 0f),
                skyAmbient: Palette.Hex("#B8D4EE"), eqAmbient: Palette.Hex("#C9BAA6"), groundAmbient: Palette.Hex("#5C4938"),
                fogColor: Palette.SurfaceFog, fogDensity: 0.0018f, useDaylightSkybox: true);

            new GameObject("GameManager").AddComponent<GameManager>();
            DeepCoreUIBuilder.EnsureEventSystem();
            PrefabUtility.InstantiatePrefab(uiPrefab);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(5.2f, 0.15f, -16.5f);
            player.transform.rotation = Quaternion.Euler(0f, -14f, 0f);

            var baseSpawn = new GameObject("SurfaceBaseSpawnPoint");
            baseSpawn.transform.position = new Vector3(5.2f, 0.15f, -16.5f);
            var collapseMgr = new GameObject("MineCollapseManager").AddComponent<MineCollapseManager>();
            collapseMgr.ConfigureBaseSpawn(baseSpawn.transform, -14f, timerEnabled: true);
            CreateWayfindingChevronPath();

            // =================================================================
            // ZONE A: SURFACE VALLEY BASE (Unity Native 180m Terrain + SetHoles Mine Mouth)
            // =================================================================
            var surface = new GameObject("SurfaceValleyBase");
            var surfaceTerrain = DeepCoreTerrainBuilder.BuildValleyTerrain(
                surface.transform, "03_DeepCore_OpenWorld", DeepCoreTerrainBuilder.ValleyPreset.Scene3OpenWorld);

            // Sculpted dark-slate crag outcrops framing the North Mine Arch seamlessly into the Unity Terrain mountainside
            SpawnFbxProp("Env_CaveWallCrag_Slate", surface.transform, new Vector3(-8.8f, -0.10f, 24.0f), Quaternion.Euler(0f, 16f, 0f), new Vector3(1.55f, 1.65f, 1.50f), addBoxColliders: true);
            SpawnFbxProp("Env_CaveWallCrag_Slate", surface.transform, new Vector3(8.8f, -0.10f, 24.0f), Quaternion.Euler(0f, -16f, 0f), new Vector3(1.55f, 1.65f, 1.50f), addBoxColliders: true);
            SpawnFbxProp("Env_CaveWallCrag_Slate", surface.transform, new Vector3(0.0f, 7.60f, 24.6f), Quaternion.Euler(84f, 0f, 0f), new Vector3(2.90f, 1.95f, 1.65f), addBoxColliders: false);
            SpawnFbxProp("Env_CaveWallCrag_Slate", surface.transform, new Vector3(0.0f, 6.75f, 26.3f), Quaternion.Euler(14f, 0f, 0f), new Vector3(3.15f, 1.45f, 1.75f), addBoxColliders: false);

            Vector3[] boulderPos = {
                new Vector3(-15f, 0f, -13f), new Vector3(18.5f, 0f, -14.5f),
                new Vector3(18f, 0f, 9f), new Vector3(-16f, 0f, 12f)
            };
            for (int i = 0; i < boulderPos.Length; i++)
            {
                Vector3 bp = boulderPos[i];
                bp.y = DeepCoreTerrainBuilder.SampleWorldHeight(surfaceTerrain, bp.x, bp.z) - 0.10f;
                SpawnKitProp("Env_QuarryBoulder", surface.transform, bp, Quaternion.Euler(0f, i * 75f, 0f), Vector3.one * 2.1f, addCollider: true);
            }

            // East Timber Forge Plaza (Env_TimberForgeCanopy + Foreman Moro + Forge Anvil)
            SpawnFbxProp("Env_TimberForgeCanopy", surface.transform, new Vector3(10.6f, -0.03f, -12.4f), Quaternion.Euler(0f, -18f, 0f), Vector3.one);
            SpawnForemanAndAnvil(surface.transform, new Vector3(9.6f, 0f, -12.0f), Quaternion.Euler(0f, 195f, 0f),
                new Vector3(10.45f, 0f, -12.8f), Quaternion.Euler(0f, 40f, 0f), addCollider: true);
            CreatePointLight("Light_EastForgeCanopy", surface.transform, new Vector3(10.6f, 3.0f, -12.4f), Palette.Amber, 26f, 14f);

            // Lantern-lined path from Spawn -> Factory -> Mine Entrance
            SpawnLanternPost(surface.transform, "Lantern_Surface_1", new Vector3(6.6f, 0f, -13.2f), Quaternion.Euler(0f, -95f, 0f), Palette.Amber, 18f, 12f);
            SpawnLanternPost(surface.transform, "Lantern_Surface_2", new Vector3(-10.5f, 0f, -8.2f), Quaternion.Euler(0f, 90f, 0f), Palette.Amber, 18f, 12f);
            SpawnLanternPost(surface.transform, "Lantern_Surface_3", new Vector3(7.4f, 0f, -4.5f), Quaternion.Euler(0f, -90f, 0f), Palette.Amber, 18f, 12f);
            SpawnLanternPost(surface.transform, "Lantern_Surface_4", new Vector3(7.4f, 0f, 6.5f), Quaternion.Euler(0f, -90f, 0f), Palette.Amber, 18f, 12f);
            SpawnLanternPost(surface.transform, "Lantern_Surface_5", new Vector3(-4.8f, 0f, 16.5f), Quaternion.Euler(0f, 90f, 0f), Palette.Amber, 22f, 13f);
            SpawnLanternPost(surface.transform, "Lantern_Surface_6", new Vector3(4.8f, 0f, 16.5f), Quaternion.Euler(0f, -90f, 0f), Palette.Amber, 22f, 13f);

            // --- Central 10-Socket Staged Forge U-Pad (Z1: 3.02m pitch; pad top +0.030f, sockets +0.036f, belts +0.038f) ---
            var factory = new GameObject("CentralModularFactory");
            CreatePrimitive("FactoryFoundationPad", factory.transform, PrimitiveType.Cube,
                new Vector3(-3.375f, 0.010f, 0.8f), Vector3.zero, new Vector3(18.25f, 0.040f, 23.0f), LoadMat("Mat_HammeredSteel"), true);

            const float sockY = 0.036f;
            const float beltY = 0.038f;
            const float crossBeltY = 0.046f;

            var spineWaypoints = new[]
            {
                new Vector3(-7.5f, 0.688f, -7.2f),
                new Vector3(-7.5f, 0.688f, 9.24f),
                new Vector3(1.5f, 0.688f, 9.24f),
                new Vector3(1.5f, 0.688f, -7.2f)
            };
            var segPos = new List<Vector3>();
            var segRot = new List<Quaternion>();
            var coupPos = new List<Vector3>();
            var coupRot = new List<Quaternion>();
            for (int i = 0; i < 5; i++)
            {
                float z = -5.20f + i * 3.02f;
                segPos.Add(new Vector3(-7.5f, beltY, z));
                segRot.Add(Quaternion.identity);
                if (i < 4)
                {
                    coupPos.Add(new Vector3(-7.5f, beltY, z + 1.51f));
                    coupRot.Add(Quaternion.identity);
                }
            }
            // Cross U-turn segments elevated +0.008m above straight legs and clear of West/East legs in Z (Z1)
            segPos.Add(new Vector3(-4.52f, crossBeltY, 9.24f)); segRot.Add(Quaternion.Euler(0f, 90f, 0f));
            segPos.Add(new Vector3(-1.50f, crossBeltY, 9.24f)); segRot.Add(Quaternion.Euler(0f, 90f, 0f));
            coupPos.Add(new Vector3(-3.01f, crossBeltY, 9.24f)); coupRot.Add(Quaternion.Euler(0f, 90f, 0f));
            for (int i = 0; i < 5; i++)
            {
                float z = 6.88f - i * 3.02f;
                segPos.Add(new Vector3(1.5f, beltY, z));
                segRot.Add(Quaternion.Euler(0f, 180f, 0f));
                if (i < 4)
                {
                    coupPos.Add(new Vector3(1.5f, beltY, z - 1.51f));
                    coupRot.Add(Quaternion.Euler(0f, 180f, 0f));
                }
            }
            var spine = BuildConveyorSpine(factory.transform, spineWaypoints, segPos.ToArray(), segRot.ToArray(), coupPos.ToArray(), coupRot.ToArray());

            // Seamless 90-degree U-Turn Corner Turntables + short connecting belt bridges (zero gap, zero Z-fighting)
            SpawnFbxProp("Machine_ConveyorCorner", spine.transform, new Vector3(-7.5f, beltY + 0.004f, 9.24f), Quaternion.identity, Vector3.one, addBoxColliders: true);
            SpawnFbxProp("Machine_ConveyorCorner", spine.transform, new Vector3(1.5f, beltY + 0.004f, 9.24f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, addBoxColliders: true);
            SpawnFbxProp("Machine_ConveyorSegment", spine.transform, new Vector3(-6.36f, crossBeltY, 9.24f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1f, 1f, 0.22f), addBoxColliders: true);
            SpawnFbxProp("Machine_ConveyorSegment", spine.transform, new Vector3(0.34f, crossBeltY, 9.24f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1f, 1f, 0.22f), addBoxColliders: true);

            SpawnStationMachine("RefineryHopper", "Machine_RefineryHopper", factory.transform,
                new Vector3(-7.5f, sockY, -7.90f), Quaternion.identity, MachineRole.Hopper, spine, 1f);
            SpawnStationMachine("SellerTerminal", "Machine_SellerTerminal", factory.transform,
                new Vector3(1.5f, sockY, -7.80f), Quaternion.Euler(0f, 180f, 0f), MachineRole.Seller, spine, 1f);

            // 10 Modular Floor Sockets along U-Spine (strictly +6mm above FactoryFoundationPad top +0.030f)
            Vector3[] socketPositions = {
                new Vector3(-7.5f, sockY, -4.5f),
                new Vector3(-7.5f, sockY, -1.2f),
                new Vector3(-7.5f, sockY, 2.2f),
                new Vector3(-7.5f, sockY, 5.6f),
                new Vector3(-4.52f, sockY, 9.24f),
                new Vector3(-1.50f, sockY, 9.24f),
                new Vector3(1.5f, sockY, 5.6f),
                new Vector3(1.5f, sockY, 2.2f),
                new Vector3(1.5f, sockY, -1.2f),
                new Vector3(1.5f, sockY, -4.5f)
            };
            Quaternion[] socketRotations = {
                Quaternion.identity, Quaternion.identity, Quaternion.identity, Quaternion.identity,
                Quaternion.Euler(0f, 90f, 0f), Quaternion.Euler(0f, 90f, 0f),
                Quaternion.Euler(0f, 180f, 0f), Quaternion.Euler(0f, 180f, 0f),
                Quaternion.Euler(0f, 180f, 0f), Quaternion.Euler(0f, 180f, 0f)
            };
            for (int i = 0; i < 10; i++)
                CreateBuildSocket(factory.transform, $"Socket_{i + 1:D2}", socketPositions[i], socketRotations[i], spine);

            // 2 Auto-Miner side sockets flanking the West Hopper leg (cleanly inside pad X=-12.50..+5.75)
            CreateBuildSocket(factory.transform, "AutoMiner_01", new Vector3(-10.8f, sockY, -2.0f), Quaternion.Euler(0f, 90f, 0f),
                spine, allowAll: false, restricted: BuildableMachineType.BiomeAutoMiner);
            CreateBuildSocket(factory.transform, "AutoMiner_02", new Vector3(-10.8f, sockY, 3.5f), Quaternion.Euler(0f, 90f, 0f),
                spine, allowAll: false, restricted: BuildableMachineType.BiomeAutoMiner);

            CreateWorldSign("FactoryBuildSignifier", factory.transform, new Vector3(-3.0f, 3.55f, -7.8f),
                "STAGED FORGE U-PAD (10 SOCKETS)\n[B] BUILD WASHER->SMELTER->PRESS->INFUSER | [X] REFUND", Palette.Amber, fontSize: 1.15f);

            var buildMgr = new GameObject("FactoryBuildManager").AddComponent<FactoryBuildManager>();
            buildMgr.ConfigurePrefabs(
                factory.transform,
                LoadModel("Machine_OreWasher"),
                LoadModel("Machine_BlastSmelter"),
                LoadModel("Machine_QuantumDuplicator"),
                turboPrefab,
                LoadModel("Machine_AutoMiner"),
                coreBuildPrefab,
                LoadMat("Mat_ParticleChips"),
                LoadModel("Machine_ForgePress"),
                LoadModel("Machine_CryoRuneInfuser"));

            // Grand Braced Mine Entrance Arch at Z = +22
            var entrance = new GameObject("MineEntrance");
            entrance.transform.SetParent(surface.transform, false);
            SpawnFbxProp("Env_TunnelArch", entrance.transform, new Vector3(0f, 0f, 22f), Quaternion.identity, new Vector3(1.45f, 1.35f, 1.25f), addBoxColliders: false);
            CreatePointLight("Light_MineMouth", entrance.transform, new Vector3(0f, 5.2f, 21f), Palette.Amber, 70f, 24f);
            CreateWorldSign("MineEntranceSign", entrance.transform, new Vector3(0f, 5.65f, 18.6f),
                "DEEPCORE MINE SHAFT\nLAYER 1 SHAFT -> LAYER 2 CAVERN -> 2B FROSTSPIRE -> LAYER 3 CALDERA", Palette.Amber);

            // Layer 0 Ores: 6 Tin + 4 Copper across East Valley Meadow
            var ores = new GameObject("OreClusters");
            Vector3[] surfaceTin = {
                new Vector3(9.5f, 0f, -6.5f), new Vector3(13.5f, 0f, -5.0f), new Vector3(11.0f, 0f, -1.0f),
                new Vector3(15.5f, 0f, -2.0f), new Vector3(12.5f, 0f, 4.0f), new Vector3(16.5f, 0f, 6.5f)
            };
            for (int i = 0; i < surfaceTin.Length; i++)
            {
                Vector3 p = surfaceTin[i];
                p.y = DeepCoreTerrainBuilder.SampleWorldHeight(surfaceTerrain, p.x, p.z);
                CreateOreNode($"Surface_Tin_{i + 1}", ores.transform, p, OreType.Tin, 20f, RockArchetype.Pebble);
            }

            Vector3[] surfaceCopper = {
                new Vector3(9.5f, 0f, 9.5f), new Vector3(14.5f, 0f, 12.0f),
                new Vector3(18.5f, 0f, 1.5f), new Vector3(17.5f, 0f, -9.0f)
            };
            for (int i = 0; i < surfaceCopper.Length; i++)
            {
                Vector3 p = surfaceCopper[i];
                p.y = DeepCoreTerrainBuilder.SampleWorldHeight(surfaceTerrain, p.x, p.z);
                CreateOreNode($"Surface_Copper_{i + 1}", ores.transform, p, OreType.Copper, 25f, RockArchetype.Pebble);
            }

            // =================================================================
            // ZONE B: LAYER 1 — RUINED QUARRY SHAFT (Hybrid Unity Native Terrain + Sculpted Vault Ceiling + Curved Ramp 1)
            // =================================================================
            DeepCoreCaveTerrainBuilder.EnsureCaveFoldersAndLayers(
                out var caveSlateLayer, out var caveDirtLayer, out var caveSandstoneLayer,
                out var caveBioCrystalLayer, out var caveGlacialIceLayer, out var caveVolcanicLayer);

            var depth1 = new GameObject("Depth1_RuinedQuarryShaft");
            BuildTunnelRamp(depth1.transform, "Ramp_SurfaceToDepth1",
                new Vector3(0f, 0f, 22f), new Vector3(0f, -18f, 78f),
                width: 10f, wallHeight: 7.5f, LoadMat("Mat_DeepSlate"),
                Palette.Amber, 65f, lanternCount: 5, archCount: 2, addCaveRibs: true, addMinecartRails: true,
                extendStart: 0.0f, extendEnd: 2.2f);

            DeepCoreCaveTerrainBuilder.BuildCaveChamber(depth1.transform, new DeepCoreCaveTerrainBuilder.CaveChamberSpec
            {
                Key = "Depth1_Quarry",
                BoundsMin = new Vector3(-36f, -20.5f, 70f),
                SizeX = 60f,
                SizeZ = 42f,
                FloorY = -18f,
                WallRiseHeight = 14.5f,
                CeilingCenterH = 11.4f,
                CeilingEdgeDrop = 2.6f,
                MaxTerrainHeight = 20f,
                FlatZones = new[]
                {
                    new DeepCoreCaveTerrainBuilder.RectZone(-15.0f, 12.2f, 76.2f, 99.8f, 5.2f),  // Main Quarry floor
                    new DeepCoreCaveTerrainBuilder.RectZone(-22.4f, -16.4f, 84.5f, 95.5f, 4.2f), // West Breakable Pocket
                    new DeepCoreCaveTerrainBuilder.RectZone(-17.0f, -14.2f, 88.2f, 91.8f, 2.0f), // Pocket doorway pinch
                    new DeepCoreCaveTerrainBuilder.RectZone(-5.2f, 5.2f, 70.0f, 77.5f, 3.0f),    // South Ramp 1 portal notch
                    new DeepCoreCaveTerrainBuilder.RectZone(11.0f, 24.0f, 82.0f, 92.0f, 3.0f)    // East Ramp 2 portal notch
                },
                HoleZones = new[]
                {
                    new DeepCoreCaveTerrainBuilder.RectZone(12.2f, 24.5f, 81.8f, 92.2f, 0f)      // Open Ramp 2 descent floor!
                },
                Layers = new[] { caveSlateLayer, caveDirtLayer, caveSandstoneLayer },
                VaultMaterial = LoadMat("Mat_DeepSlate"),
                Seed = 11.4f,
                WallNoiseAmp = 1.8f
            }, out _);

            CreateBreakableRock("D1_BreakableRock", depth1.transform, new Vector3(-15.5f, -18f, 90.0f), Quaternion.Euler(0f, -90f, 0f),
                "Breakable Quarry Rock", 35f, 10, false, "BREAKABLE ROCK POCKET\nMINE [1] OR DYNAMITE [2]", scale: new Vector3(2.2f, 1.35f, 1.1f));
            SealPortalJunction(depth1.transform, "Seal_D1_Pocket", new Vector3(-15.5f, -18f, 90.0f), Quaternion.Euler(0f, 90f, 0f),
                openingWidth: 5.2f, openingHeight: 3.1f, jambHeight: 12.5f, cragModel: "Env_CaveWallCrag_Slate");
            SealPortalJunction(depth1.transform, "Seal_D1_Ramp1Bottom", new Vector3(0f, -18f, 76.2f), Quaternion.identity,
                openingWidth: 9.8f, openingHeight: 7.4f, jambHeight: 13.0f, cragModel: "Env_CaveWallCrag_Slate");
            SealPortalJunction(depth1.transform, "Seal_D1_Ramp2Top", new Vector3(12.2f, -18f, 87.0f), Quaternion.Euler(0f, 90f, 0f),
                openingWidth: 9.8f, openingHeight: 7.4f, jambHeight: 13.0f, cragModel: "Env_CaveWallCrag_Slate");
            CreateOreNode("D1_PocketIron_1", ores.transform, new Vector3(-19.5f, -18f, 87.5f), OreType.Iron, 45f, RockArchetype.IronBoulder);
            CreateOreNode("D1_PocketIron_2", ores.transform, new Vector3(-19.5f, -18f, 92.5f), OreType.Iron, 45f, RockArchetype.IronBoulder);
            CreateOreNode("D1_PocketCopper_1", ores.transform, new Vector3(-21.2f, -18f, 90.0f), OreType.Copper, 25f, RockArchetype.Pebble);

            // East Cyan-Rimmed Arch to Depth 2 + Grounded Minecart Rail
            SpawnFbxProp("Env_TunnelArch", depth1.transform, new Vector3(12.0f, -18.0f, 87.0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.35f, 1.25f, 1.15f));
            SpawnFbxProp("Env_CaveRibSection", depth1.transform, new Vector3(0f, -18.03f, 77.5f), Quaternion.identity, new Vector3(1.22f, 1.25f, 1.0f));
            for (int r = 0; r < 2; r++)
                SpawnFbxProp("Env_MinecartRailSegment", depth1.transform, new Vector3(0f, -17.985f, 80.5f + r * 4.02f), Quaternion.identity, Vector3.one);
            for (int r = 0; r < 2; r++)
                SpawnFbxProp("Env_MinecartRailSegment", depth1.transform, new Vector3(4.0f + r * 4.02f, -17.985f, 87.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            CreatePointLight("Light_D1_EastPortal", depth1.transform, new Vector3(11.5f, -13.5f, 87f), Palette.Cobalt, 85f, 22f);

            SpawnLanternPost(depth1.transform, "Lantern_D1_1", new Vector3(-5.2f, -18f, 80.2f), Quaternion.Euler(0f, 45f, 0f), Palette.Amber, 65f);
            SpawnLanternPost(depth1.transform, "Lantern_D1_2", new Vector3(8.5f, -18f, 93.5f), Quaternion.Euler(0f, -135f, 0f), Palette.Amber, 65f);
            CreatePointLight("Light_Depth1Center", depth1.transform, new Vector3(-2f, -11.5f, 88f), Palette.Amber, 95f, 34f);
            CreatePointLight("Light_Depth1Pocket", depth1.transform, new Vector3(-19.5f, -12.5f, 90f), Palette.Amber, 75f, 24f);
            CreateWorldSign("Sign_Depth1", depth1.transform, new Vector3(10.5f, -13.5f, 87f),
                "LAYER 1: RUINED QUARRY SHAFT\nEAST CYAN ARCH -> LAYER 2: CRYSTAL CAVERN", Palette.Cobalt);

            // Depth 1 Main Floor Iron & Copper Veins
            CreateOreNode("D1_Iron_1", ores.transform, new Vector3(-5.5f, -18f, 82.5f), OreType.Iron, 45f, RockArchetype.IronBoulder);
            CreateOreNode("D1_Iron_2", ores.transform, new Vector3(4.5f, -18f, 81.5f), OreType.Iron, 45f, RockArchetype.IronBoulder);
            CreateOreNode("D1_Copper_1", ores.transform, new Vector3(-4.0f, -18f, 94.0f), OreType.Copper, 25f, RockArchetype.Pebble);
            CreateOreNode("D1_Copper_2", ores.transform, new Vector3(5.5f, -18f, 94.5f), OreType.Copper, 25f, RockArchetype.Pebble);

            // =================================================================
            // ZONE C: LAYER 2 — CRYSTAL CAVERN (Hybrid Unity Native Terrain + Sculpted Vault Ceiling + Curved Ramp 2)
            // =================================================================
            var depth2 = new GameObject("Depth2_CrystalCavern");
            BuildTunnelRamp(depth2.transform, "Ramp_Depth1ToDepth2",
                new Vector3(12f, -18f, 87f), new Vector3(48f, -30f, 87f),
                width: 10f, wallHeight: 8.5f, LoadMat("Mat_DeepSlate"),
                Palette.Cobalt, 85f, lanternCount: 4, archCount: 2, addCaveRibs: true, addMinecartRails: true);

            DeepCoreCaveTerrainBuilder.BuildCaveChamber(depth2.transform, new DeepCoreCaveTerrainBuilder.CaveChamberSpec
            {
                Key = "Depth2_Crystal",
                BoundsMin = new Vector3(41f, -32.5f, 57f),
                SizeX = 60f,
                SizeZ = 76f,
                FloorY = -30f,
                WallRiseHeight = 18.0f,
                CeilingCenterH = 14.5f,
                CeilingEdgeDrop = 5.4f,
                MaxTerrainHeight = 24f,
                FlatZones = new[]
                {
                    new DeepCoreCaveTerrainBuilder.RectZone(48.2f, 89.8f, 65.2f, 108.4f, 6.2f),  // Main Crystal Cavern
                    new DeepCoreCaveTerrainBuilder.RectZone(63.2f, 74.8f, 110.2f, 120.8f, 4.5f), // North Secret Crystal Alcove
                    new DeepCoreCaveTerrainBuilder.RectZone(66.0f, 72.0f, 107.6f, 111.2f, 2.0f), // Secret Seal throat
                    new DeepCoreCaveTerrainBuilder.RectZone(41.0f, 49.5f, 81.8f, 92.2f, 3.0f),   // West Ramp 2 portal
                    new DeepCoreCaveTerrainBuilder.RectZone(88.8f, 101.0f, 82.8f, 91.2f, 3.0f),  // East Frozen Gate portal
                    new DeepCoreCaveTerrainBuilder.RectZone(62.2f, 73.8f, 57.0f, 66.2f, 3.0f)    // South Ramp 3 portal
                },
                HoleZones = new[]
                {
                    new DeepCoreCaveTerrainBuilder.RectZone(90.2f, 101.5f, 82.6f, 91.4f, 0f),    // Open Ramp 2B descent floor!
                    new DeepCoreCaveTerrainBuilder.RectZone(62.2f, 73.8f, 56.5f, 64.8f, 0f)      // Open Ramp 3 descent floor!
                },
                Layers = new[] { caveSlateLayer, caveBioCrystalLayer, caveDirtLayer },
                VaultMaterial = LoadMat("Mat_DeepSlate"),
                Seed = 37.8f,
                WallNoiseAmp = 2.4f
            }, out var sampleD2Vault);

            // East Env_FrozenGateArch (X = 90, rotated -90 so hanging icicles face WEST toward Depth 2 player!)
            CreateFrozenGateArch(depth2.transform, new Vector3(90.0f, -30.0f, 87.0f), Quaternion.Euler(0f, -90f, 0f));
            SealPortalJunction(depth2.transform, "Seal_D2_FrozenGate", new Vector3(90.2f, -30.0f, 87.0f), Quaternion.Euler(0f, 90f, 0f),
                openingWidth: 6.0f, openingHeight: 6.0f, jambHeight: 16.5f, cragModel: "Env_CaveWallCrag_Slate");
            SealPortalJunction(depth2.transform, "Seal_D2_Ramp2Bottom", new Vector3(47.8f, -30.0f, 87.0f), Quaternion.Euler(0f, 90f, 0f),
                openingWidth: 9.8f, openingHeight: 8.2f, jambHeight: 16.5f, cragModel: "Env_CaveWallCrag_Slate");
            SealPortalJunction(depth2.transform, "Seal_D2_Ramp3Top", new Vector3(68.0f, -30.0f, 64.6f), Quaternion.identity,
                openingWidth: 10.6f, openingHeight: 8.6f, jambHeight: 16.5f, cragModel: "Env_CaveWallCrag_Slate");
            CreatePointLight("Light_D2_FrozenGate", depth2.transform, new Vector3(86.5f, -25.0f, 87.0f), Palette.GlacialIce, 95f, 24f);
            CreateWorldSign("Sign_FrozenGate", depth2.transform, new Vector3(87.0f, -24.5f, 87.0f),
                "FROSTSPIRE FROZEN GATE (LAYER 2B)\nBLAST-PROOF! REQUIRES T3 COBALT PICKAXE", Palette.GlacialIce, fontSize: 1.15f);

            CreateBreakableRock("D2_SecretCrystalWall", depth2.transform, new Vector3(69f, -30f, 109.2f), Quaternion.identity,
                "Secret Crystal Seal", 80f, 25, true, "SECRET CRYSTAL SEAL\nTHROW DYNAMITE [2] TO BREACH", scale: new Vector3(2.8f, 1.8f, 1.2f));
            SealPortalJunction(depth2.transform, "Seal_D2_SecretAlcove", new Vector3(69f, -30f, 109.2f), Quaternion.identity,
                openingWidth: 6.4f, openingHeight: 4.45f, jambHeight: 16.5f, cragModel: "Env_CaveWallCrag_Slate");
            CreateOreNode("D2_SecretCrystal_1", ores.transform, new Vector3(66.5f, -30f, 115f), OreType.Crystal, 125f, RockArchetype.CrystalSpire);
            CreateOreNode("D2_SecretCrystal_2", ores.transform, new Vector3(69.0f, -30f, 117.5f), OreType.FrostStar, 165f, RockArchetype.FrostStarCluster);
            CreateOreNode("D2_SecretCrystal_3", ores.transform, new Vector3(71.5f, -30f, 115f), OreType.Crystal, 125f, RockArchetype.CrystalSpire);

            // 4 Cavern Crystal Pillars, Lantern Posts + Vault-Anchored Ceiling Stalactites
            Vector3[] d2Pillars = {
                new Vector3(57f, -30f, 74f), new Vector3(57f, -30f, 99f),
                new Vector3(80f, -30f, 74f), new Vector3(80f, -30f, 99f)
            };
            for (int i = 0; i < d2Pillars.Length; i++)
                SpawnKitProp("Env_CavernPillar", depth2.transform, d2Pillars[i], Quaternion.Euler(0f, i * 65f, 0f), new Vector3(1.6f, 3.2f, 1.6f), addCollider: true);

            SpawnLanternPost(depth2.transform, "Lantern_D2_1", new Vector3(53.5f, -30f, 72.5f), Quaternion.Euler(0f, 45f, 0f), Palette.Amber, 65f);
            SpawnLanternPost(depth2.transform, "Lantern_D2_2", new Vector3(84.5f, -30f, 72.5f), Quaternion.Euler(0f, -45f, 0f), Palette.Cobalt, 65f);
            SpawnLanternPost(depth2.transform, "Lantern_D2_3", new Vector3(53.5f, -30f, 102.5f), Quaternion.Euler(0f, 135f, 0f), Palette.Cobalt, 65f);
            SpawnLanternPost(depth2.transform, "Lantern_D2_4", new Vector3(84.5f, -30f, 102.5f), Quaternion.Euler(0f, -135f, 0f), Palette.Amber, 65f);

            Vector3[] d2Stalactites = {
                new Vector3(62f, 0f, 78f), new Vector3(75f, 0f, 79f), new Vector3(69f, 0f, 88f),
                new Vector3(61f, 0f, 97f), new Vector3(77f, 0f, 97f), new Vector3(69f, 0f, 102f)
            };
            for (int i = 0; i < d2Stalactites.Length; i++)
            {
                Vector3 sp = d2Stalactites[i];
                sp.y = sampleD2Vault(sp.x, sp.z) + 0.35f;
                SpawnFbxProp("Env_StalactiteCluster", depth2.transform, sp, Quaternion.Euler(0f, i * 50f, 0f), Vector3.one * 1.35f);
            }

            CreatePointLight("Light_D2_Center", depth2.transform, new Vector3(69f, -21f, 87f), Palette.Cobalt, 145f, 48f);
            CreatePointLight("Light_D2_North", depth2.transform, new Vector3(69f, -22f, 100f), Palette.Crystal, 125f, 38f);
            CreatePointLight("Light_D2_South", depth2.transform, new Vector3(69f, -22f, 72f), Palette.Cobalt, 120f, 36f);
            CreatePointLight("Light_D2_Secret", depth2.transform, new Vector3(69f, -23f, 115f), Palette.Crystal, 110f, 26f);

            CreateWorldSign("Sign_Depth2", depth2.transform, new Vector3(68f, -25.2f, 67f),
                "LAYER 2: CRYSTAL CAVERN\nSOUTH DESCENT -> LAYER 3: ABYSSAL CALDERA", Palette.Magma);

            // 5 Cobalt + 5 Crystal Nodes
            Vector3[] d2Cobalt = {
                new Vector3(54f, -30f, 81f), new Vector3(59f, -30f, 93f),
                new Vector3(77f, -30f, 82f), new Vector3(83f, -30f, 94f), new Vector3(71f, -30f, 75f)
            };
            for (int i = 0; i < d2Cobalt.Length; i++)
                CreateOreNode($"D2_Cobalt_{i + 1}", ores.transform, d2Cobalt[i], OreType.Cobalt, 85f, RockArchetype.BasaltColumn);

            Vector3[] d2Crystal = {
                new Vector3(63f, -30f, 86f), new Vector3(74f, -30f, 94f),
                new Vector3(83f, -30f, 78f), new Vector3(62f, -30f, 101f), new Vector3(76f, -30f, 102f)
            };
            for (int i = 0; i < d2Crystal.Length; i++)
                CreateOreNode($"D2_Crystal_{i + 1}", ores.transform, d2Crystal[i], OreType.Crystal, 125f, RockArchetype.CrystalSpire);

            // 2 Articulated Monster_CrystalCrawler Guardians
            CreateCaveMonster("D2_CrystalCrawler_1", depth2.transform, new Vector3(65f, -30f, 82f),
                Quaternion.Euler(0f, -60f, 0f), MonsterArchetype.CrystalCrawler, trainingDummy: false);
            CreateCaveMonster("D2_CrystalCrawler_2", depth2.transform, new Vector3(75f, -30f, 97f),
                Quaternion.Euler(0f, 150f, 0f), MonsterArchetype.CrystalCrawler, trainingDummy: false);

            // =================================================================
            // ZONE C2: LAYER 2B — FROSTSPIRE VAULT & FALLEN FORGE ALTAR (Hybrid Unity Native Terrain + Sculpted Vault + Curved Ramp 2B)
            // =================================================================
            var depth2B = new GameObject("Depth2B_FrostspireVault");
            BuildTunnelRamp(depth2B.transform, "Ramp_Depth2ToDepth2B",
                new Vector3(90f, -30f, 87f), new Vector3(112f, -36f, 87f),
                width: 8f, wallHeight: 8.0f, LoadMat("Mat_DeepSlate"),
                Palette.GlacialIce, 80f, lanternCount: 3, archCount: 2, addCaveRibs: true, addMinecartRails: false);

            DeepCoreCaveTerrainBuilder.BuildCaveChamber(depth2B.transform, new DeepCoreCaveTerrainBuilder.CaveChamberSpec
            {
                Key = "Depth2B_Frostspire",
                BoundsMin = new Vector3(105f, -38.5f, 55f),
                SizeX = 56f,
                SizeZ = 80f,
                FloorY = -36f,
                WallRiseHeight = 19.0f,
                CeilingCenterH = 15.6f,
                CeilingEdgeDrop = 5.0f,
                MaxTerrainHeight = 25f,
                FlatZones = new[]
                {
                    new DeepCoreCaveTerrainBuilder.RectZone(112.0f, 148.0f, 67.2f, 106.8f, 6.0f), // Main Frozen Vault + Lake Arena
                    new DeepCoreCaveTerrainBuilder.RectZone(122.0f, 138.0f, 106.5f, 123.0f, 5.2f), // North Fallen Forge Altar Alcove
                    new DeepCoreCaveTerrainBuilder.RectZone(105.0f, 113.5f, 82.8f, 91.2f, 3.0f)    // West Ramp 2B portal
                },
                Layers = new[] { caveSlateLayer, caveGlacialIceLayer, caveBioCrystalLayer },
                VaultMaterial = LoadMat("Mat_DeepSlate"),
                Seed = 63.2f,
                WallNoiseAmp = 2.4f
            }, out var sampleD2BVault);

            // 22m-diameter Cracked GlacialIce Frozen Lake (Boss_IceGolem Arena)
            SealPortalJunction(depth2B.transform, "Seal_D2B_Ramp2BBottom", new Vector3(111.8f, -36.0f, 87.0f), Quaternion.Euler(0f, 90f, 0f),
                openingWidth: 7.8f, openingHeight: 7.8f, jambHeight: 17.5f, cragModel: "Env_CaveWallCrag_Ice");
            CreatePrimitive("Frostspire_FrozenLake", depth2B.transform, PrimitiveType.Cylinder,
                new Vector3(130f, -35.97f, 87f), Vector3.zero, new Vector3(22f, 0.04f, 22f), LoadMat("Mat_GlacialIce"), true);

            var frostArena = depth2B.AddComponent<BossArenaController>();
            var iceGolem = CreateCaveMonster("Boss_IceGolem", depth2B.transform, new Vector3(130f, -35.93f, 90f),
                Quaternion.Euler(0f, 180f, 0f), MonsterArchetype.IceGolem, trainingDummy: false);
            var altar = CreateFallenForgeAltar(depth2B.transform, new Vector3(130f, -36.03f, 117.5f), Quaternion.Euler(0f, 180f, 0f));
            frostArena.Configure("Frostspire Boss Arena", iceGolem, altar);

            CreateRecallPad("ShrineRecallPad", depth2B.transform, new Vector3(121.5f, -35.98f, 104.5f), "Shrine Recall Beacon");

            // 4 Frost Star + 2 Celestial Prismatic Ores
            Vector3[] d2bFrost = {
                new Vector3(117f, -36f, 74f), new Vector3(143f, -36f, 74f),
                new Vector3(117f, -36f, 100f), new Vector3(143f, -36f, 100f)
            };
            for (int i = 0; i < d2bFrost.Length; i++)
                CreateOreNode($"D2B_FrostStar_{i + 1}", ores.transform, d2bFrost[i], OreType.FrostStar, 165f, RockArchetype.FrostStarCluster);

            CreateOreNode("D2B_Celestial_1", ores.transform, new Vector3(124f, -36f, 104f), OreType.CelestialPrismatic, 290f, RockArchetype.CelestialPrismatic);
            CreateOreNode("D2B_Celestial_2", ores.transform, new Vector3(136f, -36f, 104f), OreType.CelestialPrismatic, 290f, RockArchetype.CelestialPrismatic);

            // Vault-Anchored Icicles, Lanterns & Subsurface Cyan + Warm Gold Altar Lighting
            Vector3[] d2bIcicles = {
                new Vector3(120f, 0f, 76f), new Vector3(140f, 0f, 76f),
                new Vector3(120f, 0f, 98f), new Vector3(140f, 0f, 98f),
                new Vector3(130f, 0f, 87f), new Vector3(130f, 0f, 114f)
            };
            for (int i = 0; i < d2bIcicles.Length; i++)
            {
                Vector3 ip = d2bIcicles[i];
                ip.y = sampleD2BVault(ip.x, ip.z) + 0.35f;
                SpawnFbxProp("Env_StalactiteCluster", depth2B.transform, ip, Quaternion.Euler(0f, i * 55f, 0f), Vector3.one * 1.45f);
            }

            SpawnLanternPost(depth2B.transform, "Lantern_D2B_1", new Vector3(115.5f, -36f, 83.5f), Quaternion.Euler(0f, 90f, 0f), Palette.GlacialIce, 60f);
            SpawnLanternPost(depth2B.transform, "Lantern_D2B_2", new Vector3(115.5f, -36f, 90.5f), Quaternion.Euler(0f, 90f, 0f), Palette.GlacialIce, 60f);
            SpawnLanternPost(depth2B.transform, "Lantern_D2B_3", new Vector3(125.0f, -36f, 106.5f), Quaternion.Euler(0f, 180f, 0f), Palette.Amber, 65f);
            SpawnLanternPost(depth2B.transform, "Lantern_D2B_4", new Vector3(135.0f, -36f, 106.5f), Quaternion.Euler(0f, 180f, 0f), Palette.Amber, 65f);

            CreatePointLight("Light_D2B_LakeCenter", depth2B.transform, new Vector3(130f, -25f, 87f), Palette.GlacialIce, 175f, 48f);
            CreatePointLight("Light_D2B_VaultFill", depth2B.transform, new Vector3(130f, -31f, 87f), Palette.FrostStar, 95f, 36f);
            CreatePointLight("Light_D2B_AltarWarm", depth2B.transform, new Vector3(130f, -30f, 117f), Palette.BronzeBright, 130f, 28f);

            // =================================================================
            // ZONE D: LAYER 3 — CONCENTRIC ABYSSAL MAGMA CALDERA (Hybrid Unity Native Volcanic Terrain + Dome Vault + Curved Ramp 3)
            // =================================================================
            var depth3 = new GameObject("Depth3_AbyssalMagmaCaldera");
            BuildTunnelRamp(depth3.transform, "Ramp_Depth2ToDepth3",
                new Vector3(68f, -30f, 65f), new Vector3(68f, -56f, -13f),
                width: 11f, wallHeight: 9.0f, LoadMat("Mat_VolcanicBasalt"),
                Palette.Magma, 115f, lanternCount: 6, archCount: 3, addCaveRibs: true, addMinecartRails: true);

            DeepCoreCaveTerrainBuilder.BuildCaveChamber(depth3.transform, new DeepCoreCaveTerrainBuilder.CaveChamberSpec
            {
                Key = "Depth3_Caldera",
                BoundsMin = new Vector3(20f, -61.0f, -85f),
                SizeX = 96f,
                SizeZ = 80f,
                FloorY = -56f,
                WallRiseHeight = 23.0f,
                CeilingCenterH = 21.0f,
                CeilingEdgeDrop = 8.0f,
                MaxTerrainHeight = 32f,
                FlatZones = new[]
                {
                    new DeepCoreCaveTerrainBuilder.RectZone(40.0f, 96.0f, -69.0f, -13.0f, 10.5f), // Outer Caldera Ring w/ mountain-like curving crater walls
                    new DeepCoreCaveTerrainBuilder.RectZone(62.0f, 74.0f, -14.5f, -5.0f, 3.2f)    // North Ramp 3 portal
                },
                CarvePits = new[]
                {
                    new DeepCoreCaveTerrainBuilder.RectZone(49.2f, 86.8f, -59.8f, -22.2f, 1.5f)   // Recessed -4.2m Volcanic Lava Pit (keeps ring flat up to bridge decks!)
                },
                PitDepth = 4.2f,
                Layers = new[] { caveSlateLayer, caveVolcanicLayer, caveDirtLayer },
                VaultMaterial = LoadMat("Mat_VolcanicBasalt"),
                Seed = 91.6f,
                WallNoiseAmp = 3.2f
            }, out var sampleD3Vault);

            // Recessed -3.5m Glowing Lava Moat (Y = -59.5m) seated inside the sculpted Terrain volcanic crater + Safe Bounce-Back Triggers
            SealPortalJunction(depth3.transform, "Seal_D3_Ramp3Bottom", new Vector3(68.0f, -56.0f, -12.6f), Quaternion.identity,
                openingWidth: 10.8f, openingHeight: 8.6f, jambHeight: 22.0f, cragModel: "Env_CaveWallCrag_Volcanic");
            CreatePrimitive("Caldera_LavaMoat", depth3.transform, PrimitiveType.Cube,
                new Vector3(68f, -59.55f, -41f), Vector3.zero, new Vector3(44f, 0.1f, 44f), LoadMat("Mat_MagmaEmissive"), false);

            Vector3 safeBouncePos = new Vector3(68f, -55.8f, -17.0f);
            CreateLavaMoatTrigger("LavaMoatTrigger_N", depth3.transform, new Vector3(68f, -58.1f, -25.0f), new Vector3(41f, 2.6f, 9.6f), safeBouncePos);
            CreateLavaMoatTrigger("LavaMoatTrigger_S", depth3.transform, new Vector3(68f, -58.1f, -57.0f), new Vector3(41f, 2.6f, 9.6f), safeBouncePos);
            CreateLavaMoatTrigger("LavaMoatTrigger_W", depth3.transform, new Vector3(52.0f, -58.1f, -41.0f), new Vector3(9.6f, 2.6f, 22f), safeBouncePos);
            CreateLavaMoatTrigger("LavaMoatTrigger_E", depth3.transform, new Vector3(84.0f, -58.1f, -41.0f), new Vector3(9.6f, 2.6f, 22f), safeBouncePos);

            // 22m x 22m Octagonal Central Forge Fortress + Bastion Pillars + Boss_CalderaForgeQueen Pit
            CreatePrimitive("Caldera_CentralFortressFloor", depth3.transform, PrimitiveType.Cylinder,
                new Vector3(68f, -56.5f, -41f), Vector3.zero, new Vector3(22f, 0.5f, 22f), LoadMat("Mat_VolcanicBasalt"), true);
            CreatePrimitive("Caldera_CentralFortressBase", depth3.transform, PrimitiveType.Cylinder,
                new Vector3(68f, -58.3f, -41f), Vector3.zero, new Vector3(20.5f, 1.25f, 20.5f), LoadMat("Mat_DeepSlate"), false);

            Vector3[] bastionPos = {
                new Vector3(60f, -56f, -33f), new Vector3(76f, -56f, -33f),
                new Vector3(60f, -56f, -49f), new Vector3(76f, -56f, -49f)
            };
            for (int i = 0; i < bastionPos.Length; i++)
            {
                SpawnFbxProp("Env_MagmaPoolVent", depth3.transform, bastionPos[i], Quaternion.Euler(0f, i * 45f, 0f), Vector3.one * 1.15f, addBoxColliders: true);
            }

            // 4 Walkable Env_CalderaBridge spans (flat deck collider + side rail colliders — zero invisible bridge wall!)
            SpawnWalkableCalderaBridge(depth3.transform, new Vector3(68f, -56.40f, -25.0f), Quaternion.identity);
            SpawnWalkableCalderaBridge(depth3.transform, new Vector3(68f, -56.40f, -57.0f), Quaternion.Euler(0f, 180f, 0f));
            SpawnWalkableCalderaBridge(depth3.transform, new Vector3(52f, -56.40f, -41.0f), Quaternion.Euler(0f, 90f, 0f));
            SpawnWalkableCalderaBridge(depth3.transform, new Vector3(84f, -56.40f, -41.0f), Quaternion.Euler(0f, -90f, 0f));

            // Cyan Prop_RecallPad at (68, -56, -28) on North Bridge Fortress threshold
            CreateRecallPad("CalderaRecallPad", depth3.transform, new Vector3(68f, -55.96f, -28f), "Caldera Recall Pad");

            var calderaArena = depth3.AddComponent<BossArenaController>();
            var forgeQueen = CreateCaveMonster("Boss_CalderaForgeQueen", depth3.transform, new Vector3(68f, -56.0f, -43.5f),
                Quaternion.identity, MonsterArchetype.CalderaForgeQueen, trainingDummy: false);
            calderaArena.Configure("Caldera Forge Queen Pit", forgeQueen, null);

            SpawnLanternPost(depth3.transform, "Lantern_D3_1", new Vector3(63.5f, -56f, -15.5f), Quaternion.Euler(0f, 35f, 0f), Palette.Magma, 75f);
            SpawnLanternPost(depth3.transform, "Lantern_D3_2", new Vector3(72.5f, -56f, -15.5f), Quaternion.Euler(0f, -35f, 0f), Palette.Magma, 75f);

            Vector3[] d3Spires = {
                new Vector3(42f, -56f, -16f), new Vector3(94f, -56f, -16f),
                new Vector3(42f, -56f, -41f), new Vector3(94f, -56f, -41f),
                new Vector3(42f, -56f, -66f), new Vector3(94f, -56f, -66f)
            };
            for (int i = 0; i < d3Spires.Length; i++)
                SpawnKitProp("Env_BasaltSpire", depth3.transform, d3Spires[i], Quaternion.Euler(0f, i * 53f, 0f), new Vector3(1.8f, 2.8f, 1.8f), addCollider: true);

            Vector3[] d3Stalactites = {
                new Vector3(54f, 0f, -24f), new Vector3(82f, 0f, -24f),
                new Vector3(68f, 0f, -41f), new Vector3(54f, 0f, -58f), new Vector3(82f, 0f, -58f)
            };
            for (int i = 0; i < d3Stalactites.Length; i++)
            {
                Vector3 dp = d3Stalactites[i];
                dp.y = sampleD3Vault(dp.x, dp.z) + 0.40f;
                SpawnFbxProp("Env_StalactiteCluster", depth3.transform, dp, Quaternion.Euler(0f, i * 70f, 0f), Vector3.one * 1.5f);
            }

            CreatePointLight("Light_D3_Center", depth3.transform, new Vector3(68f, -42f, -41f), Palette.Magma, 280f, 70f);
            CreatePointLight("Light_D3_ArenaFill", depth3.transform, new Vector3(68f, -50.5f, -41f), Palette.Hex("#FF9E64"), 130f, 38f);
            CreatePointLight("Light_D3_West", depth3.transform, new Vector3(45f, -49f, -41f), Palette.Uranium, 165f, 44f);
            CreatePointLight("Light_D3_East", depth3.transform, new Vector3(91f, -49f, -41f), Palette.Unobtainium, 175f, 44f);
            CreatePointLight("Light_D3_South", depth3.transform, new Vector3(68f, -49f, -64f), Palette.Hex("#FF9E64"), 205f, 48f);

            CreateWorldSign("Sign_Depth3", depth3.transform, new Vector3(68f, -51.5f, -15f),
                "-56m ABYSSAL MAGMA CALDERA\nCROSS BRIDGES -> DEFEAT FORGE QUEEN | [H] / PAD RECALL", Palette.Magma);

            // Outer Basalt Mining Ring: 5 Uranium + 4 Magmaite + 3 Unobtainium
            Vector3[] d3Uranium = {
                new Vector3(52f, -56f, -16.5f), new Vector3(43.5f, -56f, -25f),
                new Vector3(43.5f, -56f, -55f), new Vector3(84f, -56f, -16.5f), new Vector3(92.5f, -56f, -26f)
            };
            for (int i = 0; i < d3Uranium.Length; i++)
                CreateOreNode($"D3_Uranium_{i + 1}", ores.transform, d3Uranium[i], OreType.Uranium, 220f, RockArchetype.VolcanicMagma);

            Vector3[] d3Magmaite = {
                new Vector3(43.5f, -56f, -47f), new Vector3(56f, -56f, -65.5f),
                new Vector3(80f, -56f, -65.5f), new Vector3(92.5f, -56f, -54f)
            };
            for (int i = 0; i < d3Magmaite.Length; i++)
                CreateOreNode($"D3_Magmaite_{i + 1}", ores.transform, d3Magmaite[i], OreType.Magmaite, 220f, RockArchetype.VolcanicMagma);

            Vector3[] d3Unobt = {
                new Vector3(62.5f, -56f, -65.5f), new Vector3(92.5f, -56f, -35f), new Vector3(43.5f, -56f, -33f)
            };
            for (int i = 0; i < d3Unobt.Length; i++)
                CreateOreNode($"D3_Unobtainium_{i + 1}", ores.transform, d3Unobt[i], OreType.Unobtainium, 220f, RockArchetype.VolcanicMagma);

            // 2 Articulated Monster_MagmaGolem Patrols on Outer Basalt Mining Ring
            CreateCaveMonster("D3_MagmaGolem_1", depth3.transform, new Vector3(43.5f, -56f, -38f),
                Quaternion.Euler(0f, 90f, 0f), MonsterArchetype.MagmaGolem, trainingDummy: false);
            CreateCaveMonster("D3_MagmaGolem_2", depth3.transform, new Vector3(92.5f, -56f, -44f),
                Quaternion.Euler(0f, -90f, 0f), MonsterArchetype.MagmaGolem, trainingDummy: false);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/03_DeepCore_OpenWorld.unity");
        }

        // =====================================================================
        // SCENE 4: 04_CoreSanctuary_Victory
        // =====================================================================
        private static void BuildScene4CoreSanctuaryVictory(GameObject playerPrefab, GameObject uiPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureAtmosphere(
                sunColor: Palette.Hex("#E0F2FE"), sunIntensity: 0.95f, sunEuler: new Vector3(52f, -28f, 0f),
                skyAmbient: Palette.Hex("#384E78"), eqAmbient: Palette.Hex("#4B365F"), groundAmbient: Palette.Hex("#27272A"),
                fogColor: Palette.CavernFog, fogDensity: 0.0025f, useDaylightSkybox: false);

            new GameObject("GameManager").AddComponent<GameManager>();
            DeepCoreUIBuilder.EnsureEventSystem();
            PrefabUtility.InstantiatePrefab(uiPrefab);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(0f, 0.15f, -11.5f);
            player.transform.rotation = Quaternion.identity;

            var hall = new GameObject("CoreSanctuaryTrophyHall");
            // Monumental PBR Sanctuary Hall Geometry (Z4: 41.96m floor/ceiling 0.02m clear of ±21m inner wall faces)
            CreatePrimitive("SanctuaryFloor", hall.transform, PrimitiveType.Cube,
                new Vector3(0f, -0.5f, 0f), Vector3.zero, new Vector3(41.96f, 1f, 41.96f), LoadMat("Mat_VolcanicBasalt"), true);
            CreatePrimitive("SanctuaryCeiling", hall.transform, PrimitiveType.Cube,
                new Vector3(0f, 15.5f, 0f), Vector3.zero, new Vector3(41.96f, 1f, 41.96f), LoadMat("Mat_VolcanicBasalt"), true);
            BuildPerimeterWalls(hall.transform, 21f, 15f, LoadMat("Mat_ArcaneRuneMetal"), ceilingMat: null);

            // Central Dais & Walkway (Z7: Walkway ends cleanly at Z=-2.05f, Y=0.03f, H=0.04f above Y=0 floor)
            CreatePrimitive("WalkwayCarpet", hall.transform, PrimitiveType.Cube,
                new Vector3(0f, 0.03f, -7.55f), Vector3.zero, new Vector3(4.2f, 0.04f, 11.0f), LoadMat("Mat_ArcaneRuneMetal"), true);
            CreatePrimitive("CentralDaisBase", hall.transform, PrimitiveType.Cylinder,
                new Vector3(0f, 0.145f, 3.5f), Vector3.zero, new Vector3(11f, 0.155f, 11f), LoadMat("Mat_ArcaneRuneMetal"), true);
            CreatePrimitive("CentralDaisRing", hall.transform, PrimitiveType.Cylinder,
                new Vector3(0f, 0.315f, 3.5f), Vector3.zero, new Vector3(9.4f, 0.025f, 9.4f), LoadMat("Mat_CobaltEmissive"), false);

            // Foreman Moro + Forge Anvil congratulatory guide in Sanctuary Hall
            SpawnFbxProp("Env_TimberForgeCanopy", hall.transform, new Vector3(-5.0f, -0.03f, -8.8f), Quaternion.Euler(0f, 18f, 0f), new Vector3(0.85f, 0.9f, 0.85f));
            SpawnForemanAndAnvil(hall.transform, new Vector3(-5.2f, 0f, -8.5f), Quaternion.Euler(0f, 140f, 0f),
                new Vector3(-4.45f, 0f, -9.25f), Quaternion.Euler(0f, 30f, 0f), addCollider: true);

            // Swaying Lantern Posts lining the Sanctuary Hall walkway
            SpawnLanternPost(hall.transform, "Lantern_S4_1", new Vector3(-3.4f, 0f, -11.0f), Quaternion.Euler(0f, 90f, 0f), Palette.BronzeGold, 60f);
            SpawnLanternPost(hall.transform, "Lantern_S4_2", new Vector3(3.4f, 0f, -11.0f), Quaternion.Euler(0f, -90f, 0f), Palette.BronzeGold, 60f);
            SpawnLanternPost(hall.transform, "Lantern_S4_3", new Vector3(-3.4f, 0f, -2.5f), Quaternion.Euler(0f, 90f, 0f), Palette.Cobalt, 65f);
            SpawnLanternPost(hall.transform, "Lantern_S4_4", new Vector3(3.4f, 0f, -2.5f), Quaternion.Euler(0f, -90f, 0f), Palette.Cobalt, 65f);

            // Monumental Prop_CoreReactorHall wrapped in VisualWrapper (Core_Crystal inside)
            var reactorRoot = new GameObject("CoreReactorShowcase");
            reactorRoot.transform.SetParent(hall.transform, false);
            reactorRoot.transform.position = new Vector3(0f, 0.30f, 3.5f);
            var reactorWrapper = new GameObject("VisualWrapper");
            reactorWrapper.transform.SetParent(reactorRoot.transform, false);
            var reactorModel = SpawnFbxProp("Prop_CoreReactorHall", reactorWrapper.transform, Vector3.zero, Quaternion.identity, Vector3.one * 1.15f, addBoxColliders: true);
            var coreCrystal = reactorModel.transform.Find("Core_Crystal");

            // 4 Glowing Corner Energy Pylons
            Vector3[] pylonPos = {
                new Vector3(-11f, 0f, -4f), new Vector3(11f, 0f, -4f),
                new Vector3(-11f, 0f, 11f), new Vector3(11f, 0f, 11f)
            };
            for (int i = 0; i < pylonPos.Length; i++)
            {
                var pRoot = new GameObject($"EnergyPylon_{i + 1}");
                pRoot.transform.SetParent(hall.transform, false);
                pRoot.transform.position = pylonPos[i];
                CreatePrimitive("Base", pRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.49f, 0f), Vector3.zero, new Vector3(2.2f, 1.02f, 2.2f), LoadMat("Mat_Titanium"), true);
                CreatePrimitive("CoreBeam", pRoot.transform, PrimitiveType.Cylinder, new Vector3(0f, 4.2f, 0f), Vector3.zero, new Vector3(0.55f, 3.22f, 0.55f), i % 2 == 0 ? LoadMat("Mat_CobaltEmissive") : LoadMat("Mat_UnobtainiumEmissive"), true);
                CreatePrimitive("Cap", pRoot.transform, PrimitiveType.Cube, new Vector3(0f, 7.7f, 0f), Vector3.zero, new Vector3(1.8f, 0.6f, 1.8f), LoadMat("Mat_AmberTrim"), false);
                CreatePointLight($"Light_Pylon_{i + 1}", pRoot.transform, new Vector3(0f, 5.5f, 0f), i % 2 == 0 ? Palette.Cobalt : Palette.Unobtainium, 105f, 28f);
            }

            // Ceiling Stalactites & Reactor Lights
            Vector3[] s4Stalactites = { new Vector3(-7f, 15f, 3f), new Vector3(7f, 15f, 3f), new Vector3(-7f, 15f, 13f), new Vector3(7f, 15f, 13f) };
            for (int i = 0; i < s4Stalactites.Length; i++)
                SpawnFbxProp("Env_StalactiteCluster", hall.transform, s4Stalactites[i], Quaternion.Euler(0f, i * 60f, 0f), Vector3.one * 1.4f);

            CreatePointLight("Light_ReactorCore", hall.transform, new Vector3(0f, 6.2f, 3.5f), Palette.Unobtainium, 210f, 46f);
            CreatePointLight("Light_ReactorFill", hall.transform, new Vector3(0f, 9.5f, -5.5f), Palette.Cobalt, 150f, 44f);
            CreatePointLight("Light_Telemetry", hall.transform, new Vector3(0f, 9.5f, 13.5f), Palette.Amber, 140f, 36f);
            CreatePointLight("Light_HallSideW", hall.transform, new Vector3(-13f, 7.5f, 2f), Palette.Cobalt, 110f, 36f);
            CreatePointLight("Light_HallSideE", hall.transform, new Vector3(13f, 7.5f, 2f), Palette.Unobtainium, 110f, 36f);

            Vector3[] hallSpires = {
                new Vector3(-17f, 0f, -11f), new Vector3(17f, 0f, -11f),
                new Vector3(-17f, 0f, 15f), new Vector3(17f, 0f, 15f)
            };
            for (int i = 0; i < hallSpires.Length; i++)
                SpawnKitProp("Env_BasaltSpire", hall.transform, hallSpires[i], Quaternion.Euler(0f, i * 45f, 0f), new Vector3(1.8f, 3.2f, 1.8f), addCollider: true);

            // Run Telemetry Hologram Board elevated clearly above Reactor Halo
            var boardGo = new GameObject("RunTelemetryBoard");
            boardGo.transform.SetParent(hall.transform, false);
            boardGo.transform.position = new Vector3(0f, 11.8f, 8.0f);
            var boardTmp = boardGo.AddComponent<TextMeshPro>();
            boardTmp.text = "CORE SANCTUARY TELEMETRY";
            boardTmp.fontSize = 2.4f;
            boardTmp.fontStyle = FontStyles.Bold;
            boardTmp.alignment = TextAlignmentOptions.Center;
            boardTmp.color = Palette.TextPrimary;
            boardGo.GetComponent<RectTransform>().sizeDelta = new Vector2(13f, 4.6f);

            // Interactive Prestige Pedestal (+25%) at Left & Main Menu Gate at Right
            var prestigePad = CreateSanctuaryPedestal(hall.transform, "PrestigePedestal",
                new Vector3(-3.6f, 0f, -4.5f), isMainMenu: false,
                "[E] Activate Prestige Pedestal (+25% Ore Value)",
                "PRESTIGE PEDESTAL (+25%)\nPRESS [E] TO PRESTIGE",
                LoadMat("Mat_PadAffordable"), coreCrystal, boardTmp);

            CreateSanctuaryPedestal(hall.transform, "MainMenuPedestal",
                new Vector3(3.6f, 0f, -4.5f), isMainMenu: true,
                "[E] Return to Main Menu",
                "MAIN MENU GATE\nPRESS [E] TO RETURN",
                LoadMat("Mat_CobaltEmissive"), null, null);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/04_CoreSanctuary_Victory.unity");
        }

        // =====================================================================
        // SHARED V3 ZERO-Z-FIGHTING & DRESSING BUILDERS
        // =====================================================================
        private static void BuildCliffRing(Transform parent, int count, float radius, bool skipNorthArchGap, bool addColliders, float scaleMult)
        {
            var ring = new GameObject("ValleyCliffRing");
            ring.transform.SetParent(parent, false);
            for (int i = 0; i < count; i++)
            {
                float deg = i * (360f / count);
                if (skipNorthArchGap && (deg < 16f || deg > 344f))
                    continue;

                float rad = deg * Mathf.Deg2Rad;
                // Z6: Stagger even/odd radius ±0.75m, Y base -0.04m*(i%3) sunk below ground, yaw ±8 deg, height 0.95..1.35
                float r = radius + (i % 2 == 0 ? 0.75f : -0.75f);
                float yBase = -0.02f - 0.04f * (i % 3);
                Vector3 pos = new Vector3(Mathf.Sin(rad) * r, yBase, Mathf.Cos(rad) * r);
                Vector3 inward = new Vector3(-pos.x, 0f, -pos.z).normalized;
                float yawJitter = ((i % 5) - 2) * 4f; // -8..+8 deg
                Quaternion rot = Quaternion.LookRotation(inward, Vector3.up) * Quaternion.Euler(0f, yawJitter, 0f);
                float heightScale = 0.95f + (i % 5) * 0.10f;
                float widthScale = 1.12f + (i % 3) * 0.05f;
                Vector3 scale = new Vector3(widthScale, heightScale, 1.10f + (i % 2) * 0.08f) * scaleMult;
                SpawnFbxProp("Env_CliffWall_Modular", ring.transform, pos, rot, scale, addBoxColliders: addColliders);
            }
        }

        private static void BuildTunnelRamp(
            Transform parent, string rampName, Vector3 startTop, Vector3 endTop,
            float width, float wallHeight, Material mat, Color lanternColor, float lanternIntensity,
            int lanternCount, int archCount, bool addCaveRibs = false, bool addMinecartRails = false,
            float extendStart = 0.0f, float extendEnd = 1.8f)
        {
            var ramp = new GameObject(rampName);
            ramp.transform.SetParent(parent, false);

            Vector3 delta = endTop - startTop;
            float length = delta.magnitude;
            Vector3 dir = delta.normalized;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            Vector3 up = rot * Vector3.up;

            // Curved organic arched rock tunnel shell (replaces flat floor/wall/ceiling cubes across all 4 Ramps!)
            DeepCoreCaveTerrainBuilder.BuildCurvedTunnelShell(
                ramp.transform, rampName, startTop, endTop, width, wallHeight, mat, extendStart, extendEnd);

            // Organic Cave Rib Sections lining the tunnel shaft (embedded 3cm below floor top for 0 Z-fighting)
            if (addCaveRibs)
            {
                int ribCount = Mathf.Max(2, Mathf.FloorToInt(length / 11.5f));
                Vector3 ribScale = new Vector3(width / 8.2f, wallHeight / 6.2f, 1.0f);
                for (int i = 0; i < ribCount; i++)
                {
                    float t = (i + 0.5f) / ribCount;
                    Vector3 ribPos = Vector3.Lerp(startTop, endTop, t) - up * 0.03f;
                    SpawnFbxProp("Env_CaveRibSection", ramp.transform, ribPos, rot, ribScale, addBoxColliders: false);
                }
            }

            // Minecart Rail segments elevated +1.5cm above RampFloor top for 0 Z-fighting
            if (addMinecartRails)
            {
                int railCount = Mathf.Max(2, Mathf.FloorToInt((length - 2.0f) / 4.2f));
                for (int i = 0; i < railCount; i++)
                {
                    float d = 2.5f + i * 4.2f;
                    if (d > length - 2.0f) break;
                    Vector3 railPos = startTop + dir * d + up * 0.015f;
                    SpawnFbxProp("Env_MinecartRailSegment", ramp.transform, railPos, rot, Vector3.one, addBoxColliders: false);
                }
            }

            // Tunnel Rib Arches (level upright at stepped positions)
            for (int i = 1; i <= archCount; i++)
            {
                float t = i / (float)(archCount + 1);
                Vector3 archPos = Vector3.Lerp(startTop, endTop, t);
                Quaternion yawOnly = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z).normalized, Vector3.up);
                SpawnFbxProp("Env_TunnelArch", ramp.transform, archPos + Vector3.down * 0.35f, yawOnly, new Vector3(1.45f, 1.35f, 1.15f), addBoxColliders: false);
            }

            // Glowing Guide Lanterns + Point Lights along the slope
            for (int i = 0; i < lanternCount; i++)
            {
                float t = (i + 0.5f) / lanternCount;
                Vector3 lPos = Vector3.Lerp(startTop, endTop, t) + up * (wallHeight - 1.4f);
                CreatePointLight($"Light_{rampName}_{i + 1}", ramp.transform, lPos, lanternColor, lanternIntensity, 28f);
                CreatePrimitive($"Beacon_{i + 1}", ramp.transform, PrimitiveType.Sphere,
                    lPos + up * 0.5f, Vector3.zero, Vector3.one * 0.36f, LoadMat("Mat_AmberTrim"), false);
            }
        }

        private static GameObject CreateOrientedBox(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            if (Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)) >= 2.6f)
            {
                var mf = go.GetComponent<MeshFilter>();
                if (mf != null) mf.sharedMesh = GetOrCreateTiledCubeMesh(scale, 3.2f);
            }
            if (mat != null)
                go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void DressChamberWallsWithCrags(
            Transform parent, string cragModelName, Vector3 chamberCenter,
            float sizeX, float sizeZ, float heightScale, Vector3[] skipCenters, float skipRadius)
        {
            var container = new GameObject($"CaveCrags_{cragModelName}");
            container.transform.SetParent(parent, false);
            float halfX = sizeX * 0.5f;
            float halfZ = sizeZ * 0.5f;
            const float step = 6.2f;
            int idx = 0;

            void TrySpawn(Vector3 pos, Quaternion baseRot)
            {
                if (skipCenters != null)
                {
                    for (int s = 0; s < skipCenters.Length; s++)
                    {
                        float dx = pos.x - skipCenters[s].x;
                        float dz = pos.z - skipCenters[s].z;
                        if (dx * dx + dz * dz < skipRadius * skipRadius)
                            return;
                    }
                }
                float yawJitter = (((idx * 3) % 7) - 3) * 4.8f + (idx % 2 == 0 ? 2.4f : -2.4f);
                float ySink = -0.04f - 0.043f * (idx % 11);
                float sx = 0.93f + (idx % 5) * 0.055f;
                float sy = heightScale * (0.88f + (idx % 5) * 0.072f);
                float sz = 0.85f + (idx % 4) * 0.085f;
                SpawnFbxProp(cragModelName, container.transform,
                    new Vector3(pos.x, chamberCenter.y + ySink, pos.z),
                    baseRot * Quaternion.Euler(0f, yawJitter, 0f),
                    new Vector3(sx, sy, sz), addBoxColliders: false);
                idx++;
            }

            // North (+Z facing South 180) & South (-Z facing North 0)
            for (float x = -halfX + 3.4f; x <= halfX - 3.4f; x += step)
            {
                float insetN = (idx % 2 == 0) ? 0.85f : 1.35f;
                TrySpawn(new Vector3(chamberCenter.x + x, chamberCenter.y, chamberCenter.z + halfZ - insetN), Quaternion.Euler(0f, 180f, 0f));
                float insetS = (idx % 2 == 0) ? 1.35f : 0.85f;
                TrySpawn(new Vector3(chamberCenter.x + x, chamberCenter.y, chamberCenter.z - halfZ + insetS), Quaternion.identity);
            }

            // West (-X facing East +90) & East (+X facing West -90)
            for (float z = -halfZ + 3.4f; z <= halfZ - 3.4f; z += step)
            {
                float insetW = (idx % 2 == 0) ? 0.85f : 1.35f;
                TrySpawn(new Vector3(chamberCenter.x - halfX + insetW, chamberCenter.y, chamberCenter.z + z), Quaternion.Euler(0f, 90f, 0f));
                float insetE = (idx % 2 == 0) ? 1.35f : 0.85f;
                TrySpawn(new Vector3(chamberCenter.x + halfX - insetE, chamberCenter.y, chamberCenter.z + z), Quaternion.Euler(0f, -90f, 0f));
            }
        }

        private static ConveyorSpine BuildConveyorSpine(
            Transform parent, Vector3[] wpPositions, Vector3[] segmentPositions, Quaternion[] segmentRotations,
            Vector3[] couplerPositions = null, Quaternion[] couplerRotations = null)
        {
            var spineGo = new GameObject("ConveyorSpine");
            spineGo.transform.SetParent(parent, false);
            var spine = spineGo.AddComponent<ConveyorSpine>();

            for (int i = 0; i < segmentPositions.Length; i++)
            {
                var seg = SpawnFbxProp("Machine_ConveyorSegment", spineGo.transform, segmentPositions[i], segmentRotations[i], Vector3.one);
                var bc = seg.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.3f, 0f);
                bc.size = new Vector3(1.6f, 0.6f, 3.0f);
            }

            if (couplerPositions != null && couplerRotations != null)
            {
                int n = Mathf.Min(couplerPositions.Length, couplerRotations.Length);
                for (int i = 0; i < n; i++)
                    CreateConveyorCoupler(spineGo.transform, couplerPositions[i], couplerRotations[i]);
            }

            var wps = new Transform[wpPositions.Length];
            for (int i = 0; i < wpPositions.Length; i++)
            {
                var wp = new GameObject($"WP_{i}");
                wp.transform.SetParent(spineGo.transform, false);
                wp.transform.position = wpPositions[i];
                wps[i] = wp.transform;
            }

            var so = new SerializedObject(spine);
            var wpProp = so.FindProperty("waypoints");
            wpProp.arraySize = wps.Length;
            for (int i = 0; i < wps.Length; i++)
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = wps[i];
            so.FindProperty("rawChunkMesh").objectReferenceValue = LoadModelMesh("OreChunk_Raw");
            so.FindProperty("cleanedChunkMesh").objectReferenceValue = LoadModelMesh("OreChunk_Cleaned");
            so.FindProperty("ingotChunkMesh").objectReferenceValue = LoadModelMesh("OreChunk_MoltenIngot");
            so.FindProperty("forgedBlankChunkMesh").objectReferenceValue = LoadModelMesh("OreChunk_ForgedBlank");
            so.FindProperty("runeInfusedChunkMesh").objectReferenceValue = LoadModelMesh("OreChunk_RuneInfused");
            so.FindProperty("chunkBaseMaterial").objectReferenceValue = LoadMat("Mat_OreChunkBase");
            so.ApplyModifiedPropertiesWithoutUndo();

            return spine;
        }

        private static FactoryBuildSocket CreateBuildSocket(
            Transform parent, string socketId, Vector3 pos, Quaternion rot, ConveyorSpine spine,
            bool allowAll = true, BuildableMachineType restricted = BuildableMachineType.None)
        {
            var root = new GameObject(socketId);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(2.55f, 1.8f, 2.55f);

            var visual = SpawnFbxProp("Prop_BuildSocket", root.transform, Vector3.zero, Quaternion.identity, Vector3.one);
            var mount = new GameObject("MountPoint");
            mount.transform.SetParent(root.transform, false);

            var sock = root.AddComponent<FactoryBuildSocket>();
            sock.ConfigureSocket(socketId, spine, LoadMat("Mat_ParticleChips"));

            var so = new SerializedObject(sock);
            so.FindProperty("socketId").stringValue = socketId;
            so.FindProperty("targetSpine").objectReferenceValue = spine;
            so.FindProperty("mountPoint").objectReferenceValue = mount.transform;
            so.FindProperty("socketPlateRenderer").objectReferenceValue = visual.GetComponentInChildren<Renderer>(true);
            so.FindProperty("particleChipsMaterial").objectReferenceValue = LoadMat("Mat_ParticleChips");
            so.FindProperty("allowAllMachines").boolValue = allowAll;
            so.FindProperty("restrictedType").enumValueIndex = (int)restricted;
            so.ApplyModifiedPropertiesWithoutUndo();

            return sock;
        }

        private static GameObject SpawnStationMachine(
            string goName, string modelName, Transform parent, Vector3 pos, Quaternion rot,
            MachineRole role, ConveyorSpine spine, float mult, string childAnimName = null)
        {
            var root = new GameObject(goName);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            var visWrapper = new GameObject("VisualWrapper");
            visWrapper.transform.SetParent(root.transform, false);
            var modelGo = SpawnFbxProp(modelName, visWrapper.transform, Vector3.zero, Quaternion.identity, Vector3.one);

            var machine = root.AddComponent<RefineryMachine>();
            machine.Configure(role, spine, mult);
            spine.RegisterStation(machine);

            var anchor = new GameObject("ProcessAnchor");
            anchor.transform.SetParent(root.transform, false);
            anchor.transform.localPosition = new Vector3(0f, 0.65f, 0f);

            var so = new SerializedObject(machine);
            so.FindProperty("processAnchor").objectReferenceValue = anchor.transform;
            so.FindProperty("triggerRadius").floatValue = 1.0f;
            so.FindProperty("particleChipsMaterial").objectReferenceValue = LoadMat("Mat_ParticleChips");
            Transform animT = !string.IsNullOrEmpty(childAnimName) ? modelGo.transform.Find(childAnimName) : visWrapper.transform;
            so.FindProperty("animatedChildWrapper").objectReferenceValue = animT;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (role == MachineRole.Hopper || role == MachineRole.Seller || role == MachineRole.BiomeAutoMiner)
            {
                var bc = root.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 1.15f, 0f);
                bc.size = new Vector3(2.3f, 2.3f, 2.3f);
            }

            return root;
        }

        private static void CreateBreakableRock(
            string name, Transform parent, Vector3 pos, Quaternion rot,
            string title, float hp, int reqPower, bool dynamiteOnly, string signText, Vector3? scale = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            Vector3 sc = scale ?? Vector3.one * 1.1f;
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 1.4f * sc.y, 0f);
            bc.size = new Vector3(3.1f * sc.x, 2.8f * sc.y, 1.5f * sc.z);

            var visWrapper = new GameObject("VisualWrapper");
            visWrapper.transform.SetParent(root.transform, false);
            SpawnFbxProp("Env_BreakableRockBlock", visWrapper.transform, Vector3.zero, Quaternion.identity, sc);

            var signGo = new GameObject("RockSignifierText");
            signGo.transform.SetParent(root.transform, false);
            signGo.transform.localPosition = new Vector3(0f, 2.15f * sc.y, -0.88f);
            var tmp = signGo.AddComponent<TextMeshPro>();
            tmp.text = signText;
            tmp.fontSize = 1.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Palette.Magma;
            signGo.GetComponent<RectTransform>().sizeDelta = new Vector2(5.2f, 1.4f);

            var br = root.AddComponent<BreakableRockBlock>();
            br.Configure(title, hp, reqPower, dynamiteOnly, LoadMat("Mat_ParticleChips"));
            var so = new SerializedObject(br);
            so.FindProperty("visualWrapper").objectReferenceValue = visWrapper.transform;
            so.FindProperty("rockCollider").objectReferenceValue = bc;
            so.FindProperty("particleChipsMaterial").objectReferenceValue = LoadMat("Mat_ParticleChips");
            so.FindProperty("signifierText").objectReferenceValue = tmp;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CaveMonsterAI CreateCaveMonster(
            string name, Transform parent, Vector3 pos, Quaternion rot,
            MonsterArchetype archetype, bool trainingDummy)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            var col = root.AddComponent<CapsuleCollider>();
            if (archetype == MonsterArchetype.CalderaForgeQueen)
            {
                col.center = new Vector3(0f, 1.65f, 0f);
                col.radius = 1.95f;
                col.height = 3.4f;
            }
            else if (archetype == MonsterArchetype.IceGolem)
            {
                col.center = new Vector3(0f, 1.80f, 0f);
                col.radius = 1.35f;
                col.height = 3.6f;
            }
            else if (archetype == MonsterArchetype.MagmaGolem)
            {
                col.center = new Vector3(0f, 1.3f, 0f);
                col.radius = 0.95f;
                col.height = 2.6f;
            }
            else
            {
                col.center = new Vector3(0f, 0.55f, 0f);
                col.radius = 0.78f;
                col.height = 1.2f;
            }

            // VisualWrapper wraps the FBX so articulated child pivots stay safely nested inside parent wrapper!
            var visWrapper = new GameObject("VisualWrapper");
            visWrapper.transform.SetParent(root.transform, false);
            string fbxName = archetype switch
            {
                MonsterArchetype.CalderaForgeQueen => "Boss_CalderaForgeQueen",
                MonsterArchetype.IceGolem => "Boss_IceGolem",
                MonsterArchetype.MagmaGolem => "Monster_MagmaGolem",
                _ => "Monster_CrystalCrawler"
            };
            SpawnFbxProp(fbxName, visWrapper.transform, Vector3.zero, Quaternion.identity, Vector3.one);

            var ai = root.AddComponent<CaveMonsterAI>();
            ai.Configure(archetype, LoadMat("Mat_ParticleChips"), trainingDummy);
            var so = new SerializedObject(ai);
            so.FindProperty("visualWrapper").objectReferenceValue = visWrapper.transform;
            so.FindProperty("bodyCollider").objectReferenceValue = col;
            so.FindProperty("particleChipsMaterial").objectReferenceValue = LoadMat("Mat_ParticleChips");
            so.ApplyModifiedPropertiesWithoutUndo();
            return ai;
        }

        private static void CreateFrozenGateArch(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = new GameObject("FrozenGateArch");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            var model = Object.Instantiate(LoadModel("Env_FrozenGateArch"), root.transform);
            model.name = "Env_FrozenGateArch";
            StripColliders(model);

            // Permanent stone/ice arch pier colliders so player must breach the central seal
            var pierL = new GameObject("FrozenGatePier_L");
            pierL.transform.SetParent(root.transform, false);
            pierL.transform.localPosition = new Vector3(-3.15f, 2.5f, 0f);
            pierL.AddComponent<BoxCollider>().size = new Vector3(1.8f, 5.0f, 2.4f);

            var pierR = new GameObject("FrozenGatePier_R");
            pierR.transform.SetParent(root.transform, false);
            pierR.transform.localPosition = new Vector3(3.15f, 2.5f, 0f);
            pierR.AddComponent<BoxCollider>().size = new Vector3(1.8f, 5.0f, 2.4f);

            // Breachable FrozenGate_Seal wrapped cleanly in BreakableRockBlock (T3 Power 40 or Dynamite; +2cm Y clear of Arch base)
            var sealRoot = new GameObject("FrozenGate_SealBlock");
            sealRoot.transform.SetParent(root.transform, false);
            sealRoot.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            var bc = sealRoot.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 2.2f, 0f);
            bc.size = new Vector3(4.5f, 4.4f, 0.8f);

            var visWrapper = new GameObject("VisualWrapper");
            visWrapper.transform.SetParent(sealRoot.transform, false);
            var sealChild = model.transform.Find("FrozenGate_Seal");
            if (sealChild != null)
                sealChild.SetParent(visWrapper.transform, worldPositionStays: false);

            var signGo = new GameObject("FrozenGateSignifierText");
            signGo.transform.SetParent(sealRoot.transform, false);
            signGo.transform.localPosition = new Vector3(0f, 2.4f, -0.55f);
            var tmp = signGo.AddComponent<TextMeshPro>();
            tmp.text = "FROZEN GATE SEAL\nBLAST-PROOF! REQUIRES T3 COBALT PICKAXE";
            tmp.fontSize = 1.55f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Palette.GlacialIce;
            signGo.GetComponent<RectTransform>().sizeDelta = new Vector2(5.4f, 1.4f);

            var br = sealRoot.AddComponent<BreakableRockBlock>();
            br.Configure("Frozen Gate Seal", 90f, 40, false, LoadMat("Mat_ParticleChips"), immuneToDynamite: true);
            var so = new SerializedObject(br);
            so.FindProperty("visualWrapper").objectReferenceValue = visWrapper.transform;
            so.FindProperty("rockCollider").objectReferenceValue = bc;
            so.FindProperty("particleChipsMaterial").objectReferenceValue = LoadMat("Mat_ParticleChips");
            so.FindProperty("signifierText").objectReferenceValue = tmp;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static FallenForgeAltar CreateFallenForgeAltar(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = new GameObject("FallenForgeAltar");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 1.4f, -0.4f);
            bc.size = new Vector3(5.6f, 2.8f, 4.4f);

            SpawnFbxProp("Env_FallenForgeAltar", root.transform, Vector3.zero, Quaternion.identity, Vector3.one);

            var relicPivot = new GameObject("RelicPickaxePivot");
            relicPivot.transform.SetParent(root.transform, false);
            relicPivot.transform.localPosition = new Vector3(0f, 2.95f, -0.55f);
            SpawnFbxProp("Tool_Pickaxe_T6_HeavenlyRelic", relicPivot.transform, new Vector3(0f, -0.55f, 0f),
                Quaternion.Euler(10f, 0f, -12f), Vector3.one * 1.85f);

            var auraGo = new GameObject("RelicAuraLight");
            auraGo.transform.SetParent(root.transform, false);
            auraGo.transform.localPosition = new Vector3(0f, 3.25f, -0.55f);
            var auraLight = auraGo.AddComponent<Light>();
            auraLight.type = LightType.Point;
            auraLight.color = Palette.CelestialPrismatic;
            auraLight.intensity = 65f;
            auraLight.range = 16f;
            auraLight.shadows = LightShadows.None;
            auraGo.AddComponent<UniversalAdditionalLightData>();

            var altar = root.AddComponent<FallenForgeAltar>();
            altar.Configure(relicPivot.transform, auraGo, LoadMat("Mat_ParticleChips"));
            var so = new SerializedObject(altar);
            so.FindProperty("relicPickaxePivot").objectReferenceValue = relicPivot.transform;
            so.FindProperty("relicAuraLight").objectReferenceValue = auraGo;
            so.FindProperty("particleChipsMaterial").objectReferenceValue = LoadMat("Mat_ParticleChips");
            so.ApplyModifiedPropertiesWithoutUndo();
            return altar;
        }

        private static RecallPad CreateRecallPad(string name, Transform parent, Vector3 pos, string title)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            var bc = root.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = new Vector3(0f, 0.9f, 0f);
            bc.size = new Vector3(2.8f, 1.8f, 2.8f);

            SpawnFbxProp("Prop_RecallPad", root.transform, Vector3.zero, Quaternion.identity, Vector3.one);
            CreatePointLight($"Light_{name}", root.transform, pos + Vector3.up * 1.6f, Palette.Cobalt, 42f, 12f);

            var pad = root.AddComponent<RecallPad>();
            pad.Configure(title);
            var so = new SerializedObject(pad);
            so.FindProperty("padName").stringValue = title;
            so.ApplyModifiedPropertiesWithoutUndo();
            return pad;
        }

        private static void CreateLavaMoatTrigger(string name, Transform parent, Vector3 pos, Vector3 size, Vector3 safeReturnPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;

            var trig = go.AddComponent<LavaMoatTrigger>();
            trig.Configure(safeReturnPos, 15f);
        }

        private static CoreSanctuaryPedestal CreateSanctuaryPedestal(
            Transform parent, string name, Vector3 pos, bool isMainMenu,
            string prompt, string signText, Material plateMat, Transform crystalToSpin, TMP_Text telemetryBoard)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.0f, 0f);
            col.size = new Vector3(2.8f, 2.0f, 2.8f);

            SpawnFbxProp("Prop_PurchasePad", root.transform, Vector3.zero, Quaternion.identity, new Vector3(1.3f, 1f, 1.3f));
            CreatePrimitive("PedestalPlate", root.transform, PrimitiveType.Cylinder,
                new Vector3(0f, 0.145f, 0f), Vector3.zero, new Vector3(2.2f, 0.02f, 2.2f), plateMat, false);

            var lblGo = new GameObject("PedestalLabel");
            lblGo.transform.SetParent(root.transform, false);
            lblGo.transform.localPosition = new Vector3(0f, 1.95f, 0f);
            var tmp = lblGo.AddComponent<TextMeshPro>();
            tmp.text = signText;
            tmp.fontSize = 1.25f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = isMainMenu ? Palette.Cobalt : Palette.Affordable;
            lblGo.GetComponent<RectTransform>().sizeDelta = new Vector2(4.8f, 1.2f);

            var ped = root.AddComponent<CoreSanctuaryPedestal>();
            ped.Configure(isMainMenu, prompt, crystalToSpin, telemetryBoard, tmp);
            var so = new SerializedObject(ped);
            so.FindProperty("isMainMenuReturn").boolValue = isMainMenu;
            so.FindProperty("promptLabel").stringValue = prompt;
            so.FindProperty("crystalToSpin").objectReferenceValue = crystalToSpin;
            so.FindProperty("telemetryBoardText").objectReferenceValue = telemetryBoard;
            so.FindProperty("pedestalLabelText").objectReferenceValue = tmp;
            so.ApplyModifiedPropertiesWithoutUndo();

            return ped;
        }

        private static ScenePortal CreatePortal(
            string goName, string fbxName, string doorChildName, Transform parent,
            Vector3 pos, Quaternion rot,
            string targetScene, string displayName, string requiredUnlockId, string lockedHint)
        {
            var root = new GameObject(goName);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            var model = SpawnFbxProp(fbxName, root.transform, Vector3.zero, Quaternion.identity, Vector3.one);
            var door = !string.IsNullOrEmpty(doorChildName) ? model.transform.Find(doorChildName) : null;

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.8f, 0f);
            trigger.size = new Vector3(3.6f, 3.6f, 2.8f);

            var portal = root.AddComponent<ScenePortal>();
            var so = new SerializedObject(portal);
            so.FindProperty("targetSceneName").stringValue = targetScene;
            so.FindProperty("portalDisplayName").stringValue = displayName;
            so.FindProperty("requiredUnlockId").stringValue = requiredUnlockId;
            so.FindProperty("lockedHint").stringValue = lockedHint;
            if (door != null)
                so.FindProperty("doorWrapper").objectReferenceValue = door;
            so.ApplyModifiedPropertiesWithoutUndo();

            return portal;
        }

        private static void CreateConveyorCoupler(Transform parent, Vector3 basePos, Quaternion rot)
        {
            CreateOrientedBox("ConveyorCoupler", parent, basePos + Vector3.up * 0.484f, rot,
                new Vector3(1.20f, 0.024f, 0.04f), LoadMat("Mat_ReinforcedSteel"), keepCollider: false);
        }

        private static void CreateWayfindingChevronPath()
        {
            var go = new GameObject("WayfindingChevronPath");
            var path = go.AddComponent<WayfindingChevronPath>();
            var so = new SerializedObject(path);
            so.FindProperty("chevronMesh").objectReferenceValue = LoadModelMesh("Prop_FloorChevron");
            so.FindProperty("chevronMaterial").objectReferenceValue = LoadMat("Mat_FloorChevronGlow");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SpawnForemanAndAnvil(
            Transform parent, Vector3 moroPos, Quaternion moroRot, Vector3 anvilPos, Quaternion anvilRot, bool addCollider)
        {
            var moro = SpawnFbxProp("NPC_ForemanMoro", parent, moroPos, moroRot, Vector3.one);
            if (addCollider)
            {
                var cap = moro.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 0.92f, 0f);
                cap.radius = 0.55f;
                cap.height = 1.85f;
            }
            var guide = moro.AddComponent<NPCGuideForeman>();
            var so = new SerializedObject(guide);
            so.FindProperty("headPivot").objectReferenceValue = moro.transform.Find("Moro_Head");
            so.FindProperty("rightArmHammerPivot").objectReferenceValue = moro.transform.Find("Moro_RightArmHammer");
            so.ApplyModifiedPropertiesWithoutUndo();

            SpawnFbxProp("Prop_ForgeAnvil", parent, anvilPos, anvilRot, Vector3.one, addBoxColliders: addCollider);
        }

        private static void SpawnLanternPost(
            Transform parent, string name, Vector3 pos, Quaternion rot, Color lightColor, float intensity, float range = 18f)
        {
            var go = SpawnFbxProp("Env_LanternPost", parent, pos, rot, Vector3.one);
            go.name = name;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 1.65f, 0f);
            bc.size = new Vector3(0.45f, 3.3f, 0.45f);

            var sway = go.AddComponent<LanternSway>();
            var lamp = go.transform.Find("Lantern_Lamp");
            if (lamp != null)
            {
                var so = new SerializedObject(sway);
                so.FindProperty("lampPivot").objectReferenceValue = lamp;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            CreatePointLight($"Light_{name}", go.transform, pos + rot * new Vector3(0f, 2.75f, 0.62f), lightColor, intensity, range);
        }

        private static void CreateOreNode(
            string name, Transform parent, Vector3 pos, OreType type, float hp, RockArchetype? archetypeOverride = null)
        {
            RockArchetype arch = archetypeOverride ?? OreCatalog.GetRockArchetypeForOre(type);
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            var col = root.AddComponent<SphereCollider>();
            (col.center, col.radius) = arch switch
            {
                RockArchetype.Pebble => (new Vector3(0f, 0.55f, 0f), 0.78f),
                RockArchetype.IronBoulder => (new Vector3(0f, 0.75f, 0f), 0.95f),
                RockArchetype.BasaltColumn => (new Vector3(0f, 0.90f, 0f), 1.05f),
                RockArchetype.CrystalSpire => (new Vector3(0f, 0.95f, 0f), 1.05f),
                RockArchetype.FrostStarCluster => (new Vector3(0f, 0.90f, 0f), 1.08f),
                RockArchetype.CelestialPrismatic => (new Vector3(0f, 0.95f, 0f), 1.12f),
                _ => (new Vector3(0f, 0.95f, 0f), 1.15f)
            };

            var visWrapper = new GameObject("VisualWrapper");
            visWrapper.transform.SetParent(root.transform, false);

            string fbxName = arch switch
            {
                RockArchetype.Pebble => "Rock_PebbleCluster",
                RockArchetype.IronBoulder => "Rock_IronBoulder",
                RockArchetype.BasaltColumn => "Rock_BasaltColumn",
                RockArchetype.CrystalSpire => "Rock_CrystalSpire",
                RockArchetype.FrostStarCluster => "Rock_FrostStarCluster",
                RockArchetype.CelestialPrismatic => "Rock_CelestialPrismatic",
                _ => "Rock_VolcanicMagma"
            };
            SpawnFbxProp(fbxName, visWrapper.transform, Vector3.zero, Quaternion.identity, Vector3.one * 1.12f);

            var badgeGo = new GameObject("RarityBadge");
            badgeGo.transform.SetParent(root.transform, false);
            badgeGo.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            var badgeTmp = badgeGo.AddComponent<TextMeshPro>();
            badgeTmp.fontSize = 1.45f;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeGo.GetComponent<RectTransform>().sizeDelta = new Vector2(4f, 1f);

            var beaconRoot = new GameObject("ScannerBeaconRoot");
            beaconRoot.transform.SetParent(root.transform, false);
            CreatePrimitive("BeaconBeam", beaconRoot.transform, PrimitiveType.Cylinder,
                new Vector3(0f, 4.0f, 0f), Vector3.zero, new Vector3(0.22f, 4.0f, 0.22f), LoadMat("Mat_ScannerPulse"), false);

            var distGo = new GameObject("ScannerDistanceText");
            distGo.transform.SetParent(beaconRoot.transform, false);
            distGo.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            var distTmp = distGo.AddComponent<TextMeshPro>();
            distTmp.fontSize = 1.65f;
            distTmp.alignment = TextAlignmentOptions.Center;
            distTmp.fontStyle = FontStyles.Bold;
            distTmp.color = Palette.Cobalt;
            distGo.GetComponent<RectTransform>().sizeDelta = new Vector2(5f, 1.2f);
            beaconRoot.SetActive(false);

            var node = root.AddComponent<OreNode>();
            var so = new SerializedObject(node);
            so.FindProperty("oreType").enumValueIndex = (int)type;
            so.FindProperty("rockArchetype").enumValueIndex = (int)arch;
            so.FindProperty("useArchetypeLoot").boolValue = true;
            so.FindProperty("maxHP").floatValue = hp;
            so.FindProperty("respawnSeconds").floatValue = 7f;
            so.FindProperty("visualWrapper").objectReferenceValue = visWrapper.transform;
            so.FindProperty("nodeCollider").objectReferenceValue = col;
            so.FindProperty("particleChipsMaterial").objectReferenceValue = LoadMat("Mat_ParticleChips");
            so.FindProperty("rarityBadgeText").objectReferenceValue = badgeTmp;
            so.FindProperty("scannerBeaconRoot").objectReferenceValue = beaconRoot;
            so.FindProperty("scannerDistanceText").objectReferenceValue = distTmp;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ApplyOreTypeMaterials(GameObject fbxGo, OreType type)
        {
            var r = fbxGo.GetComponentInChildren<Renderer>(true);
            if (r == null) return;
            var mats = r.sharedMaterials;
            if (type == OreType.Tin && mats.Length >= 4)
            {
                mats[2] = LoadMat("Mat_TinOre");
                mats[3] = LoadMat("Mat_TinOre");
            }
            else if (type == OreType.Iron && mats.Length >= 4)
            {
                mats[2] = LoadMat("Mat_IronOre");
                mats[3] = LoadMat("Mat_IronOre");
            }
            else if (type == OreType.Cobalt && mats.Length >= 3)
            {
                mats[1] = LoadMat("Mat_CobaltEmissive");
                mats[2] = LoadMat("Mat_CobaltEmissive");
            }
            else if (type == OreType.Crystal && mats.Length >= 3)
            {
                mats[1] = LoadMat("Mat_CrystalEmissive");
                mats[2] = LoadMat("Mat_CrystalEmissive");
            }
            else if (type == OreType.Uranium && mats.Length >= 4)
            {
                mats[1] = LoadMat("Mat_UraniumEmissive");
                mats[2] = LoadMat("Mat_UraniumEmissive");
            }
            else if (type == OreType.Unobtainium && mats.Length >= 4)
            {
                mats[1] = LoadMat("Mat_UnobtainiumEmissive");
                mats[2] = LoadMat("Mat_UnobtainiumEmissive");
            }
            r.sharedMaterials = mats;
        }

        private static void CreateWorldSign(string name, Transform parent, Vector3 pos, string text, Color textColor, float fontSize = 1.35f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = textColor;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(5.6f, 1.5f);
            go.AddComponent<WorldSignFaceCamera>();
        }

        // =====================================================================
        // ATMOSPHERE, PRIMITIVES & ASSET LOADERS
        // =====================================================================
        private static void ConfigureAtmosphere(
            Color sunColor, float sunIntensity, Vector3 sunEuler,
            Color skyAmbient, Color eqAmbient, Color groundAmbient,
            Color fogColor, float fogDensity, bool useDaylightSkybox)
        {
            var sunGo = new GameObject("Directional Light");
            sunGo.transform.rotation = Quaternion.Euler(sunEuler);
            var light = sunGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = sunColor;
            light.intensity = sunIntensity;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.85f;
            sunGo.AddComponent<UniversalAdditionalLightData>();

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = skyAmbient;
            RenderSettings.ambientEquatorColor = eqAmbient;
            RenderSettings.ambientGroundColor = groundAmbient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.sun = light;

            if (useDaylightSkybox)
            {
                const string skyPath = "Assets/Settings/Mat_DaylightSkybox.mat";
                var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                var skyShader = Shader.Find("Skybox/Procedural");
                if (skyMat == null && skyShader != null)
                {
                    skyMat = new Material(skyShader);
                    AssetDatabase.CreateAsset(skyMat, skyPath);
                }
                if (skyMat != null)
                {
                    skyMat.SetColor("_SkyTint", Palette.Hex("#93C5FD"));
                    skyMat.SetColor("_GroundColor", Palette.SurfaceFog);
                    skyMat.SetFloat("_AtmosphereThickness", 0.95f);
                    skyMat.SetFloat("_Exposure", 1.25f);
                    EditorUtility.SetDirty(skyMat);
                    AssetDatabase.SaveAssets();
                    RenderSettings.skybox = skyMat;
                }
            }
            else
            {
                RenderSettings.skybox = null;
            }

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
        }

        private static void BuildPerimeterWalls(Transform parent, float halfExtent, float height, Material wallMat, Material ceilingMat)
        {
            float thickness = 3f;
            float span = halfExtent * 2f + thickness * 2f;
            // Z4: East/West sit strictly between North/South inner faces (zero corner overlap)
            float innerSpan = halfExtent * 2f - 0.04f;
            float y = height * 0.5f;
            CreatePrimitive("WallNorth", parent, PrimitiveType.Cube, new Vector3(0f, y, halfExtent + thickness * 0.5f), Vector3.zero, new Vector3(span, height, thickness), wallMat, true);
            CreatePrimitive("WallSouth", parent, PrimitiveType.Cube, new Vector3(0f, y, -halfExtent - thickness * 0.5f), Vector3.zero, new Vector3(span, height, thickness), wallMat, true);
            CreatePrimitive("WallEast", parent, PrimitiveType.Cube, new Vector3(halfExtent + thickness * 0.5f, y, 0f), Vector3.zero, new Vector3(thickness, height, innerSpan), wallMat, true);
            CreatePrimitive("WallWest", parent, PrimitiveType.Cube, new Vector3(-halfExtent - thickness * 0.5f, y, 0f), Vector3.zero, new Vector3(thickness, height, innerSpan), wallMat, true);
            if (ceilingMat != null)
                CreatePrimitive("Ceiling", parent, PrimitiveType.Cube, new Vector3(0f, height + 0.5f, 0f), Vector3.zero, new Vector3(innerSpan, 1f, innerSpan), ceilingMat, true);
        }

        private static GameObject SpawnFbxProp(string modelName, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale, bool addBoxColliders = false)
        {
            var model = LoadModel(modelName);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            go.name = modelName;
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            if (addBoxColliders)
            {
                var mf = go.GetComponent<MeshFilter>() ?? go.GetComponentInChildren<MeshFilter>(true);
                if (mf != null && mf.sharedMesh != null)
                {
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = mf.sharedMesh.bounds.center;
                    bc.size = mf.sharedMesh.bounds.size;
                }
            }
            return go;
        }

        private static GameObject SpawnKitProp(string childName, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, bool addCollider = false)
        {
            var kit = LoadModel("Env_LowPolyKit");
            var child = kit.transform.Find(childName);
            if (child == null)
                throw new System.Exception($"Child '{childName}' not found in Env_LowPolyKit.fbx");

            var go = Object.Instantiate(child.gameObject, parent);
            go.name = childName;
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            if (addCollider)
            {
                var bc = go.AddComponent<BoxCollider>();
                var mf = go.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    bc.center = mf.sharedMesh.bounds.center;
                    bc.size = mf.sharedMesh.bounds.size;
                }
            }
            return go;
        }

        private static void SealPortalJunction(
            Transform parent, string name, Vector3 portalCenter, Quaternion wallRot,
            float openingWidth, float openingHeight, float jambHeight, string cragModel)
        {
            // Env_CaveWallCrag_* mesh: width=8.06m (half=4.03m), height=8.0m, depth=3.52m
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = portalCenter;
            root.transform.rotation = wallRot;

            const float jambScaleX = 0.96f; // 7.74m wide jamb extending deep into curved Terrain flank
            const float jambScaleZ = 1.45f; // 5.10m thick front-to-back sealing all curved wall seams
            float jambHalfW = 4.03f * jambScaleX;
            float jambScaleY = jambHeight / 8.0f;

            // Left & Right sculpted rock jambs (strictly outside ±openingWidth*0.5, Z-staggered for 0 Z-fighting!)
            SpawnFbxProp(cragModel, root.transform, new Vector3(-(openingWidth * 0.5f + jambHalfW), -0.15f, -0.08f),
                Quaternion.identity, new Vector3(jambScaleX, jambScaleY, jambScaleZ), addBoxColliders: true);
            SpawnFbxProp(cragModel, root.transform, new Vector3(openingWidth * 0.5f + jambHalfW, -0.15f, 0.08f),
                Quaternion.Euler(0f, 180f, 0f), new Vector3(jambScaleX, jambScaleY, jambScaleZ), addBoxColliders: true);

            // Overhead sculpted rock brow (Z-staggered +0.26m so zero coplanar faces with jambs!)
            float browScaleX = (openingWidth + 10.0f) / 8.06f;
            float browScaleY = Mathf.Max(0.75f, (jambHeight - openingHeight + 2.5f) / 8.0f);
            SpawnFbxProp(cragModel, root.transform, new Vector3(0f, openingHeight - 0.15f, 0.26f),
                Quaternion.identity, new Vector3(browScaleX, browScaleY, jambScaleZ * 1.05f), addBoxColliders: true);
        }

        private static void SpawnWalkableCalderaBridge(Transform parent, Vector3 pos, Quaternion rot)
        {
            var bridge = SpawnFbxProp("Env_CalderaBridge", parent, pos, rot, Vector3.one, addBoxColliders: false);
            // Flat walkable bridge deck (spans +0.7m onto Outer Ring & Central Fortress for zero-gap crossing!)
            var deck = new GameObject("BridgeDeckCollider");
            deck.transform.SetParent(bridge.transform, false);
            var deckCol = deck.AddComponent<BoxCollider>();
            deckCol.center = new Vector3(0f, 0.21f, 0f);
            deckCol.size = new Vector3(4.50f, 0.42f, 11.60f);

            // Thin side safety rails keeping players on the 3.9m-wide bridge deck
            var railL = new GameObject("BridgeRailLeft");
            railL.transform.SetParent(bridge.transform, false);
            var colL = railL.AddComponent<BoxCollider>();
            colL.center = new Vector3(-2.14f, 0.96f, 0f);
            colL.size = new Vector3(0.22f, 1.15f, 10.0f);

            var railR = new GameObject("BridgeRailRight");
            railR.transform.SetParent(bridge.transform, false);
            var colR = railR.AddComponent<BoxCollider>();
            colR.center = new Vector3(2.14f, 0.96f, 0f);
            colR.size = new Vector3(0.22f, 1.15f, 10.0f);
        }

        private static GameObject CreatePrimitive(string name, Transform parent, PrimitiveType type,
            Vector3 pos, Vector3 euler, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            else if (type == PrimitiveType.Cylinder && scale.y * 2f < Mathf.Max(scale.x, scale.z) * 0.85f)
            {
                // Unity Cylinder defaults to CapsuleCollider whose sphere caps balloon into a giant invisible dome on flat discs!
                var cap = go.GetComponent<CapsuleCollider>();
                if (cap != null) Object.DestroyImmediate(cap);
                var mc = go.AddComponent<MeshCollider>();
                mc.convex = true;
            }
            if (type == PrimitiveType.Cube && Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)) >= 2.6f)
            {
                var mf = go.GetComponent<MeshFilter>();
                if (mf != null) mf.sharedMesh = GetOrCreateTiledCubeMesh(scale, 3.2f);
            }
            if (mat != null)
                go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Mesh GetOrCreateTiledCubeMesh(Vector3 scale, float metersPerTile)
        {
            EnsureFolder("Assets", "Meshes");
            EnsureFolder("Assets/Meshes", "TiledBoxes");

            int rx = Mathf.Max(1, Mathf.RoundToInt(scale.x * 2f));
            int ry = Mathf.Max(1, Mathf.RoundToInt(scale.y * 2f));
            int rz = Mathf.Max(1, Mathf.RoundToInt(scale.z * 2f));
            string assetPath = $"Assets/Meshes/TiledBoxes/TiledBox_{rx}_{ry}_{rz}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) return existing;

            var mesh = new Mesh { name = $"TiledBox_{rx}_{ry}_{rz}" };
            float ux = Mathf.Max(0.25f, scale.x / metersPerTile);
            float uy = Mathf.Max(0.25f, scale.y / metersPerTile);
            float uz = Mathf.Max(0.25f, scale.z / metersPerTile);

            Vector3[] v =
            {
                // Front (-Z)
                new(-0.5f,-0.5f,-0.5f), new(-0.5f, 0.5f,-0.5f), new( 0.5f, 0.5f,-0.5f), new( 0.5f,-0.5f,-0.5f),
                // Back (+Z)
                new( 0.5f,-0.5f, 0.5f), new( 0.5f, 0.5f, 0.5f), new(-0.5f, 0.5f, 0.5f), new(-0.5f,-0.5f, 0.5f),
                // Top (+Y)
                new(-0.5f, 0.5f,-0.5f), new(-0.5f, 0.5f, 0.5f), new( 0.5f, 0.5f, 0.5f), new( 0.5f, 0.5f,-0.5f),
                // Bottom (-Y)
                new(-0.5f,-0.5f, 0.5f), new(-0.5f,-0.5f,-0.5f), new( 0.5f,-0.5f,-0.5f), new( 0.5f,-0.5f, 0.5f),
                // Left (-X)
                new(-0.5f,-0.5f, 0.5f), new(-0.5f, 0.5f, 0.5f), new(-0.5f, 0.5f,-0.5f), new(-0.5f,-0.5f,-0.5f),
                // Right (+X)
                new( 0.5f,-0.5f,-0.5f), new( 0.5f, 0.5f,-0.5f), new( 0.5f, 0.5f, 0.5f), new( 0.5f,-0.5f, 0.5f)
            };
            Vector2[] uv =
            {
                new(0,0), new(0,uy), new(ux,uy), new(ux,0),
                new(0,0), new(0,uy), new(ux,uy), new(ux,0),
                new(0,0), new(0,uz), new(ux,uz), new(ux,0),
                new(0,0), new(0,uz), new(ux,uz), new(ux,0),
                new(0,0), new(0,uy), new(uz,uy), new(uz,0),
                new(0,0), new(0,uy), new(uz,uy), new(uz,0)
            };
            int[] tris =
            {
                 0, 1, 2,  0, 2, 3,
                 4, 5, 6,  4, 6, 7,
                 8, 9,10,  8,10,11,
                12,13,14, 12,14,15,
                16,17,18, 16,18,19,
                20,21,22, 20,22,23
            };
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private static void CreatePointLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            go.AddComponent<UniversalAdditionalLightData>();
        }

        private static void StripColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
        }

        private static GameObject LoadModel(string name)
        {
            string path = $"Assets/Models/{name}.fbx";
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null)
                throw new System.Exception($"Missing FBX model at {path}");
            return go;
        }

        private static Mesh LoadModelMesh(string name)
        {
            var go = LoadModel(name);
            var mf = go.GetComponentInChildren<MeshFilter>(true);
            return mf != null ? mf.sharedMesh : null;
        }

        private static Material LoadMat(string name)
        {
            string path = $"Assets/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
                throw new System.Exception($"Missing Material at {path}");
            return mat;
        }

        private static void EnsureFolder(string parent, string folder)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{folder}"))
                AssetDatabase.CreateFolder(parent, folder);
        }

        private static void RegisterBuildSettings()
        {
            var paths = new[]
            {
                "Assets/Scenes/01_MainMenu_Hub.unity",
                "Assets/Scenes/02_TrainingOutpost.unity",
                "Assets/Scenes/03_DeepCore_OpenWorld.unity",
                "Assets/Scenes/04_CoreSanctuary_Victory.unity"
            };
            var list = new List<EditorBuildSettingsScene>();
            foreach (var p in paths)
                list.Add(new EditorBuildSettingsScene(p, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
