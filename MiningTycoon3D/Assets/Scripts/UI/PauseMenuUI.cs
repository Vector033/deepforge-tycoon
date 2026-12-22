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
                    graderDrawerRoot.SetActive(!graderDrawerRoot.activeSelf);
                });
            }

            WireSettings();
            WireGraderFastTrack();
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

            if (GameInput.WasPausePressed())
            {
                if (IsPaused) Resume();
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
        }

        private void SyncControlsFromManager()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            _suppressCallbacks = true;
            if (sensitivitySlider != null) sensitivitySlider.value = gm.MouseSensitivity;
            if (sensitivityValueText != null) sensitivityValueText.text = $"{gm.MouseSensitivity:F1}x";
            if (musicVolSlider != null) musicVolSlider.value = gm.MusicVolume;
            if (sfxVolSlider != null) sfxVolSlider.value = gm.SFXVolume;
            if (colorblindToggle != null) colorblindToggle.isOn = gm.ColorblindMode;
            if (reduceShakeToggle != null) reduceShakeToggle.isOn = gm.ReduceScreenShake;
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

            if (sensitivityValueText != null) sensitivityValueText.text = $"{sens:F1}x";
            GameManager.Instance.UpdateSettings(sens, music, sfx, cb, shake);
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
