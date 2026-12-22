using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.UI;
using TMPro;
using UnityEngine;

namespace DeepCore.World
{
    /// <summary>
    /// Mineable ore vein with HP, Pickaxe Power Anti-Affordance check,
    /// hit flash + chip particles, respawn timer, Scanner beacon, and Colorblind rarity glyph.
    /// </summary>
    public class OreNode : MonoBehaviour
    {
        [Header("Ore Definition")]
        [SerializeField] private OreType oreType = OreType.Tin;
        [SerializeField] private RockArchetype rockArchetype = RockArchetype.Pebble;
        [SerializeField] private bool useArchetypeLoot = true;
        [SerializeField] private float maxHP = 30f;
        [SerializeField] private int overrideRequiredPower = -1;
        [SerializeField] private float respawnSeconds = 8f;

        [Header("Wrapper & Visuals")]
        [Tooltip("Child transform holding the meshes; animated without moving the root collider.")]
        [SerializeField] private Transform visualWrapper;
        [SerializeField] private Collider nodeCollider;
        [SerializeField] private ParticleSystem chipParticles;
        [SerializeField] private Material particleChipsMaterial;

        [Header("Accessibility & Scanner")]
        [SerializeField] private TMP_Text rarityBadgeText;
        [SerializeField] private GameObject scannerBeaconRoot;
        [SerializeField] private TMP_Text scannerDistanceText;

        private float _currentHP;
        private bool _isDepleted;
        private int _fractureStage; // 0=100%, 1=<=60%, 2=<=25%, 3=0%
        private Vector3 _baseWrapperScale = Vector3.one;
        private Vector3 _baseWrapperLocalPos = Vector3.zero;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private Coroutine _hitAnimRoutine;
        private Coroutine _scannerRoutine;
        private Coroutine _respawnRoutine;
        private Transform _playerTransform;
        private GameObject _worldHpRoot;
        private TMP_Text _worldHpText;
        private Transform _worldHpFill;
        private Renderer _worldHpFillRenderer;
        private static Mesh _sharedQuadMesh;
        private static Material _sharedBarBgMat;
        private static Material _sharedBarFillMat;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public OreType Type => oreType;
        public RockArchetype Archetype => rockArchetype;
        public float CurrentHP => _currentHP;
        public float MaxHP => maxHP;
        public bool IsDepleted => _isDepleted;
        public int RequiredPower => overrideRequiredPower > 0
            ? overrideRequiredPower
            : (useArchetypeLoot ? OreCatalog.GetRequiredPower(rockArchetype) : OreCatalog.GetRequiredPower(oreType));

        public string DisplayTitle
        {
            get
            {
                string name = useArchetypeLoot ? OreCatalog.GetRockDisplayName(rockArchetype) : OreCatalog.GetDisplayName(oreType);
                return GameManager.Instance != null && GameManager.Instance.ColorblindMode
                    ? $"{OreCatalog.GetRarityGlyph(oreType)} {name}"
                    : name;
            }
        }

        private void Awake()
        {
            if (visualWrapper == null && transform.childCount > 0)
                visualWrapper = transform.GetChild(0);
            if (visualWrapper != null)
            {
                _baseWrapperScale = visualWrapper.localScale;
                _baseWrapperLocalPos = visualWrapper.localPosition;
            }
            if (nodeCollider == null)
                nodeCollider = GetComponent<Collider>();

            _renderers = visualWrapper != null
                ? visualWrapper.GetComponentsInChildren<Renderer>(true)
                : GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();
            if (rockArchetype == RockArchetype.Pebble && oreType != OreType.Tin && oreType != OreType.Copper)
                rockArchetype = OreCatalog.GetRockArchetypeForOre(oreType);
            _currentHP = maxHP;

            EnsureChipParticles();
            EnsureWorldHpBar();
            if (rarityBadgeText != null)
            {
                OreCatalog.ApplyWorldOutline(rarityBadgeText, 0.11f);
                WorldPillBackdrop.Attach(rarityBadgeText, 0.36f, 0.18f, 1.35f);
            }
            if (scannerDistanceText != null)
            {
                OreCatalog.ApplyWorldOutline(scannerDistanceText, 0.11f);
                WorldPillBackdrop.Attach(scannerDistanceText, 0.40f, 0.20f, 1.55f);
            }
            if (scannerBeaconRoot != null)
                scannerBeaconRoot.SetActive(false);
        }

