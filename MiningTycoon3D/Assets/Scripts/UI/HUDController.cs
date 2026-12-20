using System.Collections;
using DeepCore.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeepCore.UI
{
    /// <summary>
    /// Gameplay HUD controller: Cash count-up, Depth Pill, 1-line Objective Tracker,
    /// Dynamic Crosshair + Ore HP + Anti-Affordance Lock Banner, Animated Backpack Bar,
    /// 3-Slot Hotbar, Milestone Banner, 0.3s Scene Fade, and Floating +$ Popups.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Top Left — Status")]
        [SerializeField] private TMP_Text cashText;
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
        [SerializeField] private Image[] buildSlotFrames = new Image[7];
        [SerializeField] private TMP_Text[] buildSlotLabels = new TMP_Text[7];
        [SerializeField] private GameObject hotbarGroupRoot;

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
            gm.OnBackpackChanged += HandleBackpackChanged;
            gm.OnPlayerHealthChanged += HandlePlayerHealthChanged;
            gm.OnUpgradesChanged += HandleUpgradesChanged;
            gm.OnObjectiveChanged += HandleObjectiveChanged;
            gm.OnMilestone += HandleMilestone;
            gm.OnStatusAlert += HandleStatusAlert;
        }

        private void OnDisable()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.OnCashChanged -= HandleCashChanged;
            gm.OnBackpackChanged -= HandleBackpackChanged;
            gm.OnPlayerHealthChanged -= HandlePlayerHealthChanged;
            gm.OnUpgradesChanged -= HandleUpgradesChanged;
            gm.OnObjectiveChanged -= HandleObjectiveChanged;
            gm.OnMilestone -= HandleMilestone;
            gm.OnStatusAlert -= HandleStatusAlert;
        }

        private void Start()
        {
            var gm = GameManager.EnsureExists();
            EnsureV2HudWidgets();
            _displayedCash = gm.Cash;
            if (cashText != null) cashText.text = $"${_displayedCash:N0}";
            UpdateDepthPill();
            HandleBackpackChanged(gm.BackpackCount, gm.BackpackCapacity);
            HandlePlayerHealthChanged(gm.PlayerHealth, GameManager.MaxPlayerHealth);
            HandleUpgradesChanged();
            HandleObjectiveChanged(gm.GetCurrentObjective());
            SetSelectedHotbarSlot(1);

            if (fadeOverlay != null)
            {
                fadeOverlay.gameObject.SetActive(true);
                fadeOverlay.color = Palette.ScrimSolid;
                StartCoroutine(FadeInRoutine(0.3f));
            }
        }

        private void Update()
        {
            if (SceneManager.GetActiveScene().name == GameManager.SceneDeepCoreOpenWorld)
                UpdateDepthPill();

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
                hotbarSlotFrames[i].color = active ? Palette.Amber : Palette.CardBorder;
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
            if (hotbarGroupRoot != null) hotbarGroupRoot.SetActive(!active);

            if (active)
            {
                if (oreTargetRoot != null) oreTargetRoot.SetActive(false);
                if (interactPromptText != null)
                {
                    bool show = !string.IsNullOrEmpty(hoverPrompt);
                    interactPromptText.gameObject.SetActive(show);
                    if (show) interactPromptText.text = hoverPrompt;
                }

                int cash = GameManager.Instance != null ? GameManager.Instance.Cash : 0;
                for (int i = 0; i < 6; i++)
                {
                    var spec = FactoryCatalog.GetByIndex(i);
                    bool isSel = !demolishMode && spec.Type == selected;
                    if (buildSlotFrames[i] != null)
                        buildSlotFrames[i].color = isSel ? Palette.Amber : (cash >= spec.Cost ? Palette.CardBorder : Palette.Unaffordable);
                    if (buildSlotLabels[i] != null)
                        buildSlotLabels[i].color = cash >= spec.Cost ? Palette.TextPrimary : Palette.TextMuted;
                }

                if (buildSlotFrames[6] != null)
                    buildSlotFrames[6].color = demolishMode ? Palette.Unaffordable : Palette.CardBorder;
                if (buildSlotLabels[6] != null)
                    buildSlotLabels[6].color = demolishMode ? Palette.Unaffordable : Palette.TextPrimary;
            }
            else if (interactPromptText != null)
            {
                interactPromptText.gameObject.SetActive(false);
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
            var go = new GameObject("FloatingCashPopup");
            go.transform.position = worldPos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = $"+${amount:N0}";
            tmp.fontSize = 3.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Palette.Affordable;
            var rt = go.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(4f, 1.5f);
            OreCatalog.ApplyWorldOutline(tmp, 0.11f);
            tmp.ForceMeshUpdate();
            StartCoroutine(AnimateFloatingCashRoutine(go.transform, tmp));
        }

        private IEnumerator AnimateFloatingCashRoutine(Transform popup, TMP_Text tmp)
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
                    tmp.color = Palette.WithAlpha(Palette.Affordable, alpha);
                }
            }, Ease.OutCubic, false);

            if (popup != null) Destroy(popup.gameObject);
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
                float y = _camTransform != null ? _camTransform.position.y : 0f;
                if (y >= -5f) depthPillText.text = "DEPTH 1: SURFACE BASE & QUARRY";
                else if (y >= -32f) depthPillText.text = "DEPTH 2: CRYSTAL CAVERN";
                else depthPillText.text = "DEPTH 3: ABYSSAL MAGMA CORE";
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
                collapseTimerRoot = CreateHudBox("CollapseTimerPill", hudParent, Palette.PillBackdrop,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -24f), new Vector2(310f, 44f));
                collapseTimerText = CreateHudText("CollapseTimerText", collapseTimerRoot.transform,
                    "MINE RESET: 05:00", 19, FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Center);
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
                buildToolbarRoot = CreateHudBox("BuildToolbar", hudParent, Palette.PillBackdrop,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 20f), new Vector2(1060f, 84f));

                string[] labels =
                {
                    "[1] Cleaner\n$350 \u00D71.5",
                    "[2] Smelter\n$200 \u00D72.0",
                    "[3] Splitter\n$800 \u00D72.0",
                    "[4] Turbo\n$300 1.5\u00D7",
                    "[5] AutoMiner\n$2,200",
                    "[6] Core [WIN]\n$10,000",
                    "[X] Demolish\n100% Refund"
                };

                for (int i = 0; i < 7; i++)
                {
                    float x = (i - 3) * 148f;
                    var frame = CreateHudBox($"BuildSlot_{i + 1}", buildToolbarRoot.transform, Palette.CardBorder,
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(x, 0f), new Vector2(140f, 68f));
                    buildSlotFrames[i] = frame.GetComponent<Image>();

                    var inner = CreateHudBox("Inner", frame.transform, Palette.ScrimSolid,
                        Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-6f, -6f));
                    buildSlotLabels[i] = CreateHudText("Lbl", inner.transform, labels[i], 15,
                        FontStyles.Bold, Palette.TextPrimary, TextAlignmentOptions.Center);
                }

                buildToolbarRoot.SetActive(false);
            }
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
