using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepCore.World
{
    /// <summary>
    /// Interactive 3D pedestal in 04_CoreSanctuary_Victory:
    /// spins Core_Crystal, populates 3D run telemetry board, and triggers Prestige UI or Main Menu return.
    /// </summary>
    public class CoreSanctuaryPedestal : MonoBehaviour
    {
        [Header("Action")]
        [SerializeField] private bool isMainMenuReturn;
        [SerializeField] private string promptLabel = "[E] Activate Prestige Pedestal (+25% Ore Value)";

        [Header("Trophy Hall Visuals (Optional)")]
        [SerializeField] private Transform crystalToSpin;
        [SerializeField] private TMP_Text telemetryBoardText;
        [SerializeField] private TMP_Text pedestalLabelText;

        private bool _transitioning;
        private Transform _camTransform;

        private void Start()
        {
            if (Camera.main != null) _camTransform = Camera.main.transform;

            if (pedestalLabelText != null)
            {
                OreCatalog.ApplyWorldOutline(pedestalLabelText, 0.11f);
                WorldPillBackdrop.Attach(pedestalLabelText, 0.45f, 0.22f, 2.0f);
            }

            if (telemetryBoardText != null)
            {
                OreCatalog.ApplyWorldOutline(telemetryBoardText, 0.11f);
                WorldPillBackdrop.Attach(telemetryBoardText, 0.70f, 0.35f, 4.6f);
                RefreshTelemetry();
            }
        }

        private void Update()
        {
            if (crystalToSpin != null)
                crystalToSpin.Rotate(Vector3.up, 42f * Time.unscaledDeltaTime, Space.Self);
        }

        private void LateUpdate()
        {
            if (_camTransform == null && Camera.main != null)
                _camTransform = Camera.main.transform;

            if (_camTransform != null && pedestalLabelText != null && pedestalLabelText.gameObject.activeInHierarchy)
            {
                Vector3 dir = pedestalLabelText.transform.position - _camTransform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    pedestalLabelText.transform.rotation = Quaternion.LookRotation(dir);
            }
        }

        public void Configure(bool mainMenuReturn, string prompt, Transform crystal = null, TMP_Text telemetry = null, TMP_Text label = null)
        {
            isMainMenuReturn = mainMenuReturn;
            promptLabel = prompt;
            crystalToSpin = crystal;
            telemetryBoardText = telemetry;
            pedestalLabelText = label;
        }

        public string GetPromptText() => promptLabel;

        public void Interact()
        {
            if (_transitioning) return;
            ProceduralAudioManager.Instance?.PlayUIClick();

            if (isMainMenuReturn)
            {
                StartCoroutine(ReturnMenuRoutine());
                return;
            }

            GameManager.Instance?.TriggerVictory();
        }

        private void RefreshTelemetry()
        {
            var gm = GameManager.EnsureExists();
            float elapsed = Mathf.Max(1f, Time.realtimeSinceStartup - gm.RunStartTime);
            int mins = Mathf.FloorToInt(elapsed / 60f);
            int secs = Mathf.FloorToInt(elapsed % 60f);

            telemetryBoardText.text =
                $"CORE SANCTUARY TELEMETRY\n" +
                $"Total Cash Earned: ${gm.TotalEarned:N0}\n" +
                $"Ores Mined: {gm.OresMined:N0}   |   Monsters Defeated: {gm.MonstersDefeated:N0}\n" +
                $"Run Duration: {mins:D2}:{secs:D2}   |   Current Prestige: {gm.PrestigeCount} (+{gm.PrestigeCount * 25}%)\n" +
                $"Next Prestige Tier: +{(gm.PrestigeCount + 1) * 25}% Ore Value";
        }

        private IEnumerator ReturnMenuRoutine()
        {
            _transitioning = true;
            if (HUDController.Instance != null)
                yield return HUDController.Instance.FadeOutRoutine(0.3f);
            GameManager.Instance?.SaveGame();
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameManager.SceneMainMenu);
        }
    }
}
