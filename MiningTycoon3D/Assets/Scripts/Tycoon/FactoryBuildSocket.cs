using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.UI;
using TMPro;
using UnityEngine;

namespace DeepCore.Tycoon
{
    /// <summary>
    /// Modular Base Factory socket along a ConveyorSpine.
    /// Supports green/red hologram preview, Ease.OutBack placement pop-in, spark burst,
    /// 100% cash refund demolish/replace, Auto-Connect spine registration, and GameManager persistence.
    /// </summary>
    public class FactoryBuildSocket : MonoBehaviour
    {
        [Header("Socket Identity & Spine")]
        [SerializeField] private string socketId = "Socket_01";
        [SerializeField] private ConveyorSpine targetSpine;
        [SerializeField] private Transform mountPoint;
        [SerializeField] private Renderer socketPlateRenderer;
        [SerializeField] private TMP_Text billboardText;
        [SerializeField] private Material particleChipsMaterial;

        [Header("Optional Machine Rules")]
        [SerializeField] private bool allowAllMachines = true;
        [SerializeField] private BuildableMachineType restrictedType = BuildableMachineType.None;

        public string SocketId => socketId;
        public BuildableMachineType BuiltType { get; private set; } = BuildableMachineType.None;
        public RefineryMachine BuiltMachine { get; private set; }

        private GameObject _machineGo;
        private GameObject _previewGo;
        private Renderer[] _previewRenderers;
        private Material _previewMat;
        private Transform _playerCam;
        private bool _buildModeActive;
        private bool _isHovered;

        private void Awake()
        {
            if (mountPoint == null) mountPoint = transform;
            if (targetSpine == null) targetSpine = FindAnyObjectByType<ConveyorSpine>();
            EnsureBillboard();
        }

        private void OnEnable()
        {
            var gm = GameManager.EnsureExists();
            gm.OnCashChanged += OnStateUpdated;
            gm.OnUpgradesChanged += RefreshBillboard;
            gm.OnSettingsChanged += RefreshBillboard;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnCashChanged -= OnStateUpdated;
                GameManager.Instance.OnUpgradesChanged -= RefreshBillboard;
                GameManager.Instance.OnSettingsChanged -= RefreshBillboard;
            }
        }

        private void Start()
        {
            _playerCam = Camera.main != null ? Camera.main.transform : null;
            RestoreFromSave();
            RefreshBillboard();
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

            if (_previewGo != null && _previewGo.activeSelf)
            {
                float bob = 0.06f * Mathf.Sin(Time.unscaledTime * 4f);
                _previewGo.transform.localPosition = new Vector3(0f, 0.12f + bob, 0f);
            }
        }

        private void OnStateUpdated(int _) => RefreshBillboard();

        public void ConfigureSocket(string id, ConveyorSpine spine, Material chipsMat = null)
        {
            socketId = id;
            targetSpine = spine;
            if (chipsMat != null) particleChipsMaterial = chipsMat;
        }

        public bool AcceptsMachine(BuildableMachineType type)
        {
            if (type == BuildableMachineType.None) return false;
            if (type == BuildableMachineType.BiomeAutoMiner)
                return restrictedType == BuildableMachineType.BiomeAutoMiner;
            return allowAllMachines || restrictedType == BuildableMachineType.None || restrictedType == type;
        }

        public void SetBuildModeActive(bool active)
        {
            _buildModeActive = active;
            if (!active) ClearPreview();
            RefreshBillboard();
        }

        public void ShowPreview(BuildableMachineType type, bool demolishMode, bool canAfford)
        {
            _isHovered = true;
            if (demolishMode)
            {
                if (BuiltType == BuildableMachineType.None)
                {
                    ClearPreview();
                    return;
                }
                EnsurePreviewObject(BuiltType);
                SetPreviewColor(Palette.HologramInvalid);
                _previewGo.SetActive(true);
                RefreshBillboard();
                return;
            }

            if (!AcceptsMachine(type))
            {
                EnsurePreviewObject(type);
                SetPreviewColor(Palette.HologramInvalid);
                _previewGo.SetActive(true);
                RefreshBillboard();
                return;
            }

            EnsurePreviewObject(type);
            SetPreviewColor(canAfford ? Palette.HologramValid : Palette.HologramInvalid);
            _previewGo.SetActive(true);
            RefreshBillboard();
        }

        public void ClearPreview()
        {
            _isHovered = false;
            if (_previewGo != null)
                _previewGo.SetActive(false);
            RefreshBillboard();
        }

