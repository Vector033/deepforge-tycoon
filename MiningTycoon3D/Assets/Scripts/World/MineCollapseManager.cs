using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.Player;
using DeepCore.UI;
using UnityEngine;

namespace DeepCore.World
{
    /// <summary>
    /// Controls the 5:00 (300s) Mine Collapse cycle, 0:30 amber/red seismic warning,
    /// [H] 1.5s channel Recall to Surface Base, safe Emergency Evac on 0 HP,
    /// and full world regeneration (OreNodes, BreakableRockBlocks, CaveMonsterAIs).
    /// </summary>
    public class MineCollapseManager : MonoBehaviour
    {
        public static MineCollapseManager Instance { get; private set; }

        [Header("Collapse Cycle")]
        [SerializeField] private bool enableCollapseTimer = true;
        [SerializeField] private float cycleDurationSeconds = 300f;
        [SerializeField] private float warningThresholdSeconds = 30f;

        [Header("Surface Base Spawn & Recall")]
        [SerializeField] private Transform baseSpawnPoint;
        [SerializeField] private float baseSpawnYaw;
        [SerializeField] private float recallChannelDuration = 1.5f;
        [SerializeField] private float baseRegenRadius = 26f;

        private float _timeRemaining;
        private float _recallProgress;
        private bool _isCollapsingOrRecalling;
        private float _warningSirenCooldown;
        private float _seismicTremorCooldown;
        private bool _warned30s;

        private PlayerFPSController _playerFps;

        public float TimeRemaining => _timeRemaining;
        public float RecallProgressNormalized => Mathf.Clamp01(_recallProgress / Mathf.Max(0.1f, recallChannelDuration));
        public bool IsWarningWindow => enableCollapseTimer && _timeRemaining <= warningThresholdSeconds;

        private void Awake()
        {
            Instance = this;
            _timeRemaining = cycleDurationSeconds;
        }

        private void OnEnable()
        {
            var gm = GameManager.EnsureExists();
            gm.OnEmergencyEvacRequested += HandleEmergencyEvac;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnEmergencyEvacRequested -= HandleEmergencyEvac;
        }

        private void Start()
        {
            CachePlayer();
            SyncTimerHud();
            HUDController.Instance?.SetRecallProgress(0f, false);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing || gm.IsModalOverlayOpen)
                return;

            CachePlayer();
            HandleSurfaceBaseHealing(gm);

            if (_isCollapsingOrRecalling) return;

            HandleRecallChannel();

            if (!enableCollapseTimer) return;

            _timeRemaining = Mathf.Max(0f, _timeRemaining - Time.deltaTime);
            SyncTimerHud();

            if (_timeRemaining <= warningThresholdSeconds && _timeRemaining > 0f)
            {
                if (!_warned30s)
                {
                    _warned30s = true;
                    gm.RaiseStatusAlert("MINE COLLAPSE IN 30s! Hold [H] to Recall to Base (Ores Kept!)");
                }

                _warningSirenCooldown -= Time.deltaTime;
                if (_warningSirenCooldown <= 0f)
                {
                    _warningSirenCooldown = 6.5f;
                    ProceduralAudioManager.Instance?.PlayCollapseWarning();
                }

                _seismicTremorCooldown -= Time.deltaTime;
                if (_seismicTremorCooldown <= 0f)
                {
                    _seismicTremorCooldown = 1.6f;
                    _playerFps?.TriggerCameraShake(0.045f, 0.35f);
                }
            }

            if (_timeRemaining <= 0f)
                StartCoroutine(CollapseAndRegenerateRoutine());
        }

        public void ConfigureBaseSpawn(Transform spawnTransform, float yaw = 0f, bool timerEnabled = true)
        {
            baseSpawnPoint = spawnTransform;
            baseSpawnYaw = yaw;
            enableCollapseTimer = timerEnabled;
            _timeRemaining = cycleDurationSeconds;
            SyncTimerHud();
        }

        public void TriggerCollapseNow()
        {
            if (_isCollapsingOrRecalling) return;
            StopAllCoroutines();
            StartCoroutine(CollapseAndRegenerateRoutine());
        }

        public void TriggerInstantSafeRecall(string sourceLabel = "Recall Pad")
        {
            if (_isCollapsingOrRecalling) return;
            StopAllCoroutines();
            StartCoroutine(EvacuateToBaseRoutine($"Recalled via {sourceLabel}! 0 Ores Lost.", resetWorld: false));
        }