        private void OnEnable()
        {
            var gm = GameManager.EnsureExists();
            gm.OnSettingsChanged += RefreshBadge;
            RefreshBadge();
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnSettingsChanged -= RefreshBadge;
        }

        private void Start()
        {
            var cam = Camera.main;
            if (cam != null) _playerTransform = cam.transform;
            RefreshBadge();
        }

        private void LateUpdate()
        {
            if (_playerTransform == null && Camera.main != null)
                _playerTransform = Camera.main.transform;

            if (visualWrapper != null && !_isDepleted && _fractureStage == 2)
            {
                float wob = Mathf.Sin(Time.time * 28f) * 0.022f;
                float pulse = 1.4f + Mathf.Sin(Time.time * 12f) * 0.6f;
                visualWrapper.localPosition = _baseWrapperLocalPos + new Vector3(wob, 0f, -wob * 0.7f);
                if (_hitAnimRoutine == null)
                    SetEmissionBoost(OreCatalog.GetColor(oreType), pulse);
            }
            else if (visualWrapper != null && _fractureStage < 2 && _hitAnimRoutine == null)
            {
                visualWrapper.localPosition = _baseWrapperLocalPos;
            }

            if (_playerTransform != null)
            {
                if (rarityBadgeText != null && rarityBadgeText.gameObject.activeInHierarchy)
                    FaceCamera(rarityBadgeText.transform);

                if (_worldHpRoot != null && _worldHpRoot.activeSelf)
                    FaceCamera(_worldHpRoot.transform);

                if (scannerBeaconRoot != null && scannerBeaconRoot.activeSelf)
                {
                    FaceCamera(scannerBeaconRoot.transform);
                    if (scannerDistanceText != null)
                    {
                        float dist = Vector3.Distance(_playerTransform.position, transform.position);
                        scannerDistanceText.text = $"{OreCatalog.GetRarityGlyph(oreType)} {oreType} {dist:F0}m";
                    }
                }
            }
        }

        public void Configure(OreType type, float hp, int reqPower = -1)
        {
            oreType = type;
            rockArchetype = OreCatalog.GetRockArchetypeForOre(type);
            maxHP = hp;
            _currentHP = hp;
            overrideRequiredPower = reqPower;
            RefreshBadge();
            RefreshWorldHpBar();
        }

        public void ConfigureArchetype(RockArchetype arch, OreType primaryOre, float? overrideHp = null, int reqPower = -1)
        {
            rockArchetype = arch;
            oreType = primaryOre;
            useArchetypeLoot = true;
            var stats = OreCatalog.GetRockStats(arch);
            maxHP = overrideHp ?? stats.hp;
            _currentHP = maxHP;
            overrideRequiredPower = reqPower > 0 ? reqPower : stats.requiredPower;
            RefreshBadge();
            RefreshWorldHpBar();
        }

        public bool CanMine(int pickaxePower) => !_isDepleted && pickaxePower >= RequiredPower;

        public string GetLockReason() =>
            $"Requires {OreCatalog.GetRequiredPickaxeName(RequiredPower)}";

        /// <summary>
        /// Applies mining damage. Returns true if the ore shattered and granted an item.
        /// </summary>
        public bool ApplyDamage(float damage, Vector3 hitPoint, bool fromExplosion = false, float luckBonus = 0f)
        {
            if (_isDepleted) return false;

            _currentHP = Mathf.Max(0f, _currentHP - damage);
            UpdateFractureStage();
            PlayHitFeedback(hitPoint);
            RefreshWorldHpBar();

            if (_currentHP <= 0f)
            {
                Shatter(fromExplosion, luckBonus);
                return true;
            }
            return false;
        }

