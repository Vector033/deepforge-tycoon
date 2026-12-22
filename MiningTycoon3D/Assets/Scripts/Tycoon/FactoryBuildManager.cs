using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.UI;
using UnityEngine;

namespace DeepCore.Tycoon
{
    /// <summary>
    /// Modular Factory Build Grid controller:
    /// [B] near Base toggles Build Mode, [1-6] selects machine, [X] toggles Demolish (100% refund),
    /// raycasts FactoryBuildSockets for live green/red hologram previews, and Left-Click places/demolishes.
    /// </summary>
    public class FactoryBuildManager : MonoBehaviour
    {
        public static FactoryBuildManager Instance { get; private set; }

        [Header("Base Zone & Reach")]
        [SerializeField] private Transform baseAnchor;
        [SerializeField] private float baseBuildRadius = 28f;
        [SerializeField] private float buildRayDistance = 12f;
        [SerializeField] private Camera playerCamera;

        [Header("Machine Visual Prefabs (Optional — Fallback Mesh if Null)")]
        [SerializeField] private GameObject cleanerPrefab;
        [SerializeField] private GameObject smelterPrefab;
        [SerializeField] private GameObject forgePressPrefab;
        [SerializeField] private GameObject cryoInfuserPrefab;
        [SerializeField] private GameObject splitterPrefab;
        [SerializeField] private GameObject turboBoostPrefab;
        [SerializeField] private GameObject autoMinerPrefab;
        [SerializeField] private GameObject coreExtractorPrefab;
        [SerializeField] private Material particleChipsMaterial;

        public bool IsBuildModeActive { get; private set; }
        public BuildableMachineType SelectedMachine { get; private set; } = BuildableMachineType.BlastSmelter;
        public bool IsDemolishMode { get; private set; }
        public FactoryBuildSocket HoveredSocket { get; private set; }
        public Material ParticleChipsMaterial => particleChipsMaterial;

        private Transform _playerTransform;

        private void Awake()
        {
            Instance = this;
            if (playerCamera == null) playerCamera = Camera.main;
            var playerGo = GameObject.FindGameObjectWithTag("Player");
            if (playerGo != null) _playerTransform = playerGo.transform;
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

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing || gm.IsModalOverlayOpen)
                return;

            if (_playerTransform == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _playerTransform = p.transform;
            }
            if (playerCamera == null && Camera.main != null)
                playerCamera = Camera.main;

            if (GameInput.WasBuildModePressed())
                ToggleBuildMode();

            if (!IsBuildModeActive) return;

            if (!IsPlayerNearBase())
            {
                ExitBuildMode();
                gm.RaiseStatusAlert("Exited Build Mode (left Surface Base area).");
                return;
            }

            HandleBuildHotkeys();
            UpdateSocketHoverPreview();

            if (GameInput.WasPrimaryAttackPressed())
                HandleBuildClick();
        }

        public bool IsPlayerNearBase()
        {
            if (_playerTransform == null) return true;
            Vector3 anchorPos = baseAnchor != null ? baseAnchor.position : Vector3.zero;
            Vector2 playerXZ = new Vector2(_playerTransform.position.x, _playerTransform.position.z);
            Vector2 anchorXZ = new Vector2(anchorPos.x, anchorPos.z);
            bool verticalOk = Mathf.Abs(_playerTransform.position.y - anchorPos.y) <= 10f;
            return verticalOk && Vector2.Distance(playerXZ, anchorXZ) <= baseBuildRadius;
        }

        public void ToggleBuildMode()
        {
            if (IsBuildModeActive)
            {
                ExitBuildMode();
                return;
            }

            if (!IsPlayerNearBase())
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                GameManager.Instance?.RaiseStatusAlert("Return to Surface Base to toggle [B] Build Mode!");
                return;
            }