        public bool CanAffordBuildOrReplace(BuildableMachineType newType)
        {
            if (GameManager.Instance == null || newType == BuildableMachineType.None) return false;
            if (!AcceptsMachine(newType)) return false;

            var gm = GameManager.Instance;
            int cost = gm.GetScaledMachineCost(newType);
            int essCost = gm.GetScaledMachineEssenceCost(newType);
            int refund = BuiltType != BuildableMachineType.None ? gm.GetScaledMachineCost(BuiltType) : 0;
            bool cashOk = (gm.Cash + refund) >= cost;
            bool essenceOk = gm.ForgeEssence >= essCost;
            return cashOk && essenceOk;
        }

        public bool TryBuildOrReplace(BuildableMachineType newType, FactoryBuildManager manager)
        {
            if (newType == BuildableMachineType.None || GameManager.Instance == null) return false;
            if (!AcceptsMachine(newType))
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                string err = newType == BuildableMachineType.BiomeAutoMiner
                    ? "Auto-Miner can only be built on the 2 West Side Drill Sockets!"
                    : $"Socket {socketId} only accepts {restrictedType}!";
                GameManager.Instance.RaiseStatusAlert(err);
                return false;
            }

            if (BuiltType == newType)
            {
                GameManager.Instance.RaiseStatusAlert($"{FactoryCatalog.GetSpec(newType).DisplayName} is already built here.");
                return false;
            }