        private void HandleEmergencyEvac()
        {
            if (_isCollapsingOrRecalling) return;
            StartCoroutine(EvacuateToBaseRoutine("EMERGENCY EVAC TO BASE — 0 ORES LOST!", resetWorld: false));
        }

        private void HandleRecallChannel()
        {
            if (GameInput.IsRecallHeld())
            {
                if (_recallProgress <= 0.001f)
                    ProceduralAudioManager.Instance?.PlayRecallHum();

                _recallProgress += Time.deltaTime;
                HUDController.Instance?.SetRecallProgress(RecallProgressNormalized, true);

                if (_recallProgress >= recallChannelDuration)
                {
                    _recallProgress = 0f;
                    HUDController.Instance?.SetRecallProgress(0f, false);
                    StartCoroutine(EvacuateToBaseRoutine("Recalled Safely to Surface Base!", resetWorld: false));
                }
            }
            else if (_recallProgress > 0f)
            {
                _recallProgress = 0f;
                HUDController.Instance?.SetRecallProgress(0f, false);
            }
        }

        private void HandleSurfaceBaseHealing(GameManager gm)
        {
            if (_playerFps == null || gm.PlayerHealth >= GameManager.MaxPlayerHealth) return;
            Vector3 anchor = baseSpawnPoint != null ? baseSpawnPoint.position : Vector3.zero;
            Vector3 p = _playerFps.transform.position;
            if (p.y >= anchor.y - 4f && Vector2.Distance(new Vector2(p.x, p.z), new Vector2(anchor.x, anchor.z)) <= baseRegenRadius)
                gm.HealPlayer(6f * Time.deltaTime);
        }

        private IEnumerator CollapseAndRegenerateRoutine()
        {
            _isCollapsingOrRecalling = true;
            _recallProgress = 0f;
            HUDController.Instance?.SetRecallProgress(0f, false);

            ProceduralAudioManager.Instance?.PlayDynamiteBoom();
            _playerFps?.TriggerCameraShake(0.22f, 0.45f);

            if (HUDController.Instance != null)
                yield return HUDController.Instance.FadeOutRoutine(0.45f);

            TeleportPlayerToBase();
            RegenerateWorld();
            GameManager.Instance?.ResetPlayerHealth();

            _timeRemaining = cycleDurationSeconds;
            _warned30s = false;
            _warningSirenCooldown = 0f;
            _seismicTremorCooldown = 0f;
            SyncTimerHud();

            if (HUDController.Instance != null)
                yield return HUDController.Instance.FadeInRoutine(0.45f);

            GameManager.Instance?.TriggerMilestoneBanner("Mine Collapsed & Regenerated! Backpack Ores Saved.");
            _isCollapsingOrRecalling = false;
        }

        private IEnumerator EvacuateToBaseRoutine(string alertText, bool resetWorld)
        {
            _isCollapsingOrRecalling = true;
            _recallProgress = 0f;
            HUDController.Instance?.SetRecallProgress(0f, false);

            if (HUDController.Instance != null)
                yield return HUDController.Instance.FadeOutRoutine(0.28f);

            TeleportPlayerToBase();
            if (resetWorld) RegenerateWorld();
            GameManager.Instance?.ResetPlayerHealth();

            if (HUDController.Instance != null)
                yield return HUDController.Instance.FadeInRoutine(0.28f);

            ProceduralAudioManager.Instance?.PlayCashChime();
            GameManager.Instance?.RaiseStatusAlert(alertText);
            _isCollapsingOrRecalling = false;
        }

        private void TeleportPlayerToBase()
        {
            CachePlayer();
            if (_playerFps == null) return;

            Vector3 targetPos = baseSpawnPoint != null ? baseSpawnPoint.position : new Vector3(0f, 0.2f, -4f);
            float yaw = baseSpawnPoint != null ? baseSpawnPoint.eulerAngles.y : baseSpawnYaw;
            _playerFps.TeleportTo(targetPos, yaw);
        }

        private void RegenerateWorld()
        {
            foreach (var ore in FindObjectsByType<OreNode>())
                ore?.RestoreImmediately();

            foreach (var block in FindObjectsByType<BreakableRockBlock>())
                block?.RestoreOnCollapse();

            foreach (var monster in FindObjectsByType<CaveMonsterAI>())
                monster?.RespawnOnCollapse();
        }

        private void SyncTimerHud()
        {
            HUDController.Instance?.SetCollapseTimer(_timeRemaining, enableCollapseTimer, IsWarningWindow);
        }

        private void CachePlayer()
        {
            if (_playerFps == null)
                _playerFps = FindAnyObjectByType<PlayerFPSController>();
        }
    }
}
