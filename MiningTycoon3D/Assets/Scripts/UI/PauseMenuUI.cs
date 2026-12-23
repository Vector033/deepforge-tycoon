using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.World;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeepCore.UI
{
    /// <summary>
    /// [Esc] Pause Menu with Settings (Sensitivity, MusicVol, SFXVol, Colorblind, Reduce Shake)
    /// and a collapsible "Grader Fast-Track" drawer for quick scene & economy evaluation.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [Header("Root & Main Actions")]
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private Transform panelScaleWrapper;
        [SerializeField] private UpgradeShopUI shopUI;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitButton;

        [Header("Settings Controls")]
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TMP_Text sensitivityValueText;
        [SerializeField] private Slider musicVolSlider;
        [SerializeField] private Slider sfxVolSlider;
        [SerializeField] private Toggle colorblindToggle;
        [SerializeField] private Toggle reduceShakeToggle;

        [Header("Tucked Grader Fast-Track Drawer")]
        [SerializeField] private Button toggleGraderDrawerButton;
        [SerializeField] private GameObject graderDrawerRoot;
        [SerializeField] private Button addCash1kButton;
        [SerializeField] private Button addCash10kButton;
        [SerializeField] private Button addEssence5Button;
        [SerializeField] private Button jumpScene1Button;
        [SerializeField] private Button jumpScene2Button;
        [SerializeField] private Button jumpScene3Button;
        [SerializeField] private Button jumpScene4Button;
        [SerializeField] private Button unlockAllGearButton;
        [SerializeField] private Button triggerCollapseButton;

        private bool _suppressCallbacks;
        private TMP_Text _pauseTitleText;
        private TMP_Text _saveFeedbackText;
        private TMP_Text _musicValueText;
        private TMP_Text _sfxValueText;
        private Slider _fovSlider;
        private TMP_Text _fovValueText;
        private ConfirmModalDialog _quitConfirmModal;

        public bool IsPaused => pauseRoot != null && pauseRoot.activeSelf;

        private void Awake()
        {
            if (pauseRoot != null) pauseRoot.SetActive(false);
            if (graderDrawerRoot != null) graderDrawerRoot.SetActive(false);

            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(ReturnToMainMenu);
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);

            if (toggleGraderDrawerButton != null && graderDrawerRoot != null)
            {
                toggleGraderDrawerButton.onClick.AddListener(() =>
                {
                    ProceduralAudioManager.Instance?.PlayUIClick();
                    bool nextOpen = !graderDrawerRoot.activeSelf;
                    graderDrawerRoot.SetActive(nextOpen);
                    Transform p = panelScaleWrapper != null ? panelScaleWrapper : (pauseRoot != null ? pauseRoot.transform.Find("PausePanel") : null);
                    var prt = p != null ? p.GetComponent<RectTransform>() : null;
                    if (prt != null) prt.sizeDelta = new Vector2(740f, nextOpen ? 865f : 770f);
                });
            }

            EnsureHciPauseControls();
            WireSettings();
            WireGraderFastTrack();
        }

        private void EnsureHciPauseControls()
        {
            Transform panel = panelScaleWrapper != null ? panelScaleWrapper : (pauseRoot != null ? pauseRoot.transform.Find("PausePanel") : null);
            if (panel == null) return;

            var prt = panel.GetComponent<RectTransform>();
            if (prt != null) prt.sizeDelta = new Vector2(740f, 770f);
            _pauseTitleText = panel.Find("PauseTitle")?.GetComponent<TMP_Text>();

            _musicValueText = panel.Find("Row_Music Volume/Value")?.GetComponent<TMP_Text>();
            _sfxValueText = panel.Find("Row_SFX Volume/Value")?.GetComponent<TMP_Text>();

            // FOV slider below Reduce Shake (-452) + Reset Defaults button (-514)
            _fovSlider = RuntimeUIHelper.CreateSliderRow(panel, "Field of View (FOV)", -452f, 60f, 100f, 70f, out _fovValueText);
            _fovSlider.wholeNumbers = true;

            var saveBtn = RuntimeUIHelper.CreateButton("ManualSaveButton", panel, "SAVE GAME", 16,
                Palette.Affordable, Palette.DarkInk,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-215f, -522f), new Vector2(200f, 44f));
            saveBtn.onClick.AddListener(() =>
            {
                var gm = GameManager.Instance;
                if (gm == null) return;
                ProceduralAudioManager.Instance?.PlayCashChime();
                gm.SaveGame();
                if (_saveFeedbackText != null)
                    _saveFeedbackText.text = $"\u2713 Saved Slot {gm.ActiveSaveSlot} ({System.DateTime.Now:HH:mm})";
            });

            var helpBtn = RuntimeUIHelper.CreateButton("PauseHelpButton", panel, "HELP [F1]", 16,
                Palette.ObsidianCard, Palette.GlacialIce,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -522f), new Vector2(200f, 44f), Palette.GlacialIce);
            helpBtn.onClick.AddListener(() =>
            {
                ProceduralAudioManager.Instance?.PlayUIClick();
                HUDController.Instance?.ToggleHelpOverlay();
            });

            var resetBtn = RuntimeUIHelper.CreateButton("PauseResetDefaultsButton", panel, "RESET DEFAULTS", 15,
                Palette.ObsidianCard, Palette.Amber,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(215f, -522f), new Vector2(200f, 44f), Palette.Amber);
            resetBtn.onClick.AddListener(() =>
            {
                ProceduralAudioManager.Instance?.PlayUIClick();
                GameManager.Instance?.ResetSettingsToDefaults();
                SyncControlsFromManager();
            });

            _saveFeedbackText = RuntimeUIHelper.CreateText("SaveFeedbackText", panel, "", 14,
                FontStyles.Bold, Palette.Affordable, TextAlignmentOptions.Center);
            _saveFeedbackText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _saveFeedbackText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _saveFeedbackText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _saveFeedbackText.rectTransform.anchoredPosition = new Vector2(0f, -572f);
            _saveFeedbackText.rectTransform.sizeDelta = new Vector2(-56f, 22f);

            if (toggleGraderDrawerButton != null)
            {
                var gbrt = toggleGraderDrawerButton.GetComponent<RectTransform>();
                if (gbrt != null) gbrt.anchoredPosition = new Vector2(0f, -604f);
            }
            if (graderDrawerRoot != null)
            {
                var gdrt = graderDrawerRoot.GetComponent<RectTransform>();
                if (gdrt != null) gdrt.anchoredPosition = new Vector2(0f, -654f);
            }

            if (pauseRoot != null)
                _quitConfirmModal = new ConfirmModalDialog(pauseRoot.transform, "PauseConfirmModal");
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState == GameState.Title || gm.CurrentState == GameState.Ended)
                return;

            if (shopUI != null && (shopUI.IsOpen || shopUI.LastClosedFrame == Time.frameCount))
                return;
            if (NPCDialogUI.Instance != null && (NPCDialogUI.Instance.IsOpen || NPCDialogUI.Instance.LastClosedFrame == Time.frameCount))
                return;
            if (HUDController.Instance != null && (HUDController.Instance.IsHelpOpen || HUDController.Instance.LastHelpClosedFrame == Time.frameCount))
                return;

            if (GameInput.WasPausePressed())
            {
                if (_quitConfirmModal != null && _quitConfirmModal.IsOpen)
                    _quitConfirmModal.Hide();
                else if (IsPaused) Resume();
                else Pause();
            }
        }

        public void Pause()
        {
            if (pauseRoot == null || GameManager.Instance == null) return;
            ProceduralAudioManager.Instance?.PlayUIClick();
            SyncControlsFromManager();
            pauseRoot.SetActive(true);
            GameManager.Instance.SetGameState(GameState.Paused);
            if (panelScaleWrapper != null)
            {
                StartCoroutine(Ease.Tween(0.22f, t =>
                {
                    if (panelScaleWrapper != null)
                        panelScaleWrapper.localScale = Vector3.LerpUnclamped(Vector3.one * 0.9f, Vector3.one, t);
                }, Ease.OutBack, true));
            }
        }

        public void Resume()
        {
            if (pauseRoot == null || GameManager.Instance == null) return;
            ProceduralAudioManager.Instance?.PlayUIClick();
            pauseRoot.SetActive(false);
            GameManager.Instance.SetGameState(GameState.Playing);
        }

        public void ReturnToMainMenu()
        {
            ProceduralAudioManager.Instance?.PlayUIClick();
            if (pauseRoot != null) pauseRoot.SetActive(false);
            GameManager.Instance?.SaveGame();
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameManager.SceneMainMenu);
        }

        public void QuitGame()
        {
            ProceduralAudioManager.Instance?.PlayUIClick();
            GameManager.Instance?.SaveGame();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void WireSettings()
        {
            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = 0.2f;
                sensitivitySlider.maxValue = 3.0f;
                sensitivitySlider.onValueChanged.AddListener(_ => ApplySettingsFromUI());
            }
            if (musicVolSlider != null)
            {
                musicVolSlider.minValue = 0f;
                musicVolSlider.maxValue = 1f;
                musicVolSlider.onValueChanged.AddListener(_ => ApplySettingsFromUI());
            }
            if (sfxVolSlider != null)
            {
                sfxVolSlider.minValue = 0f;
                sfxVolSlider.maxValue = 1f;
                sfxVolSlider.onValueChanged.AddListener(_ => ApplySettingsFromUI());
            }
            if (colorblindToggle != null)
                colorblindToggle.onValueChanged.AddListener(_ => ApplySettingsFromUI());
            if (reduceShakeToggle != null)
                reduceShakeToggle.onValueChanged.AddListener(_ => ApplySettingsFromUI());
            if (_fovSlider != null)
                _fovSlider.onValueChanged.AddListener(_ => ApplySettingsFromUI());
        }

        private void SyncControlsFromManager()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            _suppressCallbacks = true;
            if (_pauseTitleText != null) _pauseTitleText.text = $"\u2726 PAUSED \u2014 SLOT {gm.ActiveSaveSlot}";
            if (_saveFeedbackText != null) _saveFeedbackText.text = "";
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

        private void ApplySettingsFromUI()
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

        private void WireGraderFastTrack()
        {
            if (addCash1kButton != null)
                addCash1kButton.onClick.AddListener(() => GameManager.Instance?.GraderAddCash(1000));
            if (addCash10kButton != null)
                addCash10kButton.onClick.AddListener(() => GameManager.Instance?.GraderAddCash(10000));
            if (addEssence5Button != null)
                addEssence5Button.onClick.AddListener(() => GameManager.Instance?.GraderAddForgeEssence(5));
            if (jumpScene1Button != null)
                jumpScene1Button.onClick.AddListener(() =>
                {
                    if (pauseRoot != null) pauseRoot.SetActive(false);
                    GameManager.Instance?.GraderJumpToScene(GameManager.SceneMainMenu);
                });
            if (jumpScene2Button != null)
                jumpScene2Button.onClick.AddListener(() =>
                {
                    if (pauseRoot != null) pauseRoot.SetActive(false);
                    string target = Application.CanStreamedLevelBeLoaded(GameManager.SceneTrainingOutpost)
                        ? GameManager.SceneTrainingOutpost
                        : GameManager.SceneSurfaceQuarry;
                    GameManager.Instance?.GraderJumpToScene(target);
                });
            if (jumpScene3Button != null)
                jumpScene3Button.onClick.AddListener(() =>
                {
                    if (pauseRoot != null) pauseRoot.SetActive(false);
                    string target = Application.CanStreamedLevelBeLoaded(GameManager.SceneDeepCoreOpenWorld)
                        ? GameManager.SceneDeepCoreOpenWorld
                        : GameManager.SceneCrystalCavern;
                    GameManager.Instance?.GraderJumpToScene(target);
                });
            if (jumpScene4Button != null)
                jumpScene4Button.onClick.AddListener(() =>
                {
                    if (pauseRoot != null) pauseRoot.SetActive(false);
                    string target = Application.CanStreamedLevelBeLoaded(GameManager.SceneCoreSanctuaryVictory)
                        ? GameManager.SceneCoreSanctuaryVictory
                        : GameManager.SceneAbyssalCore;
                    GameManager.Instance?.GraderJumpToScene(target);
                });
            if (unlockAllGearButton != null)
                unlockAllGearButton.onClick.AddListener(() => GameManager.Instance?.GraderUnlockAllGear());

            EnsureTriggerCollapseButton();
            if (triggerCollapseButton != null)
            {
                triggerCollapseButton.onClick.AddListener(() =>
                {
                    Resume();
                    var mgr = MineCollapseManager.Instance != null
                        ? MineCollapseManager.Instance
                        : FindAnyObjectByType<MineCollapseManager>();
                    if (mgr != null)
                        mgr.TriggerCollapseNow();
                    else
                        GameManager.Instance?.RaiseStatusAlert("Mine Collapse timer runs in Open World scene!");
                });
            }
        }

        private void EnsureTriggerCollapseButton()
        {
            if (triggerCollapseButton != null || graderDrawerRoot == null) return;

            var drawerRt = graderDrawerRoot.GetComponent<RectTransform>();
            if (drawerRt != null && drawerRt.sizeDelta.y < 185f)
                drawerRt.sizeDelta = new Vector2(drawerRt.sizeDelta.x, 190f);

            var go = new GameObject("TriggerCollapseNowButton", typeof(RectTransform));
            go.transform.SetParent(graderDrawerRoot.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -128f);
            rt.sizeDelta = new Vector2(572f, 46f);

            var img = go.AddComponent<Image>();
            img.color = Palette.Unaffordable;
            triggerCollapseButton = go.AddComponent<Button>();
            triggerCollapseButton.targetGraphic = img;

            var lblGo = new GameObject("Label", typeof(RectTransform));
            lblGo.transform.SetParent(go.transform, false);
            var lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            var tmp = lblGo.AddComponent<TextMeshProUGUI>();
            tmp.text = "TRIGGER MINE COLLAPSE NOW";
            tmp.fontSize = 18f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Palette.PureWhite;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }
    }
}