            var sockets = FindObjectsByType<FactoryBuildSocket>();
            if (sockets == null || sockets.Length == 0)
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                GameManager.Instance?.RaiseStatusAlert("No Factory Build Sockets in this area.");
                return;
            }

            IsBuildModeActive = true;
            IsDemolishMode = false;
            ProceduralAudioManager.Instance?.PlayUIClick();

            foreach (var s in sockets)
                s?.SetBuildModeActive(true);

            SyncBuildHud();
        }

        public void ExitBuildMode()
        {
            if (!IsBuildModeActive) return;
            IsBuildModeActive = false;
            IsDemolishMode = false;

            if (HoveredSocket != null)
            {
                HoveredSocket.ClearPreview();
                HoveredSocket = null;
            }

            foreach (var s in FindObjectsByType<FactoryBuildSocket>())
                s?.SetBuildModeActive(false);

            SyncBuildHud();
        }

        public void SelectMachine(BuildableMachineType type)
        {
            if (type == BuildableMachineType.None) return;
            SelectedMachine = type;
            IsDemolishMode = false;
            ProceduralAudioManager.Instance?.PlayUIClick();
            SyncBuildHud();
        }

        public void ToggleDemolishMode()
        {
            IsDemolishMode = !IsDemolishMode;
            ProceduralAudioManager.Instance?.PlayUIClick();
            SyncBuildHud();
        }

        public GameObject GetMachineVisualPrefab(BuildableMachineType type)
        {
            return type switch
            {
                BuildableMachineType.OreWasher => cleanerPrefab,
                BuildableMachineType.BlastSmelter => smelterPrefab,
                BuildableMachineType.ForgePress => forgePressPrefab,
                BuildableMachineType.CryoRuneInfuser => cryoInfuserPrefab,
                BuildableMachineType.QuantumDuplicator => splitterPrefab,
                BuildableMachineType.TurboRoller => turboBoostPrefab,
                BuildableMachineType.BiomeAutoMiner => autoMinerPrefab,
                BuildableMachineType.CoreExtractor => coreExtractorPrefab,
                _ => null
            };
        }

        public void ConfigurePrefabs(
            Transform anchor,
            GameObject cleaner,
            GameObject smelter,
            GameObject splitter,
            GameObject turbo,
            GameObject autoMiner,
            GameObject coreExtractor,
            Material chipsMat,
            GameObject forgePress = null,
            GameObject cryoInfuser = null)
        {
            baseAnchor = anchor;
            cleanerPrefab = cleaner;
            smelterPrefab = smelter;
            forgePressPrefab = forgePress;
            cryoInfuserPrefab = cryoInfuser;
            splitterPrefab = splitter;
            turboBoostPrefab = turbo;
            autoMinerPrefab = autoMiner;
            coreExtractorPrefab = coreExtractor;
            particleChipsMaterial = chipsMat;
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state != GameState.Playing && IsBuildModeActive)
                ExitBuildMode();
        }

        private void HandleBuildHotkeys()
        {
            for (int d = 1; d <= 8; d++)
            {
                if (GameInput.WasDigitPressed(d))
                {
                    SelectMachine((BuildableMachineType)d);
                    return;
                }
            }

            if (GameInput.WasDemolishPressed())
                ToggleDemolishMode();
        }

        private void UpdateSocketHoverPreview()
        {
            FactoryBuildSocket hitSocket = null;
            if (playerCamera != null)
            {
                Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (Physics.Raycast(ray, out RaycastHit hit, buildRayDistance, ~0, QueryTriggerInteraction.Collide))
                    hitSocket = hit.collider.GetComponentInParent<FactoryBuildSocket>();
            }

            if (HoveredSocket != null && HoveredSocket != hitSocket)
                HoveredSocket.ClearPreview();

            HoveredSocket = hitSocket;
            if (HoveredSocket != null)
            {
                bool canAfford = HoveredSocket.CanAffordBuildOrReplace(SelectedMachine);
                HoveredSocket.ShowPreview(SelectedMachine, IsDemolishMode, canAfford);
            }

            SyncBuildHud();
        }

        private void HandleBuildClick()
        {
            if (HoveredSocket == null)
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                GameManager.Instance?.RaiseStatusAlert("Aim at a Floor Socket to build or demolish!");
                return;
            }

            if (IsDemolishMode)
                HoveredSocket.TryDemolish();
            else
                HoveredSocket.TryBuildOrReplace(SelectedMachine, this);

            SyncBuildHud();
        }

        private void SyncBuildHud()
        {
            string prompt = HoveredSocket != null
                ? HoveredSocket.GetHoverPrompt(SelectedMachine, IsDemolishMode)
                : "";
            HUDController.Instance?.SetBuildModeState(IsBuildModeActive, SelectedMachine, IsDemolishMode, prompt);
        }
    }
}
