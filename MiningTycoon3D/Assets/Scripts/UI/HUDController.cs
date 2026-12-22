using System.Collections;
using System.Collections.Generic;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeepCore.UI
{
    /// <summary>
    /// 'The Forge' Obsidian+Bronze Gameplay HUD controller:
    /// Top Scrolling Compass + Waypoint Distance, Zone-Entry Banner, Left Quest Checklist w/ strikethrough,
    /// Rarity Loot Toast Feed, Keybind Strip + [Q] Dash Cooldown, Crosshair, Backpack, Hotbar [1-3], & Collapse Timer.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Top Left — Status")]
        [SerializeField] private TMP_Text cashText;
        [SerializeField] private TMP_Text forgeEssenceText;
        [SerializeField] private TMP_Text depthPillText;
        [SerializeField] private TMP_Text prestigeBadgeText;

        [Header("Top Right — Guidance")]
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private TMP_Text controlsHintText;

        [Header("Center — Reticle & Targeting")]
        [SerializeField] private Image crosshairImage;
        [SerializeField] private GameObject oreTargetRoot;
        [SerializeField] private TMP_Text oreNameText;
        [SerializeField] private Image oreHpFill;
        [SerializeField] private TMP_Text lockReasonText;
        [SerializeField] private TMP_Text interactPromptText;
        [SerializeField] private TMP_Text statusAlertText;

        [Header("Bottom Left — Backpack")]
        [SerializeField] private Image backpackFillImage;
        [SerializeField] private TMP_Text backpackCountText;
        [SerializeField] private Transform backpackGroupWrapper;

        [Header("Bottom Center — Hotbar [1-3]")]
        [SerializeField] private Image[] hotbarSlotFrames = new Image[3];
        [SerializeField] private TMP_Text dynamiteCountText;
        [SerializeField] private TMP_Text pickaxeTierText;

        [Header("Overlays & Milestone")]
        [SerializeField] private Image fadeOverlay;
        [SerializeField] private Image milestoneFlashImage;
        [SerializeField] private GameObject milestoneBannerRoot;
        [SerializeField] private TMP_Text milestoneBannerText;

        [Header("V2 — Collapse Timer, Health, Recall & Build Toolbar (Optional Auto-Built)")]
        [SerializeField] private GameObject collapseTimerRoot;
        [SerializeField] private TMP_Text collapseTimerText;
        [SerializeField] private GameObject healthBarRoot;
        [SerializeField] private Image healthFillImage;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private GameObject recallChannelRoot;
        [SerializeField] private Image recallFillImage;
        [SerializeField] private GameObject buildToolbarRoot;
        [SerializeField] private GameObject buildInfoRoot;
        [SerializeField] private TMP_Text buildInfoText;
        [SerializeField] private Image[] buildSlotFrames = new Image[9];
        [SerializeField] private TMP_Text[] buildSlotLabels = new TMP_Text[9];
        [SerializeField] private GameObject hotbarGroupRoot;

        [Header("V3.1 — Boss HP Bar")]
        [SerializeField] private GameObject bossBarRoot;
        [SerializeField] private TMP_Text bossNameText;
        [SerializeField] private Image bossHpFill;
        [SerializeField] private TMP_Text bossSubText;

        [Header("V3 — The Forge Compass, Zone Banner, Quest Checklist, Loot Toasts & Dash")]
        [SerializeField] private GameObject compassRoot;
        [SerializeField] private RectTransform compassViewport;
        [SerializeField] private RectTransform compassWaypointIcon;
        [SerializeField] private TMP_Text compassDistanceText;
        [SerializeField] private GameObject zoneBannerRoot;
        [SerializeField] private CanvasGroup zoneBannerGroup;
        [SerializeField] private TMP_Text zoneBannerTitleText;
        [SerializeField] private TMP_Text zoneBannerSubText;
        [SerializeField] private GameObject questChecklistRoot;
        [SerializeField] private TMP_Text questChecklistText;
        [SerializeField] private Transform lootToastContainer;
        [SerializeField] private GameObject keybindStripRoot;
        [SerializeField] private Image dashCooldownFill;
        [SerializeField] private TMP_Text dashStatusText;

        private readonly List<RectTransform> _compassCardinalRects = new List<RectTransform>();
        private readonly float[] _compassCardinalAngles = { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f };
        private readonly string[] _compassCardinalLabels = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        private string _currentZoneId = "";
        private Coroutine _zoneBannerRoutine;

        private int _displayedCash;
        private float _displayedBackpackFill;
        private string _lastTargetOreName;
        private float _fullHpHideTimer;
        private bool _inBuildMode;
        private static Sprite _sharedWhiteSprite;
        private Coroutine _cashTween;
        private Coroutine _backpackTween;
        private Coroutine _backpackPunchRoutine;
        private Coroutine _alertRoutine;
        private Coroutine _milestoneRoutine;
        private Transform _camTransform;

        // HCI Additions: [F1] Help Overlay + Auto-Save Feedback Pill
        private GameObject _helpModalRoot;
        private GameObject _saveToastRoot;
        private TMP_Text _saveToastText;
        private CanvasGroup _saveToastCg;
        private Coroutine _saveToastRoutine;
        public bool IsHelpOpen => _helpModalRoot != null && _helpModalRoot.activeSelf;
        public int LastHelpClosedFrame { get; private set; } = -1;

        private void Awake()
        {
            Instance = this;
            if (Camera.main != null) _camTransform = Camera.main.transform;
            if (milestoneBannerRoot != null) milestoneBannerRoot.SetActive(false);
            if (milestoneFlashImage != null) milestoneFlashImage.color = Palette.Clear;
            if (oreTargetRoot != null) oreTargetRoot.SetActive(false);
            if (statusAlertText != null) statusAlertText.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            var gm = GameManager.EnsureExists();
            gm.OnCashChanged += HandleCashChanged;
            gm.OnForgeEssenceChanged += HandleForgeEssenceChanged;
            gm.OnBackpackChanged += HandleBackpackChanged;
            gm.OnPlayerHealthChanged += HandlePlayerHealthChanged;
            gm.OnUpgradesChanged += HandleUpgradesChanged;
            gm.OnObjectiveChanged += HandleObjectiveChanged;
            gm.OnMilestone += HandleMilestone;
            gm.OnStatusAlert += HandleStatusAlert;
            gm.OnGameSaved += HandleGameSaved;

            var qm = QuestManager.EnsureExists();
            qm.OnQuestUpdated += RefreshQuestChecklist;
        }

        private void OnDisable()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnCashChanged -= HandleCashChanged;
                gm.OnForgeEssenceChanged -= HandleForgeEssenceChanged;
                gm.OnBackpackChanged -= HandleBackpackChanged;
                gm.OnPlayerHealthChanged -= HandlePlayerHealthChanged;
                gm.OnUpgradesChanged -= HandleUpgradesChanged;
                gm.OnObjectiveChanged -= HandleObjectiveChanged;
                gm.OnMilestone -= HandleMilestone;
                gm.OnStatusAlert -= HandleStatusAlert;
                gm.OnGameSaved -= HandleGameSaved;
            }
            if (QuestManager.Instance != null)
                QuestManager.Instance.OnQuestUpdated -= RefreshQuestChecklist;
        }

        private void Start()
        {
            var gm = GameManager.EnsureExists();
            EnsureV2HudWidgets();
            EnsureV3HudWidgets();
            EnsureV31HudWidgets();
            EnsureHciHudWidgets();
            _displayedCash = gm.Cash;
            if (cashText != null) cashText.text = $"${_displayedCash:N0}";
            HandleForgeEssenceChanged(gm.ForgeEssence);
            UpdateDepthPill();
            HandleBackpackChanged(gm.BackpackCount, gm.BackpackCapacity);
            HandlePlayerHealthChanged(gm.PlayerHealth, GameManager.MaxPlayerHealth);
            HandleUpgradesChanged();
            HandleObjectiveChanged(gm.GetCurrentObjective());
            RefreshQuestChecklist();
            SetSelectedHotbarSlot(1);
            UpdateZoneTracking(triggerBanner: true);

            if (fadeOverlay != null)
            {
                fadeOverlay.gameObject.SetActive(true);
                fadeOverlay.color = Palette.ScrimSolid;
                StartCoroutine(FadeInRoutine(0.3f));
            }
        }

        private void Update()
        {
            if (GameInput.WasHelpPressed())
                ToggleHelpOverlay();
            else if (IsHelpOpen && GameInput.WasPausePressed())
                CloseHelpOverlay();

            if (SceneManager.GetActiveScene().name == GameManager.SceneDeepCoreOpenWorld)
            {
                UpdateDepthPill();
                UpdateZoneTracking(triggerBanner: true);
            }

            UpdateCompass();
            UpdateDashIndicator();

            if (_fullHpHideTimer > 0f && healthBarRoot != null && healthBarRoot.activeSelf)
            {
                _fullHpHideTimer -= Time.unscaledDeltaTime;
                if (_fullHpHideTimer <= 0f && GameManager.Instance != null && GameManager.Instance.PlayerHealth >= GameManager.MaxPlayerHealth)
                    healthBarRoot.SetActive(false);
            }
        }

        public void SetSelectedHotbarSlot(int slot)
        {
            for (int i = 0; i < hotbarSlotFrames.Length; i++)
            {
                if (hotbarSlotFrames[i] == null) continue;
                bool active = (i + 1) == slot;
                hotbarSlotFrames[i].color = active ? Palette.BronzeGold : Palette.ObsidianCard;
            }
        }

        public void SetTargetInfo(
            bool hasOre,
            string oreName,
            float hpRatio,
            bool isLocked,
            string lockReason,
            string interactPrompt)
        {
            if (oreTargetRoot != null)
                oreTargetRoot.SetActive(hasOre);

            if (hasOre)
            {
                if (oreNameText != null) oreNameText.text = oreName;
                if (oreHpFill != null)
                {
                    float targetFill = Mathf.Clamp01(hpRatio);
                    if (_lastTargetOreName != oreName)
                        oreHpFill.fillAmount = targetFill;
                    else
                        oreHpFill.fillAmount = Mathf.Lerp(oreHpFill.fillAmount, targetFill, Mathf.Clamp01(Time.unscaledDeltaTime * 22f));
                    oreHpFill.color = isLocked ? Palette.Unaffordable : Palette.Affordable;
                }
                _lastTargetOreName = oreName;
                if (lockReasonText != null)
                {
                    lockReasonText.gameObject.SetActive(isLocked);
                    lockReasonText.text = isLocked ? $"\u2715 {lockReason}" : "";
                    lockReasonText.color = Palette.Unaffordable;
                }
            }
            else
            {
                _lastTargetOreName = null;
            }

            if (crosshairImage != null)
            {
                if (hasOre && isLocked) crosshairImage.color = Palette.Unaffordable;
                else if (hasOre || !string.IsNullOrEmpty(interactPrompt)) crosshairImage.color = Palette.Affordable;
                else crosshairImage.color = Palette.PureWhite;
            }

            if (interactPromptText != null && !_inBuildMode)
            {
                bool showPrompt = !string.IsNullOrEmpty(interactPrompt);
                interactPromptText.gameObject.SetActive(showPrompt);
                if (showPrompt) interactPromptText.text = interactPrompt;
            }
        }

        public void SetCollapseTimer(float secondsRemaining, bool visible, bool isWarning)
        {
            if (collapseTimerRoot == null) return;
            collapseTimerRoot.SetActive(visible);
            if (!visible || collapseTimerText == null) return;

            int totalSecs = Mathf.Max(0, Mathf.CeilToInt(secondsRemaining));
            int mins = totalSecs / 60;
            int secs = totalSecs % 60;
            collapseTimerText.text = isWarning
                ? $"COLLAPSE IN {mins:D2}:{secs:D2}  ([H] RECALL)"
                : $"MINE RESET: {mins:D2}:{secs:D2}";
            collapseTimerText.color = isWarning
                ? (secs % 2 == 0 ? Palette.Unaffordable : Palette.Amber)
                : Palette.TextPrimary;
        }

        public void SetRecallProgress(float normalized, bool visible)
        {
            if (recallChannelRoot == null) return;
            recallChannelRoot.SetActive(visible);
            if (visible && recallFillImage != null)
                recallFillImage.fillAmount = Mathf.Clamp01(normalized);
        }

        public void SetBuildModeState(bool active, BuildableMachineType selected, bool demolishMode, string hoverPrompt)
        {
            _inBuildMode = active;
            if (buildToolbarRoot != null) buildToolbarRoot.SetActive(active);
            if (buildInfoRoot != null) buildInfoRoot.SetActive(active);
            if (hotbarGroupRoot != null) hotbarGroupRoot.SetActive(!active);
            if (keybindStripRoot != null) keybindStripRoot.SetActive(!active);

            if (active)
            {
                if (oreTargetRoot != null) oreTargetRoot.SetActive(false);
                if (interactPromptText != null)
                {
                    bool show = !string.IsNullOrEmpty(hoverPrompt);
                    interactPromptText.gameObject.SetActive(show);
                    if (show) interactPromptText.text = hoverPrompt;
                }

                if (buildInfoText != null)
                    buildInfoText.text = GetBuildMachineDescription(selected, demolishMode);

                var gm = GameManager.Instance;
                int cash = gm != null ? gm.Cash : 0;
                int essence = gm != null ? gm.ForgeEssence : 0;
                string[] shortTags = { "Washer", "Smelter", "Press", "Infuser", "Dupe", "Turbo", "Drill", "Core [WIN]" };
                string[] effectTags = { "\u00D71.2", "\u00D71.35", "\u00D71.5", "\u00D71.6", "1\u21922", "+4s", "Early", "WIN" };
                bool cb = gm != null && gm.ColorblindMode;
                for (int i = 0; i < 8 && i < buildSlotFrames.Length; i++)
                {
                    var spec = FactoryCatalog.GetByIndex(i);
                    int mCost = gm != null ? gm.GetScaledMachineCost(spec.Type) : spec.Cost;
                    int mEss = gm != null ? gm.GetScaledMachineEssenceCost(spec.Type) : spec.EssenceCost;
                    bool isSel = !demolishMode && spec.Type == selected;
                    bool afford = cash >= mCost && essence >= mEss;
                    if (buildSlotFrames[i] != null)
                        buildSlotFrames[i].color = isSel ? Palette.Amber : (afford ? Palette.CardBorder : Palette.Unaffordable);
                    if (buildSlotLabels[i] != null)
                    {
                        string priceStr = mCost >= 1000 ? $"${(mCost / 1000f):0.#}k" : $"${mCost}";
                        string essStr = mEss > 0 ? $"+{mEss}\u2726" : effectTags[i];
                        string cbMark = cb ? (afford ? "\u2713 " : "\u2715 ") : "";
                        buildSlotLabels[i].text = $"{cbMark}[{i + 1}] {shortTags[i]}\n{priceStr} {essStr}";
                        buildSlotLabels[i].color = afford ? Palette.TextPrimary : Palette.TextMuted;
                    }
                }

                if (buildSlotFrames.Length > 8 && buildSlotFrames[8] != null)
                    buildSlotFrames[8].color = demolishMode ? Palette.Unaffordable : Palette.CardBorder;
                if (buildSlotLabels.Length > 8 && buildSlotLabels[8] != null)
                    buildSlotLabels[8].color = demolishMode ? Palette.Unaffordable : Palette.TextPrimary;
            }
            else if (interactPromptText != null)
            {
                interactPromptText.gameObject.SetActive(false);
            }
        }

        private static string GetBuildMachineDescription(BuildableMachineType selected, bool demolishMode)
        {
            string gold = ColorUtility.ToHtmlStringRGB(Palette.BronzeBright);
            string muted = ColorUtility.ToHtmlStringRGB(Palette.TextMuted);
            if (demolishMode)
                return $"<color=#{gold}><b>[X] DEMOLISH MODE</b></color> — Click any built machine to remove it for a 100% Cash + Essence refund. <color=#{muted}>([1-8] Select  |  [B] Exit)</color>";

            var gm = GameManager.Instance;
            int c(BuildableMachineType t) => gm != null ? gm.GetScaledMachineCost(t) : FactoryCatalog.GetCost(t);
            int e(BuildableMachineType t) => gm != null ? gm.GetScaledMachineEssenceCost(t) : FactoryCatalog.GetSpec(t).EssenceCost;

            switch (selected)
            {
                case BuildableMachineType.OreWasher:
                    return $"<color=#{gold}><b>[1] ORE WASHER (${c(selected):N0})</b></color> — Stage 1: Cleans Raw Ore (x1.2) & prevents the -30% Slag penalty in Smelter. <color=#{muted}>([Click] Place  |  [B] Exit)</color>";
                case BuildableMachineType.BlastSmelter:
                    return $"<color=#{gold}><b>[2] BLAST SMELTER (${c(selected):N0})</b></color> — Stage 2: Smelts ore (x1.35 washed / x0.95 raw) & sets 8.0s HeatTimer for Forge Press.";
                case BuildableMachineType.ForgePress:
                    return $"<color=#{gold}><b>[3] HYDRAULIC FORGE PRESS (${c(selected):N0})</b></color> — Stage 3: Stamps HOT Molten Ingot into Forged Blank (x1.5). Requires HeatTimer > 0!";
                case BuildableMachineType.CryoRuneInfuser:
                    return $"<color=#{gold}><b>[4] CRYO-RUNE INFUSER (${c(selected):N0})</b></color> — Stage 4: Quenches Forged Blank (x1.6) + awards +1 Forge Essence on Rare+ ores.";
                case BuildableMachineType.QuantumDuplicator:
                    return $"<color=#{gold}><b>[5] QUANTUM DUPLICATOR (${c(selected):N0})</b></color> — Stage 5: Physically clones 1 -> 2 chunks along the belt (max 1x per ore).";
                case BuildableMachineType.TurboRoller:
                    return $"<color=#{gold}><b>[6] TURBO ROLLER (${c(selected):N0})</b></color> — Utility: Speeds belt 1.6x + adds +4.0s Heat so molten ingots survive U-turns before Press.";
                case BuildableMachineType.BiomeAutoMiner:
                    return $"<color=#{gold}><b>[7] EARLY AUTO-MINER (${c(selected):N0})</b></color> — West Side Socket: Passively drills Early-Zone ore (Tin/Copper/Iron) every 4.0s.";
                case BuildableMachineType.CoreExtractor:
                    return $"<color=#{gold}><b>[8] CORE EXTRACTOR (${c(selected):N0} + {e(selected)} Essence)</b></color> — VICTORY MACHINE: Build on any main socket to unlock Core Sanctuary!";
                default:
                    return $"<color=#{gold}><b>BUILD MODE</b></color> — Press [1-8] to pick a Staged Forge machine, [X] to Demolish (100% refund), [B] to exit.";
            }
        }

        private void HandlePlayerHealthChanged(float current, float max)
        {
            if (healthBarRoot == null) return;
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 1f;
            bool damaged = current < max - 0.1f;
            if (damaged)
            {
                healthBarRoot.SetActive(true);
                _fullHpHideTimer = 0f;
            }
            else if (healthBarRoot.activeSelf)
            {
                _fullHpHideTimer = 1.6f;
            }

            if (healthFillImage != null)
            {
                healthFillImage.fillAmount = ratio;
                healthFillImage.color = ratio > 0.5f ? Palette.HealthFull : (ratio > 0.25f ? Palette.HealthMid : Palette.HealthLow);
            }
            if (healthText != null)
                healthText.text = $"HP {Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        public IEnumerator FadeInRoutine(float duration = 0.3f)
        {
            if (fadeOverlay == null) yield break;
            fadeOverlay.gameObject.SetActive(true);
            yield return Ease.Tween(duration, t =>
            {
                if (fadeOverlay != null)
                    fadeOverlay.color = Palette.WithAlpha(Palette.ScrimSolid, 1f - t);
            }, Ease.OutCubic, true);
            if (fadeOverlay != null) fadeOverlay.gameObject.SetActive(false);
        }

        public IEnumerator FadeOutRoutine(float duration = 0.3f)
        {
            if (fadeOverlay == null) yield break;
            fadeOverlay.gameObject.SetActive(true);
            yield return Ease.Tween(duration, t =>
            {
                if (fadeOverlay != null)
                    fadeOverlay.color = Palette.WithAlpha(Palette.ScrimSolid, t);
            }, Ease.OutCubic, true);
        }

        public void SpawnFloatingCash(Vector3 worldPos, int amount)
        {
            SpawnFloatingText(worldPos, $"+${amount:N0}", Palette.Affordable, 3.2f);
        }

        public void SpawnFloatingText(Vector3 worldPos, string text, Color color, float fontSize = 2.6f)
        {
            var go = new GameObject("FloatingWorldText");
            go.transform.position = worldPos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.color = color;
            var rt = go.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(6f, 1.5f);
            OreCatalog.ApplyWorldOutline(tmp, 0.11f);
            tmp.ForceMeshUpdate();
            StartCoroutine(AnimateFloatingTextRoutine(go.transform, tmp, color));
        }

        private IEnumerator AnimateFloatingTextRoutine(Transform popup, TMP_Text tmp, Color baseColor)
        {
            Vector3 startPos = popup.position;
            Vector3 endPos = startPos + Vector3.up * 1.15f;

            yield return Ease.Tween(1.25f, t =>
            {
                if (popup == null) return;
                popup.position = Vector3.Lerp(startPos, endPos, t);
                float popScale = t < 0.2f ? Ease.OutBack(t / 0.2f) : 1f;
                popup.localScale = Vector3.one * Mathf.Max(0.6f, popScale);
                if (_camTransform == null && Camera.main != null) _camTransform = Camera.main.transform;
                if (_camTransform != null)
                {
                    Vector3 lookDir = popup.position - _camTransform.position;
                    lookDir.y = 0f;
                    if (lookDir.sqrMagnitude > 0.001f)
                        popup.rotation = Quaternion.LookRotation(lookDir);
                }
                if (tmp != null)
                {
                    float alpha = t < 0.65f ? 1f : 1f - Mathf.InverseLerp(0.65f, 1f, t);
                    tmp.color = Palette.WithAlpha(baseColor, alpha);
                }
            }, Ease.OutCubic, false);

            if (popup != null) Destroy(popup.gameObject);
        }

        private void HandleForgeEssenceChanged(int essence)
        {
            if (forgeEssenceText != null)
                forgeEssenceText.text = $"\u2726 {essence} ESSENCE";
        }

        public void SetBossBar(bool visible, string bossName, float hpRatio, string subText, bool isIce = false)
        {
            EnsureV31HudWidgets();
            if (bossBarRoot == null) return;
            bossBarRoot.SetActive(visible);
            if (!visible) return;

            if (bossNameText != null) bossNameText.text = bossName.ToUpperInvariant();
            if (bossSubText != null) bossSubText.text = subText;
            if (bossHpFill != null)
            {
                bossHpFill.fillAmount = Mathf.Clamp01(hpRatio);
                bossHpFill.color = isIce ? Palette.BossBarIce : Palette.BossBarMagma;
            }
        }

        private void HandleCashChanged(int newCash)
        {
            if (_cashTween != null) StopCoroutine(_cashTween);
            int startCash = _displayedCash;
            _cashTween = StartCoroutine(Ease.Tween(0.35f, t =>
            {
                _displayedCash = Mathf.RoundToInt(Mathf.Lerp(startCash, newCash, t));
                if (cashText != null) cashText.text = $"${_displayedCash:N0}";
            }, Ease.OutCubic, true));
        }

        private void HandleBackpackChanged(int count, int capacity)
        {
            float targetFill = capacity > 0 ? Mathf.Clamp01(count / (float)capacity) : 0f;
            bool isFull = count >= capacity;
            bool isNearFull = targetFill >= 0.8f;

            if (backpackCountText != null)
                backpackCountText.text = isFull ? $"{count}/{capacity} FULL!" : $"{count}/{capacity}";

            if (backpackFillImage != null)
            {
                backpackFillImage.color = isFull ? Palette.Unaffordable : (isNearFull ? Palette.Amber : Palette.Cobalt);
                if (_backpackTween != null) StopCoroutine(_backpackTween);
                float startFill = _displayedBackpackFill;
                _backpackTween = StartCoroutine(Ease.Tween(0.28f, t =>
                {
                    _displayedBackpackFill = Mathf.Lerp(startFill, targetFill, t);
                    if (backpackFillImage != null) backpackFillImage.fillAmount = _displayedBackpackFill;
                }, Ease.OutCubic, true));
            }

            if (isFull && backpackGroupWrapper != null)
            {
                if (_backpackPunchRoutine != null) StopCoroutine(_backpackPunchRoutine);
                backpackGroupWrapper.localScale = Vector3.one;
                _backpackPunchRoutine = StartCoroutine(Ease.PunchScale(backpackGroupWrapper, Vector3.one, 1.12f, 0.2f, true));
            }
        }

        private void HandleUpgradesChanged()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (dynamiteCountText != null) dynamiteCountText.text = $"x{gm.DynamiteCount}";
            if (pickaxeTierText != null) pickaxeTierText.text = $"T{gm.PickaxeTier}";
            if (prestigeBadgeText != null)
            {
                prestigeBadgeText.gameObject.SetActive(gm.PrestigeCount > 0);
                if (gm.PrestigeCount > 0)
                    prestigeBadgeText.text = $"Prestige {gm.PrestigeCount} (+{gm.PrestigeCount * 25}%)";
            }
            RefreshQuestChecklist();
        }

        private void HandleObjectiveChanged(string obj)
        {
            if (objectiveText != null) objectiveText.text = obj;
        }

        private void HandleStatusAlert(string msg)
        {
            if (statusAlertText == null) return;
            if (_alertRoutine != null) StopCoroutine(_alertRoutine);
            _alertRoutine = StartCoroutine(StatusAlertRoutine(msg));
        }

        private IEnumerator StatusAlertRoutine(string msg)
        {
            statusAlertText.gameObject.SetActive(true);
            statusAlertText.text = msg;
            statusAlertText.color = Palette.Warning;
            yield return new WaitForSecondsRealtime(2.4f);
            if (statusAlertText != null) statusAlertText.gameObject.SetActive(false);
        }

        private void HandleMilestone(string title)
        {
            if (_milestoneRoutine != null) StopCoroutine(_milestoneRoutine);
            _milestoneRoutine = StartCoroutine(MilestoneRoutine(title));
        }

        private IEnumerator MilestoneRoutine(string title)
        {
            if (milestoneFlashImage != null)
            {
                yield return Ease.Tween(0.12f, t =>
                {
                    if (milestoneFlashImage != null)
                        milestoneFlashImage.color = Palette.WithAlpha(Palette.Amber, 0.35f * (1f - t));
                }, Ease.OutCubic, true);
                if (milestoneFlashImage != null) milestoneFlashImage.color = Palette.Clear;
            }

            if (milestoneBannerRoot != null && milestoneBannerText != null)
            {
                milestoneBannerText.text = title;
                milestoneBannerRoot.SetActive(true);
                Transform bannerT = milestoneBannerRoot.transform;
                yield return Ease.Tween(0.32f, t =>
                {
                    if (bannerT != null) bannerT.localScale = Vector3.LerpUnclamped(Vector3.zero, Vector3.one, t);
                }, Ease.OutBack, true);

                yield return new WaitForSecondsRealtime(1.25f);

                yield return Ease.Tween(0.2f, t =>
                {
                    if (bannerT != null) bannerT.localScale = Vector3.Lerp(Vector3.one, Vector3.zero, t);
                }, Ease.OutCubic, true);
                milestoneBannerRoot.SetActive(false);
                bannerT.localScale = Vector3.one;
            }
        }

        private void UpdateDepthPill()
        {
            if (depthPillText == null) return;
            string scene = SceneManager.GetActiveScene().name;
            if (scene == GameManager.SceneDeepCoreOpenWorld)
            {
                if (_camTransform == null && Camera.main != null) _camTransform = Camera.main.transform;
                Vector3 pos = _camTransform != null ? _camTransform.position : Vector3.zero;
                if (pos.y >= -5f) depthPillText.text = "LAYER 0: SURFACE VALLEY";
                else if (pos.y >= -24f) depthPillText.text = "LAYER 1: RUINED QUARRY";
                else if (pos.y >= -42f && pos.x >= 94f) depthPillText.text = "LAYER 2B: FROSTSPIRE VAULT";
                else if (pos.y >= -42f) depthPillText.text = "LAYER 2: CRYSTAL CAVERN";
                else depthPillText.text = "LAYER 3: ABYSSAL CALDERA";
                return;
            }

            depthPillText.text = scene switch
            {
                GameManager.SceneTrainingOutpost => "TRAINING OUTPOST",
                GameManager.SceneCoreSanctuaryVictory => "CORE SANCTUARY HALL",
                GameManager.SceneSurfaceQuarry => "DEPTH 1: SURFACE QUARRY",
                GameManager.SceneCrystalCavern => "DEPTH 2: CRYSTAL CAVERN",
                GameManager.SceneAbyssalCore => "DEPTH 3: ABYSSAL CORE",
                _ => "DEEPCORE TYCOON"
            };
        }

        private void EnsureV2HudWidgets()
        {
            Transform hudParent = transform.Find("HUDRoot") ?? transform;
            if (hotbarGroupRoot == null)
            {
                var hb = hudParent.Find("HotbarGroup");
                if (hb != null) hotbarGroupRoot = hb.gameObject;
            }

            if (collapseTimerRoot == null)
            {
                collapseTimerRoot = CreateHudBox("CollapseTimerPill", hudParent, Palette.ObsidianBg,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -88f), new Vector2(280f, 32f));
                CornerBracketFrame.Attach(collapseTimerRoot, Palette.BronzeBorder, 8f, 1.5f);
                collapseTimerText = CreateHudText("CollapseTimerText", collapseTimerRoot.transform,
                    "MINE RESET: 05:00", 16, FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Center);
                collapseTimerRoot.SetActive(false);
            }

            if (healthBarRoot == null)
            {
                healthBarRoot = CreateHudBox("PlayerHealthGroup", hudParent, Palette.PillBackdrop,
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(28f, 118f), new Vector2(320f, 42f));
                var bg = CreateHudBox("HpBg", healthBarRoot.transform, Palette.DarkBelt,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(14f, 0f), new Vector2(180f, 16f));
                var fill = CreateHudBox("HpFill", bg.transform, Palette.HealthFull,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                healthFillImage = fill.GetComponent<Image>();
                healthFillImage.sprite = GetWhiteSprite();
                healthFillImage.type = Image.Type.Filled;
                healthFillImage.fillMethod = Image.FillMethod.Horizontal;
                healthFillImage.fillAmount = 1f;

                healthText = CreateHudText("HpText", healthBarRoot.transform, "HP 100/100", 17,
                    FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Right);
                var rt = healthText.rectTransform;
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-12f, 0f);
                rt.sizeDelta = new Vector2(115f, 0f);
                healthBarRoot.SetActive(false);
            }

            if (recallChannelRoot == null)
            {
                recallChannelRoot = CreateHudBox("RecallChannelBar", hudParent, Palette.PillBackdrop,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 112f), new Vector2(340f, 46f));
                var lbl = CreateHudText("RecallLabel", recallChannelRoot.transform, "RECALLING TO BASE [H]...", 16,
                    FontStyles.Bold, Palette.Cobalt, TextAlignmentOptions.Top);
                lbl.rectTransform.anchoredPosition = new Vector2(0f, -4f);
                var bg = CreateHudBox("RecallBg", recallChannelRoot.transform, Palette.DarkBelt,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 8f), new Vector2(308f, 12f));
                var fill = CreateHudBox("RecallFill", bg.transform, Palette.Cobalt,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                recallFillImage = fill.GetComponent<Image>();
                recallFillImage.sprite = GetWhiteSprite();
                recallFillImage.type = Image.Type.Filled;
                recallFillImage.fillMethod = Image.FillMethod.Horizontal;
                recallFillImage.fillAmount = 0f;
                recallChannelRoot.SetActive(false);
            }

            if (buildToolbarRoot == null)
            {
                buildToolbarRoot = CreateHudBox("BuildToolbar", hudParent, Palette.ObsidianBg,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 18f), new Vector2(1056f, 80f));
                CornerBracketFrame.Attach(buildToolbarRoot, Palette.BronzeGold, 12f, 2f);

                buildSlotFrames = new Image[9];
                buildSlotLabels = new TMP_Text[9];
                string[] labels =
                {
                    "[1] Washer\n$400 \u00D71.2",
                    "[2] Smelter\n$850 \u00D71.35",
                    "[3] Press\n$1.6k \u00D71.5",
                    "[4] Infuser\n$3.2k \u00D71.6",
                    "[5] Dupe\n$5.5k 1\u21922",
                    "[6] Turbo\n$750 +4s",
                    "[7] Drill\n$4.5k Early",
                    "[8] Core [WIN]\n$35k + 5\u2726",
                    "[X] Demolish\n100% Refund"
                };

                for (int i = 0; i < 9; i++)
                {
                    float x = (i - 4) * 115f;
                    var frame = CreateHudBox($"BuildSlot_{i + 1}", buildToolbarRoot.transform, Palette.CardBorder,
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(x, 0f), new Vector2(109f, 64f));
                    buildSlotFrames[i] = frame.GetComponent<Image>();

                    var inner = CreateHudBox("Inner", frame.transform, Palette.ObsidianCard,
                        Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-6f, -6f));
                    buildSlotLabels[i] = CreateHudText("Lbl", inner.transform, labels[i], 12.5f,
                        FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Center);
                }

                buildToolbarRoot.SetActive(false);
            }

            if (buildInfoRoot == null)
            {
                buildInfoRoot = CreateHudBox("BuildInfoTooltip", hudParent, Palette.ObsidianBg,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 106f), new Vector2(880f, 44f));
                CornerBracketFrame.Attach(buildInfoRoot, Palette.BronzeBorder, 8f, 1.5f);
                buildInfoText = CreateHudText("BuildInfoText", buildInfoRoot.transform, "", 13.5f,
                    FontStyles.Normal, Palette.TextPrimary, TextAlignmentOptions.Center);
                var rt = buildInfoText.rectTransform;
                rt.offsetMin = new Vector2(14f, 4f);
                rt.offsetMax = new Vector2(-14f, -4f);
                buildInfoRoot.SetActive(false);
            }
        }

        // --- V3 'The Forge' HUD Widgets & Runtime Updaters ---
        public void ShowLootToast(OreType oreType, int count = 1)
        {
            EnsureV3HudWidgets();
            if (lootToastContainer == null) return;

            OreRarity rarity = OreCatalog.GetRarity(oreType);
            Color rarityCol = OreCatalog.GetRarityColor(rarity);
            float mult = OreCatalog.GetValueMultiplier(oreType);
            string rarityLabel = OreCatalog.GetRarityLabel(rarity);
            string glyph = (GameManager.Instance != null && GameManager.Instance.ColorblindMode)
                ? $"{OreCatalog.GetRarityGlyph(rarity)} "
                : "";

            var toast = CreateHudBox($"LootToast_{oreType}", lootToastContainer, Palette.ObsidianCard,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0.5f),
                Vector2.zero, new Vector2(360f, 42f));
            var cg = toast.AddComponent<CanvasGroup>();
            CornerBracketFrame.Attach(toast, rarityCol, 8f, 1.5f);

            var stripe = CreateHudBox("RarityStripe", toast.transform, rarityCol,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(2f, 0f), new Vector2(5f, -8f));

            var txt = CreateHudText("ToastLabel", toast.transform,
                $"{glyph}+{count} {oreType}  [{rarityLabel} {mult:0.#}x]", 16,
                FontStyles.Bold, rarityCol, TextAlignmentOptions.Left);
            var trt = txt.rectTransform;
            trt.offsetMin = new Vector2(16f, 2f);
            trt.offsetMax = new Vector2(-12f, -2f);
            txt.textWrappingMode = TextWrappingModes.NoWrap;

            if (lootToastContainer.childCount > 4)
            {
                var oldest = lootToastContainer.GetChild(0);
                if (oldest != null && oldest.gameObject != toast)
                    Destroy(oldest.gameObject);
            }

            StartCoroutine(AnimateLootToastRoutine(toast, cg));
        }

        public void TriggerZoneBanner(string zoneTitle, string subtitle)
        {
            EnsureV3HudWidgets();
            if (zoneBannerRoot == null) return;
            if (_zoneBannerRoutine != null) StopCoroutine(_zoneBannerRoutine);
            _zoneBannerRoutine = StartCoroutine(ZoneBannerRoutine(zoneTitle, subtitle));
        }

        private void RefreshQuestChecklist()
        {
            var qm = QuestManager.Instance;
            string rich = qm != null ? qm.GetQuestChecklistRichText() : "";
            bool show = qm != null && !qm.IsQuestsSuppressed && !string.IsNullOrEmpty(rich);
            if (questChecklistRoot != null)
                questChecklistRoot.SetActive(show);
            if (questChecklistText != null)
                questChecklistText.text = show ? rich : "";
        }

        private void UpdateZoneTracking(bool triggerBanner)
        {
            string scene = SceneManager.GetActiveScene().name;
            string zoneId;
            string zoneTitle;
            string sub;

            if (scene == GameManager.SceneDeepCoreOpenWorld)
            {
                if (_camTransform == null && Camera.main != null) _camTransform = Camera.main.transform;
                Vector3 pos = _camTransform != null ? _camTransform.position : Vector3.zero;
                if (pos.y >= -5f)
                {
                    zoneId = "OpenWorld_Surface";
                    zoneTitle = "SURFACE VALLEY";
                    sub = "Staged Forge base, Foreman Moro & sunlit quarry";
                }
                else if (pos.y >= -24f)
                {
                    zoneId = "OpenWorld_Upper";
                    zoneTitle = "RUINED QUARRY SHAFT";
                    sub = "Iron boulders & descending mineway";
                    GameManager.Instance?.UnlockZone(1);
                }
                else if (pos.y >= -42f && pos.x >= 94f)
                {
                    zoneId = "OpenWorld_Frostspire";
                    zoneTitle = "FROSTSPIRE VAULT";
                    sub = "Frozen Lake Boss Arena & Fallen Forge Altar";
                    GameManager.Instance?.UnlockZone(2);
                }
                else if (pos.y >= -42f)
                {
                    zoneId = "OpenWorld_Crystal";
                    zoneTitle = "CRYSTAL CAVERN";
                    sub = "Footsteps echo — glowing veins & Crawlers lurk";
                    GameManager.Instance?.UnlockZone(2);
                }
                else
                {
                    zoneId = "OpenWorld_Abyss";
                    zoneTitle = "ABYSSAL MAGMA CALDERA";
                    sub = "Basalt bridges, Lava Moat & Caldera Forge Queen";
                    GameManager.Instance?.UnlockZone(3);
                }
            }
            else if (scene == GameManager.SceneTrainingOutpost)
            {
                zoneId = "TrainingOutpost";
                zoneTitle = "TRAINING OUTPOST";
                sub = "Foreman Moro's forge & starter quarry";
            }
            else if (scene == GameManager.SceneCrystalCavern)
            {
                zoneId = "CrystalCavern";
                zoneTitle = "CRYSTAL CAVERN";
                sub = "Bioluminescent shafts & hidden vaults";
            }
            else if (scene == GameManager.SceneAbyssalCore)
            {
                zoneId = "AbyssalCore";
                zoneTitle = "ABYSSAL CORE";
                sub = "Superheated bedrock & Core Extractor site";
            }
            else
            {
                return;
            }

            if (zoneId == _currentZoneId) return;
            _currentZoneId = zoneId;
            QuestManager.Instance?.RecordZoneEntered(zoneTitle);
            if (triggerBanner)
                TriggerZoneBanner(zoneTitle, sub);
        }

        private void UpdateCompass()
        {
            if (compassRoot == null || !compassRoot.activeInHierarchy) return;
            if (_camTransform == null && Camera.main != null) _camTransform = Camera.main.transform;
            if (_camTransform == null) return;

            float camYaw = _camTransform.eulerAngles.y;
            const float pxPerDeg = 3.1f;

            for (int i = 0; i < _compassCardinalRects.Count && i < _compassCardinalAngles.Length; i++)
            {
                var rt = _compassCardinalRects[i];
                if (rt == null) continue;
                float delta = Mathf.DeltaAngle(camYaw, _compassCardinalAngles[i]);
                bool visible = Mathf.Abs(delta) <= 78f;
                if (rt.gameObject.activeSelf != visible)
                    rt.gameObject.SetActive(visible);
                if (visible)
                    rt.anchoredPosition = new Vector2(delta * pxPerDeg, 0f);
            }

            var qm = QuestManager.Instance;
            if (qm != null && qm.HasWaypoint)
            {
                Vector3 flat = qm.CurrentWaypointPosition - _camTransform.position;
                flat.y = 0f;
                float dist = qm.GetLiveRouteDistance(_camTransform.position);
                if (compassWaypointIcon != null)
                {
                    compassWaypointIcon.gameObject.SetActive(true);
                    float targetYaw = flat.sqrMagnitude > 0.01f ? Quaternion.LookRotation(flat).eulerAngles.y : camYaw;
                    float delta = Mathf.DeltaAngle(camYaw, targetYaw);
                    compassWaypointIcon.anchoredPosition = new Vector2(Mathf.Clamp(delta * pxPerDeg, -206f, 206f), 0f);
                }
                if (compassDistanceText != null)
                    compassDistanceText.text = $"{Mathf.RoundToInt(dist)}m \u2014 {qm.CurrentWaypointLabel}";
            }
            else
            {
                if (compassWaypointIcon != null) compassWaypointIcon.gameObject.SetActive(false);
                if (compassDistanceText != null)
                    compassDistanceText.text = depthPillText != null ? depthPillText.text : "DEEPCORE";
            }
        }

        private void UpdateDashIndicator()
        {
            var fps = PlayerFPSController.Instance;
            if (fps == null) return;
            float cd = fps.DashCooldownNormalized;
            if (dashCooldownFill != null)
            {
                dashCooldownFill.fillAmount = 1f - cd;
                dashCooldownFill.color = cd <= 0.01f
                    ? Palette.WithAlpha(Palette.BronzeGold, 0.28f)
                    : Palette.WithAlpha(Palette.Locked, 0.30f);
            }
            if (dashStatusText != null)
            {
                dashStatusText.text = cd <= 0.01f ? "[Q] DASH READY" : $"[Q] DASH {(cd * 1.8f):F1}s";
                dashStatusText.color = cd <= 0.01f ? Palette.BronzeBright : Palette.TextMuted;
            }
        }

        private IEnumerator ZoneBannerRoutine(string title, string sub)
        {
            if (zoneBannerTitleText != null) zoneBannerTitleText.text = $"\u2666 {title} \u2666";
            if (zoneBannerSubText != null) zoneBannerSubText.text = sub;
            zoneBannerRoot.SetActive(true);

            yield return Ease.Tween(0.35f, t =>
            {
                if (zoneBannerGroup != null) zoneBannerGroup.alpha = t;
            }, Ease.OutCubic, true);

            yield return new WaitForSecondsRealtime(1.85f);

            yield return Ease.Tween(0.45f, t =>
            {
                if (zoneBannerGroup != null) zoneBannerGroup.alpha = 1f - t;
            }, Ease.OutCubic, true);

            if (zoneBannerRoot != null) zoneBannerRoot.SetActive(false);
        }

        private IEnumerator AnimateLootToastRoutine(GameObject toast, CanvasGroup cg)
        {
            if (toast == null) yield break;
            if (cg != null) cg.alpha = 0f;
            yield return Ease.Tween(0.18f, t =>
            {
                if (cg != null) cg.alpha = t;
            }, Ease.OutCubic, true);

            yield return new WaitForSecondsRealtime(2.0f);

            yield return Ease.Tween(0.30f, t =>
            {
                if (cg != null) cg.alpha = 1f - t;
            }, Ease.OutCubic, true);

            if (toast != null) Destroy(toast);
        }

        private void EnsureV3HudWidgets()
        {
            Transform hudParent = transform.Find("HUDRoot") ?? transform;

            // Ensure cardinal rects if pre-built in prefab
            if (compassViewport != null && _compassCardinalRects.Count == 0)
            {
                for (int i = 0; i < _compassCardinalLabels.Length; i++)
                {
                    var found = compassViewport.Find($"Cardinal_{_compassCardinalLabels[i]}");
                    if (found != null) _compassCardinalRects.Add(found as RectTransform);
                }
            }

            if (compassRoot == null)
            {
                compassRoot = CreateHudBox("CompassRoot", hudParent, Palette.ObsidianBg,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -18f), new Vector2(460f, 58f));
                CornerBracketFrame.Attach(compassRoot, Palette.BronzeGold, 10f, 2f);

                var vpGo = new GameObject("CompassViewport", typeof(RectTransform));
                vpGo.transform.SetParent(compassRoot.transform, false);
                compassViewport = vpGo.GetComponent<RectTransform>();
                compassViewport.anchorMin = new Vector2(0f, 1f);
                compassViewport.anchorMax = new Vector2(1f, 1f);
                compassViewport.pivot = new Vector2(0.5f, 1f);
                compassViewport.anchoredPosition = new Vector2(0f, -4f);
                compassViewport.sizeDelta = new Vector2(-24f, 28f);
                vpGo.AddComponent<RectMask2D>();

                _compassCardinalRects.Clear();
                for (int i = 0; i < _compassCardinalLabels.Length; i++)
                {
                    bool major = i % 2 == 0;
                    var lbl = CreateHudText($"Cardinal_{_compassCardinalLabels[i]}", compassViewport, _compassCardinalLabels[i],
                        major ? 18f : 14f, FontStyles.Bold, major ? Palette.TextPrimary : Palette.TextMuted, TextAlignmentOptions.Center);
                    var lrt = lbl.rectTransform;
                    lrt.anchorMin = new Vector2(0.5f, 0.5f);
                    lrt.anchorMax = new Vector2(0.5f, 0.5f);
                    lrt.pivot = new Vector2(0.5f, 0.5f);
                    lrt.sizeDelta = new Vector2(44f, 26f);
                    _compassCardinalRects.Add(lrt);
                }

                var wpGo = CreateHudText("CompassWaypoint", compassViewport, "\u25C6", 18f,
                    FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Center);
                compassWaypointIcon = wpGo.rectTransform;
                compassWaypointIcon.anchorMin = new Vector2(0.5f, 0.5f);
                compassWaypointIcon.anchorMax = new Vector2(0.5f, 0.5f);
                compassWaypointIcon.pivot = new Vector2(0.5f, 0.5f);
                compassWaypointIcon.sizeDelta = new Vector2(28f, 26f);

                var centerTick = CreateHudText("CenterArrow", compassRoot.transform, "\u2191", 13f,
                    FontStyles.Bold, Palette.BronzeGold, TextAlignmentOptions.Center);
                var ctrt = centerTick.rectTransform;
                ctrt.anchorMin = new Vector2(0.5f, 0f);
                ctrt.anchorMax = new Vector2(0.5f, 0f);
                ctrt.pivot = new Vector2(0.5f, 0f);
                ctrt.anchoredPosition = new Vector2(0f, 16f);
                ctrt.sizeDelta = new Vector2(24f, 16f);

                compassDistanceText = CreateHudText("CompassDistance", compassRoot.transform, "Surface Valley", 14f,
                    FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Center);
                var drt = compassDistanceText.rectTransform;
                drt.anchorMin = new Vector2(0f, 0f);
                drt.anchorMax = new Vector2(1f, 0f);
                drt.pivot = new Vector2(0.5f, 0f);
                drt.anchoredPosition = new Vector2(0f, 2f);
                drt.sizeDelta = new Vector2(-16f, 20f);
            }

            if (zoneBannerRoot == null)
            {
                zoneBannerRoot = CreateHudBox("ZoneBannerRoot", hudParent, Palette.ObsidianDim,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -134f), new Vector2(540f, 76f));
                zoneBannerGroup = zoneBannerRoot.AddComponent<CanvasGroup>();
                CornerBracketFrame.Attach(zoneBannerRoot, Palette.BronzeGold, 12f, 2f);

                zoneBannerTitleText = CreateHudText("ZoneTitle", zoneBannerRoot.transform, "\u2666 SURFACE VALLEY \u2666", 24f,
                    FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Top);
                zoneBannerTitleText.rectTransform.anchoredPosition = new Vector2(0f, -8f);

                zoneBannerSubText = CreateHudText("ZoneSub", zoneBannerRoot.transform, "Refinery base & quarry", 15f,
                    FontStyles.Normal, Palette.TextMuted, TextAlignmentOptions.Bottom);
                zoneBannerSubText.rectTransform.anchoredPosition = new Vector2(0f, 10f);

                zoneBannerRoot.SetActive(false);
            }

            if (questChecklistRoot == null)
            {
                questChecklistRoot = CreateHudBox("QuestChecklistRoot", hudParent, Palette.ObsidianDim,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(28f, -150f), new Vector2(360f, 210f));
                CornerBracketFrame.Attach(questChecklistRoot, Palette.BronzeGold, 10f, 1.5f);

                questChecklistText = CreateHudText("QuestChecklistText", questChecklistRoot.transform,
                    "", 16f, FontStyles.Normal, Palette.TextPrimary, TextAlignmentOptions.TopLeft);
                var qrt = questChecklistText.rectTransform;
                qrt.offsetMin = new Vector2(14f, 10f);
                qrt.offsetMax = new Vector2(-14f, -10f);
                questChecklistText.richText = true;
            }

            if (lootToastContainer == null)
            {
                var ltc = new GameObject("LootToastContainer", typeof(RectTransform));
                ltc.transform.SetParent(hudParent, false);
                var lrt = ltc.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(1f, 0f);
                lrt.anchorMax = new Vector2(1f, 0f);
                lrt.pivot = new Vector2(1f, 0f);
                lrt.anchoredPosition = new Vector2(-28f, 128f);
                lrt.sizeDelta = new Vector2(370f, 210f);
                var vlg = ltc.AddComponent<VerticalLayoutGroup>();
                vlg.childAlignment = TextAnchor.LowerRight;
                vlg.spacing = 6f;
                vlg.childControlWidth = false;
                vlg.childControlHeight = false;
                lootToastContainer = ltc.transform;
            }

            if (keybindStripRoot == null)
            {
                keybindStripRoot = CreateHudBox("KeybindStripRoot", hudParent, Palette.ObsidianBg,
                    new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-28f, 24f), new Vector2(590f, 40f));
                CornerBracketFrame.Attach(keybindStripRoot, Palette.BronzeBorder, 8f, 1.5f);
                var kbTxt = CreateHudText("KeybindText", keybindStripRoot.transform,
                    "[LMB] Combo   [Q] Dash   [E] Interact   [B] Build   [H] Recall   [Tab] Shop   [F1] Help", 13.5f,
                    FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Center);
                kbTxt.textWrappingMode = TextWrappingModes.NoWrap;

                var dashPill = CreateHudBox("DashCooldownPill", hudParent, Palette.ObsidianBg,
                    new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-28f, 70f), new Vector2(170f, 34f));
                CornerBracketFrame.Attach(dashPill, Palette.BronzeGold, 8f, 1.5f);

                var fillGo = CreateHudBox("DashFill", dashPill.transform, Palette.BronzeGold,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-6f, -6f));
                dashCooldownFill = fillGo.GetComponent<Image>();
                dashCooldownFill.sprite = GetWhiteSprite();
                dashCooldownFill.type = Image.Type.Filled;
                dashCooldownFill.fillMethod = Image.FillMethod.Horizontal;
                dashCooldownFill.color = Palette.WithAlpha(Palette.BronzeGold, 0.25f);

                dashStatusText = CreateHudText("DashStatusText", dashPill.transform, "[Q] DASH READY", 14f,
                    FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Center);
            }
        }

        private void EnsureV31HudWidgets()
        {
            Transform hudParent = transform.Find("HUDRoot") ?? transform;

            if (forgeEssenceText == null)
            {
                var topLeft = hudParent.Find("TopLeftPanel");
                if (topLeft != null)
                {
                    forgeEssenceText = CreateHudText("ForgeEssenceText", topLeft, "\u2726 0 ESSENCE", 16f,
                        FontStyles.Bold, Palette.EssenceViolet, TextAlignmentOptions.Right);
                    var ert = forgeEssenceText.rectTransform;
                    ert.anchorMin = new Vector2(0.45f, 1f);
                    ert.anchorMax = new Vector2(1f, 1f);
                    ert.pivot = new Vector2(1f, 1f);
                    ert.anchoredPosition = new Vector2(-14f, -14f);
                    ert.sizeDelta = new Vector2(0f, 28f);
                }
            }

            if (bossBarRoot == null)
            {
                bossBarRoot = CreateHudBox("BossBarRoot", hudParent, Palette.ObsidianModal,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -124f), new Vector2(540f, 64f));
                CornerBracketFrame.Attach(bossBarRoot, Palette.BossBarMagma, 10f, 2f);

                bossNameText = CreateHudText("BossNameText", bossBarRoot.transform, "BOSS", 17f,
                    FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Top);
                bossNameText.rectTransform.anchoredPosition = new Vector2(0f, -5f);

                var bg = CreateHudBox("BossHpBg", bossBarRoot.transform, Palette.DarkBelt,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -1f), new Vector2(490f, 14f));
                var fill = CreateHudBox("BossHpFill", bg.transform, Palette.BossBarMagma,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                bossHpFill = fill.GetComponent<Image>();
                bossHpFill.sprite = GetWhiteSprite();
                bossHpFill.type = Image.Type.Filled;
                bossHpFill.fillMethod = Image.FillMethod.Horizontal;
                bossHpFill.fillAmount = 1f;

                bossSubText = CreateHudText("BossSubText", bossBarRoot.transform, "", 13f,
                    FontStyles.Bold, Palette.TextMuted, TextAlignmentOptions.Bottom);
                bossSubText.rectTransform.anchoredPosition = new Vector2(0f, 4f);

                bossBarRoot.SetActive(false);
            }
        }

        private void EnsureHciHudWidgets()
        {
            Transform hudParent = transform.Find("HUDRoot") ?? transform;

            if (_saveToastRoot == null)
            {
                _saveToastRoot = RuntimeUIHelper.CreateBox("AutoSaveToast", hudParent, Palette.ObsidianBg,
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(28f, 170f), new Vector2(275f, 34f));
                CornerBracketFrame.Attach(_saveToastRoot, Palette.Affordable, 8f, 1.5f);
                _saveToastCg = _saveToastRoot.AddComponent<CanvasGroup>();
                _saveToastText = RuntimeUIHelper.CreateText("SaveToastText", _saveToastRoot.transform,
                    "\u2713 SAVED (SLOT 1)", 14, FontStyles.Bold, Palette.Affordable, TextAlignmentOptions.Center);
                _saveToastRoot.SetActive(false);
            }

            if (_helpModalRoot == null)
            {
                _helpModalRoot = RuntimeUIHelper.CreateBox("HelpModalOverlay", transform, Palette.Scrim,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

                var panel = RuntimeUIHelper.CreateBox("HelpModalPanel", _helpModalRoot.transform, Palette.ObsidianModal,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(780f, 610f));
                CornerBracketFrame.Attach(panel, Palette.GlacialIce, 16f, 2f);

                var hTitle = RuntimeUIHelper.CreateText("HelpTitle", panel.transform,
                    "\u2726 DEEPCORE CONTROLS & GAME GUIDE [F1]", 26, FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Left);
                hTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
                hTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
                hTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
                hTitle.rectTransform.anchoredPosition = new Vector2(0f, -20f);
                hTitle.rectTransform.sizeDelta = new Vector2(-56f, 38f);

                var closeBtn = RuntimeUIHelper.CreateButton("CloseHelpBtn", panel.transform, "CLOSE [ESC]", 16,
                    Palette.BronzeGold, Palette.DarkInk,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-24f, -20f), new Vector2(148f, 38f));
                closeBtn.onClick.AddListener(CloseHelpOverlay);

                var hBody = RuntimeUIHelper.CreateText("HelpBody", panel.transform,
                    RuntimeUIHelper.GetFullGuideRichText(), 15.5f, FontStyles.Normal, Palette.TextPrimary, TextAlignmentOptions.TopLeft);
                hBody.rectTransform.offsetMin = new Vector2(30f, 26f);
                hBody.rectTransform.offsetMax = new Vector2(-30f, -74f);

                _helpModalRoot.SetActive(false);
            }
        }

        public void ToggleHelpOverlay()
        {
            EnsureHciHudWidgets();
            if (IsHelpOpen) CloseHelpOverlay();
            else OpenHelpOverlay();
        }

        public void OpenHelpOverlay()
        {
            EnsureHciHudWidgets();
            if (_helpModalRoot == null) return;
            ProceduralAudioManager.Instance?.PlayUIClick();
            _helpModalRoot.transform.SetAsLastSibling();
            _helpModalRoot.SetActive(true);
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
                GameManager.Instance.SetModalOverlayOpen(true);
        }

        public void CloseHelpOverlay()
        {
            if (_helpModalRoot == null || !_helpModalRoot.activeSelf) return;
            ProceduralAudioManager.Instance?.PlayUIClick();
            _helpModalRoot.SetActive(false);
            LastHelpClosedFrame = Time.frameCount;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
                GameManager.Instance.SetModalOverlayOpen(false);
        }

        private void HandleGameSaved(int slot, string timestamp)
        {
            EnsureHciHudWidgets();
            if (_saveToastRoot == null || !gameObject.activeInHierarchy) return;
            if (_saveToastText != null)
                _saveToastText.text = $"\u2713 SAVED  SLOT {slot}  \u2022  {(string.IsNullOrEmpty(timestamp) ? "NOW" : timestamp)}";
            if (_saveToastRoutine != null) StopCoroutine(_saveToastRoutine);
            _saveToastRoutine = StartCoroutine(SaveToastRoutine());
        }

        private IEnumerator SaveToastRoutine()
        {
            _saveToastRoot.SetActive(true);
            yield return Ease.Tween(0.18f, t =>
            {
                if (_saveToastCg != null) _saveToastCg.alpha = t;
            }, Ease.OutCubic, true);
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Ease.Tween(0.32f, t =>
            {
                if (_saveToastCg != null) _saveToastCg.alpha = 1f - t;
            }, Ease.Linear, true);
            if (_saveToastRoot != null) _saveToastRoot.SetActive(false);
        }

        private static GameObject CreateHudBox(string name, Transform parent, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static TMP_Text CreateHudText(string name, Transform parent, string text, float size,
            FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Sprite GetWhiteSprite()
        {
            if (_sharedWhiteSprite != null) return _sharedWhiteSprite;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color32 w = Palette.PureWhite;
            tex.SetPixels32(new[] { w, w, w, w });
            tex.Apply(false, true);
            _sharedWhiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
            return _sharedWhiteSprite;
        }
    }
}
