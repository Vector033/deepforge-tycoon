using DeepCore.Audio;
using DeepCore.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeepCore.UI
{
    /// <summary>
    /// End-of-run Victory / Prestige summary overlay triggered by building the Final Core Extractor ($10,000) in Scene 4.
    /// </summary>
    public class VictoryPrestigeUI : MonoBehaviour
    {
        [SerializeField] private GameObject victoryRoot;
        [SerializeField] private Transform panelScaleWrapper;
        [SerializeField] private TMP_Text statsSummaryText;
        [SerializeField] private Button prestigeButton;
        [SerializeField] private Button mainMenuButton;

        private void Awake()
        {
            if (victoryRoot != null) victoryRoot.SetActive(false);

            if (prestigeButton != null)
            {
                prestigeButton.onClick.AddListener(() =>
                {
                    ProceduralAudioManager.Instance?.PlayUIClick();
                    if (victoryRoot != null) victoryRoot.SetActive(false);
                    GameManager.Instance?.PrestigeAndRestart();
                });
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(() =>
                {
                    ProceduralAudioManager.Instance?.PlayUIClick();
                    if (victoryRoot != null) victoryRoot.SetActive(false);
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(GameManager.SceneMainMenu);
                });
            }
        }

        private void OnEnable()
        {
            var gm = GameManager.EnsureExists();
            gm.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.Ended)
                ShowVictory();
        }

        public void ShowVictory()
        {
            var gm = GameManager.Instance;
            if (victoryRoot == null || gm == null) return;

            float elapsed = Mathf.Max(1f, Time.realtimeSinceStartup - gm.RunStartTime);
            int mins = Mathf.FloorToInt(elapsed / 60f);
            int secs = Mathf.FloorToInt(elapsed % 60f);

            if (statsSummaryText != null)
            {
                statsSummaryText.text =
                    $"Total Cash Earned: ${gm.TotalEarned:N0}\n" +
                    $"Ores Mined: {gm.OresMined:N0}   |   Monsters Defeated: {gm.MonstersDefeated:N0}\n" +
                    $"Run Duration: {mins:D2}:{secs:D2}\n" +
                    $"Next Prestige Bonus: +{(gm.PrestigeCount + 1) * 25}% Ore Value";
            }

            victoryRoot.SetActive(true);
            if (panelScaleWrapper != null)
            {
                StartCoroutine(Ease.Tween(0.32f, t =>
                {
                    if (panelScaleWrapper != null)
                        panelScaleWrapper.localScale = Vector3.LerpUnclamped(Vector3.zero, Vector3.one, t);
                }, Ease.OutBack, true));
            }
        }
    }
}
