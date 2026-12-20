using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.UI;
using TMPro;
using UnityEngine;

namespace DeepCore.Tycoon
{
    /// <summary>
    /// Slot/Pad-based Tycoon purchase trigger. Shows Green/Red/Locked status + Colorblind glyphs
    /// on a 1.8m world billboard and spawns targetMachine directly on-pad with Ease.OutBack pop-in.
    /// </summary>
    public class TycoonPad : MonoBehaviour
    {
        [Header("Pad Configuration")]
        [SerializeField] private string padId = "S2_Smelter";
        [SerializeField] private string machineName = "Basic Smelter";
        [SerializeField] private int cost = 150;
        [SerializeField] private string prerequisitePadId = "";
        [SerializeField] private bool isVictoryPad;
        [SerializeField] private GameObject targetMachine;
        [SerializeField] private Transform machineScaleWrapper;

        [Header("Visuals & Materials")]
        [SerializeField] private Renderer padPlateRenderer;
        [SerializeField] private Material affordableMat;
        [SerializeField] private Material unaffordableMat;
        [SerializeField] private Material lockedMat;
        [SerializeField] private TMP_Text billboardText;
        [SerializeField] private GameObject scannerBeaconRoot;

        private bool _purchased;
        private Transform _playerCam;
        private Vector3 _machineBaseScale = Vector3.one;
        private Coroutine _scannerRoutine;

        public string PadId => padId;
        public string MachineName => machineName;
        public int Cost => cost;
        public bool IsPurchased => _purchased;
        public bool IsPrerequisiteMet => string.IsNullOrEmpty(prerequisitePadId) ||
                                         (GameManager.Instance != null && GameManager.Instance.IsUnlocked(prerequisitePadId));
        public bool IsAffordable => GameManager.Instance != null && GameManager.Instance.Cash >= cost;

        private void Awake()
        {
            if (machineScaleWrapper == null && targetMachine != null)
                machineScaleWrapper = targetMachine.transform;
            if (machineScaleWrapper != null)
                _machineBaseScale = machineScaleWrapper.localScale;
            if (scannerBeaconRoot != null)
                scannerBeaconRoot.SetActive(false);
            if (billboardText != null)
            {
                OreCatalog.ApplyWorldOutline(billboardText, 0.11f);
                WorldPillBackdrop.Attach(billboardText, 0.50f, 0.24f, 2.0f);
            }
        }

        private void OnEnable()
        {
            var gm = GameManager.EnsureExists();
            gm.OnCashChanged += OnStateUpdated;
            gm.OnUpgradesChanged += RefreshVisuals;
            gm.OnSettingsChanged += RefreshVisuals;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnCashChanged -= OnStateUpdated;
                GameManager.Instance.OnUpgradesChanged -= RefreshVisuals;
                GameManager.Instance.OnSettingsChanged -= RefreshVisuals;
            }
        }

        private void Start()
        {
            _playerCam = Camera.main != null ? Camera.main.transform : null;

            if (GameManager.Instance != null && GameManager.Instance.IsUnlocked(padId))
            {
                ApplyPurchasedState(immediate: true);
            }
            else
            {
                if (targetMachine != null) targetMachine.SetActive(false);
                RefreshVisuals();
            }
        }

        private void LateUpdate()
        {
            if (_playerCam == null && Camera.main != null)
                _playerCam = Camera.main.transform;

            if (_playerCam != null && billboardText != null && billboardText.gameObject.activeInHierarchy)
            {
                Vector3 dir = billboardText.transform.position - _playerCam.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    billboardText.transform.rotation = Quaternion.LookRotation(dir);
            }
        }

        private void OnStateUpdated(int _) => RefreshVisuals();

        public string GetPromptText()
        {
            if (_purchased) return "";
            if (!IsPrerequisiteMet)
                return $"[LOCKED] Unlock previous upgrade first";
            if (IsAffordable)
                return $"[E] Buy {machineName} (${cost:N0})";
            int delta = cost - (GameManager.Instance != null ? GameManager.Instance.Cash : 0);
            return $"Need ${delta:N0} more for {machineName}";
        }

        public void TryPurchase()
        {
            if (_purchased) return;

            if (!IsPrerequisiteMet)
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                GameManager.Instance?.RaiseStatusAlert($"Locked! Build prerequisite before {machineName}");
                return;
            }

