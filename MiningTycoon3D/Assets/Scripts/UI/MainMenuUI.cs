using DeepCore.Audio;
using DeepCore.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeepCore.UI
{
    /// <summary>
    /// 01_MainMenu_Hub controller: live 3D quarry diorama orbit camera (5 deg/s),
    /// Play / Continue / Settings & Accessibility / Quit.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Diorama Camera Orbit")]
        [SerializeField] private Transform orbitCamera;
        [SerializeField] private Transform orbitPivot;
        [SerializeField] private float orbitDegreesPerSecond = 5f;
        [SerializeField] private float orbitDistance = 16f;
        [SerializeField] private float orbitHeight = 7.5f;

        [Header("Main Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button settingsToggleButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text prestigeNoteText;

        [Header("Settings Drawer")]
        [SerializeField] private GameObject settingsDrawerRoot;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TMP_Text sensitivityValueText;
        [SerializeField] private Slider musicVolSlider;
        [SerializeField] private Slider sfxVolSlider;
        [SerializeField] private Toggle colorblindToggle;
        [SerializeField] private Toggle reduceShakeToggle;

        private float _orbitAngle = 155f;
        private bool _suppressCallbacks;

        // HCI Runtime Enhancements (Save Slots Drawer, Confirm Modal, Help Drawer, Settings %/FOV/Reset)
        private TMP_Text _musicValueText;
        private TMP_Text _sfxValueText;
        private Slider _fovSlider;
        private TMP_Text _fovValueText;
        private GameObject _saveSlotsDrawerRoot;
        private readonly TMP_Text[] _slotTitleTexts = new TMP_Text[3];
        private readonly TMP_Text[] _slotMetaTexts = new TMP_Text[3];
        private readonly Button[] _slotPrimaryBtns = new Button[3];
        private readonly TMP_Text[] _slotPrimaryTexts = new TMP_Text[3];
        private readonly Button[] _slotOverwriteBtns = new Button[3];
        private readonly Button[] _slotDeleteBtns = new Button[3];
        private GameObject _helpDrawerRoot;
        private ConfirmModalDialog _confirmModal;

        private void Awake()
        {
            var gm = GameManager.EnsureExists();
            if (settingsDrawerRoot != null) settingsDrawerRoot.SetActive(false);

            if (playButton != null)
            {
                var lbl = playButton.GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.text = "SAVE SLOTS / NEW GAME";
                playButton.onClick.AddListener(() =>
                {
                    ProceduralAudioManager.Instance?.PlayUIClick();
                    ToggleSaveSlotsDrawer();
                });
            }

            if (continueButton != null)
            {
                var rt = continueButton.GetComponent<RectTransform>();
                if (rt != null) rt.sizeDelta = new Vector2(360f, 78f);
                var lbl = continueButton.GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.fontSize = 18f;
                RefreshContinueButton();
                continueButton.onClick.AddListener(() =>
                {
                    ProceduralAudioManager.Instance?.PlayUIClick();
                    gm.ContinueFromSave();
                });
            }

            if (settingsToggleButton != null && settingsDrawerRoot != null)
            {
                settingsToggleButton.onClick.AddListener(() =>
                {
                    ProceduralAudioManager.Instance?.PlayUIClick();
                    bool open = !settingsDrawerRoot.activeSelf;
                    CloseAllRightDrawers();
                    settingsDrawerRoot.SetActive(open);
                    if (open)
                    {
                        SyncSettingsUI();
                        StartCoroutine(Ease.Tween(0.22f, t =>
                        {
                            if (settingsDrawerRoot != null)
                                settingsDrawerRoot.transform.localScale = Vector3.LerpUnclamped(Vector3.one * 0.92f, Vector3.one, t);
                        }, Ease.OutBack, true));
                    }
                });
            }

            if (quitButton != null)
            {
                quitButton.onClick.AddListener(() =>
                {
                    ProceduralAudioManager.Instance?.PlayUIClick();
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                });
            }

            EnsureHciMenuWidgets();
            WireSettings();
            SyncSettingsUI();
            if (prestigeNoteText != null)
            {
                prestigeNoteText.gameObject.SetActive(gm.PrestigeCount > 0);
                if (gm.PrestigeCount > 0)
                    prestigeNoteText.text = $"Current Prestige Bonus: +{gm.PrestigeCount * 25}% Value";
            }
        }

        private void CloseAllRightDrawers()
        {
            if (settingsDrawerRoot != null) settingsDrawerRoot.SetActive(false);
            if (_saveSlotsDrawerRoot != null) _saveSlotsDrawerRoot.SetActive(false);
            if (_helpDrawerRoot != null) _helpDrawerRoot.SetActive(false);
        }

        private void RefreshContinueButton()
        {
            if (continueButton == null || GameManager.Instance == null) return;
            var gm = GameManager.Instance;
            bool hasSave = gm.HasAnySaveFile();
            continueButton.gameObject.SetActive(hasSave);
            if (!hasSave) return;

            int recent = gm.GetMostRecentSaveSlot();
            var sum = gm.GetSaveSlotSummary(recent);
            var lbl = continueButton.GetComponentInChildren<TMP_Text>();
            if (lbl != null)
            {
                string prestigeStr = sum.PrestigeCount > 0 ? $" · P{sum.PrestigeCount}" : "";
                lbl.text = $"<b>CONTINUE SAVE (SLOT {sum.SlotIndex})</b>\n" +
                           $"<size=13>${sum.Cash:N0} · T{sum.PickaxeTier} Pick{prestigeStr} · {sum.SceneDisplayName} · {sum.SavedTimestamp}</size>";
            }
        }

        private void ToggleSaveSlotsDrawer()
        {
            if (_saveSlotsDrawerRoot == null) return;
            bool open = !_saveSlotsDrawerRoot.activeSelf;
            CloseAllRightDrawers();
            _saveSlotsDrawerRoot.SetActive(open);
            if (open)
            {
                RefreshSaveSlotCards();
                StartCoroutine(Ease.Tween(0.22f, t =>
                {
                    if (_saveSlotsDrawerRoot != null)
                        _saveSlotsDrawerRoot.transform.localScale = Vector3.LerpUnclamped(Vector3.one * 0.92f, Vector3.one, t);
                }, Ease.OutBack, true));
            }
        }

        private void ToggleHelpDrawer()
        {
            if (_helpDrawerRoot == null) return;
            bool open = !_helpDrawerRoot.activeSelf;
            CloseAllRightDrawers();
            _helpDrawerRoot.SetActive(open);
            if (open)
            {
                StartCoroutine(Ease.Tween(0.22f, t =>
                {
                    if (_helpDrawerRoot != null)
                        _helpDrawerRoot.transform.localScale = Vector3.LerpUnclamped(Vector3.one * 0.92f, Vector3.one, t);
                }, Ease.OutBack, true));
            }
        }

        private void EnsureHciMenuWidgets()
        {
            Transform canvasT = transform;
            Transform scrim = playButton != null ? playButton.transform.parent : null;

            // 1) Compact Menu Help button alongside Settings & Quit
            if (scrim != null)
            {
                if (quitButton != null)
                {
                    var qrt = quitButton.GetComponent<RectTransform>();
                    if (qrt != null) qrt.anchoredPosition = new Vector2(48f, -604f);
                }
                var helpBtn = RuntimeUIHelper.CreateButton("HelpGuideButton", scrim, "CONTROLS & GAME GUIDE [F1]", 18,
                    Palette.ObsidianCard, Palette.GlacialIce,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(48f, -536f), new Vector2(360f, 52f), Palette.GlacialIce);
                helpBtn.onClick.AddListener(() =>
                {
                    ProceduralAudioManager.Instance?.PlayUIClick();
                    ToggleHelpDrawer();
                });
            }

            // 2) Enhance Settings Drawer (% values, FOV Slider, Reset Defaults)
            if (settingsDrawerRoot != null)
            {
                var drt = settingsDrawerRoot.GetComponent<RectTransform>();
                if (drt != null) drt.sizeDelta = new Vector2(560f, 650f);

                _musicValueText = settingsDrawerRoot.transform.Find("Row_Music Volume/Value")?.GetComponent<TMP_Text>();
                _sfxValueText = settingsDrawerRoot.transform.Find("Row_SFX Volume/Value")?.GetComponent<TMP_Text>();
                var oldGuide = settingsDrawerRoot.transform.Find("ControlsGuideText");
                if (oldGuide != null) oldGuide.gameObject.SetActive(false);

                _fovSlider = RuntimeUIHelper.CreateSliderRow(settingsDrawerRoot.transform, "Field of View (FOV)", -425f,
                    60f, 100f, 70f, out _fovValueText);
                _fovSlider.wholeNumbers = true;

                var resetBtn = RuntimeUIHelper.CreateButton("ResetDefaultsButton", settingsDrawerRoot.transform,
                    "RESET TO DEFAULTS", 17, Palette.ObsidianCard, Palette.Amber,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 34f), new Vector2(260f, 44f), Palette.Amber);
                resetBtn.onClick.AddListener(() =>
                {
                    ProceduralAudioManager.Instance?.PlayUIClick();
                    GameManager.Instance?.ResetSettingsToDefaults();
                    SyncSettingsUI();
                });
            }

            // 3) 3-Slot Save Manager Drawer
            _saveSlotsDrawerRoot = RuntimeUIHelper.CreateBox("SaveSlotsDrawer", canvasT, Palette.ObsidianModal,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(610f, 0f), new Vector2(610f, 620f));
            CornerBracketFrame.Attach(_saveSlotsDrawerRoot, Palette.BronzeGold, 14f, 2f);

            var sTitle = RuntimeUIHelper.CreateText("SlotsTitle", _saveSlotsDrawerRoot.transform,
                "\u2726 SELECT SAVE SLOT (3 SLOTS)", 26, FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Left);
            sTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            sTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            sTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            sTitle.rectTransform.anchoredPosition = new Vector2(0f, -22f);
            sTitle.rectTransform.sizeDelta = new Vector2(-56f, 38f);

            for (int i = 0; i < GameManager.MaxSaveSlots; i++)
            {
                int slotNum = i + 1;
                float y = -76f - i * 172f;
                var card = RuntimeUIHelper.CreateBox($"SlotCard_{slotNum}", _saveSlotsDrawerRoot.transform, Palette.ObsidianCard,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, y), new Vector2(-52f, 154f));
                CornerBracketFrame.Attach(card, Palette.BronzeBorder, 10f, 1.5f);

                _slotTitleTexts[i] = RuntimeUIHelper.CreateText("SlotHeader", card.transform, $"SLOT {slotNum}", 20,
                    FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.TopLeft);
                _slotTitleTexts[i].rectTransform.anchorMin = new Vector2(0f, 1f);
                _slotTitleTexts[i].rectTransform.anchorMax = new Vector2(1f, 1f);
                _slotTitleTexts[i].rectTransform.pivot = new Vector2(0.5f, 1f);
                _slotTitleTexts[i].rectTransform.anchoredPosition = new Vector2(0f, -12f);
                _slotTitleTexts[i].rectTransform.sizeDelta = new Vector2(-28f, 28f);

                _slotMetaTexts[i] = RuntimeUIHelper.CreateText("SlotMeta", card.transform, "", 15,
                    FontStyles.Normal, Palette.TextPrimary, TextAlignmentOptions.TopLeft);
                _slotMetaTexts[i].rectTransform.anchorMin = new Vector2(0f, 1f);
                _slotMetaTexts[i].rectTransform.anchorMax = new Vector2(1f, 1f);
                _slotMetaTexts[i].rectTransform.pivot = new Vector2(0.5f, 1f);
                _slotMetaTexts[i].rectTransform.anchoredPosition = new Vector2(0f, -44f);
                _slotMetaTexts[i].rectTransform.sizeDelta = new Vector2(-28f, 46f);

                _slotPrimaryBtns[i] = RuntimeUIHelper.CreateButton("PrimaryBtn", card.transform, "LOAD SAVE", 16,
                    Palette.Affordable, Palette.DarkInk,
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(14f, 14f), new Vector2(190f, 42f));
                _slotPrimaryTexts[i] = _slotPrimaryBtns[i].GetComponentInChildren<TMP_Text>();

                _slotOverwriteBtns[i] = RuntimeUIHelper.CreateButton("OverwriteBtn", card.transform, "NEW GAME", 15,
                    Palette.Amber, Palette.DarkInk,
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(216f, 14f), new Vector2(160f, 42f));

                _slotDeleteBtns[i] = RuntimeUIHelper.CreateButton("DeleteBtn", card.transform, "DELETE", 15,
                    Palette.Unaffordable, Palette.TextPrimary,
                    new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-14f, 14f), new Vector2(118f, 42f));

                _slotPrimaryBtns[i].onClick.AddListener(() => OnClickSlotPrimary(slotNum));
                _slotOverwriteBtns[i].onClick.AddListener(() => OnClickSlotOverwrite(slotNum));
                _slotDeleteBtns[i].onClick.AddListener(() => OnClickSlotDelete(slotNum));
            }
            _saveSlotsDrawerRoot.SetActive(false);

            // 4) Help & Controls Drawer
            _helpDrawerRoot = RuntimeUIHelper.CreateBox("HelpGuideDrawer", canvasT, Palette.ObsidianModal,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(610f, 0f), new Vector2(650f, 620f));
            CornerBracketFrame.Attach(_helpDrawerRoot, Palette.GlacialIce, 14f, 2f);
            var hTitle = RuntimeUIHelper.CreateText("HelpTitle", _helpDrawerRoot.transform,
                "\u2726 CONTROLS & GAME MECHANICS GUIDE", 24, FontStyles.Bold, Palette.BronzeBright, TextAlignmentOptions.Left);
            hTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            hTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            hTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            hTitle.rectTransform.anchoredPosition = new Vector2(0f, -20f);
            hTitle.rectTransform.sizeDelta = new Vector2(-56f, 36f);

            var hBody = RuntimeUIHelper.CreateText("HelpBody", _helpDrawerRoot.transform,
                RuntimeUIHelper.GetFullGuideRichText(), 15, FontStyles.Normal, Palette.TextPrimary, TextAlignmentOptions.TopLeft);
            hBody.rectTransform.offsetMin = new Vector2(28f, 24f);
            hBody.rectTransform.offsetMax = new Vector2(-28f, -68f);
            _helpDrawerRoot.SetActive(false);

            // 5) Confirmation Modal (Overwrite / Delete)
            _confirmModal = new ConfirmModalDialog(canvasT, "MenuConfirmModal");
        }

        private void RefreshSaveSlotCards()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            for (int i = 0; i < GameManager.MaxSaveSlots; i++)
            {
                var s = gm.GetSaveSlotSummary(i + 1);
                if (s.Exists)
                {
                    if (_slotTitleTexts[i] != null)
                        _slotTitleTexts[i].text = $"SLOT {s.SlotIndex}  \u2022  {s.SceneDisplayName}";
                    if (_slotMetaTexts[i] != null)
                    {
                        string timeStr = RuntimeUIHelper.FormatPlayTime(s.PlayTimeSeconds);
                        _slotMetaTexts[i].text =
                            $"Cash: ${s.Cash:N0}   |   Pickaxe: T{s.PickaxeTier}   |   Prestige: {s.PrestigeCount}\n" +
                            $"Saved: {s.SavedTimestamp}   |   Play Time: {timeStr}";
                    }
                    if (_slotPrimaryTexts[i] != null) _slotPrimaryTexts[i].text = "LOAD SAVE";
                    if (_slotPrimaryBtns[i] != null) _slotPrimaryBtns[i].GetComponent<Image>().color = Palette.Affordable;
                    if (_slotOverwriteBtns[i] != null) _slotOverwriteBtns[i].gameObject.SetActive(true);
                    if (_slotDeleteBtns[i] != null) _slotDeleteBtns[i].gameObject.SetActive(true);
                }
                else
                {
                    if (_slotTitleTexts[i] != null)
                        _slotTitleTexts[i].text = $"SLOT {s.SlotIndex}  \u2014  EMPTY";
                    if (_slotMetaTexts[i] != null)
                        _slotMetaTexts[i].text = "No save data in this slot. Click START NEW GAME to begin.";
                    if (_slotPrimaryTexts[i] != null) _slotPrimaryTexts[i].text = "START NEW GAME";
                    if (_slotPrimaryBtns[i] != null) _slotPrimaryBtns[i].GetComponent<Image>().color = Palette.BronzeGold;
                    if (_slotOverwriteBtns[i] != null) _slotOverwriteBtns[i].gameObject.SetActive(false);
                    if (_slotDeleteBtns[i] != null) _slotDeleteBtns[i].gameObject.SetActive(false);
                }
            }
        }

        private void OnClickSlotPrimary(int slot)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            ProceduralAudioManager.Instance?.PlayUIClick();
            if (gm.GetSaveSlotSummary(slot).Exists)
                gm.LoadSaveSlot(slot);
            else
                gm.StartNewGameInSlot(slot);
        }

        private void OnClickSlotOverwrite(int slot)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var s = gm.GetSaveSlotSummary(slot);
            ProceduralAudioManager.Instance?.PlayUIClick();
            if (!s.Exists)
            {
                gm.StartNewGameInSlot(slot);
                return;
            }
            _confirmModal?.Show(
                $"OVERWRITE SAVE SLOT {slot}?",
                $"Existing save in Slot {slot} ({s.SceneDisplayName}, ${s.Cash:N0}, T{s.PickaxeTier} Pickaxe, Prestige {s.PrestigeCount}) will be permanently replaced with a brand-new run.",
                "OVERWRITE & START",
                Palette.Unaffordable,
                () => gm.StartNewGameInSlot(slot));
        }

        private void OnClickSlotDelete(int slot)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var s = gm.GetSaveSlotSummary(slot);
            if (!s.Exists) return;
            ProceduralAudioManager.Instance?.PlayUIClick();
            _confirmModal?.Show(
                $"DELETE SAVE SLOT {slot}?",
                $"Permanently delete Slot {slot} (${s.Cash:N0}, T{s.PickaxeTier} Pickaxe, saved {s.SavedTimestamp})? This cannot be undone.",
                "DELETE SAVE",
                Palette.Unaffordable,
                () =>
                {
                    gm.DeleteSaveSlot(slot);
                    RefreshSaveSlotCards();
                    RefreshContinueButton();
                });
        }

        private void Update()
        {
            if (GameInput.WasHelpPressed())
                ToggleHelpDrawer();
            if (GameInput.WasPausePressed())
            {
                if (_confirmModal != null && _confirmModal.IsOpen) _confirmModal.Hide();
                else CloseAllRightDrawers();
            }

            if (orbitCamera == null) return;
            Vector3 center = orbitPivot != null ? orbitPivot.position : Vector3.zero;
            _orbitAngle += orbitDegreesPerSecond * Time.unscaledDeltaTime;
            float rad = _orbitAngle * Mathf.Deg2Rad;
            Vector3 pos = center + new Vector3(Mathf.Sin(rad) * orbitDistance, orbitHeight, Mathf.Cos(rad) * orbitDistance);
            orbitCamera.position = pos;
            orbitCamera.LookAt(center + Vector3.up * 1.5f);
        }

        private void WireSettings()
        {
            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = 0.2f;
                sensitivitySlider.maxValue = 3.0f;
                sensitivitySlider.onValueChanged.AddListener(_ => ApplySettings());
            }
            if (musicVolSlider != null)
            {
                musicVolSlider.minValue = 0f;
                musicVolSlider.maxValue = 1f;
                musicVolSlider.onValueChanged.AddListener(_ => ApplySettings());
            }
            if (sfxVolSlider != null)
            {
                sfxVolSlider.minValue = 0f;
                sfxVolSlider.maxValue = 1f;
                sfxVolSlider.onValueChanged.AddListener(_ => ApplySettings());
            }
            if (colorblindToggle != null)
                colorblindToggle.onValueChanged.AddListener(_ => ApplySettings());
            if (reduceShakeToggle != null)
                reduceShakeToggle.onValueChanged.AddListener(_ => ApplySettings());
            if (_fovSlider != null)
                _fovSlider.onValueChanged.AddListener(_ => ApplySettings());
        }

        private void SyncSettingsUI()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            _suppressCallbacks = true;
            if (sensitivitySlider != null) sensitivitySlider.value = gm.MouseSensitivity;
            if (sensitivityValueText != null) sensitivityValueText.text = $"{gm.MouseSensitivity:F1}x";
            if (musicVolSlider != null) musicVolSlider.value = gm.MusicVolume;
            if (_musicValueText != null) _musicValueText.text = $"{Mathf.RoundToInt(gm.MusicVolume * 100f)}%";
            if (sfxVolSlider != null) sfxVolSlider.value = gm.SFXVolume;
            if (_sfxValueText != null) _sfxValueText.text = $"{Mathf.RoundToInt(gm.SFXVolume * 100f)}%";
            if (colorblindToggle != null) colorblindToggle.isOn = gm.ColorblindMode;
            if (reduceShakeToggle != null) reduceShakeToggle.isOn = gm.ReduceScreenShake;
            if (_fovSlider != null) _fovSlider.value = gm.FieldOfView;
            if (_fovValueText != null) _fovValueText.text = $"{Mathf.RoundToInt(gm.FieldOfView)}\u00B0";
            _suppressCallbacks = false;
        }

        private void ApplySettings()
        {
            if (_suppressCallbacks || GameManager.Instance == null) return;
            float sens = sensitivitySlider != null ? sensitivitySlider.value : GameManager.Instance.MouseSensitivity;
            float music = musicVolSlider != null ? musicVolSlider.value : GameManager.Instance.MusicVolume;
            float sfx = sfxVolSlider != null ? sfxVolSlider.value : GameManager.Instance.SFXVolume;
            bool cb = colorblindToggle != null ? colorblindToggle.isOn : GameManager.Instance.ColorblindMode;
            bool shake = reduceShakeToggle != null ? reduceShakeToggle.isOn : GameManager.Instance.ReduceScreenShake;
            float fov = _fovSlider != null ? _fovSlider.value : GameManager.Instance.FieldOfView;

            if (sensitivityValueText != null) sensitivityValueText.text = $"{sens:F1}x";
            if (_musicValueText != null) _musicValueText.text = $"{Mathf.RoundToInt(music * 100f)}%";
            if (_sfxValueText != null) _sfxValueText.text = $"{Mathf.RoundToInt(sfx * 100f)}%";
            if (_fovValueText != null) _fovValueText.text = $"{Mathf.RoundToInt(fov)}\u00B0";
            GameManager.Instance.UpdateSettings(sens, music, sfx, cb, shake, fov);
        }
    }
}