        private void UpdateFractureStage()
        {
            float ratio = maxHP > 0f ? _currentHP / maxHP : 0f;
            int newStage = ratio <= 0f ? 3 : (ratio <= 0.25f ? 2 : (ratio <= 0.60f ? 1 : 0));
            if (newStage > _fractureStage)
            {
                _fractureStage = newStage;
                if (chipParticles != null && newStage < 3)
                {
                    chipParticles.transform.position = transform.position + Vector3.up * 0.65f;
                    var main = chipParticles.main;
                    main.startColor = OreCatalog.GetColor(oreType);
                    chipParticles.Emit(newStage == 2 ? 12 : 7);
                }
            }
        }

        public void HighlightForScanner(float duration = 6f)
        {
            if (_isDepleted) return;
            if (_scannerRoutine != null) StopCoroutine(_scannerRoutine);
            _scannerRoutine = StartCoroutine(ScannerHighlightRoutine(duration));
        }

        private void RefreshBadge()
        {
            if (rarityBadgeText == null) return;
            bool show = !_isDepleted && (GameManager.Instance != null && GameManager.Instance.ColorblindMode);
            rarityBadgeText.gameObject.SetActive(show);
            if (show)
            {
                rarityBadgeText.text = $"{OreCatalog.GetRarityGlyph(oreType)} {oreType}";
                rarityBadgeText.color = OreCatalog.GetColor(oreType);
            }
        }

        private void PlayHitFeedback(Vector3 hitPoint)
        {
            if (chipParticles != null)
            {
                chipParticles.transform.position = hitPoint;
                var main = chipParticles.main;
                main.startColor = OreCatalog.GetColor(oreType);
                chipParticles.Play();
            }

            if (_hitAnimRoutine != null) StopCoroutine(_hitAnimRoutine);
            _hitAnimRoutine = StartCoroutine(HitFlashAndPunchRoutine());
        }

        private IEnumerator HitFlashAndPunchRoutine()
        {
            SetEmissionBoost(Palette.PureWhite, 1.8f);
            if (visualWrapper != null)
                yield return Ease.PunchScale(visualWrapper, _baseWrapperScale, 0.88f, 0.12f, false);
            else
                yield return new WaitForSeconds(0.08f);

            if (_fractureStage == 1)
                SetEmissionBoost(OreCatalog.GetColor(oreType), 0.55f);
            else if (_fractureStage == 2)
                SetEmissionBoost(OreCatalog.GetColor(oreType), 1.65f);
            else
                SetEmissionBoost(Palette.Clear, 0f);

            _hitAnimRoutine = null;
        }

        private void Shatter(bool fromExplosion, float luckBonus = 0f)
        {
            _isDepleted = true;
            _fractureStage = 3;
            ProceduralAudioManager.Instance?.PlayOreShatter(transform.position);
            QuestManager.EnsureExists().RecordRockMined(rockArchetype);

            OreType dropped = useArchetypeLoot ? OreCatalog.RollLoot(rockArchetype, luckBonus) : oreType;
            OreMagnetChunk.SpawnBurst(transform.position, dropped, visualCount: 3, grantCount: 1);

            if (scannerBeaconRoot != null)
                scannerBeaconRoot.SetActive(false);
            if (_worldHpRoot != null)
                _worldHpRoot.SetActive(false);

            if (chipParticles != null)
            {
                chipParticles.transform.position = transform.position + Vector3.up * 0.6f;
                var main = chipParticles.main;
                main.startColor = OreCatalog.GetColor(dropped);
                chipParticles.Emit(fromExplosion ? 18 : 12);
            }

            RefreshBadge();
            if (_respawnRoutine != null) StopCoroutine(_respawnRoutine);
            _respawnRoutine = StartCoroutine(DepleteAndRespawnRoutine());
        }

