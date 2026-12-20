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

        private void Awake()
        {
            var gm = GameManager.EnsureExists();
            if (settingsDrawerRoot != null) settingsDrawerRoot.SetActive(false);

            if (playButton != null)
                playButton.onClick.AddListener(() =>
                {
                    ProceduralAudioManager.Instance?.PlayUIClick();
                    gm.StartNewGame();
                });

            if (continueButton != null)
            {
                bool hasSave = gm.HasSaveFile();
                continueButton.gameObject.SetActive(hasSave);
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

            WireSettings();
            SyncSettingsUI();
            if (prestigeNoteText != null)
            {
                prestigeNoteText.gameObject.SetActive(gm.PrestigeCount > 0);
                if (gm.PrestigeCount > 0)
                    prestigeNoteText.text = $"Current Prestige Bonus: +{gm.PrestigeCount * 25}% Value";
            }
        }

        private void Update()
        {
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
        }

        private void SyncSettingsUI()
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

        private void ApplySettings()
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
    }
}
