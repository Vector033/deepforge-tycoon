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
    /// V2-3 Seamless Open-World Scene & Prefab Builder:
    /// builds PlayerRig, GameplayUICanvas, Machine build prefabs, and all 4 V2 scenes:
    /// 01_MainMenu_Hub, 02_TrainingOutpost, 03_DeepCore_OpenWorld, 04_CoreSanctuary_Victory.
    /// </summary>
    public static class DeepCoreSceneBuilder
    {
        private const string PlayerRigPrefabPath = "Assets/Prefabs/PlayerRig.prefab";
        private const string ThrownDynPrefabPath = "Assets/Prefabs/ThrownDynamiteVisual.prefab";
        private const string BuildTurboPrefabPath = "Assets/Prefabs/Build_TurboBoost.prefab";
        private const string BuildCorePrefabPath = "Assets/Prefabs/Build_CoreExtractor.prefab";
        private const string VolumeProfilePath = "Assets/Settings/GlobalVolumeProfile.asset";

        [MenuItem("DeepCore/Build All 4 V2 Scenes (V2-3)")]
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
            return "[V2-3 Build Complete] Built prefabs + 4 V2 scenes and registered EditorBuildSettings.";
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
            var model = LoadModel("Machine_OreCleaner");
            var root = Object.Instantiate(model);
            root.name = "Build_TurboBoost";
            StripColliders(root);
            root.transform.localScale = new Vector3(1.0f, 0.9f, 0.72f);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                if (mats.Length > 0) mats[0] = LoadMat("Mat_AmberTrim");
                r.sharedMaterials = mats;
            }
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

            var p1 = InstantiateViewModel("Tool_Pickaxe_T1_Iron", swingWrapper.transform, new Vector3(0f, -0.24f, 0.06f), new Vector3(8f, -22f, 8f), 0.9f);
            var p2 = InstantiateViewModel("Tool_Pickaxe_T2_Crystal", swingWrapper.transform, new Vector3(0f, -0.24f, 0.06f), new Vector3(8f, -22f, 8f), 0.9f);
            var p3 = InstantiateViewModel("Tool_Pickaxe_T3_Core", swingWrapper.transform, new Vector3(0f, -0.24f, 0.06f), new Vector3(8f, -22f, 8f), 0.9f);
            var dyn = InstantiateViewModel("Tool_DynamiteBundle", swingWrapper.transform, new Vector3(0f, -0.05f, 0.05f), new Vector3(15f, -20f, 12f), 1.0f);
            var scan = InstantiateViewModel("Tool_OreScanner", swingWrapper.transform, new Vector3(0f, -0.08f, 0.05f), new Vector3(-8f, 168f, 0f), 1.0f);

            p2.SetActive(false);
            p3.SetActive(false);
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
            soTools.FindProperty("dynamiteHandModel").objectReferenceValue = dyn;
            soTools.FindProperty("scannerHandModel").objectReferenceValue = scan;
            soTools.FindProperty("dynamiteProjectileVisualPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ThrownDynPrefabPath);
            soTools.FindProperty("particleChipsMaterial").objectReferenceValue = LoadMat("Mat_ParticleChips");
            soTools.FindProperty("scannerPulseMaterial").objectReferenceValue = LoadMat("Mat_ScannerPulse");
            soTools.FindProperty("dynamiteFuseMaterial").objectReferenceValue = LoadMat("Mat_DynamiteFuse");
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
            CreatePrimitive("ValleyFloor", world.transform, PrimitiveType.Cylinder,
                new Vector3(0f, -0.6f, 0f), Vector3.zero, new Vector3(84f, 0.6f, 84f), LoadMat("Mat_Sandstone"), false);
            CreatePrimitive("ValleyGrassMeadow", world.transform, PrimitiveType.Cylinder,
                new Vector3(3.5f, 0.02f, 2.0f), Vector3.zero, new Vector3(42f, 0.14f, 42f), LoadMat("Mat_Grass"), false);
            CreatePrimitive("RefineryDeck", world.transform, PrimitiveType.Cube,
                new Vector3(0f, 0.12f, 1.5f), Vector3.zero, new Vector3(13f, 0.15f, 18f), LoadMat("Mat_Steel"), false);

            // Ring of modular sculpted cliff mountains framing the valley
            BuildCliffRing(world.transform, 18, 36f, skipNorthArchGap: false, addColliders: false, scaleMult: 1.4f);

            // Central Refinery Showcase (Hopper -> Spine -> Cleaner -> Smelter -> Splitter -> Seller + BuildSockets)
            SpawnFbxProp("Machine_RefineryHopper", world.transform, new Vector3(-1.5f, 0.2f, -5.0f), Quaternion.identity, Vector3.one);
            for (int i = 0; i < 5; i++)
                SpawnFbxProp("Machine_ConveyorSegment", world.transform, new Vector3(-1.5f, 0.2f, -2.5f + i * 2.8f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Machine_OreCleaner", world.transform, new Vector3(-1.5f, 0.2f, -0.5f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Machine_SmelterFurnace", world.transform, new Vector3(-1.5f, 0.2f, 3.2f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Machine_SplitterMultiplier", world.transform, new Vector3(-1.5f, 0.2f, 6.8f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Machine_SellerTerminal", world.transform, new Vector3(-1.5f, 0.2f, 10.2f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Prop_BuildSocket", world.transform, new Vector3(2.8f, 0.2f, -0.5f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Prop_BuildSocket", world.transform, new Vector3(2.8f, 0.2f, 3.2f), Quaternion.identity, Vector3.one);
            SpawnFbxProp("Env_TunnelArch", world.transform, new Vector3(5.5f, 0.1f, 12.0f), Quaternion.Euler(0f, -25f, 0f), Vector3.one * 1.15f);

            // Decorative Ores, Boulders & Pine Trees
            SpawnFbxProp("OreNode_Tier1_TinIron", world.transform, new Vector3(7.5f, 0.1f, -3.8f), Quaternion.Euler(0f, 20f, 0f), Vector3.one * 1.3f);
            SpawnFbxProp("OreNode_Tier2_CrystalCobalt", world.transform, new Vector3(-7.5f, 0.1f, 2.8f), Quaternion.Euler(0f, -35f, 0f), Vector3.one * 1.25f);
            SpawnFbxProp("OreNode_Tier3_Abyssal", world.transform, new Vector3(8.5f, 0.1f, 5.2f), Quaternion.Euler(0f, 70f, 0f), Vector3.one * 1.15f);

            Vector3[] treePositions = {
                new Vector3(-12f, 0.1f, 9f), new Vector3(-14f, 0.1f, -8f), new Vector3(13f, 0.1f, -10f),
                new Vector3(15f, 0.1f, 7f), new Vector3(11f, 0.1f, 16f), new Vector3(-10f, 0.1f, 18f),
                new Vector3(21f, 0.1f, -4f), new Vector3(-21f, 0.1f, 2f)
            };
            for (int i = 0; i < treePositions.Length; i++)
                SpawnKitProp("Env_PineTree", world.transform, treePositions[i], Quaternion.Euler(0f, i * 43f, 0f), Vector3.one * (1.45f + (i % 3) * 0.25f));

            Vector3[] boulderPositions = {
                new Vector3(-9f, 0.1f, -11f), new Vector3(10f, 0.1f, -12f), new Vector3(16f, 0.1f, 14f)
            };
            for (int i = 0; i < boulderPositions.Length; i++)
                SpawnKitProp("Env_QuarryBoulder", world.transform, boulderPositions[i], Quaternion.Euler(0f, i * 65f, 0f), Vector3.one * 2.0f);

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

            // Compact 60-Second Quarry Arena
            var env = new GameObject("Environment");
            CreatePrimitive("OutpostFloor", env.transform, PrimitiveType.Cube,
                new Vector3(0f, -0.5f, 0f), Vector3.zero, new Vector3(46f, 1f, 46f), LoadMat("Mat_Sandstone"), true);
            CreatePrimitive("GrassEdgeWest", env.transform, PrimitiveType.Cube,
                new Vector3(-14f, -0.46f, 0f), Vector3.zero, new Vector3(14f, 1f, 38f), LoadMat("Mat_Grass"), true);
            CreatePrimitive("GrassEdgeEast", env.transform, PrimitiveType.Cube,
                new Vector3(14f, -0.46f, 0f), Vector3.zero, new Vector3(14f, 1f, 38f), LoadMat("Mat_Grass"), true);

            BuildCliffRing(env.transform, 14, 20.5f, skipNorthArchGap: false, addColliders: true, scaleMult: 1.08f);

            Vector3[] trees = { new Vector3(-12.5f, 0f, -9f), new Vector3(-13f, 0f, 8f), new Vector3(13f, 0f, -9f), new Vector3(13f, 0f, 10f) };
            for (int i = 0; i < trees.Length; i++)
                SpawnKitProp("Env_PineTree", env.transform, trees[i], Quaternion.Euler(0f, i * 55f, 0f), Vector3.one * 1.45f, addCollider: true);

            // 1. Starter Tin Ore + Hopper + Modular Build Socket ([B] Tutorial)
            var tycoon = new GameObject("TrainingFactoryPlot");
            CreatePrimitive("RefineryPad", tycoon.transform, PrimitiveType.Cube,
                new Vector3(-5.0f, 0.02f, 2.0f), Vector3.zero, new Vector3(6.5f, 0.06f, 15.5f), LoadMat("Mat_Steel"), true);

            var spine = BuildConveyorSpine(tycoon.transform, new[]
            {
                new Vector3(-5.0f, 0.65f, -3.8f),
                new Vector3(-5.0f, 0.65f, 1.8f),
                new Vector3(-5.0f, 0.65f, 7.2f)
            }, segmentPositions: new[]
            {
                new Vector3(-5.0f, 0f, -2.0f),
                new Vector3(-5.0f, 0f, 1.0f),
                new Vector3(-5.0f, 0f, 4.0f),
                new Vector3(-5.0f, 0f, 6.2f)
            }, segmentRotations: new[]
            {
                Quaternion.identity, Quaternion.identity, Quaternion.identity, Quaternion.identity
            });

            SpawnStationMachine("RefineryHopper", "Machine_RefineryHopper", tycoon.transform,
                new Vector3(-5.0f, 0f, -4.2f), Quaternion.identity, MachineRole.Hopper, spine, 1f);
            SpawnStationMachine("SellerTerminal", "Machine_SellerTerminal", tycoon.transform,
                new Vector3(-5.0f, 0f, 8.0f), Quaternion.identity, MachineRole.Seller, spine, 1f);

            CreateBuildSocket(tycoon.transform, "Train_Socket_01", new Vector3(-5.0f, 0f, 1.8f), Quaternion.identity, spine);
            CreateWorldSign("BuildTutorialSign", tycoon.transform, new Vector3(-5.0f, 2.75f, 1.8f),
                "STEP 2: PRESS [B] TO BUILD SMELTER ($200)\n[X] DEMOLISH = 100% REFUND", Palette.Cobalt, fontSize: 1.15f);

            var buildMgrGo = new GameObject("FactoryBuildManager");
            var buildMgr = buildMgrGo.AddComponent<FactoryBuildManager>();
            buildMgr.ConfigurePrefabs(
                tycoon.transform,
                LoadModel("Machine_OreCleaner"),
                LoadModel("Machine_SmelterFurnace"),
                LoadModel("Machine_SplitterMultiplier"),
                turboPrefab,
                LoadModel("Machine_AutoMiner"),
                coreBuildPrefab,
                LoadMat("Mat_ParticleChips"));

            // 1 Tin Ore right next to spawn
            CreateOreNode("OreNode_Tin_Training", env.transform, new Vector3(-0.6f, 0f, -4.2f), OreType.Tin, 25f);
            CreateWorldSign("MineTutorialSign", env.transform, new Vector3(-0.6f, 2.25f, -4.2f),
                "STEP 1: CLICK [1] TO MINE TIN\nDEPOSIT AT HOPPER [E]", Palette.Amber, fontSize: 1.15f);

            // 2. Breakable Rock Block ([2] Dynamite Sign)
            CreatePrimitive("AlcoveSideL", env.transform, PrimitiveType.Cube,
                new Vector3(5.0f, 1.5f, 8.5f), Vector3.zero, new Vector3(1.5f, 3.0f, 5.0f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("AlcoveSideR", env.transform, PrimitiveType.Cube,
                new Vector3(10.5f, 1.5f, 8.5f), Vector3.zero, new Vector3(1.5f, 3.0f, 5.0f), LoadMat("Mat_DeepSlate"), true);
            CreateBreakableRock("BreakableRock_Training", env.transform, new Vector3(7.75f, 0f, 6.2f), Quaternion.identity,
                "Cracked Outpost Rock", 45f, 25, true, "STEP 3: THROW DYNAMITE [2]\nTO BREACH ROCK BARRIER");
            CreateOreNode("OreNode_Reward_Iron", env.transform, new Vector3(7.75f, 0f, 9.5f), OreType.Iron, 35f);

            // 3. Docile Monster_CrystalCrawler Telegraph Pen
            CreatePrimitive("PenFloor", env.transform, PrimitiveType.Cube,
                new Vector3(6.8f, 0.03f, -3.5f), Vector3.zero, new Vector3(6.0f, 0.06f, 6.0f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("PenRailFront", env.transform, PrimitiveType.Cube,
                new Vector3(6.8f, 0.45f, -6.4f), Vector3.zero, new Vector3(6.0f, 0.9f, 0.25f), LoadMat("Mat_Timber"), true);
            CreatePrimitive("PenRailLeft", env.transform, PrimitiveType.Cube,
                new Vector3(3.9f, 0.45f, -3.5f), Vector3.zero, new Vector3(0.25f, 0.9f, 6.0f), LoadMat("Mat_Timber"), true);
            CreatePrimitive("PenRailRight", env.transform, PrimitiveType.Cube,
                new Vector3(9.7f, 0.45f, -3.5f), Vector3.zero, new Vector3(0.25f, 0.9f, 6.0f), LoadMat("Mat_Timber"), true);
            CreatePrimitive("PenRailBack", env.transform, PrimitiveType.Cube,
                new Vector3(6.8f, 0.45f, -0.6f), Vector3.zero, new Vector3(6.0f, 0.9f, 0.25f), LoadMat("Mat_Timber"), true);

            CreateCaveMonster("Dummy_CrystalCrawler", env.transform, new Vector3(6.8f, 0.06f, -3.5f),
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

            // =================================================================
            // ZONE A: SURFACE VALLEY BASE (Y = 0m)
            // =================================================================
            var surface = new GameObject("SurfaceValleyBase");
            // Floor stops cleanly at Z = +22 so Depth 1 Ramp descends unobstructed!
            CreatePrimitive("SurfaceFloor", surface.transform, PrimitiveType.Cube,
                new Vector3(0f, -0.5f, -4.5f), Vector3.zero, new Vector3(68f, 1f, 53f), LoadMat("Mat_Sandstone"), true);
            CreatePrimitive("GrassMeadowWest", surface.transform, PrimitiveType.Cube,
                new Vector3(-22f, -0.46f, -4.5f), Vector3.zero, new Vector3(20f, 1f, 48f), LoadMat("Mat_Grass"), true);
            CreatePrimitive("GrassMeadowEast", surface.transform, PrimitiveType.Cube,
                new Vector3(21f, -0.46f, -4.5f), Vector3.zero, new Vector3(22f, 1f, 48f), LoadMat("Mat_Grass"), true);

            // Ring of modular cliffs with open passage at North Mine Entrance (X=-5..+5, Z=+22)
            BuildCliffRing(surface.transform, 18, 30f, skipNorthArchGap: true, addColliders: true, scaleMult: 1.25f);
            // Sculpted modular cliffs flanking the North Mine Entrance (Z=+22) instead of flat boxes
            SpawnFbxProp("Env_CliffWall_Modular", surface.transform, new Vector3(-10.5f, 0f, 22.5f), Quaternion.Euler(0f, 168f, 0f), new Vector3(1.1f, 1.15f, 1.1f), addBoxColliders: true);
            SpawnFbxProp("Env_CliffWall_Modular", surface.transform, new Vector3(10.5f, 0f, 22.5f), Quaternion.Euler(0f, 192f, 0f), new Vector3(1.1f, 1.15f, 1.1f), addBoxColliders: true);

            Vector3[] treePos = {
                new Vector3(-22f, 0f, -18f), new Vector3(-23f, 0f, 2f), new Vector3(-20f, 0f, 14f),
                new Vector3(22f, 0f, -16f), new Vector3(23f, 0f, 3f), new Vector3(19f, 0f, 16f),
                new Vector3(-14f, 0f, -21f), new Vector3(14f, 0f, -21f)
            };
            for (int i = 0; i < treePos.Length; i++)
                SpawnKitProp("Env_PineTree", surface.transform, treePos[i], Quaternion.Euler(0f, i * 47f, 0f), Vector3.one * (1.5f + (i % 3) * 0.25f), addCollider: true);

            Vector3[] boulderPos = {
                new Vector3(-15f, 0f, -13f), new Vector3(15f, 0f, -14f),
                new Vector3(18f, 0f, 9f), new Vector3(-16f, 0f, 12f)
            };
            for (int i = 0; i < boulderPos.Length; i++)
                SpawnKitProp("Env_QuarryBoulder", surface.transform, boulderPos[i], Quaternion.Euler(0f, i * 75f, 0f), Vector3.one * 2.1f, addCollider: true);

            // --- Central 10-Socket Modular Factory Plot (U-Shaped Auto-Connect Spine) ---
            var factory = new GameObject("CentralModularFactory");
            CreatePrimitive("FactoryFoundationPad", factory.transform, PrimitiveType.Cube,
                new Vector3(-3.0f, 0.02f, 0.5f), Vector3.zero, new Vector3(17.5f, 0.06f, 22.5f), LoadMat("Mat_Steel"), true);

            var spineWaypoints = new[]
            {
                new Vector3(-7.5f, 0.65f, -7.2f),
                new Vector3(-7.5f, 0.65f, 9.0f),
                new Vector3(1.5f, 0.65f, 9.0f),
                new Vector3(1.5f, 0.65f, -7.4f)
            };
            var segPos = new List<Vector3>();
            var segRot = new List<Quaternion>();
            for (int i = 0; i < 5; i++)
            {
                segPos.Add(new Vector3(-7.5f, 0f, -5.2f + i * 3.1f));
                segRot.Add(Quaternion.identity);
            }
            segPos.Add(new Vector3(-4.5f, 0f, 9.0f)); segRot.Add(Quaternion.Euler(0f, 90f, 0f));
            segPos.Add(new Vector3(-1.5f, 0f, 9.0f)); segRot.Add(Quaternion.Euler(0f, 90f, 0f));
            for (int i = 0; i < 5; i++)
            {
                segPos.Add(new Vector3(1.5f, 0f, 7.2f - i * 3.1f));
                segRot.Add(Quaternion.Euler(0f, 180f, 0f));
            }
            var spine = BuildConveyorSpine(factory.transform, spineWaypoints, segPos.ToArray(), segRot.ToArray());

            SpawnStationMachine("RefineryHopper", "Machine_RefineryHopper", factory.transform,
                new Vector3(-7.5f, 0f, -7.8f), Quaternion.identity, MachineRole.Hopper, spine, 1f);
            SpawnStationMachine("SellerTerminal", "Machine_SellerTerminal", factory.transform,
                new Vector3(1.5f, 0f, -8.0f), Quaternion.Euler(0f, 180f, 0f), MachineRole.Seller, spine, 1f);

            // 10 Modular Floor Sockets along U-Spine
            Vector3[] socketPositions = {
                new Vector3(-7.5f, 0f, -4.0f),
                new Vector3(-7.5f, 0f, -0.5f),
                new Vector3(-7.5f, 0f, 3.0f),
                new Vector3(-7.5f, 0f, 6.5f),
                new Vector3(-4.5f, 0f, 9.0f),
                new Vector3(-1.5f, 0f, 9.0f),
                new Vector3(1.5f, 0f, 6.5f),
                new Vector3(1.5f, 0f, 3.0f),
                new Vector3(1.5f, 0f, -0.5f),
                new Vector3(1.5f, 0f, -4.0f)
            };
            Quaternion[] socketRotations = {
                Quaternion.identity, Quaternion.identity, Quaternion.identity, Quaternion.identity,
                Quaternion.Euler(0f, 90f, 0f), Quaternion.Euler(0f, 90f, 0f),
                Quaternion.Euler(0f, 180f, 0f), Quaternion.Euler(0f, 180f, 0f),
                Quaternion.Euler(0f, 180f, 0f), Quaternion.Euler(0f, 180f, 0f)
            };
            for (int i = 0; i < 10; i++)
                CreateBuildSocket(factory.transform, $"Socket_{i + 1:D2}", socketPositions[i], socketRotations[i], spine);

            // 2 Auto-Miner side sockets flanking the West Hopper leg
            CreateBuildSocket(factory.transform, "AutoMiner_01", new Vector3(-10.8f, 0f, -2.0f), Quaternion.Euler(0f, 90f, 0f),
                spine, allowAll: false, restricted: BuildableMachineType.AutoMiner);
            CreateBuildSocket(factory.transform, "AutoMiner_02", new Vector3(-10.8f, 0f, 3.5f), Quaternion.Euler(0f, 90f, 0f),
                spine, allowAll: false, restricted: BuildableMachineType.AutoMiner);

            CreateWorldSign("FactoryBuildSignifier", factory.transform, new Vector3(-3.0f, 2.85f, -7.8f),
                "CENTRAL MODULAR FACTORY (10 SOCKETS)\nPRESS [B] TO BUILD  |  [X] 100% REFUND", Palette.Amber, fontSize: 1.25f);

            var buildMgr = new GameObject("FactoryBuildManager").AddComponent<FactoryBuildManager>();
            buildMgr.ConfigurePrefabs(
                factory.transform,
                LoadModel("Machine_OreCleaner"),
                LoadModel("Machine_SmelterFurnace"),
                LoadModel("Machine_SplitterMultiplier"),
                turboPrefab,
                LoadModel("Machine_AutoMiner"),
                coreBuildPrefab,
                LoadMat("Mat_ParticleChips"));

            // Grand Braced Mine Entrance Arch at Z = +22
            var entrance = new GameObject("MineEntrance");
            entrance.transform.SetParent(surface.transform, false);
            SpawnFbxProp("Env_TunnelArch", entrance.transform, new Vector3(0f, 0f, 22f), Quaternion.identity, new Vector3(1.45f, 1.35f, 1.25f), addBoxColliders: false);
            CreatePointLight("Light_MineMouth", entrance.transform, new Vector3(0f, 5.2f, 21f), Palette.Amber, 70f, 24f);
            CreateWorldSign("MineEntranceSign", entrance.transform, new Vector3(0f, 5.8f, 19.6f),
                "DEEPCORE MINE SHAFT\nDEPTH 1 (-18m) -> DEPTH 2 (-30m) -> DEPTH 3 (-56m)", Palette.Amber);

            // Surface Tin & Iron Ore Clusters (East Valley Meadow)
            var ores = new GameObject("OreClusters");
            Vector3[] surfaceTin = {
                new Vector3(9.5f, 0f, -8.5f), new Vector3(13.5f, 0f, -6.0f), new Vector3(11.0f, 0f, -1.5f),
                new Vector3(15.5f, 0f, -2.5f), new Vector3(12.5f, 0f, 4.0f), new Vector3(16.5f, 0f, 6.5f)
            };
            for (int i = 0; i < surfaceTin.Length; i++)
                CreateOreNode($"Surface_Tin_{i + 1}", ores.transform, surfaceTin[i], OreType.Tin, 25f);

            Vector3[] surfaceIron = {
                new Vector3(9.5f, 0f, 9.5f), new Vector3(14.5f, 0f, 12.0f),
                new Vector3(18.5f, 0f, 1.0f), new Vector3(17.5f, 0f, -10.0f)
            };
            for (int i = 0; i < surfaceIron.Length; i++)
                CreateOreNode($"Surface_Iron_{i + 1}", ores.transform, surfaceIron[i], OreType.Iron, 40f);

            // =================================================================
            // ZONE B: DEPTH 1 — UPPER MINE SHAFT (0m -> -18m, <= 18 deg slope)
            // =================================================================
            var depth1 = new GameObject("Depth1_UpperMineShaft");
            BuildTunnelRamp(depth1.transform, "Ramp_SurfaceToDepth1",
                new Vector3(0f, 0f, 22f), new Vector3(0f, -18f, 78f),
                width: 10f, wallHeight: 7.5f, LoadMat("Mat_DeepSlate"),
                Palette.Amber, 65f, lanternCount: 4, archCount: 2);

            // Flat Depth 1 Landing Chamber (Y = -18m, X in [-11..+13], Z in [78..98])
            CreatePrimitive("Depth1_Floor", depth1.transform, PrimitiveType.Cube,
                new Vector3(1f, -18.5f, 88f), Vector3.zero, new Vector3(24f, 1f, 20f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("Depth1_Ceiling", depth1.transform, PrimitiveType.Cube,
                new Vector3(1f, -9.5f, 88f), Vector3.zero, new Vector3(24f, 1f, 20f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("Depth1_WallNorth", depth1.transform, PrimitiveType.Cube,
                new Vector3(1f, -14f, 98.5f), Vector3.zero, new Vector3(26f, 10f, 1.5f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("Depth1_WallWest", depth1.transform, PrimitiveType.Cube,
                new Vector3(-11.5f, -14f, 88f), Vector3.zero, new Vector3(1.5f, 10f, 22f), LoadMat("Mat_DeepSlate"), true);
            // South wall flanks Ramp 1 opening (X=-5..+5 at Z=78)
            CreatePrimitive("Depth1_WallSouthW", depth1.transform, PrimitiveType.Cube,
                new Vector3(-8.5f, -14f, 77.5f), Vector3.zero, new Vector3(7f, 10f, 1.5f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("Depth1_WallSouthE", depth1.transform, PrimitiveType.Cube,
                new Vector3(9.5f, -14f, 77.5f), Vector3.zero, new Vector3(9f, 10f, 1.5f), LoadMat("Mat_DeepSlate"), true);
            // East wall flanks Ramp 2 opening (Z=82..92 at X=13)
            CreatePrimitive("Depth1_WallEastS", depth1.transform, PrimitiveType.Cube,
                new Vector3(13.5f, -14f, 79.5f), Vector3.zero, new Vector3(1.5f, 10f, 5f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("Depth1_WallEastN", depth1.transform, PrimitiveType.Cube,
                new Vector3(13.5f, -14f, 95.5f), Vector3.zero, new Vector3(1.5f, 10f, 7f), LoadMat("Mat_DeepSlate"), true);

            CreatePointLight("Light_Depth1Center", depth1.transform, new Vector3(0f, -11.5f, 88f), Palette.Amber, 95f, 34f);
            CreatePointLight("Light_Depth1Pocket", depth1.transform, new Vector3(-7f, -12.5f, 91f), Palette.Amber, 70f, 24f);
            CreateWorldSign("Sign_Depth1", depth1.transform, new Vector3(12f, -13.5f, 87f),
                "-18m UPPER SHAFT\nCONTINUE EAST -> CRYSTAL CAVERN (-30m)", Palette.Cobalt);

            // Depth 1 Ores + Breakable Rock Pocket (West side of Depth 1)
            CreateOreNode("D1_Tin_1", ores.transform, new Vector3(-3.5f, -18f, 82.5f), OreType.Tin, 25f);
            CreateOreNode("D1_Tin_2", ores.transform, new Vector3(5.5f, -18f, 81.5f), OreType.Tin, 25f);
            CreateOreNode("D1_Iron_1", ores.transform, new Vector3(4.5f, -18f, 93.0f), OreType.Iron, 40f);
            CreateOreNode("D1_Iron_2", ores.transform, new Vector3(8.0f, -18f, 94.0f), OreType.Iron, 40f);

            // Breakable Rock Pocket in Depth 1 West
            CreatePrimitive("D1_PocketWallS", depth1.transform, PrimitiveType.Cube,
                new Vector3(-8.5f, -14f, 85.5f), Vector3.zero, new Vector3(6f, 8f, 1.2f), LoadMat("Mat_DeepSlate"), true);
            CreateBreakableRock("D1_BreakableRock", depth1.transform, new Vector3(-5.8f, -18f, 90.5f), Quaternion.Euler(0f, 90f, 0f),
                "Soft Shaft Rock", 35f, 10, false, "WEAK ROCK POCKET\nMINE [1] OR DYNAMITE [2]");
            CreateOreNode("D1_PocketIron_1", ores.transform, new Vector3(-9.0f, -18f, 90.5f), OreType.Iron, 40f);
            CreateOreNode("D1_PocketIron_2", ores.transform, new Vector3(-9.0f, -18f, 94.0f), OreType.Iron, 40f);

            // =================================================================
            // ZONE C: DEPTH 2 — BIOLUMINESCENT CRYSTAL CAVERN (-18m -> -30m)
            // =================================================================
            var depth2 = new GameObject("Depth2_CrystalCavern");
            BuildTunnelRamp(depth2.transform, "Ramp_Depth1ToDepth2",
                new Vector3(13f, -18f, 87f), new Vector3(50f, -30f, 87f),
                width: 10f, wallHeight: 8.5f, LoadMat("Mat_DeepSlate"),
                Palette.Cobalt, 85f, lanternCount: 4, archCount: 2);

            // Crystal Cavern Chamber (Y = -30m, X in [50..88], Z in [66..108])
            CreatePrimitive("Depth2_Floor", depth2.transform, PrimitiveType.Cube,
                new Vector3(69f, -30.5f, 87f), Vector3.zero, new Vector3(38f, 1f, 42f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("Depth2_Ceiling", depth2.transform, PrimitiveType.Cube,
                new Vector3(69f, -16.5f, 87f), Vector3.zero, new Vector3(38f, 1f, 42f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("Depth2_WallEast", depth2.transform, PrimitiveType.Cube,
                new Vector3(88.5f, -23.5f, 87f), Vector3.zero, new Vector3(1.5f, 14f, 44f), LoadMat("Mat_DeepSlate"), true);
            // West wall flanks Ramp 2 opening (Z=82..92 at X=50)
            CreatePrimitive("Depth2_WallWestS", depth2.transform, PrimitiveType.Cube,
                new Vector3(49.5f, -23.5f, 74f), Vector3.zero, new Vector3(1.5f, 14f, 16f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("Depth2_WallWestN", depth2.transform, PrimitiveType.Cube,
                new Vector3(49.5f, -23.5f, 100f), Vector3.zero, new Vector3(1.5f, 14f, 16f), LoadMat("Mat_DeepSlate"), true);
            // North wall flanks Secret Crystal Alcove (X=63..75 at Z=108)
            CreatePrimitive("Depth2_WallNorthW", depth2.transform, PrimitiveType.Cube,
                new Vector3(56f, -23.5f, 108.5f), Vector3.zero, new Vector3(14f, 14f, 1.5f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("Depth2_WallNorthE", depth2.transform, PrimitiveType.Cube,
                new Vector3(82f, -23.5f, 108.5f), Vector3.zero, new Vector3(14f, 14f, 1.5f), LoadMat("Mat_DeepSlate"), true);
            // South wall flanks Ramp 3 opening (X=62.5..73.5 at Z=66)
            CreatePrimitive("Depth2_WallSouthW", depth2.transform, PrimitiveType.Cube,
                new Vector3(56f, -23.5f, 65.5f), Vector3.zero, new Vector3(13f, 14f, 1.5f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("Depth2_WallSouthE", depth2.transform, PrimitiveType.Cube,
                new Vector3(81f, -23.5f, 65.5f), Vector3.zero, new Vector3(15f, 14f, 1.5f), LoadMat("Mat_DeepSlate"), true);

            // Secret Crystal Alcove (North of Z=108, X in [63..75], Z in [108..120])
            CreatePrimitive("SecretAlcove_Floor", depth2.transform, PrimitiveType.Cube,
                new Vector3(69f, -30.5f, 114f), Vector3.zero, new Vector3(14f, 1f, 12f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("SecretAlcove_Ceiling", depth2.transform, PrimitiveType.Cube,
                new Vector3(69f, -19.5f, 114f), Vector3.zero, new Vector3(14f, 1f, 12f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("SecretAlcove_North", depth2.transform, PrimitiveType.Cube,
                new Vector3(69f, -25f, 120.5f), Vector3.zero, new Vector3(14f, 12f, 1.5f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("SecretAlcove_West", depth2.transform, PrimitiveType.Cube,
                new Vector3(62.5f, -25f, 114f), Vector3.zero, new Vector3(1.5f, 12f, 12f), LoadMat("Mat_DeepSlate"), true);
            CreatePrimitive("SecretAlcove_East", depth2.transform, PrimitiveType.Cube,
                new Vector3(75.5f, -25f, 114f), Vector3.zero, new Vector3(1.5f, 12f, 12f), LoadMat("Mat_DeepSlate"), true);
            // Seal upper gap above BreakableRockBlock
            CreatePrimitive("SecretAlcove_Lintels", depth2.transform, PrimitiveType.Cube,
                new Vector3(69f, -22.5f, 108.5f), Vector3.zero, new Vector3(12f, 7f, 1.5f), LoadMat("Mat_DeepSlate"), true);

            CreateBreakableRock("D2_SecretCrystalWall", depth2.transform, new Vector3(69f, -30f, 108.5f), Quaternion.identity,
                "Secret Crystal Seal", 80f, 25, true, "SECRET CRYSTAL SEAL\nTHROW DYNAMITE [2] TO BREACH", scale: new Vector3(2.8f, 1.8f, 1.2f));
            CreateOreNode("D2_SecretCrystal_1", ores.transform, new Vector3(66.5f, -30f, 114f), OreType.Crystal, 85f);
            CreateOreNode("D2_SecretCrystal_2", ores.transform, new Vector3(69.0f, -30f, 116.5f), OreType.Crystal, 85f);
            CreateOreNode("D2_SecretCrystal_3", ores.transform, new Vector3(71.5f, -30f, 114f), OreType.Crystal, 85f);

            // Cavern Pillars + Ceiling Stalactites (ceiling bottom is Y = -17m)
            Vector3[] d2Pillars = {
                new Vector3(57f, -30f, 74f), new Vector3(57f, -30f, 99f),
                new Vector3(81f, -30f, 74f), new Vector3(81f, -30f, 99f)
            };
            for (int i = 0; i < d2Pillars.Length; i++)
                SpawnKitProp("Env_CavernPillar", depth2.transform, d2Pillars[i], Quaternion.Euler(0f, i * 65f, 0f), new Vector3(1.6f, 3.2f, 1.6f), addCollider: true);

            Vector3[] d2Stalactites = {
                new Vector3(62f, -17f, 78f), new Vector3(75f, -17f, 79f), new Vector3(69f, -17f, 88f),
                new Vector3(61f, -17f, 97f), new Vector3(77f, -17f, 97f), new Vector3(69f, -17f, 102f)
            };
            for (int i = 0; i < d2Stalactites.Length; i++)
                SpawnFbxProp("Env_StalactiteCluster", depth2.transform, d2Stalactites[i], Quaternion.Euler(0f, i * 50f, 0f), Vector3.one * 1.35f);

            // Bioluminescent Lights
            CreatePointLight("Light_D2_Center", depth2.transform, new Vector3(69f, -21f, 87f), Palette.Cobalt, 145f, 48f);
            CreatePointLight("Light_D2_North", depth2.transform, new Vector3(69f, -22f, 100f), Palette.Crystal, 125f, 38f);
            CreatePointLight("Light_D2_South", depth2.transform, new Vector3(69f, -22f, 72f), Palette.Cobalt, 120f, 36f);
            CreatePointLight("Light_D2_Secret", depth2.transform, new Vector3(69f, -23f, 114f), Palette.Crystal, 110f, 26f);

            CreateWorldSign("Sign_Depth2", depth2.transform, new Vector3(68f, -25.2f, 67f),
                "-30m CRYSTAL CAVERN\nSOUTH DESCENT -> ABYSSAL MAGMA CORE (-56m)", Palette.Magma);

            // Cobalt & Crystal Ore Veins
            Vector3[] d2Cobalt = {
                new Vector3(55f, -30f, 81f), new Vector3(59f, -30f, 93f),
                new Vector3(77f, -30f, 83f), new Vector3(83f, -30f, 90f), new Vector3(71f, -30f, 76f)
            };
            for (int i = 0; i < d2Cobalt.Length; i++)
                CreateOreNode($"D2_Cobalt_{i + 1}", ores.transform, d2Cobalt[i], OreType.Cobalt, 70f);

            Vector3[] d2Crystal = {
                new Vector3(63f, -30f, 86f), new Vector3(74f, -30f, 94f),
                new Vector3(83f, -30f, 78f), new Vector3(62f, -30f, 101f), new Vector3(76f, -30f, 102f)
            };
            for (int i = 0; i < d2Crystal.Length; i++)
                CreateOreNode($"D2_Crystal_{i + 1}", ores.transform, d2Crystal[i], OreType.Crystal, 90f);

            // 2 Monster_CrystalCrawler Guardians
            CreateCaveMonster("D2_CrystalCrawler_1", depth2.transform, new Vector3(65f, -30f, 82f),
                Quaternion.Euler(0f, -60f, 0f), MonsterArchetype.CrystalCrawler, trainingDummy: false);
            CreateCaveMonster("D2_CrystalCrawler_2", depth2.transform, new Vector3(75f, -30f, 97f),
                Quaternion.Euler(0f, 150f, 0f), MonsterArchetype.CrystalCrawler, trainingDummy: false);

            // =================================================================
            // ZONE D: DEPTH 3 — ABYSSAL MAGMA CORE (-30m -> -56m)
            // =================================================================
            var depth3 = new GameObject("Depth3_AbyssalMagmaCore");
            BuildTunnelRamp(depth3.transform, "Ramp_Depth2ToDepth3",
                new Vector3(68f, -30f, 66f), new Vector3(68f, -56f, -12f),
                width: 11f, wallHeight: 9.0f, LoadMat("Mat_Basalt"),
                Palette.Magma, 115f, lanternCount: 5, archCount: 2);

            // Abyssal Magma Core Chamber (Y = -56m, X in [46..90], Z in [-56..-12])
            CreatePrimitive("Depth3_Floor", depth3.transform, PrimitiveType.Cube,
                new Vector3(68f, -56.5f, -34f), Vector3.zero, new Vector3(44f, 1f, 44f), LoadMat("Mat_Basalt"), true);
            CreatePrimitive("Depth3_Ceiling", depth3.transform, PrimitiveType.Cube,
                new Vector3(68f, -40.5f, -34f), Vector3.zero, new Vector3(44f, 1f, 44f), LoadMat("Mat_Basalt"), true);
            CreatePrimitive("Depth3_WallSouth", depth3.transform, PrimitiveType.Cube,
                new Vector3(68f, -48.5f, -56.5f), Vector3.zero, new Vector3(46f, 16f, 1.5f), LoadMat("Mat_Basalt"), true);
            CreatePrimitive("Depth3_WallWest", depth3.transform, PrimitiveType.Cube,
                new Vector3(45.5f, -48.5f, -34f), Vector3.zero, new Vector3(1.5f, 16f, 46f), LoadMat("Mat_Basalt"), true);
            CreatePrimitive("Depth3_WallEast", depth3.transform, PrimitiveType.Cube,
                new Vector3(90.5f, -48.5f, -34f), Vector3.zero, new Vector3(1.5f, 16f, 46f), LoadMat("Mat_Basalt"), true);
            // North wall flanks Ramp 3 opening (X=62.5..73.5 at Z=-12)
            CreatePrimitive("Depth3_WallNorthW", depth3.transform, PrimitiveType.Cube,
                new Vector3(54f, -48.5f, -11.5f), Vector3.zero, new Vector3(17f, 16f, 1.5f), LoadMat("Mat_Basalt"), true);
            CreatePrimitive("Depth3_WallNorthE", depth3.transform, PrimitiveType.Cube,
                new Vector3(82f, -48.5f, -11.5f), Vector3.zero, new Vector3(17f, 16f, 1.5f), LoadMat("Mat_Basalt"), true);

            // Glowing Lava Perimeter Channels + 4 Env_MagmaPoolVent craters
            CreatePrimitive("MagmaChannelWest", depth3.transform, PrimitiveType.Cube,
                new Vector3(48.5f, -55.98f, -34f), Vector3.zero, new Vector3(2.8f, 0.05f, 38f), LoadMat("Mat_MagmaEmissive"), false);
            CreatePrimitive("MagmaChannelEast", depth3.transform, PrimitiveType.Cube,
                new Vector3(87.5f, -55.98f, -34f), Vector3.zero, new Vector3(2.8f, 0.05f, 38f), LoadMat("Mat_MagmaEmissive"), false);
            CreatePrimitive("MagmaChannelSouth", depth3.transform, PrimitiveType.Cube,
                new Vector3(68f, -55.98f, -53.5f), Vector3.zero, new Vector3(38f, 0.05f, 2.8f), LoadMat("Mat_MagmaEmissive"), false);

            Vector3[] magmaVents = {
                new Vector3(56f, -56f, -24f), new Vector3(80f, -56f, -24f),
                new Vector3(56f, -56f, -44f), new Vector3(80f, -56f, -44f)
            };
            for (int i = 0; i < magmaVents.Length; i++)
                SpawnFbxProp("Env_MagmaPoolVent", depth3.transform, magmaVents[i], Quaternion.Euler(0f, i * 45f, 0f), Vector3.one * 1.15f, addBoxColliders: true);

            // Basalt Spires & Ceiling Stalactites (ceiling bottom Y = -41m)
            Vector3[] d3Spires = {
                new Vector3(52f, -56f, -18f), new Vector3(84f, -56f, -18f),
                new Vector3(51f, -56f, -34f), new Vector3(85f, -56f, -34f),
                new Vector3(53f, -56f, -50f), new Vector3(83f, -56f, -50f)
            };
            for (int i = 0; i < d3Spires.Length; i++)
                SpawnKitProp("Env_BasaltSpire", depth3.transform, d3Spires[i], Quaternion.Euler(0f, i * 53f, 0f), new Vector3(1.8f, 2.8f, 1.8f), addCollider: true);

            Vector3[] d3Stalactites = {
                new Vector3(60f, -41f, -22f), new Vector3(76f, -41f, -22f),
                new Vector3(68f, -41f, -34f), new Vector3(58f, -41f, -44f), new Vector3(78f, -41f, -44f)
            };
            for (int i = 0; i < d3Stalactites.Length; i++)
                SpawnFbxProp("Env_StalactiteCluster", depth3.transform, d3Stalactites[i], Quaternion.Euler(0f, i * 70f, 0f), Vector3.one * 1.45f);

            // High-Contrast Volcanic Lighting
            CreatePointLight("Light_D3_Center", depth3.transform, new Vector3(68f, -44f, -34f), Palette.Magma, 230f, 62f);
            CreatePointLight("Light_D3_West", depth3.transform, new Vector3(55f, -48f, -34f), Palette.Uranium, 155f, 44f);
            CreatePointLight("Light_D3_East", depth3.transform, new Vector3(81f, -48f, -34f), Palette.Unobtainium, 165f, 44f);
            CreatePointLight("Light_D3_South", depth3.transform, new Vector3(68f, -48f, -48f), Palette.Hex("#FF9E64"), 195f, 48f);

            CreateWorldSign("Sign_Depth3", depth3.transform, new Vector3(68f, -51.5f, -15f),
                "-56m ABYSSAL MAGMA CORE\nHOLD [H] TO RECALL TO BASE WITH ORES", Palette.Magma);

            // Uranium & Unobtainium Veins
            Vector3[] d3Uranium = {
                new Vector3(55f, -56f, -19f), new Vector3(62f, -56f, -28f),
                new Vector3(76f, -56f, -29f), new Vector3(53f, -56f, -38f), new Vector3(82f, -56f, -36f)
            };
            for (int i = 0; i < d3Uranium.Length; i++)
                CreateOreNode($"D3_Uranium_{i + 1}", ores.transform, d3Uranium[i], OreType.Uranium, 140f);

            Vector3[] d3Unobt = {
                new Vector3(63f, -56f, -46f), new Vector3(73f, -56f, -47f),
                new Vector3(68f, -56f, -50f), new Vector3(76f, -56f, -40f)
            };
            for (int i = 0; i < d3Unobt.Length; i++)
                CreateOreNode($"D3_Unobtainium_{i + 1}", ores.transform, d3Unobt[i], OreType.Unobtainium, 200f);

            // 2 Monster_MagmaGolem Guardians
            CreateCaveMonster("D3_MagmaGolem_1", depth3.transform, new Vector3(63f, -56f, -34f),
                Quaternion.Euler(0f, 35f, 0f), MonsterArchetype.MagmaGolem, trainingDummy: false);
            CreateCaveMonster("D3_MagmaGolem_2", depth3.transform, new Vector3(73f, -56f, -43f),
                Quaternion.Euler(0f, -25f, 0f), MonsterArchetype.MagmaGolem, trainingDummy: false);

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
            // Monumental Hall Geometry
            CreatePrimitive("SanctuaryFloor", hall.transform, PrimitiveType.Cube,
                new Vector3(0f, -0.5f, 0f), Vector3.zero, new Vector3(44f, 1f, 44f), LoadMat("Mat_Basalt"), true);
            CreatePrimitive("SanctuaryCeiling", hall.transform, PrimitiveType.Cube,
                new Vector3(0f, 15.5f, 0f), Vector3.zero, new Vector3(44f, 1f, 44f), LoadMat("Mat_Basalt"), true);
            BuildPerimeterWalls(hall.transform, 21f, 15f, LoadMat("Mat_DeepSlate"), ceilingMat: null);

            // Central Dais & Walkway
            CreatePrimitive("WalkwayCarpet", hall.transform, PrimitiveType.Cube,
                new Vector3(0f, 0.02f, -5.0f), Vector3.zero, new Vector3(4.2f, 0.04f, 16f), LoadMat("Mat_ReinforcedSteel"), true);
            CreatePrimitive("CentralDaisBase", hall.transform, PrimitiveType.Cylinder,
                new Vector3(0f, 0.15f, 3.5f), Vector3.zero, new Vector3(11f, 0.15f, 11f), LoadMat("Mat_Titanium"), true);
            CreatePrimitive("CentralDaisRing", hall.transform, PrimitiveType.Cylinder,
                new Vector3(0f, 0.31f, 3.5f), Vector3.zero, new Vector3(9.4f, 0.03f, 9.4f), LoadMat("Mat_CobaltEmissive"), false);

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
                CreatePrimitive("Base", pRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), Vector3.zero, new Vector3(2.2f, 1f, 2.2f), LoadMat("Mat_Titanium"), true);
                CreatePrimitive("CoreBeam", pRoot.transform, PrimitiveType.Cylinder, new Vector3(0f, 4.2f, 0f), Vector3.zero, new Vector3(0.55f, 3.6f, 0.55f), i % 2 == 0 ? LoadMat("Mat_CobaltEmissive") : LoadMat("Mat_UnobtainiumEmissive"), true);
                CreatePrimitive("Cap", pRoot.transform, PrimitiveType.Cube, new Vector3(0f, 8.0f, 0f), Vector3.zero, new Vector3(1.8f, 0.6f, 1.8f), LoadMat("Mat_AmberTrim"), false);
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
        // SHARED V2 OPEN-WORLD BUILDERS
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
                Vector3 pos = new Vector3(Mathf.Sin(rad) * radius, 0f, Mathf.Cos(rad) * radius);
                Vector3 inward = new Vector3(-pos.x, 0f, -pos.z).normalized;
                Quaternion rot = Quaternion.LookRotation(inward, Vector3.up);
                Vector3 scale = new Vector3(1.18f, 1.0f + (i % 3) * 0.14f, 1.15f) * scaleMult;
                SpawnFbxProp("Env_CliffWall_Modular", ring.transform, pos, rot, scale, addBoxColliders: addColliders);
            }
        }

        private static void BuildTunnelRamp(
            Transform parent, string rampName, Vector3 startTop, Vector3 endTop,
            float width, float wallHeight, Material mat, Color lanternColor, float lanternIntensity,
            int lanternCount, int archCount)
        {
            var ramp = new GameObject(rampName);
            ramp.transform.SetParent(parent, false);

            Vector3 delta = endTop - startTop;
            float length = delta.magnitude;
            Vector3 dir = delta.normalized;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            Vector3 up = rot * Vector3.up;
            Vector3 right = rot * Vector3.right;
            Vector3 mid = (startTop + endTop) * 0.5f;

            // Floor slab (top face passes strictly through startTop -> endTop)
            CreateOrientedBox("RampFloor", ramp.transform, mid - up * 0.5f, rot, new Vector3(width, 1.0f, length + 0.6f), mat, true);
            // Ceiling slab
            CreateOrientedBox("RampCeiling", ramp.transform, mid + up * (wallHeight + 0.5f), rot, new Vector3(width + 2f, 1.0f, length + 0.6f), mat, true);
            // Left & Right side walls
            CreateOrientedBox("RampWallLeft", ramp.transform, mid - right * (width * 0.5f + 0.75f) + up * (wallHeight * 0.5f), rot, new Vector3(1.5f, wallHeight + 2f, length + 0.8f), mat, true);
            CreateOrientedBox("RampWallRight", ramp.transform, mid + right * (width * 0.5f + 0.75f) + up * (wallHeight * 0.5f), rot, new Vector3(1.5f, wallHeight + 2f, length + 0.8f), mat, true);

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
            if (mat != null)
                go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static ConveyorSpine BuildConveyorSpine(Transform parent, Vector3[] wpPositions, Vector3[] segmentPositions, Quaternion[] segmentRotations)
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
            so.FindProperty("ingotChunkMesh").objectReferenceValue = LoadModelMesh("OreChunk_Ingot");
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

            if (role == MachineRole.Hopper || role == MachineRole.Seller || role == MachineRole.AutoMiner)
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
            signGo.transform.localPosition = new Vector3(0f, 3.0f * sc.y, 0f);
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

        private static void CreateCaveMonster(
            string name, Transform parent, Vector3 pos, Quaternion rot,
            MonsterArchetype archetype, bool trainingDummy)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            var col = root.AddComponent<CapsuleCollider>();
            if (archetype == MonsterArchetype.MagmaGolem)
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

            // VisualWrapper wraps the FBX so Crawler_Body / Golem_Upper stay safely nested inside parent wrapper!
            var visWrapper = new GameObject("VisualWrapper");
            visWrapper.transform.SetParent(root.transform, false);
            string fbxName = archetype == MonsterArchetype.MagmaGolem ? "Monster_MagmaGolem" : "Monster_CrystalCrawler";
            SpawnFbxProp(fbxName, visWrapper.transform, Vector3.zero, Quaternion.identity, Vector3.one);

            var ai = root.AddComponent<CaveMonsterAI>();
            ai.Configure(archetype, LoadMat("Mat_ParticleChips"), trainingDummy);
            var so = new SerializedObject(ai);
            so.FindProperty("visualWrapper").objectReferenceValue = visWrapper.transform;
            so.FindProperty("bodyCollider").objectReferenceValue = col;
            so.FindProperty("particleChipsMaterial").objectReferenceValue = LoadMat("Mat_ParticleChips");
            so.ApplyModifiedPropertiesWithoutUndo();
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

        private static void CreateOreNode(string name, Transform parent, Vector3 pos, OreType type, float hp)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            var col = root.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.75f, 0f);
            col.radius = 0.95f;

            var visWrapper = new GameObject("VisualWrapper");
            visWrapper.transform.SetParent(root.transform, false);

            string fbxName = type switch
            {
                OreType.Tin or OreType.Iron => "OreNode_Tier1_TinIron",
                OreType.Cobalt or OreType.Crystal => "OreNode_Tier2_CrystalCobalt",
                _ => "OreNode_Tier3_Abyssal"
            };
            var fbxGo = SpawnFbxProp(fbxName, visWrapper.transform, Vector3.zero, Quaternion.identity, Vector3.one * 1.15f);
            ApplyOreTypeMaterials(fbxGo, type);

            var badgeGo = new GameObject("RarityBadge");
            badgeGo.transform.SetParent(root.transform, false);
            badgeGo.transform.localPosition = new Vector3(0f, 1.85f, 0f);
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
            float y = height * 0.5f;
            CreatePrimitive("WallNorth", parent, PrimitiveType.Cube, new Vector3(0f, y, halfExtent + thickness * 0.5f), Vector3.zero, new Vector3(span, height, thickness), wallMat, true);
            CreatePrimitive("WallSouth", parent, PrimitiveType.Cube, new Vector3(0f, y, -halfExtent - thickness * 0.5f), Vector3.zero, new Vector3(span, height, thickness), wallMat, true);
            CreatePrimitive("WallEast", parent, PrimitiveType.Cube, new Vector3(halfExtent + thickness * 0.5f, y, 0f), Vector3.zero, new Vector3(thickness, height, span), wallMat, true);
            CreatePrimitive("WallWest", parent, PrimitiveType.Cube, new Vector3(-halfExtent - thickness * 0.5f, y, 0f), Vector3.zero, new Vector3(thickness, height, span), wallMat, true);
            if (ceilingMat != null)
                CreatePrimitive("Ceiling", parent, PrimitiveType.Cube, new Vector3(0f, height + 0.5f, 0f), Vector3.zero, new Vector3(span, 1f, span), ceilingMat, true);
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
            if (mat != null)
                go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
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