        public void RestoreImmediately()
        {
            if (_respawnRoutine != null)
            {
                StopCoroutine(_respawnRoutine);
                _respawnRoutine = null;
            }
            if (_hitAnimRoutine != null)
            {
                StopCoroutine(_hitAnimRoutine);
                _hitAnimRoutine = null;
            }

            _currentHP = maxHP;
            _isDepleted = false;
            _fractureStage = 0;
            SetEmissionBoost(Palette.Clear, 0f);
            if (nodeCollider != null) nodeCollider.enabled = true;
            if (visualWrapper != null)
            {
                visualWrapper.gameObject.SetActive(true);
                visualWrapper.localScale = _baseWrapperScale;
                visualWrapper.localPosition = _baseWrapperLocalPos;
            }
            RefreshBadge();
            RefreshWorldHpBar();
        }

        private IEnumerator DepleteAndRespawnRoutine()
        {
            if (nodeCollider != null) nodeCollider.enabled = false;
            if (visualWrapper != null)
            {
                yield return Ease.Tween(0.16f, t =>
                {
                    if (visualWrapper != null)
                        visualWrapper.localScale = Vector3.Lerp(_baseWrapperScale, Vector3.zero, t);
                }, Ease.OutCubic, false);
                visualWrapper.gameObject.SetActive(false);
            }

            yield return new WaitForSeconds(respawnSeconds);

            _currentHP = maxHP;
            _isDepleted = false;
            _fractureStage = 0;
            SetEmissionBoost(Palette.Clear, 0f);
            if (nodeCollider != null) nodeCollider.enabled = true;

            if (visualWrapper != null)
            {
                visualWrapper.gameObject.SetActive(true);
                visualWrapper.localPosition = _baseWrapperLocalPos;
                yield return Ease.Tween(0.28f, t =>
                {
                    if (visualWrapper != null)
                        visualWrapper.localScale = Vector3.LerpUnclamped(Vector3.zero, _baseWrapperScale, t);
                }, Ease.OutBack, false);
                visualWrapper.localScale = _baseWrapperScale;
            }
            RefreshBadge();
            RefreshWorldHpBar();
        }

        private IEnumerator ScannerHighlightRoutine(float duration)
        {
            if (scannerBeaconRoot != null)
                scannerBeaconRoot.SetActive(true);

            Color pulseColor = OreCatalog.GetColor(oreType);
            float elapsed = 0f;
            while (elapsed < duration && !_isDepleted)
            {
                elapsed += Time.deltaTime;
                float pulse = 1.2f + Mathf.Sin(elapsed * 6f) * 0.8f;
                SetEmissionBoost(pulseColor, pulse);
                yield return null;
            }

            SetEmissionBoost(Palette.Clear, 0f);
            if (scannerBeaconRoot != null)
                scannerBeaconRoot.SetActive(false);
        }

        private void SetEmissionBoost(Color color, float intensity)
        {
            if (_renderers == null) return;
            foreach (var r in _renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorId, intensity > 0f ? Palette.Hdr(color, intensity) : Palette.Clear);
                r.SetPropertyBlock(_mpb);
            }
        }

