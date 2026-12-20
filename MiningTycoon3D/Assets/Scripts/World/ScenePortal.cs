using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepCore.World
{
    /// <summary>
    /// Interactive Depth Gate / Cavern Elevator / Return Lift with unlock check and 0.3s fade transition.
    /// </summary>
    public class ScenePortal : MonoBehaviour
    {
        [SerializeField] private string targetSceneName = GameManager.SceneCrystalCavern;
        [SerializeField] private string portalDisplayName = "Depth Gate -> Crystal Cavern";
        [SerializeField] private string requiredUnlockId = "";
        [SerializeField] private string lockedHint = "Buy Depth Gate Pad ($500) to unlock!";
        [SerializeField] private Transform doorWrapper;

        private bool _transitioning;

        public bool IsUnlocked => string.IsNullOrEmpty(requiredUnlockId) ||
                                  (GameManager.Instance != null && GameManager.Instance.IsUnlocked(requiredUnlockId));

        public string GetPromptText()
        {
            return IsUnlocked
                ? $"[E] Enter {portalDisplayName}"
                : $"[LOCKED] {lockedHint}";
        }

        public void TryUsePortal()
        {
            if (_transitioning) return;

            if (!IsUnlocked)
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                GameManager.Instance?.RaiseStatusAlert(lockedHint);
                return;
            }

            StartCoroutine(TransitionRoutine());
        }

        private IEnumerator TransitionRoutine()
        {
            _transitioning = true;
            ProceduralAudioManager.Instance?.PlayUIClick();

            if (doorWrapper != null)
            {
                Vector3 basePos = doorWrapper.localPosition;
                yield return Ease.Tween(0.22f, t =>
                {
                    if (doorWrapper != null)
                        doorWrapper.localPosition = basePos + Vector3.up * (1.8f * t);
                }, Ease.OutCubic, true);
            }

            if (HUDController.Instance != null)
                yield return HUDController.Instance.FadeOutRoutine(0.3f);

            GameManager.Instance?.SaveGame();
            SceneManager.LoadScene(targetSceneName);
        }
    }
}
