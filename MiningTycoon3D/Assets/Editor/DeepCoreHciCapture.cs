using System;
using System.Collections;
using System.IO;
using DeepCore.Core;
using DeepCore.Player;
using DeepCore.Tycoon;
using DeepCore.UI;
using DeepCore.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DeepCore.Editor
{
    /// <summary>
    /// Phase E automated live Play-Mode capture pipeline for all 18 HCI Term Project screenshots
    /// at full 16:9 UI+URP parity (`docs/screenshots/Shot_01..18_*.png`).
    /// </summary>
    public static class DeepCoreHciCapture
    {
        private static string RepoRoot => Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName;
        private static string ShotsDir => Path.Combine(RepoRoot, "docs", "screenshots");
        private static string TempCapDir => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "hci_cap");

        public static string SeedPreviewSavesForMenu()
        {
            for (int i = 1; i <= GameManager.MaxSaveSlots; i++)
            {
                string p = GameManager.GetSaveSlotPath(i);
                if (File.Exists(p)) File.Delete(p);
            }

            string json1 = "{\n" +
                "  \"cash\": 14200,\n  \"totalEarned\": 28400,\n  \"oresMined\": 142,\n  \"monstersDefeated\": 9,\n" +
                "  \"forgeEssence\": 3,\n  \"deepestUnlockedZone\": 2,\n  \"defeatedIceGolem\": true,\n" +
                "  \"pickaxeTier\": 4,\n  \"backpackTier\": 2,\n  \"dynamiteCount\": 5,\n  \"prestigeCount\": 0,\n" +
                "  \"lastGameplayScene\": \"03_DeepCore_OpenWorld\",\n" +
                $"  \"savedTimestamp\": \"{DateTime.Now:yyyy-MM-dd HH:mm}\",\n" +
                $"  \"savedUnixSeconds\": {DateTimeOffset.UtcNow.ToUnixTimeSeconds()},\n" +
                "  \"playTimeSeconds\": 745.0,\n  \"questAcceptedChapters\": 4,\n  \"questActiveChapter\": 3\n" +
                "}";
            string json2 = "{\n" +
                "  \"cash\": 48500,\n  \"totalEarned\": 112000,\n  \"oresMined\": 390,\n  \"monstersDefeated\": 24,\n" +
                "  \"forgeEssence\": 6,\n  \"deepestUnlockedZone\": 3,\n  \"defeatedIceGolem\": true,\n" +
                "  \"defeatedForgeQueen\": true,\n  \"unlockedRelicPickaxe\": true,\n" +
                "  \"pickaxeTier\": 6,\n  \"backpackTier\": 3,\n  \"dynamiteCount\": 8,\n  \"prestigeCount\": 1,\n" +
                "  \"lastGameplayScene\": \"03_DeepCore_OpenWorld\",\n" +
                "  \"savedTimestamp\": \"2026-12-22 18:10\",\n" +
                $"  \"savedUnixSeconds\": {DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 3600},\n" +
                "  \"playTimeSeconds\": 1420.0,\n  \"questAcceptedChapters\": 5,\n  \"questActiveChapter\": 5\n" +
                "}";
            File.WriteAllText(GameManager.GetSaveSlotPath(1), json1);
            File.WriteAllText(GameManager.GetSaveSlotPath(2), json2);
            return "SEEDED_SLOTS_1_2";
        }

        public static string CleanupSeededSaves()
        {
            for (int i = 1; i <= GameManager.MaxSaveSlots; i++)
            {
                string p = GameManager.GetSaveSlotPath(i);
                if (File.Exists(p)) File.Delete(p);
            }
            return "CLEANED_SLOTS";
        }

        public static void PrepareGameView1080p()
        {
            Application.runInBackground = true;
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            var gvType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gvType == null) return;
            var gv = EditorWindow.GetWindow(gvType, false, null, true);
            gv.Focus();

            var sizesType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameViewSizes");
            var groupType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameViewSizeGroup");
            if (sizesType == null) return;
            var instProp = sizesType.BaseType?.GetProperty("instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            object sizesInst = instProp?.GetValue(null);
            var curGroupProp = sizesType.GetProperty("currentGroup");
            object group = curGroupProp?.GetValue(sizesInst);
            if (group == null) return;

            var getTotal = groupType.GetMethod("GetTotalCount");
            var getSize = groupType.GetMethod("GetGameViewSize");
            int count = (int)getTotal.Invoke(group, null);
            int targetIdx = -1;
            for (int i = 0; i < count; i++)
            {
                object sz = getSize.Invoke(group, new object[] { i });
                int w = (int)sz.GetType().GetProperty("width").GetValue(sz);
                int h = (int)sz.GetType().GetProperty("height").GetValue(sz);
                if (w == 1920 && h == 1080) { targetIdx = i; break; }
            }
            if (targetIdx >= 0)
            {
                var idxProp = gvType.GetProperty("selectedSizeIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                idxProp?.SetValue(gv, targetIdx);
            }
            gv.Repaint();
        }

        public static string StartMainMenuCapture()
        {
            if (!EditorApplication.isPlaying) return "NOT_PLAYING";
            PrepareGameView1080p();
            Directory.CreateDirectory(ShotsDir);
            Directory.CreateDirectory(TempCapDir);
            var host = new GameObject("_HciCaptureRunner");
            host.AddComponent<HciRunner>().StartRoutine(RunMenuShots());
            return "STARTED_MENU_CAP";
        }

        public static string StartScene2Capture()
        {
            if (!EditorApplication.isPlaying) return "NOT_PLAYING";
            PrepareGameView1080p();
            Directory.CreateDirectory(TempCapDir);
            var host = new GameObject("_HciCaptureRunner");
            host.AddComponent<HciRunner>().StartRoutine(RunScene2Shot());
            return "STARTED_S2_CAP";
        }

        public static string StartScene3Capture()
        {
            if (!EditorApplication.isPlaying) return "NOT_PLAYING";
            PrepareGameView1080p();
            Directory.CreateDirectory(ShotsDir);
            Directory.CreateDirectory(TempCapDir);
            File.WriteAllText(Path.Combine(TempCapDir, "trace.log"), "START_S3\n");
            var host = new GameObject("_HciCaptureRunner");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<HciRunner>().StartRoutine(RunScene3Shots());
            return "STARTED_S3_CAP";
        }

        public static string StartScene4Capture()
        {
            if (!EditorApplication.isPlaying) return "NOT_PLAYING";
            PrepareGameView1080p();
            Directory.CreateDirectory(ShotsDir);
            var host = new GameObject("_HciCaptureRunner");
            host.AddComponent<HciRunner>().StartRoutine(RunScene4Shot());
            return "STARTED_S4_CAP";
        }

        public static string ComposeMultiPanelShots()
        {
            string s2 = Path.Combine(TempCapDir, "hci_cap_s2.png");
            string s3Ice = Path.Combine(TempCapDir, "hci_cap_s3_ice.png");
            string s3Cal = Path.Combine(TempCapDir, "hci_cap_s3_caldera.png");
            string out15 = Path.Combine(ShotsDir, "Shot_15_CogLoad_Progression3Scenes.png");

            string cbOff = Path.Combine(TempCapDir, "hci_cap_cb_off.png");
            string cbOn = Path.Combine(TempCapDir, "hci_cap_cb_on.png");
            string out16 = Path.Combine(ShotsDir, "Shot_16_A11y_ColorblindCompare.png");

            string r1 = DeepCorePhaseDTools.ComposeHorizontalPanels(new[] { s2, s3Ice, s3Cal }, out15);
            string r2 = DeepCorePhaseDTools.ComposeHorizontalPanels(new[] { cbOff, cbOn }, out16);
            return $"{r1}\n{r2}";
        }

        private static IEnumerator Snap(string fullPath)
        {
            File.AppendAllText(Path.Combine(TempCapDir, "trace.log"), $"SNAP_BEGIN {Path.GetFileName(fullPath)}\n");
            if (File.Exists(fullPath)) File.Delete(fullPath);
            yield return new WaitForSecondsRealtime(0.18f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(fullPath);
            float wait = 0f;
            while (!File.Exists(fullPath) && wait < 4.0f)
            {
                wait += 0.05f;
                yield return new WaitForSecondsRealtime(0.05f);
            }
            yield return new WaitForSecondsRealtime(0.15f);
            File.AppendAllText(Path.Combine(TempCapDir, "trace.log"), $"SNAP_END {Path.GetFileName(fullPath)} exists={File.Exists(fullPath)} wait={wait:F2}\n");
        }

        private static void WriteDoneFlag(string tag)
        {
            File.WriteAllText(Path.Combine(TempCapDir, $"{tag}.done"), DateTime.Now.ToString("O"));
        }

        private static IEnumerator RunMenuShots()
        {
            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            if (menu == null) { WriteDoneFlag("menu_err"); yield break; }

            // 1) Shot 11: Main Menu + 1-Click Continue preview + 3-Slot Save Manager Drawer
            var playBtn = menu.transform.Find("LeftScrim/PlayButton")?.GetComponent<Button>();
            playBtn?.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.32f);
            yield return Snap(Path.Combine(ShotsDir, "Shot_11_Fitts_MenuShopTargets.png"));

            // 2) Shot 09: Overwrite Save Confirmation Modal over Save Slots
            var owBtn = menu.transform.Find("SaveSlotsDrawer/SlotCard_1/OverwriteBtn")?.GetComponent<Button>();
            owBtn?.onClick.Invoke();
            yield return Snap(Path.Combine(ShotsDir, "Shot_09_Nielsen5_ErrorPrevention.png"));

            var cancelBtn = menu.transform.Find("MenuConfirmModal/ConfirmPanel/CancelBtn")?.GetComponent<Button>();
            cancelBtn?.onClick.Invoke();

            // 3) Shot 17: Settings & Accessibility Drawer (FOV, % sliders, Colorblind, Reset Defaults)
            var settingsBtn = menu.transform.Find("LeftScrim/SettingsToggleButton")?.GetComponent<Button>();
            settingsBtn?.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.30f);
            yield return Snap(Path.Combine(ShotsDir, "Shot_17_A11y_SettingsPanel.png"));

            WriteDoneFlag("menu");
        }

        private static IEnumerator RunScene2Shot()
        {
            var gm = GameManager.EnsureExists();
            gm.SetGameState(GameState.Playing);
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerFPSController>();
            if (player != null)
            {
                player.TeleportTo(new Vector3(-1.5f, 0.05f, -7.0f));
                Physics.SyncTransforms();
                player.LookAtWorldPoint(new Vector3(0.5f, 1.4f, 4.5f));
            }
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Snap(Path.Combine(TempCapDir, "hci_cap_s2.png"));
            WriteDoneFlag("s2");
        }

        private static IEnumerator RunScene3Shots()
        {
            // Wait 2 frames so all scene Awake/Start singletons & event listeners finish initializing
            yield return null;
            yield return null;

            var gm = GameManager.EnsureExists();
            var qm = QuestManager.EnsureExists();
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerFPSController>();
            var hud = HUDController.Instance;
            var buildMgr = FactoryBuildManager.Instance;
            var shop = UnityEngine.Object.FindAnyObjectByType<UpgradeShopUI>();
            var pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuUI>();
            var moro = UnityEngine.Object.FindAnyObjectByType<NPCGuideForeman>();

            gm.ResetProgressForNewRun(keepPrestige: false);
            gm.SetGameState(GameState.Playing);
            if (moro != null) moro.Interact(); // Accept Ch.1
            var npcDlg = NPCDialogUI.Instance;
            if (npcDlg != null && npcDlg.IsOpen) npcDlg.CloseDialog();
            gm.AddCash(8500);
            gm.AddForgeEssence(3);
            gm.TryBuyPickaxeT2();
            yield return new WaitForSecondsRealtime(1.6f); // Wait out Ch.1 milestone banner

            // Shot 13: Clean Gestalt Surface Valley HUD vista
            if (player != null)
            {
                gm.TryAddOre(OreType.Tin);
                gm.TryAddOre(OreType.Copper);
                gm.TryAddOre(OreType.Iron);
                player.TeleportTo(new Vector3(-0.5f, 0.05f, -15.5f));
                Physics.SyncTransforms();
                player.LookAtWorldPoint(new Vector3(-1.5f, 2.2f, 12.0f));
            }
            yield return Snap(Path.Combine(ShotsDir, "Shot_13_Gestalt_HUDLayout.png"));

            // Shot 01: Affordance — Sloped Hopper + Conveyor Input + Surface Ores
            RefineryMachine mainHopper = null;
            foreach (var rm in UnityEngine.Object.FindObjectsByType<RefineryMachine>())
                if (rm != null && rm.name.Contains("Hopper")) { mainHopper = rm; break; }
            if (player != null)
            {
                Vector3 hp = mainHopper != null ? mainHopper.transform.position : new Vector3(-5.2f, 0f, -2.5f);
                Vector3 camPos = hp + new Vector3(-2.8f, 0f, -4.4f);
                camPos.y = 0.05f;
                player.TeleportTo(camPos);
                Physics.SyncTransforms();
                player.LookAtWorldPoint(hp + new Vector3(0.6f, 0.95f, 0.8f));
            }
            yield return Snap(Path.Combine(ShotsDir, "Shot_01_Affordance_OreHopper.png"));

            // Shot 02: Signifiers — Aiming at Surface Tin Ore (Green crosshair + Ore HP + Glyph)
            OreNode tinNode = null;
            foreach (var n in UnityEngine.Object.FindObjectsByType<OreNode>())
                if (n != null && n.Type == OreType.Tin && n.transform.position.y > -2f) { tinNode = n; break; }
            if (player != null && tinNode != null)
            {
                Vector3 op = tinNode.transform.position;
                Vector3 stand = op + new Vector3(-2.1f, 0f, -1.6f);
                stand.y = 0.05f;
                player.TeleportTo(stand);
                Physics.SyncTransforms();
                player.LookAtWorldPoint(op + Vector3.up * 0.65f);
                yield return null;
                hud?.SetTargetInfo(true, $"{OreCatalog.GetRarityGlyph(tinNode.Type)} {tinNode.DisplayTitle}", 0.72f, false, "", "[LMB] Mine Ore");
            }
            yield return Snap(Path.Combine(ShotsDir, "Shot_02_Signifiers_CrosshairWall.png"));
            hud?.SetTargetInfo(false, "", 0f, false, "", "");

            // Shot 06: Nielsen #1 — Backpack FULL + Live Distance + Save Toast
            while (!gm.IsBackpackFull) gm.TryAddOre(OreType.Iron);
            if (player != null)
            {
                player.TeleportTo(new Vector3(-7.0f, 0.05f, -5.5f));
                Physics.SyncTransforms();
                player.LookAtWorldPoint(new Vector3(-2.5f, 1.3f, -2.5f));
            }
            gm.SaveGameToSlot(1);
            yield return Snap(Path.Combine(ShotsDir, "Shot_06_Nielsen1_BackpackFull.png"));
            yield return new WaitForSecondsRealtime(1.8f); // Wait out save toast before next clean shot

            // Shot 05 & Shot 16 (Colorblind Off vs On): Build Mode Socket Preview + Toolbar
            if (player != null && buildMgr != null)
            {
                FactoryBuildSocket targetSock = null;
                foreach (var s in UnityEngine.Object.FindObjectsByType<FactoryBuildSocket>())
                    if (s != null && s.BuiltType == BuildableMachineType.None && !s.name.Contains("AutoMiner")) { targetSock = s; break; }
                if (targetSock != null)
                {
                    Vector3 sp = targetSock.transform.position;
                    player.TeleportTo(sp + new Vector3(-2.4f, 0f, -2.8f));
                    Physics.SyncTransforms();
                    player.LookAtWorldPoint(sp + Vector3.up * 0.35f);
                    buildMgr.SelectMachine(BuildableMachineType.BlastSmelter);
                    if (!buildMgr.IsBuildModeActive) buildMgr.ToggleBuildMode();
                    yield return null;
                    targetSock.ShowPreview(BuildableMachineType.BlastSmelter, false, true);
                    yield return Snap(Path.Combine(ShotsDir, "Shot_05_SpatialMapping_PadBuild.png"));

                    gm.UpdateSettings(gm.MouseSensitivity, gm.MusicVolume, gm.SFXVolume, false, gm.ReduceScreenShake, gm.FieldOfView);
                    hud?.SetBuildModeState(true, BuildableMachineType.BlastSmelter, false, "[Click] Build Blast Smelter ($850)");
                    yield return Snap(Path.Combine(TempCapDir, "hci_cap_cb_off.png"));

                    gm.UpdateSettings(gm.MouseSensitivity, gm.MusicVolume, gm.SFXVolume, true, gm.ReduceScreenShake, gm.FieldOfView);
                    hud?.SetBuildModeState(true, BuildableMachineType.BlastSmelter, false, "[Click] Build Blast Smelter ($850)");
                    yield return Snap(Path.Combine(TempCapDir, "hci_cap_cb_on.png"));

                    gm.UpdateSettings(gm.MouseSensitivity, gm.MusicVolume, gm.SFXVolume, false, gm.ReduceScreenShake, gm.FieldOfView);
                    buildMgr.ExitBuildMode();
                }
            }

            // Shot 07: Nielsen #2 — Built Staged Forge Conveyor Line + Active Chunks
            if (buildMgr != null)
            {
                var sockets = UnityEngine.Object.FindObjectsByType<FactoryBuildSocket>();
                Array.Sort(sockets, (a, b) => string.CompareOrdinal(a.name, b.name));
                var chain = new[]
                {
                    BuildableMachineType.OreWasher,
                    BuildableMachineType.BlastSmelter,
                    BuildableMachineType.ForgePress,
                    BuildableMachineType.CryoRuneInfuser,
                    BuildableMachineType.QuantumDuplicator
                };
                int bi = 0;
                foreach (var s in sockets)
                {
                    if (bi < chain.Length && s.BuiltType == BuildableMachineType.None && s.AcceptsMachine(chain[bi]))
                    {
                        s.TryBuildOrReplace(chain[bi], buildMgr);
                        bi++;
                    }
                }
                yield return new WaitForSecondsRealtime(1.6f); // Wait out built milestone banner

                RefineryMachine hopper = null;
                foreach (var rm in UnityEngine.Object.FindObjectsByType<RefineryMachine>())
                    if (rm.name.Contains("Hopper")) { hopper = rm; break; }
                hopper?.InteractHopper();
                yield return new WaitForSecondsRealtime(2.2f);
            }
            if (player != null)
            {
                player.TeleportTo(new Vector3(-1.2f, 0.05f, -11.5f));
                Physics.SyncTransforms();
                player.LookAtWorldPoint(new Vector3(-6.2f, 1.3f, 1.5f));
            }
            yield return Snap(Path.Combine(ShotsDir, "Shot_07_Nielsen2_RefineryMetaphor.png"));

            // Shot 04: Feedback (<100ms) — Seller + Floating Cash + Hit Feedback (horizontally separated)
            if (player != null)
            {
                player.TeleportTo(new Vector3(1.5f, 0.05f, -5.5f));
                Physics.SyncTransforms();
                player.LookAtWorldPoint(new Vector3(1.8f, 1.7f, 1.2f));
                hud?.SpawnFloatingCash(new Vector3(2.8f, 2.2f, 2.2f), 840);
                hud?.SpawnFloatingText(new Vector3(2.2f, 2.95f, 2.2f), "+15% MASTERWORK SYNERGY", Palette.BronzeBright);
                FloatingDamagePopup.Spawn(new Vector3(-0.2f, 1.85f, 0.2f), 36, true);
            }
            yield return Snap(Path.Combine(ShotsDir, "Shot_04_Feedback_MiningAndSeller.png"));

            // Shot 12: Hick's Law — Upgrade Shop (3 Tabs x 3 Cards)
            shop?.OpenShop();
            yield return new WaitForSecondsRealtime(0.28f);
            yield return Snap(Path.Combine(ShotsDir, "Shot_12_Hicks_Shop3Cards.png"));
            shop?.CloseShop();
            yield return null;

            // Shot 10: Nielsen #6 & #10 — [F1] Help & Controls Modal
            hud?.OpenHelpOverlay();
            yield return Snap(Path.Combine(ShotsDir, "Shot_10_Nielsen6_HotbarObjective.png"));
            hud?.CloseHelpOverlay();
            yield return null;

            // Shot 08: Nielsen #3 — Pause Menu (Slot 1, Save Game, Help, FOV, Grader Fast-Track)
            pause?.Pause();
            var graderBtn = pause?.transform.Find("PauseMenuRoot/PausePanel/ToggleGraderDrawerButton")?.GetComponent<Button>();
            graderBtn?.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.28f);
            yield return Snap(Path.Combine(ShotsDir, "Shot_08_Nielsen3_PauseAndReturn.png"));
            pause?.Resume();
            yield return null;

            // Shot 03: Anti-Affordance — Locked Blast-Proof Frozen Gate w/ T1 Pickaxe (within mineRange)
            gm.ResetProgressForNewRun(keepPrestige: false);
            if (player != null)
            {
                player.TeleportTo(new Vector3(87.3f, -29.95f, 87.0f));
                Physics.SyncTransforms();
                player.LookAtWorldPoint(new Vector3(90.0f, -28.4f, 87.0f));
                yield return new WaitForSecondsRealtime(2.8f); // Wait out Crystal Cavern banner
                hud?.SetTargetInfo(true, "Frozen Gate Seal", 1f, true, "Blast-Proof! Requires Cobalt Crystal (Power 40)", "");
            }
            yield return Snap(Path.Combine(ShotsDir, "Shot_03_AntiAffordance_LockedOre.png"));
            hud?.SetTargetInfo(false, "", 0f, false, "", "");

            // Shot 14: Gestalt — Crystal Cavern High-Contrast Figure-Ground
            if (player != null)
            {
                player.TeleportTo(new Vector3(54.5f, -29.95f, 81.0f));
                Physics.SyncTransforms();
                player.LookAtWorldPoint(new Vector3(72.0f, -28.5f, 92.0f));
            }
            yield return Snap(Path.Combine(ShotsDir, "Shot_14_Gestalt_CavernContrast.png"));

            // Panel 2 of Shot 15: Frostspire Vault (Ice Golem + Twin-Hands Altar)
            if (player != null)
            {
                player.TeleportTo(new Vector3(117.2f, -35.95f, 89.2f));
                Physics.SyncTransforms();
                player.LookAtWorldPoint(new Vector3(130.0f, -33.2f, 97.5f));
                yield return new WaitForSecondsRealtime(2.8f); // Wait out Frostspire Vault banner
            }
            yield return Snap(Path.Combine(TempCapDir, "hci_cap_s3_ice.png"));

            // Panel 3 of Shot 15: Abyssal Caldera (Bridges + Lava Moat + Forge Queen)
            if (player != null)
            {
                player.TeleportTo(new Vector3(68.0f, -55.95f, -18.5f));
                Physics.SyncTransforms();
                player.LookAtWorldPoint(new Vector3(68.0f, -53.2f, -41.0f));
            }
            yield return Snap(Path.Combine(TempCapDir, "hci_cap_s3_caldera.png"));

            WriteDoneFlag("s3");
        }

        private static IEnumerator RunScene4Shot()
        {
            var gm = GameManager.EnsureExists();
            gm.SetGameState(GameState.Playing);
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerFPSController>();
            if (player != null)
            {
                player.TeleportTo(new Vector3(0f, 0.05f, -13.2f));
                Physics.SyncTransforms();
                player.LookAtWorldPoint(new Vector3(0f, 2.0f, 0f));
            }
            yield return Snap(Path.Combine(ShotsDir, "Shot_18_ColorRule_AbyssalCore.png"));
            WriteDoneFlag("s4");
        }
    }

    public class HciRunner : MonoBehaviour
    {
        public void StartRoutine(IEnumerator routine) => StartCoroutine(RunAndDestroy(routine));

        private IEnumerator RunAndDestroy(IEnumerator routine)
        {
            yield return routine;
            Destroy(gameObject);
        }
    }
}