        private void EnsureChipParticles()
        {
            if (chipParticles != null) return;
            var psGo = new GameObject("ChipParticles");
            psGo.transform.SetParent(transform);
            psGo.transform.localPosition = Vector3.up * 0.6f;

            chipParticles = psGo.AddComponent<ParticleSystem>();
            chipParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = chipParticles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.4f;
            main.startLifetime = 0.45f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.6f, 5.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            main.gravityModifier = 1.4f;
            main.maxParticles = 32;
            main.startColor = OreCatalog.GetColor(oreType);

            var emission = chipParticles.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });

            var shape = chipParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var pr = psGo.GetComponent<ParticleSystemRenderer>();
            if (particleChipsMaterial != null)
            {
                pr.sharedMaterial = particleChipsMaterial;
            }
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader != null)
                    pr.sharedMaterial = new Material(shader) { color = Palette.PureWhite };
            }
        }

        private void FaceCamera(Transform target)
        {
            Vector3 dir = target.position - _playerTransform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                target.rotation = Quaternion.LookRotation(dir);
        }

        private void EnsureWorldHpBar()
        {
            if (_worldHpRoot != null) return;
            _worldHpRoot = new GameObject("ForgeWorldHpBar");
            _worldHpRoot.transform.SetParent(transform, false);
            _worldHpRoot.transform.localPosition = new Vector3(0f, 1.85f, 0f);

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(_worldHpRoot.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            _worldHpText = txtGo.AddComponent<TextMeshPro>();
            _worldHpText.fontSize = 1.25f;
            _worldHpText.alignment = TextAlignmentOptions.Center;
            _worldHpText.fontStyle = FontStyles.Bold;
            _worldHpText.textWrappingMode = TextWrappingModes.NoWrap;
            var rt = txtGo.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(4.0f, 0.9f);
            OreCatalog.ApplyWorldOutline(_worldHpText, 0.10f);
            WorldPillBackdrop.Attach(_worldHpText, 0.34f, 0.14f, 1.3f);

            if (_sharedQuadMesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
                _sharedQuadMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);
            }
            if (_sharedBarBgMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit");
                _sharedBarBgMat = new Material(sh) { name = "Mat_WorldHpBg" };
                _sharedBarBgMat.SetColor(BaseColorId, Palette.ObsidianBg);
            }
            if (_sharedBarFillMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit");
                _sharedBarFillMat = new Material(sh) { name = "Mat_WorldHpFill" };
                _sharedBarFillMat.SetColor(BaseColorId, Palette.BronzeBright);
            }

            var bgGo = new GameObject("BarBg");
            bgGo.transform.SetParent(_worldHpRoot.transform, false);
            bgGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            bgGo.transform.localScale = new Vector3(1.5f, 0.10f, 1f);
            bgGo.AddComponent<MeshFilter>().sharedMesh = _sharedQuadMesh;
            bgGo.AddComponent<MeshRenderer>().sharedMaterial = _sharedBarBgMat;

            var fillGo = new GameObject("BarFill");
            fillGo.transform.SetParent(_worldHpRoot.transform, false);
            fillGo.transform.localPosition = new Vector3(0f, 0f, 0f);
            fillGo.transform.localScale = new Vector3(1.46f, 0.07f, 1f);
            fillGo.AddComponent<MeshFilter>().sharedMesh = _sharedQuadMesh;
            _worldHpFillRenderer = fillGo.AddComponent<MeshRenderer>();
            _worldHpFillRenderer.sharedMaterial = _sharedBarFillMat;
            _worldHpFill = fillGo.transform;

            _worldHpRoot.SetActive(false);
        }

        private void RefreshWorldHpBar()
        {
            if (_worldHpRoot == null) return;
            bool damaged = !_isDepleted && _currentHP < maxHP - 0.01f;
            _worldHpRoot.SetActive(damaged);
            if (!damaged) return;

            float ratio = maxHP > 0f ? Mathf.Clamp01(_currentHP / maxHP) : 0f;
            string glyph = (GameManager.Instance != null && GameManager.Instance.ColorblindMode)
                ? $"{OreCatalog.GetRarityGlyph(oreType)} "
                : "";
            string rockTitle = useArchetypeLoot ? OreCatalog.GetRockDisplayName(rockArchetype) : OreCatalog.GetDisplayName(oreType);

            if (_worldHpText != null)
            {
                _worldHpText.color = Palette.TextPrimary;
                _worldHpText.text = $"{glyph}{rockTitle}  {Mathf.CeilToInt(_currentHP)} HP\nv";
            }

            if (_worldHpFill != null)
            {
                float fullW = 1.46f;
                float w = Mathf.Max(0.02f, fullW * ratio);
                _worldHpFill.localScale = new Vector3(w, 0.07f, 1f);
                _worldHpFill.localPosition = new Vector3(-(fullW - w) * 0.5f, 0f, 0f);
            }
        }
    }
}