            if (GameManager.Instance == null || !GameManager.Instance.TrySpendCash(cost))
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                int delta = cost - (GameManager.Instance != null ? GameManager.Instance.Cash : 0);
                GameManager.Instance?.RaiseStatusAlert($"Need ${delta:N0} more for {machineName}!");
                return;
            }

            GameManager.Instance.MarkUnlocked(padId);
            ApplyPurchasedState(immediate: false);
            GameManager.Instance.SaveGame();

            if (isVictoryPad)
                GameManager.Instance.TriggerVictory();
            else
                GameManager.Instance.TriggerMilestoneBanner($"Built: {machineName}!");
        }

        public void HighlightForScanner(float duration = 6f)
        {
            if (_purchased || scannerBeaconRoot == null) return;
            if (_scannerRoutine != null) StopCoroutine(_scannerRoutine);
            _scannerRoutine = StartCoroutine(ScannerBeaconRoutine(duration));
        }

        private IEnumerator ScannerBeaconRoutine(float duration)
        {
            scannerBeaconRoot.SetActive(true);
            yield return new WaitForSeconds(duration);
            if (scannerBeaconRoot != null)
                scannerBeaconRoot.SetActive(false);
            if (billboardText != null)
            {
                OreCatalog.ApplyWorldOutline(billboardText, 0.11f);
                WorldPillBackdrop.Attach(billboardText, 0.50f, 0.24f, 2.0f);
            }
        }

        private void ApplyPurchasedState(bool immediate)
        {
            _purchased = true;
            if (scannerBeaconRoot != null) scannerBeaconRoot.SetActive(false);
            if (billboardText != null) billboardText.gameObject.SetActive(false);
            if (padPlateRenderer != null && affordableMat != null)
                padPlateRenderer.sharedMaterial = affordableMat;

            if (targetMachine != null)
            {
                targetMachine.SetActive(true);
                if (!immediate && machineScaleWrapper != null)
                    StartCoroutine(PopInMachineRoutine());
                else if (machineScaleWrapper != null)
                    machineScaleWrapper.localScale = _machineBaseScale;
            }
        }

        private IEnumerator PopInMachineRoutine()
        {
            yield return Ease.Tween(0.32f, t =>
            {
                if (machineScaleWrapper != null)
                    machineScaleWrapper.localScale = Vector3.LerpUnclamped(Vector3.zero, _machineBaseScale, t);
            }, Ease.OutBack, false);

            if (machineScaleWrapper != null)
                machineScaleWrapper.localScale = _machineBaseScale;
        }

        public void RefreshVisuals()
        {
            if (_purchased) return;

            bool prereq = IsPrerequisiteMet;
            bool afford = prereq && IsAffordable;

            if (padPlateRenderer != null)
            {
                if (!prereq && lockedMat != null) padPlateRenderer.sharedMaterial = lockedMat;
                else if (afford && affordableMat != null) padPlateRenderer.sharedMaterial = affordableMat;
                else if (unaffordableMat != null) padPlateRenderer.sharedMaterial = unaffordableMat;
            }

            if (billboardText != null)
            {
                bool cb = GameManager.Instance != null && GameManager.Instance.ColorblindMode;
                billboardText.gameObject.SetActive(true);
                var lp = billboardText.transform.localPosition;
                if (!prereq)
                {
                    billboardText.transform.localPosition = new Vector3(lp.x, 1.32f, lp.z);
                    billboardText.fontSize = 1.25f;
                    billboardText.color = Palette.Locked;
                    billboardText.text = cb
                        ? $"\u2715 [LOCK] {machineName}\n${cost:N0}"
                        : $"[LOCK] {machineName}\n${cost:N0}";
                }
                else if (afford)
                {
                    billboardText.transform.localPosition = new Vector3(lp.x, 1.95f, lp.z);
                    billboardText.fontSize = 1.55f;
                    billboardText.color = Palette.Affordable;
                    billboardText.text = cb
                        ? $"\u2713 {machineName}\n[E] ${cost:N0}"
                        : $"{machineName}\n[E] ${cost:N0}";
                }
                else
                {
                    billboardText.transform.localPosition = new Vector3(lp.x, 1.95f, lp.z);
                    billboardText.fontSize = 1.55f;
                    int delta = cost - (GameManager.Instance != null ? GameManager.Instance.Cash : 0);
                    billboardText.color = Palette.Unaffordable;
                    billboardText.text = cb
                        ? $"\u2715 {machineName}\n${cost:N0} (-${delta:N0})"
                        : $"{machineName}\n${cost:N0} (-${delta:N0})";
                }
            }
        }
    }
}