            var spec = FactoryCatalog.GetSpec(newType);
            int newCost = GameManager.Instance.GetScaledMachineCost(newType);
            int essCost = GameManager.Instance.GetScaledMachineEssenceCost(newType);
            if (GameManager.Instance.ForgeEssence < essCost)
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                int needEss = essCost - GameManager.Instance.ForgeEssence;
                GameManager.Instance.RaiseStatusAlert($"Need {needEss} more Forge Essence (\u2726) for {spec.DisplayName}!");
                return false;
            }

            int refund = BuiltType != BuildableMachineType.None ? GameManager.Instance.GetScaledMachineCost(BuiltType) : 0;
            int netDelta = newCost - refund;

            if (GameManager.Instance.Cash < netDelta)
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                int missing = netDelta - GameManager.Instance.Cash;
                GameManager.Instance.RaiseStatusAlert($"Need ${missing:N0} more for {spec.DisplayName}!");
                return false;
            }

            if (refund > 0)
                GameManager.Instance.AddCash(refund);

            if (!GameManager.Instance.TrySpendCash(newCost))
                return false;
            if (essCost > 0)
                GameManager.Instance.TrySpendForgeEssence(essCost);

            ClearBuiltMachine();
            SpawnMachine(newType, manager, immediate: false);
            GameManager.Instance.SetSocketMachine(socketId, newType);
            GameManager.Instance.MarkUnlocked("Training_Built");

            ProceduralAudioManager.Instance?.PlayBuildPlace(transform.position);
            SpawnBuildSparks(spec.IsVictoryMachine ? Palette.Unobtainium : Palette.Affordable);

            if (spec.IsVictoryMachine)
                GameManager.Instance.TriggerVictory();
            else
                GameManager.Instance.TriggerMilestoneBanner($"Built {spec.DisplayName} ({spec.EffectLabel})!");

            RefreshBillboard();
            return true;
        }

        public bool TryDemolish()
        {
            if (BuiltType == BuildableMachineType.None || GameManager.Instance == null)
                return false;

            var oldSpec = FactoryCatalog.GetSpec(BuiltType);
            int refund = GameManager.Instance.GetScaledMachineCost(BuiltType);

            ClearBuiltMachine();
            GameManager.Instance.AddCash(refund);
            GameManager.Instance.SetSocketMachine(socketId, BuildableMachineType.None);

            ProceduralAudioManager.Instance?.PlayBuildDemolish(transform.position);
            SpawnBuildSparks(Palette.Amber);
            HUDController.Instance?.SpawnFloatingCash(mountPoint.position + Vector3.up * 1.4f, refund);
            GameManager.Instance.RaiseStatusAlert($"Demolished {oldSpec.DisplayName} (+${refund:N0} 100% Refund)");

            ClearPreview();
            RefreshBillboard();
            return true;
        }

        public string GetHoverPrompt(BuildableMachineType selected, bool demolishMode)
        {
            var gm = GameManager.Instance;
            if (demolishMode)
            {
                if (BuiltType == BuildableMachineType.None)
                    return $"Socket {socketId} (Empty)";
                var oldSpec = FactoryCatalog.GetSpec(BuiltType);
                int demolRefund = gm != null ? gm.GetScaledMachineCost(BuiltType) : oldSpec.Cost;
                return $"[Click] Demolish {oldSpec.DisplayName} (+${demolRefund:N0} Refund)";
            }

            var spec = FactoryCatalog.GetSpec(selected);
            if (!AcceptsMachine(selected))
            {
                return selected == BuildableMachineType.BiomeAutoMiner
                    ? "[INVALID] Auto-Miner only fits the 2 West Side Drill Sockets"
                    : $"[INVALID] Socket {socketId} only accepts {restrictedType}";
            }
            if (BuiltType == selected)
                return $"{spec.DisplayName} Built (Press [X] + Click to Demolish)";

            int selCost = gm != null ? gm.GetScaledMachineCost(selected) : spec.Cost;
            int selEss = gm != null ? gm.GetScaledMachineEssenceCost(selected) : spec.EssenceCost;

            if (BuiltType != BuildableMachineType.None)
            {
                int refund = gm != null ? gm.GetScaledMachineCost(BuiltType) : FactoryCatalog.GetCost(BuiltType);
                int net = selCost - refund;
                return net >= 0
                    ? $"[Click] Replace with {spec.DisplayName} (Net ${net:N0})"
                    : $"[Click] Replace with {spec.DisplayName} (+${-net:N0} Refund)";
            }

            string essNote = selEss > 0 ? $" + {selEss}\u2726" : "";
            return $"[Click] Build {spec.DisplayName} (${selCost:N0}{essNote} | {spec.EffectLabel})";
        }

        private void RestoreFromSave()
        {
            if (GameManager.Instance == null) return;
            var savedType = GameManager.Instance.GetSocketMachine(socketId);
            if (savedType != BuildableMachineType.None && AcceptsMachine(savedType))
            {
                var manager = FactoryBuildManager.Instance;
                SpawnMachine(savedType, manager, immediate: true);
            }
        }

        private void SpawnMachine(BuildableMachineType type, FactoryBuildManager manager, bool immediate)
        {
            BuiltType = type;
            var spec = FactoryCatalog.GetSpec(type);

            if (targetSpine == null)
                targetSpine = FindAnyObjectByType<ConveyorSpine>();

            GameObject prefab = manager != null ? manager.GetMachineVisualPrefab(type) : null;
            if (prefab != null)
            {
                _machineGo = Instantiate(prefab, mountPoint);
                _machineGo.name = $"Built_{type}";
                _machineGo.transform.localPosition = Vector3.zero;
                _machineGo.transform.localRotation = Quaternion.identity;
            }
            else
            {
                _machineGo = BuildFallbackMachineVisual(type, mountPoint);
            }

            var machine = _machineGo.GetComponent<RefineryMachine>();
            if (machine == null) machine = _machineGo.AddComponent<RefineryMachine>();

            Transform animChild = FindAnimWrapper(_machineGo.transform, type);
            if (animChild != null) machine.SetAnimatedWrapper(animChild);

            Material chips = particleChipsMaterial != null
                ? particleChipsMaterial
                : (manager != null ? manager.ParticleChipsMaterial : null);
            machine.SetParticleChipsMaterial(chips);
            machine.Configure(spec.Role, targetSpine, spec.ValueMultiplier, spec.BeltSpeedBoost);
            BuiltMachine = machine;

            if (!immediate)
                StartCoroutine(PopInRoutine(_machineGo.transform));
        }

        private void ClearBuiltMachine()
        {
            if (BuiltMachine != null && targetSpine != null)
                targetSpine.UnregisterStation(BuiltMachine);

            if (_machineGo != null)
                Destroy(_machineGo);

            _machineGo = null;
            BuiltMachine = null;
            BuiltType = BuildableMachineType.None;
        }

        private IEnumerator PopInRoutine(Transform t)
        {
            if (t == null) yield break;
            Vector3 targetScale = t.localScale;
            yield return Ease.Tween(0.30f, p =>
            {
                if (t != null)
                    t.localScale = Vector3.LerpUnclamped(Vector3.zero, targetScale, p);
            }, Ease.OutBack, false);
            if (t != null) t.localScale = targetScale;
        }

        private void EnsurePreviewObject(BuildableMachineType type)
        {
            if (_previewGo != null)
            {
                Destroy(_previewGo);
                _previewGo = null;
            }

            var manager = FactoryBuildManager.Instance;
            GameObject prefab = manager != null ? manager.GetMachineVisualPrefab(type) : null;
            if (prefab != null)
            {
                _previewGo = Instantiate(prefab, mountPoint);
                _previewGo.name = "SocketHologramPreview";
                foreach (var c in _previewGo.GetComponentsInChildren<Collider>(true))
                    Destroy(c);
                foreach (var m in _previewGo.GetComponentsInChildren<RefineryMachine>(true))
                    Destroy(m);
            }
            else
            {
                _previewGo = BuildFallbackMachineVisual(type, mountPoint, stripColliders: true);
                _previewGo.name = "SocketHologramPreview";
            }

            _previewGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            _previewGo.transform.localRotation = Quaternion.identity;

            if (_previewMat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                _previewMat = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
                _previewMat.SetFloat("_Surface", 1f);
                _previewMat.SetFloat("_Blend", 0f);
                _previewMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _previewMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _previewMat.SetFloat("_ZWrite", 0f);
                _previewMat.SetOverrideTag("RenderType", "Transparent");
                _previewMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _previewMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }

            _previewRenderers = _previewGo.GetComponentsInChildren<Renderer>(true);
            foreach (var r in _previewRenderers)
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = _previewMat;
                r.sharedMaterials = mats;
            }
        }

        private void SetPreviewColor(Color color)
        {
            if (_previewMat == null) return;
            _previewMat.SetColor("_BaseColor", color);
            _previewMat.color = color;
        }

        private void RefreshBillboard()
        {
            if (billboardText == null) return;

            bool show = _buildModeActive || _isHovered;
            billboardText.gameObject.SetActive(show);
            if (!show) return;

            bool cb = GameManager.Instance != null && GameManager.Instance.ColorblindMode;
            if (BuiltType == BuildableMachineType.None)
            {
                billboardText.color = Palette.Cobalt;
                billboardText.text = cb ? $"\u25CB {socketId}\n[EMPTY SOCKET]" : $"{socketId}\n[EMPTY SOCKET]";
                billboardText.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            }
            else
            {
                var spec = FactoryCatalog.GetSpec(BuiltType);
                int refund = GameManager.Instance != null ? GameManager.Instance.GetScaledMachineCost(BuiltType) : spec.Cost;
                billboardText.color = Palette.Affordable;
                billboardText.text = $"{spec.DisplayName} ({spec.EffectLabel})\n[X] Refund ${refund:N0}";
                billboardText.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            }
        }

        private void EnsureBillboard()
        {
            if (billboardText == null)
            {
                var bbGo = new GameObject("SocketBillboard");
                bbGo.transform.SetParent(transform, false);
                bbGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
                billboardText = bbGo.AddComponent<TextMeshPro>();
                billboardText.fontSize = 1.45f;
                billboardText.alignment = TextAlignmentOptions.Center;
                billboardText.fontStyle = FontStyles.Bold;
                billboardText.textWrappingMode = TextWrappingModes.NoWrap;
                var rt = bbGo.GetComponent<RectTransform>();
                if (rt != null) rt.sizeDelta = new Vector2(4.6f, 1.3f);
            }

            OreCatalog.ApplyWorldOutline(billboardText, 0.11f);
            WorldPillBackdrop.Attach(billboardText, 0.48f, 0.24f, 1.8f);
        }

        private void SpawnBuildSparks(Color color)
        {
            var go = new GameObject("BuildSparkVFX");
            go.transform.position = mountPoint.position + Vector3.up * 0.65f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = 0.48f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.2f, 6.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.gravityModifier = 1.2f;
            main.startColor = color;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var pr = go.GetComponent<ParticleSystemRenderer>();
            if (particleChipsMaterial != null)
                pr.sharedMaterial = particleChipsMaterial;
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader != null)
                    pr.sharedMaterial = new Material(shader) { color = Palette.PureWhite };
            }

            ps.Emit(18);
            Destroy(go, 1.4f);
        }

        private static Transform FindAnimWrapper(Transform root, BuildableMachineType type)
        {
            if (type == BuildableMachineType.QuantumDuplicator) return root.Find("Duplicator_Prism");
            if (type == BuildableMachineType.CryoRuneInfuser) return root.Find("Infuser_Emitter");
            if (type == BuildableMachineType.BiomeAutoMiner) return root.Find("AutoMiner_Auger");
            if (type == BuildableMachineType.CoreExtractor) return root.Find("Core_Crystal");
            return null;
        }

        private static GameObject BuildFallbackMachineVisual(BuildableMachineType type, Transform parent, bool stripColliders = false)
        {
            var root = new GameObject($"Fallback_{type}");
            root.transform.SetParent(parent, false);

            var body = GameObject.CreatePrimitive(type == BuildableMachineType.CoreExtractor ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            body.transform.localScale = type == BuildableMachineType.CoreExtractor
                ? new Vector3(1.8f, 0.9f, 1.8f)
                : new Vector3(1.5f, 1.2f, 1.5f);

            if (stripColliders)
            {
                var col = body.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }

            var r = body.GetComponent<Renderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null && r != null)
            {
                Color c = type switch
                {
                    BuildableMachineType.OreWasher => Palette.Cobalt,
                    BuildableMachineType.BlastSmelter => Palette.Magma,
                    BuildableMachineType.ForgePress => Palette.BronzeGold,
                    BuildableMachineType.CryoRuneInfuser => Palette.GlacialIce,
                    BuildableMachineType.QuantumDuplicator => Palette.Crystal,
                    BuildableMachineType.TurboRoller => Palette.Amber,
                    BuildableMachineType.BiomeAutoMiner => Palette.Uranium,
                    BuildableMachineType.CoreExtractor => Palette.Unobtainium,
                    _ => Palette.Steel
                };
                r.sharedMaterial = new Material(shader) { color = c };
            }
            return root;
        }
    }
}
