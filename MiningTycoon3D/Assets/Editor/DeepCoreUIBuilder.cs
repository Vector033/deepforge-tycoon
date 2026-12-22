using DeepCore.Core;
using DeepCore.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DeepCore.Editor
{
    /// <summary>
    /// Builds palette-styled uGUI + TMP prefabs and scene canvases:
    /// GameplayUICanvas.prefab (HUD, Shop, Pause + Grader Fast-Track, Victory/Prestige)
    /// and MainMenuCanvas for 01_MainMenu_Hub.
    /// </summary>
    public static class DeepCoreUIBuilder
    {
        public const string GameplayCanvasPrefabPath = "Assets/Prefabs/GameplayUICanvas.prefab";

        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        public static GameObject CreateOrUpdateGameplayCanvasPrefab()
        {
            var root = CreateOverlayCanvas("GameplayUICanvas");

            var hud = BuildHudPanel(root.transform);
            var npcDialog = BuildNpcDialogPanel(root.transform);
            var shop = BuildUpgradeShopPanel(root.transform);
            var pause = BuildPauseMenuPanel(root.transform, shop);
            var victory = BuildVictoryPanel(root.transform);

            // Place NPCDialog, MilestoneBanner above Shop/Pause (but below Victory), and Fade/Flash on top
            MoveOverlayAbove(root.transform, "NPCDialogRoot");
            MoveOverlayAbove(root.transform, "MilestoneBanner");
            MoveOverlayAbove(root.transform, "VictoryRoot");
            MoveOverlayAbove(root.transform, "FadeOverlay");
            MoveOverlayAbove(root.transform, "MilestoneFlash");

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, GameplayCanvasPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        public static GameObject BuildMainMenuCanvas(Transform orbitCam, Transform orbitPivot)
        {
            var canvasGo = CreateOverlayCanvas("MainMenuCanvas");
            var menu = canvasGo.AddComponent<MainMenuUI>();

            // Left-third Obsidian scrim
            var scrim = CreatePanel("LeftScrim", canvasGo.transform, Palette.ObsidianBg,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(580f, 0f));
            CornerBracketFrame.Attach(scrim, Palette.BronzeGold, 16f, 2f);

            // Title block
            var title = CreateText("TitleText", scrim.transform, "DEEPCORE\nTYCOON", 54,
                FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.TopLeft);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -64f), new Vector2(-96f, 140f));

            var sub = CreateText("SubtitleText", scrim.transform, "THE FORGE EDITION — 3D MINING & REFINERY", 17,
                FontStyles.Bold, Palette.BronzeGold, TextAlignmentOptions.TopLeft);
            SetRect(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -206f), new Vector2(-96f, 34f));

            var prestigeNote = CreateText("PrestigeNoteText", scrim.transform, "", 20,
                FontStyles.Bold, Palette.Uranium, TextAlignmentOptions.Left);
            SetRect(prestigeNote.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -252f), new Vector2(-96f, 32f));

            // Primary Fitts's Law CTA Buttons (360x64 / 360x54)
            var playBtn = CreateButton("PlayButton", scrim.transform, "PLAY NEW GAME", 24,
                Palette.BronzeGold, Palette.DarkInk, new Vector2(360f, 64f));
            CornerBracketFrame.Attach(playBtn.gameObject, Palette.BracketWhite, 10f, 1.5f);
            SetRect(playBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(48f, -310f), new Vector2(360f, 64f));

            var continueBtn = CreateButton("ContinueButton", scrim.transform, "CONTINUE SAVE", 24,
                Palette.Affordable, Palette.DarkInk, new Vector2(360f, 64f));
            CornerBracketFrame.Attach(continueBtn.gameObject, Palette.BracketWhite, 10f, 1.5f);
            SetRect(continueBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(48f, -388f), new Vector2(360f, 64f));

            var settingsBtn = CreateButton("SettingsToggleButton", scrim.transform, "CONTROLS & ACCESSIBILITY", 20,
                Palette.ObsidianCard, Palette.TextPrimary, new Vector2(360f, 54f));
            CornerBracketFrame.Attach(settingsBtn.gameObject, Palette.BronzeGold, 8f, 1.5f);
            SetRect(settingsBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(48f, -468f), new Vector2(360f, 54f));

            var quitBtn = CreateButton("QuitButton", scrim.transform, "QUIT TO DESKTOP", 20,
                Palette.ObsidianCard, Palette.TextMuted, new Vector2(360f, 54f));
            CornerBracketFrame.Attach(quitBtn.gameObject, Palette.BronzeBorder, 8f, 1.5f);
            SetRect(quitBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(48f, -536f), new Vector2(360f, 54f));

            var hintFoot = CreateText("ControlsHintFooter", scrim.transform,
                "WASD Move | LMB Combo | [Q] Dash | [B] Build | [H] Recall | [Tab] Shop | [F1] Help", 14,
                FontStyles.Normal, Palette.TextMuted, TextAlignmentOptions.BottomLeft);
            hintFoot.textWrappingMode = TextWrappingModes.NoWrap;
            SetRect(hintFoot.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 32f), new Vector2(-64f, 36f));

            // Collapsible Settings & Controls Drawer (to the right of scrim)
            var drawer = CreatePanel("SettingsDrawer", canvasGo.transform, Palette.ObsidianModal,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(610f, 0f), new Vector2(550f, 610f));
            CornerBracketFrame.Attach(drawer, Palette.BronzeGold, 14f, 2f);

            var dTitle = CreateText("DrawerTitle", drawer.transform, "CONTROLS & ACCESSIBILITY", 26,
                FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Left);
            SetRect(dTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(-56f, 40f));

            var sensRow = BuildSliderRow(drawer.transform, "Mouse Sensitivity", -90f, 0.2f, 3.0f, 1.0f, out var sensSlider, out var sensVal);
            var musicRow = BuildSliderRow(drawer.transform, "Music Volume", -160f, 0f, 1f, 0.7f, out var musicSlider, out _);
            var sfxRow = BuildSliderRow(drawer.transform, "SFX Volume", -230f, 0f, 1f, 0.85f, out var sfxSlider, out _);
            var cbToggle = BuildToggleRow(drawer.transform, "Colorblind Icon Mode (\u25CB / \u25C6 / \u25B2 / \u2605 / \u2726 + \u2713 / \u2715)", -305f);
            var shakeToggle = BuildToggleRow(drawer.transform, "Reduce Screen Shake & Head-Bob", -360f);

            var keyHelp = CreateText("ControlsGuideText", drawer.transform,
                "CONTROLS\n" +
                "  WASD / Space : Move & Jump (Shift Sprint, Q Dash Dodge)\n" +
                "  Left-Click   : 3-Hit Pickaxe Combo / Dynamite / Scanner\n" +
                "  E            : Talk to Moro / Hopper / Portal / Pedestal\n" +
                "  B / X / 1-8  : Staged Forge Build Mode & 100% Refund\n" +
                "  H / Tab / Esc: Recall to Base / Upgrade Shop / Pause",
                15, FontStyles.Normal, Palette.TextMuted, TextAlignmentOptions.TopLeft);
            SetRect(keyHelp.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -420f), new Vector2(-56f, 165f));

            var so = new SerializedObject(menu);
            so.FindProperty("orbitCamera").objectReferenceValue = orbitCam;
            so.FindProperty("orbitPivot").objectReferenceValue = orbitPivot;
            so.FindProperty("orbitDegreesPerSecond").floatValue = 5f;
            so.FindProperty("orbitDistance").floatValue = 17f;
            so.FindProperty("orbitHeight").floatValue = 7.8f;
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("continueButton").objectReferenceValue = continueBtn;
            so.FindProperty("settingsToggleButton").objectReferenceValue = settingsBtn;
            so.FindProperty("quitButton").objectReferenceValue = quitBtn;
            so.FindProperty("prestigeNoteText").objectReferenceValue = prestigeNote;
            so.FindProperty("settingsDrawerRoot").objectReferenceValue = drawer;
            so.FindProperty("sensitivitySlider").objectReferenceValue = sensSlider;
            so.FindProperty("sensitivityValueText").objectReferenceValue = sensVal;
            so.FindProperty("musicVolSlider").objectReferenceValue = musicSlider;
            so.FindProperty("sfxVolSlider").objectReferenceValue = sfxSlider;
            so.FindProperty("colorblindToggle").objectReferenceValue = cbToggle;
            so.FindProperty("reduceShakeToggle").objectReferenceValue = shakeToggle;
            so.ApplyModifiedPropertiesWithoutUndo();

            return canvasGo;
        }

        private static HUDController BuildHudPanel(Transform parent)
        {
            var hudRoot = CreateFullStretch("HUDRoot", parent);
            var hud = parent.gameObject.AddComponent<HUDController>();

            // --- Top-Left Status (Obsidian + Bronze) ---
            var topLeft = CreatePanel("TopLeftPanel", hudRoot.transform, Palette.ObsidianBg,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -18f), new Vector2(340f, 112f));
            CornerBracketFrame.Attach(topLeft, Palette.BronzeGold, 12f, 2f);

            var cashTxt = CreateText("CashText", topLeft.transform, "$0", 34,
                FontStyles.Bold, Palette.Affordable, TextAlignmentOptions.Left);
            SetRect(cashTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -10f), new Vector2(-28f, 40f));

            var essTxt = CreateText("ForgeEssenceText", topLeft.transform, "\u2726 0 ESSENCE", 16,
                FontStyles.Bold, Palette.EssenceViolet, TextAlignmentOptions.Right);
            SetRect(essTxt.rectTransform, new Vector2(0.45f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-14f, -14f), new Vector2(0f, 28f));

            var depthTxt = CreateText("DepthPillText", topLeft.transform, "SURFACE VALLEY", 16,
                FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Left);
            SetRect(depthTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -52f), new Vector2(-28f, 26f));

            var prestigeTxt = CreateText("PrestigeBadgeText", topLeft.transform, "", 16,
                FontStyles.Bold, Palette.Uranium, TextAlignmentOptions.Left);
            SetRect(prestigeTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -78f), new Vector2(-28f, 24f));

            // --- Top-Right Guidance (Compact Obsidian + Bronze) ---
            var topRight = CreatePanel("TopRightPanel", hudRoot.transform, Palette.ObsidianBg,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -18f), new Vector2(560f, 82f));
            CornerBracketFrame.Attach(topRight, Palette.BronzeGold, 12f, 2f);

            var objTxt = CreateText("ObjectiveText", topRight.transform, "Mine Rocks -> Hopper [E]", 17,
                FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Right);
            objTxt.enableAutoSizing = true;
            objTxt.fontSizeMin = 13f;
            objTxt.fontSizeMax = 17f;
            objTxt.textWrappingMode = TextWrappingModes.NoWrap;
            SetRect(objTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -10f), new Vector2(-28f, 30f));

            var ctrlHint = CreateText("ControlsHintText", topRight.transform, "[Tab] Shop  |  [B] Build  |  [F1] Help  |  [Esc] Pause", 15,
                FontStyles.Normal, Palette.BronzeGold, TextAlignmentOptions.Right);
            SetRect(ctrlHint.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -46f), new Vector2(-28f, 24f));

            // --- Center Reticle & Targeting ---
            var crosshairGo = CreatePanel("Crosshair", hudRoot.transform, Palette.PureWhite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(8f, 8f));
            var crosshairImg = crosshairGo.GetComponent<Image>();
            crosshairImg.raycastTarget = false;

            var oreTarget = CreatePanel("OreTargetRoot", hudRoot.transform, Palette.ObsidianBg,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f),
                new Vector2(0f, -28f), new Vector2(430f, 80f));
            CornerBracketFrame.Attach(oreTarget, Palette.BronzeGold, 10f, 1.5f);

            var oreNameTxt = CreateText("OreNameText", oreTarget.transform, "Tin", 20,
                FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Center);
            SetRect(oreNameTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f), new Vector2(-24f, 28f));

            var hpBg = CreatePanel("OreHpBg", oreTarget.transform, Palette.DarkBelt,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -38f), new Vector2(360f, 12f));
            var hpFillGo = CreatePanel("OreHpFill", hpBg.transform, Palette.Affordable,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var hpFillImg = hpFillGo.GetComponent<Image>();
            hpFillImg.sprite = GetOrCreateWhiteSprite();
            hpFillImg.type = Image.Type.Filled;
            hpFillImg.fillMethod = Image.FillMethod.Horizontal;

            var lockTxt = CreateText("LockReasonText", oreTarget.transform, "", 17,
                FontStyles.Bold, Palette.Unaffordable, TextAlignmentOptions.Center);
            lockTxt.textWrappingMode = TextWrappingModes.NoWrap;
            SetRect(lockTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 6f), new Vector2(-16f, 24f));

            var interactTxt = CreateText("InteractPromptText", hudRoot.transform, "[E] Interact", 22,
                FontStyles.Bold, Palette.Amber, TextAlignmentOptions.Center);
            SetRect(interactTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -132f), new Vector2(560f, 36f));

            var statusAlertTxt = CreateText("StatusAlertText", hudRoot.transform, "", 22,
                FontStyles.Bold, Palette.Warning, TextAlignmentOptions.Center);
            SetRect(statusAlertTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 156f), new Vector2(760f, 40f));

            // --- Bottom-Left Backpack (Obsidian + Bronze) ---
            var bpGroup = CreatePanel("BackpackGroup", hudRoot.transform, Palette.ObsidianBg,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(28f, 24f), new Vector2(320f, 84f));
            CornerBracketFrame.Attach(bpGroup, Palette.BronzeGold, 10f, 1.5f);

            var bpLbl = CreateText("BackpackLabel", bpGroup.transform, "BACKPACK", 16,
                FontStyles.Bold, Palette.BronzeGold, TextAlignmentOptions.Left);
            SetRect(bpLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -10f), new Vector2(140f, 24f));

            var bpCountTxt = CreateText("BackpackCountText", bpGroup.transform, "0/8", 19,
                FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Right);
            SetRect(bpCountTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-16f, -10f), new Vector2(140f, 24f));

            var bpBg = CreatePanel("BackpackBarBg", bpGroup.transform, Palette.DarkBelt,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 18f), new Vector2(284f, 18f));
            var bpFillGo = CreatePanel("BackpackFill", bpBg.transform, Palette.Cobalt,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var bpFillImg = bpFillGo.GetComponent<Image>();
            bpFillImg.sprite = GetOrCreateWhiteSprite();
            bpFillImg.type = Image.Type.Filled;
            bpFillImg.fillMethod = Image.FillMethod.Horizontal;
            bpFillImg.fillAmount = 0f;

            // --- Bottom-Center 3-Slot Obsidian+Bronze Square Hotbar ---
            var hotbar = CreatePanel("HotbarGroup", hudRoot.transform, Palette.Clear,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(396f, 82f));
            hotbar.GetComponent<Image>().raycastTarget = false;

            var slotFrames = new Image[3];
            string[] slotLabels = { "[1]\nPICK", "[2]\nBOMB", "[3]\nSCAN" };
            TMP_Text pickTierTxt = null;
            TMP_Text dynCountTxt = null;

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 126f;
                var frame = CreatePanel($"HotbarSlot_{i + 1}", hotbar.transform, Palette.ObsidianCard,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x, 0f), new Vector2(114f, 78f));
                slotFrames[i] = frame.GetComponent<Image>();
                CornerBracketFrame.Attach(frame, i == 0 ? Palette.BronzeBright : Palette.BronzeBorder, 8f, 1.5f);

                var inner = CreatePanel("Inner", frame.transform, Palette.ObsidianBg,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-6f, -6f));

                var title = CreateText("SlotTitle", inner.transform, slotLabels[i], 15,
                    FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Center);
                SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -6f), new Vector2(-8f, 36f));

                var subTxt = CreateText("SlotSub", inner.transform, i == 0 ? "T1" : (i == 1 ? "x2" : "PULSE"), 15,
                    FontStyles.Bold, i == 2 ? Palette.Cobalt : Palette.BronzeBright, TextAlignmentOptions.Center);
                SetRect(subTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 6f), new Vector2(-8f, 24f));

                if (i == 0) pickTierTxt = subTxt;
                if (i == 1) dynCountTxt = subTxt;
            }

            // --- Boss HP Bar (Below Top Compass) ---
            var bossBar = CreatePanel("BossBarRoot", hudRoot.transform, Palette.ObsidianModal,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -124f), new Vector2(540f, 64f));
            CornerBracketFrame.Attach(bossBar, Palette.BossBarMagma, 10f, 2f);
            var bossName = CreateText("BossNameText", bossBar.transform, "BOSS", 17,
                FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Top);
            SetRect(bossName.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -4f), new Vector2(-24f, 24f));
            var bossBg = CreatePanel("BossHpBg", bossBar.transform, Palette.DarkBelt,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -1f), new Vector2(490f, 14f));
            var bossFill = CreatePanel("BossHpFill", bossBg.transform, Palette.BossBarMagma,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var bossFillImg = bossFill.GetComponent<Image>();
            bossFillImg.sprite = GetOrCreateWhiteSprite();
            bossFillImg.type = Image.Type.Filled;
            bossFillImg.fillMethod = Image.FillMethod.Horizontal;
            bossFillImg.fillAmount = 1f;
            var bossSub = CreateText("BossSubText", bossBar.transform, "", 13,
                FontStyles.Bold, Palette.TextMuted, TextAlignmentOptions.Bottom);
            SetRect(bossSub.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 3f), new Vector2(-24f, 20f));
            bossBar.SetActive(false);

            // --- Milestone Flash, Banner & Fade Overlay ---
            var milestoneFlash = CreateFullStretch("MilestoneFlash", parent);
            var flashImg = milestoneFlash.AddComponent<Image>();
            flashImg.color = Palette.Clear;
            flashImg.raycastTarget = false;

            var milestoneBanner = CreatePanel("MilestoneBanner", parent, Palette.ObsidianModal,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -216f), new Vector2(560f, 54f));
            milestoneBanner.GetComponent<Image>().raycastTarget = false;
            CornerBracketFrame.Attach(milestoneBanner, Palette.BronzeBright, 12f, 2f);
            var bannerTxt = CreateText("MilestoneBannerText", milestoneBanner.transform, "Milestone!", 22,
                FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Center);
            SetRect(bannerTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            milestoneBanner.SetActive(false);

            var fadeGo = CreateFullStretch("FadeOverlay", parent);
            var fadeImg = fadeGo.AddComponent<Image>();
            fadeImg.color = Palette.Clear;
            fadeImg.raycastTarget = false;
            fadeGo.SetActive(false);

            // Wire HUDController
            var so = new SerializedObject(hud);
            so.FindProperty("cashText").objectReferenceValue = cashTxt;
            so.FindProperty("forgeEssenceText").objectReferenceValue = essTxt;
            so.FindProperty("depthPillText").objectReferenceValue = depthTxt;
            so.FindProperty("prestigeBadgeText").objectReferenceValue = prestigeTxt;
            so.FindProperty("bossBarRoot").objectReferenceValue = bossBar;
            so.FindProperty("bossNameText").objectReferenceValue = bossName;
            so.FindProperty("bossHpFill").objectReferenceValue = bossFillImg;
            so.FindProperty("bossSubText").objectReferenceValue = bossSub;
            so.FindProperty("objectiveText").objectReferenceValue = objTxt;
            so.FindProperty("controlsHintText").objectReferenceValue = ctrlHint;
            so.FindProperty("crosshairImage").objectReferenceValue = crosshairImg;
            so.FindProperty("oreTargetRoot").objectReferenceValue = oreTarget;
            so.FindProperty("oreNameText").objectReferenceValue = oreNameTxt;
            so.FindProperty("oreHpFill").objectReferenceValue = hpFillImg;
            so.FindProperty("lockReasonText").objectReferenceValue = lockTxt;
            so.FindProperty("interactPromptText").objectReferenceValue = interactTxt;
            so.FindProperty("statusAlertText").objectReferenceValue = statusAlertTxt;
            so.FindProperty("backpackFillImage").objectReferenceValue = bpFillImg;
            so.FindProperty("backpackCountText").objectReferenceValue = bpCountTxt;
            so.FindProperty("backpackGroupWrapper").objectReferenceValue = bpGroup.transform;
            var framesProp = so.FindProperty("hotbarSlotFrames");
            framesProp.arraySize = 3;
            for (int i = 0; i < 3; i++) framesProp.GetArrayElementAtIndex(i).objectReferenceValue = slotFrames[i];
            so.FindProperty("dynamiteCountText").objectReferenceValue = dynCountTxt;
            so.FindProperty("pickaxeTierText").objectReferenceValue = pickTierTxt;
            so.FindProperty("fadeOverlay").objectReferenceValue = fadeImg;
            so.FindProperty("milestoneFlashImage").objectReferenceValue = flashImg;
            so.FindProperty("milestoneBannerRoot").objectReferenceValue = milestoneBanner;
            so.FindProperty("milestoneBannerText").objectReferenceValue = bannerTxt;
            so.ApplyModifiedPropertiesWithoutUndo();

            return hud;
        }

        private static NPCDialogUI BuildNpcDialogPanel(Transform parent)
        {
            var root = CreatePanel("NPCDialogRoot", parent, Palette.ObsidianModal,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 126f), new Vector2(760f, 152f));
            CornerBracketFrame.Attach(root, Palette.BronzeGold, 14f, 2f);

            var header = CreateText("SpeakerHeader", root.transform, "\u2726 Foreman Moro", 21,
                FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.TopLeft);
            SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(-44f, 30f));

            var body = CreateText("DialogueBody", root.transform, "Welcome to DeepCore!", 17,
                FontStyles.Normal, Palette.TextPrimary, TextAlignmentOptions.TopLeft);
            SetRect(body.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -48f), new Vector2(-44f, 64f));

            var contBtn = CreateButton("ContinueDialogButton", root.transform, "[E / Click] Continue", 15,
                Palette.ObsidianCard, Palette.BronzeBright, new Vector2(210f, 34f));
            CornerBracketFrame.Attach(contBtn.gameObject, Palette.BronzeBorder, 6f, 1.5f);
            SetRect(contBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-18f, 12f), new Vector2(210f, 34f));

            root.SetActive(false);

            var dialog = parent.gameObject.AddComponent<NPCDialogUI>();
            var so = new SerializedObject(dialog);
            so.FindProperty("dialogRoot").objectReferenceValue = root;
            so.FindProperty("panelScaleWrapper").objectReferenceValue = root.transform;
            so.FindProperty("speakerHeaderText").objectReferenceValue = header;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("continueButton").objectReferenceValue = contBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
            return dialog;
        }

        private static UpgradeShopUI BuildUpgradeShopPanel(Transform parent)
        {
            var shopScrim = CreateFullStretch("UpgradeShopRoot", parent);
            shopScrim.AddComponent<Image>().color = Palette.Scrim;
            var shop = parent.gameObject.AddComponent<UpgradeShopUI>();

            var wrapper = CreatePanel("ShopPanelWrapper", shopScrim.transform, Palette.ObsidianModal,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(960f, 590f));
            CornerBracketFrame.Attach(wrapper, Palette.BronzeGold, 16f, 2.5f);

            var title = CreateText("ShopTitle", wrapper.transform, "\u2726 FORGE UPGRADE SHOP", 30,
                FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Left);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                new Vector2(32f, -24f), new Vector2(400f, 44f));

            var balTxt = CreateText("CashBalanceText", wrapper.transform, "Balance: $0", 26,
                FontStyles.Bold, Palette.Affordable, TextAlignmentOptions.Right);
            SetRect(balTxt.rectTransform, new Vector2(0.4f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-96f, -26f), new Vector2(360f, 40f));

            var closeBtn = CreateButton("CloseShopButton", wrapper.transform, "X", 24,
                Palette.ObsidianCard, Palette.BronzeBright, new Vector2(48f, 48f));
            CornerBracketFrame.Attach(closeBtn.gameObject, Palette.BronzeBorder, 8f, 1.5f);
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -20f), new Vector2(48f, 48f));

            // 3 Tabs
            string[] tabNames = { "GEAR", "EXPLOSIVES", "PLOT & DEPTH" };
            var tabButtons = new Button[3];
            var tabImages = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 296f;
                var tb = CreateButton($"Tab_{i}", wrapper.transform, tabNames[i], 20,
                    i == 0 ? Palette.BronzeGold : Palette.ObsidianCard, Palette.TextPrimary, new Vector2(280f, 50f));
                CornerBracketFrame.Attach(tb.gameObject, Palette.BronzeBorder, 8f, 1.5f);
                SetRect(tb.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(x, -86f), new Vector2(280f, 50f));
                tabButtons[i] = tb;
                tabImages[i] = tb.GetComponent<Image>();
            }

            // 3 Cards
            var cardRoots = new GameObject[3];
            var cardTitles = new TMP_Text[3];
            var cardDescs = new TMP_Text[3];
            var cardCosts = new TMP_Text[3];
            var cardBtns = new Button[3];
            var cardBtnImgs = new Image[3];

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 296f;
                var card = CreatePanel($"Card_{i}", wrapper.transform, Palette.ObsidianCard,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x, -56f), new Vector2(276f, 360f));
                CornerBracketFrame.Attach(card, Palette.BronzeBorder, 10f, 1.5f);
                cardRoots[i] = card;

                cardTitles[i] = CreateText("CardTitle", card.transform, "Upgrade", 24,
                    FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.TopLeft);
                SetRect(cardTitles[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -24f), new Vector2(-36f, 64f));

                cardDescs[i] = CreateText("CardDesc", card.transform, "Description", 19,
                    FontStyles.Normal, Palette.TextMuted, TextAlignmentOptions.TopLeft);
                SetRect(cardDescs[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -104f), new Vector2(-36f, 150f));

                var buyBtn = CreateButton("BuyButton", card.transform, "BUY", 20,
                    Palette.Affordable, Palette.DarkInk, new Vector2(240f, 52f));
                SetRect(buyBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 22f), new Vector2(240f, 52f));

                cardBtns[i] = buyBtn;
                cardBtnImgs[i] = buyBtn.GetComponent<Image>();
                cardCosts[i] = buyBtn.GetComponentInChildren<TMP_Text>();
            }

            shopScrim.SetActive(false);

            var so = new SerializedObject(shop);
            so.FindProperty("shopRoot").objectReferenceValue = shopScrim;
            so.FindProperty("panelScaleWrapper").objectReferenceValue = wrapper.transform;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("cashBalanceText").objectReferenceValue = balTxt;

            var tbProp = so.FindProperty("tabButtons");
            var tiProp = so.FindProperty("tabButtonImages");
            tbProp.arraySize = 3;
            tiProp.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                tbProp.GetArrayElementAtIndex(i).objectReferenceValue = tabButtons[i];
                tiProp.GetArrayElementAtIndex(i).objectReferenceValue = tabImages[i];
            }

            var cardsProp = so.FindProperty("cards");
            cardsProp.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var elem = cardsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("root").objectReferenceValue = cardRoots[i];
                elem.FindPropertyRelative("titleText").objectReferenceValue = cardTitles[i];
                elem.FindPropertyRelative("descText").objectReferenceValue = cardDescs[i];
                elem.FindPropertyRelative("costText").objectReferenceValue = cardCosts[i];
                elem.FindPropertyRelative("buyButton").objectReferenceValue = cardBtns[i];
                elem.FindPropertyRelative("buyButtonImage").objectReferenceValue = cardBtnImgs[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            return shop;
        }

        private static PauseMenuUI BuildPauseMenuPanel(Transform parent, UpgradeShopUI shop)
        {
            var pauseScrim = CreateFullStretch("PauseMenuRoot", parent);
            pauseScrim.AddComponent<Image>().color = Palette.Scrim;
            var pause = parent.gameObject.AddComponent<PauseMenuUI>();

            var panel = CreatePanel("PausePanel", pauseScrim.transform, Palette.ObsidianModal,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(740f, 710f));
            CornerBracketFrame.Attach(panel, Palette.BronzeGold, 16f, 2.5f);

            var title = CreateText("PauseTitle", panel.transform, "\u2726 PAUSED", 34,
                FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Center);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -22f), new Vector2(-48f, 44f));

            var resumeBtn = CreateButton("ResumeButton", panel.transform, "RESUME", 20,
                Palette.BronzeGold, Palette.DarkInk, new Vector2(190f, 52f));
            SetRect(resumeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-205f, -78f), new Vector2(190f, 52f));

            var menuBtn = CreateButton("MainMenuButton", panel.transform, "MAIN MENU", 20,
                Palette.ObsidianCard, Palette.TextPrimary, new Vector2(190f, 52f));
            CornerBracketFrame.Attach(menuBtn.gameObject, Palette.BronzeBorder, 8f, 1.5f);
            SetRect(menuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -78f), new Vector2(190f, 52f));

            var quitBtn = CreateButton("QuitButton", panel.transform, "QUIT", 20,
                Palette.ObsidianCard, Palette.Unaffordable, new Vector2(190f, 52f));
            CornerBracketFrame.Attach(quitBtn.gameObject, Palette.BronzeBorder, 8f, 1.5f);
            SetRect(quitBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(205f, -78f), new Vector2(190f, 52f));

            BuildSliderRow(panel.transform, "Mouse Sensitivity", -155f, 0.2f, 3.0f, 1.0f, out var sensSlider, out var sensVal);
            BuildSliderRow(panel.transform, "Music Volume", -220f, 0f, 1f, 0.7f, out var musicSlider, out _);
            BuildSliderRow(panel.transform, "SFX Volume", -285f, 0f, 1f, 0.85f, out var sfxSlider, out _);
            var cbToggle = BuildToggleRow(panel.transform, "Colorblind Icon Mode (\u25CB / \u25C6 / \u25B2 / \u2605 / \u2726 + \u2713 / \u2715)", -352f);
            var shakeToggle = BuildToggleRow(panel.transform, "Reduce Screen Shake & Head-Bob", -404f);

            // Tucked Grader Fast-Track Drawer (All 4 V2/V3 Scenes + Economy + Collapse Test)
            var graderBtn = CreateButton("ToggleGraderDrawerButton", panel.transform, "GRADER FAST-TRACK TOOLS (EXPAND / HIDE)", 18,
                Palette.ObsidianCard, Palette.Cobalt, new Vector2(660f, 44f));
            CornerBracketFrame.Attach(graderBtn.gameObject, Palette.Cobalt, 8f, 1.5f);
            SetRect(graderBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -456f), new Vector2(660f, 44f));

            var graderDrawer = CreatePanel("GraderDrawerRoot", panel.transform, Palette.ObsidianCard,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -506f), new Vector2(660f, 184f));
            CornerBracketFrame.Attach(graderDrawer, Palette.Cobalt, 10f, 1.5f);

            var cash1k = CreateButton("AddCash1k", graderDrawer.transform, "+$1,000 Cash", 16, Palette.Affordable, Palette.DarkInk, new Vector2(148f, 44f));
            SetRect(cash1k.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-240f, -12f), new Vector2(148f, 44f));

            var cash10k = CreateButton("AddCash10k", graderDrawer.transform, "+$10,000 Cash", 16, Palette.Affordable, Palette.DarkInk, new Vector2(148f, 44f));
            SetRect(cash10k.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-80f, -12f), new Vector2(148f, 44f));

            var ess5 = CreateButton("AddEssence5", graderDrawer.transform, "+5 \u2726 Essence", 16, Palette.EssenceViolet, Palette.DarkInk, new Vector2(148f, 44f));
            SetRect(ess5.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(80f, -12f), new Vector2(148f, 44f));

            var unlockGear = CreateButton("UnlockAllGear", graderDrawer.transform, "Unlock All Gear", 16, Palette.Amber, Palette.DarkInk, new Vector2(148f, 44f));
            SetRect(unlockGear.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(240f, -12f), new Vector2(148f, 44f));

            var jump1 = CreateButton("JumpScene1", graderDrawer.transform, "S1: Hub", 16, Palette.ReinforcedSteel, Palette.TextPrimary, new Vector2(148f, 44f));
            SetRect(jump1.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-240f, -66f), new Vector2(148f, 44f));

            var jump2 = CreateButton("JumpScene2", graderDrawer.transform, "S2: Outpost", 16, Palette.ReinforcedSteel, Palette.TextPrimary, new Vector2(148f, 44f));
            SetRect(jump2.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-80f, -66f), new Vector2(148f, 44f));

            var jump3 = CreateButton("JumpScene3", graderDrawer.transform, "S3: OpenWorld", 16, Palette.ReinforcedSteel, Palette.TextPrimary, new Vector2(148f, 44f));
            SetRect(jump3.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(80f, -66f), new Vector2(148f, 44f));

            var jump4 = CreateButton("JumpScene4", graderDrawer.transform, "S4: Sanctuary", 16, Palette.ReinforcedSteel, Palette.TextPrimary, new Vector2(148f, 44f));
            SetRect(jump4.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(240f, -66f), new Vector2(148f, 44f));

            var collapseBtn = CreateButton("TriggerCollapseNow", graderDrawer.transform, "TRIGGER MINE COLLAPSE NOW", 17, Palette.Unaffordable, Palette.PureWhite, new Vector2(628f, 44f));
            SetRect(collapseBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -122f), new Vector2(628f, 44f));

            graderDrawer.SetActive(false);
            pauseScrim.SetActive(false);

            var so = new SerializedObject(pause);
            so.FindProperty("pauseRoot").objectReferenceValue = pauseScrim;
            so.FindProperty("panelScaleWrapper").objectReferenceValue = panel.transform;
            so.FindProperty("shopUI").objectReferenceValue = shop;
            so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            so.FindProperty("mainMenuButton").objectReferenceValue = menuBtn;
            so.FindProperty("quitButton").objectReferenceValue = quitBtn;
            so.FindProperty("sensitivitySlider").objectReferenceValue = sensSlider;
            so.FindProperty("sensitivityValueText").objectReferenceValue = sensVal;
            so.FindProperty("musicVolSlider").objectReferenceValue = musicSlider;
            so.FindProperty("sfxVolSlider").objectReferenceValue = sfxSlider;
            so.FindProperty("colorblindToggle").objectReferenceValue = cbToggle;
            so.FindProperty("reduceShakeToggle").objectReferenceValue = shakeToggle;
            so.FindProperty("toggleGraderDrawerButton").objectReferenceValue = graderBtn;
            so.FindProperty("graderDrawerRoot").objectReferenceValue = graderDrawer;
            so.FindProperty("addCash1kButton").objectReferenceValue = cash1k;
            so.FindProperty("addCash10kButton").objectReferenceValue = cash10k;
            so.FindProperty("addEssence5Button").objectReferenceValue = ess5;
            so.FindProperty("jumpScene1Button").objectReferenceValue = jump1;
            so.FindProperty("jumpScene2Button").objectReferenceValue = jump2;
            so.FindProperty("jumpScene3Button").objectReferenceValue = jump3;
            so.FindProperty("jumpScene4Button").objectReferenceValue = jump4;
            so.FindProperty("unlockAllGearButton").objectReferenceValue = unlockGear;
            so.FindProperty("triggerCollapseButton").objectReferenceValue = collapseBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            return pause;
        }

        private static VictoryPrestigeUI BuildVictoryPanel(Transform parent)
        {
            var winScrim = CreateFullStretch("VictoryRoot", parent);
            winScrim.AddComponent<Image>().color = Palette.Scrim;
            var victory = parent.gameObject.AddComponent<VictoryPrestigeUI>();

            var wrapper = CreatePanel("VictoryPanelWrapper", winScrim.transform, Palette.ObsidianModal,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680f, 440f));
            CornerBracketFrame.Attach(wrapper, Palette.BronzeBright, 16f, 2.5f);

            var title = CreateText("VictoryTitle", wrapper.transform, "\u2726 ABYSSAL CORE EXTRACTED!", 34,
                FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Center);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -34f), new Vector2(-48f, 48f));

            var stats = CreateText("StatsSummaryText", wrapper.transform, "Total Cash Earned: $0", 24,
                FontStyles.Normal, Palette.TextPrimary, TextAlignmentOptions.Center);
            SetRect(stats.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 10f), new Vector2(-64f, 190f));

            var prestigeBtn = CreateButton("PrestigeButton", wrapper.transform, "PRESTIGE (+25% VALUE)", 20,
                Palette.Affordable, Palette.DarkInk, new Vector2(290f, 58f));
            SetRect(prestigeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-156f, 34f), new Vector2(290f, 58f));

            var menuBtn = CreateButton("MainMenuButton", wrapper.transform, "MAIN MENU", 20,
                Palette.CardBg, Palette.TextPrimary, new Vector2(220f, 58f));
            SetRect(menuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(138f, 34f), new Vector2(220f, 58f));

            winScrim.SetActive(false);

            var so = new SerializedObject(victory);
            so.FindProperty("victoryRoot").objectReferenceValue = winScrim;
            so.FindProperty("panelScaleWrapper").objectReferenceValue = wrapper.transform;
            so.FindProperty("statsSummaryText").objectReferenceValue = stats;
            so.FindProperty("prestigeButton").objectReferenceValue = prestigeBtn;
            so.FindProperty("mainMenuButton").objectReferenceValue = menuBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            return victory;
        }

        // --- Low-level uGUI Helpers ---
        private static GameObject CreateOverlayCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static GameObject CreateFullStretch(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject CreatePanel(
            string name, Transform parent, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void AddOutline(GameObject go, Color color, float thickness)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
        }

        private static TMP_Text CreateText(string name, Transform parent, string text, float fontSize,
            FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(string name, Transform parent, string label, float fontSize,
            Color bgColor, Color textColor, Vector2 size)
        {
            var go = CreatePanel(name, parent, bgColor,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, size);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            var cols = btn.colors;
            cols.normalColor = Palette.PureWhite;
            cols.highlightedColor = Palette.WithAlpha(Palette.PureWhite, 0.9f);
            cols.pressedColor = Palette.WithAlpha(Palette.PureWhite, 0.75f);
            btn.colors = cols;

            var txt = CreateText("Label", go.transform, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-12f, -8f));
            return btn;
        }

        private static GameObject BuildSliderRow(Transform parent, string label, float yOffset,
            float min, float max, float defaultVal, out Slider slider, out TMP_Text valueLabel)
        {
            var row = CreatePanel($"Row_{label}", parent, Palette.Clear,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, yOffset), new Vector2(-56f, 54f));
            row.GetComponent<Image>().raycastTarget = false;

            var lbl = CreateText("Label", row.transform, label, 19, FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Left);
            SetRect(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(0.75f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, 24f));

            valueLabel = CreateText("Value", row.transform, max > 1.5f ? $"{defaultVal:F1}x" : "", 18, FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Right);
            SetRect(valueLabel.rectTransform, new Vector2(0.75f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 24f));

            var sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            var srt = sliderGo.AddComponent<RectTransform>();
            SetRect(srt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(0f, 24f));

            var bg = CreatePanel("Background", sliderGo.transform, Palette.DarkBelt,
                new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            var fart = fillArea.AddComponent<RectTransform>();
            SetRect(fart, new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-12f, 0f));

            var fill = CreatePanel("Fill", fillArea.transform, Palette.BronzeGold,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var handleArea = new GameObject("HandleSlideArea");
            handleArea.transform.SetParent(sliderGo.transform, false);
            var hart = handleArea.AddComponent<RectTransform>();
            SetRect(hart, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-16f, 0f));

            var handle = CreatePanel("Handle", handleArea.transform, Palette.TextPrimary,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 0f));

            slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = defaultVal;

            return row;
        }

        private static Toggle BuildToggleRow(Transform parent, string label, float yOffset)
        {
            var row = CreatePanel($"Toggle_{label}", parent, Palette.ObsidianCard,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, yOffset), new Vector2(-56f, 44f));

            var box = CreatePanel("Box", row.transform, Palette.DarkBelt,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(12f, 0f), new Vector2(26f, 26f));
            AddOutline(box, Palette.BronzeBorder, 1.5f);

            var check = CreatePanel("Checkmark", box.transform, Palette.Affordable,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, -8f));

            var lbl = CreateText("Label", row.transform, label, 18, FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Left);
            SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f),
                new Vector2(48f, 0f), new Vector2(-56f, 0f));

            var toggle = row.AddComponent<Toggle>();
            toggle.targetGraphic = box.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggle.isOn = false;
            return toggle;
        }

        private static void MoveOverlayAbove(Transform canvasTransform, string childName)
        {
            var t = canvasTransform.Find(childName);
            if (t != null) t.SetAsLastSibling();
        }

        private static Sprite GetOrCreateWhiteSprite()
        {
            const string spritePath = "Assets/Settings/UI_SolidWhite.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (existing != null) return existing;

            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Palette.PureWhite;
            tex.SetPixels(cols);
            tex.Apply();
            System.IO.File.WriteAllBytes(spritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(spritePath, ImportAssetOptions.ForceUpdate);

            var ti = AssetImporter.GetAtPath(spritePath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        }
    }
}
