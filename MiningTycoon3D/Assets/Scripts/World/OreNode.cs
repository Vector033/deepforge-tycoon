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
        private Vector3 _baseWrapperScale = Vector3.one;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private Coroutine _hitAnimRoutine;
        private Coroutine _scannerRoutine;
        private Coroutine _respawnRoutine;
        private Transform _playerTransform;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public OreType Type => oreType;
        public float CurrentHP => _currentHP;
        public float MaxHP => maxHP;
        public bool IsDepleted => _isDepleted;
        public int RequiredPower => overrideRequiredPower > 0
            ? overrideRequiredPower
            : OreCatalog.GetRequiredPower(oreType);

        public string DisplayTitle => GameManager.Instance != null && GameManager.Instance.ColorblindMode
            ? $"{OreCatalog.GetRarityGlyph(oreType)} {OreCatalog.GetDisplayName(oreType)}"
            : OreCatalog.GetDisplayName(oreType);

        private void Awake()
        {
            if (visualWrapper == null && transform.childCount > 0)
                visualWrapper = transform.GetChild(0);
            if (visualWrapper != null)
                _baseWrapperScale = visualWrapper.localScale;
            if (nodeCollider == null)
                nodeCollider = GetComponent<Collider>();

            _renderers = visualWrapper != null
                ? visualWrapper.GetComponentsInChildren<Renderer>(true)
                : GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();
            _currentHP = maxHP;

            EnsureChipParticles();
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

            if (_playerTransform != null)
            {
                if (rarityBadgeText != null && rarityBadgeText.gameObject.activeInHierarchy)
                    FaceCamera(rarityBadgeText.transform);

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
            maxHP = hp;
            _currentHP = hp;
            overrideRequiredPower = reqPower;
            RefreshBadge();
        }

        public bool CanMine(int pickaxePower) => !_isDepleted && pickaxePower >= RequiredPower;

        public string GetLockReason() =>
            $"Requires {OreCatalog.GetRequiredPickaxeName(RequiredPower)}";

        /// <summary>
        /// Applies mining damage. Returns true if the ore shattered and granted an item.
        /// </summary>
        public bool ApplyDamage(float damage, Vector3 hitPoint, bool fromExplosion = false)
        {
            if (_isDepleted) return false;

            _currentHP = Mathf.Max(0f, _currentHP - damage);
            PlayHitFeedback(hitPoint);

            if (_currentHP <= 0f)
            {
                Shatter(fromExplosion);
                return true;
            }
            return false;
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
            SetEmissionBoost(Palette.Clear, 0f);
        }

        private void Shatter(bool fromExplosion)
        {
            _isDepleted = true;
            ProceduralAudioManager.Instance?.PlayOreShatter();

            if (GameManager.Instance != null)
                GameManager.Instance.TryAddOre(oreType);

            if (scannerBeaconRoot != null)
                scannerBeaconRoot.SetActive(false);

            if (chipParticles != null)
            {
                chipParticles.transform.position = transform.position + Vector3.up * 0.6f;
                var main = chipParticles.main;
                main.startColor = OreCatalog.GetColor(oreType);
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
            SetEmissionBoost(Palette.Clear, 0f);
            if (nodeCollider != null) nodeCollider.enabled = true;
            if (visualWrapper != null)
            {
                visualWrapper.gameObject.SetActive(true);
                visualWrapper.localScale = _baseWrapperScale;
            }
            RefreshBadge();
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
            if (nodeCollider != null) nodeCollider.enabled = true;

            if (visualWrapper != null)
            {
                visualWrapper.gameObject.SetActive(true);
                yield return Ease.Tween(0.28f, t =>
                {
                    if (visualWrapper != null)
                        visualWrapper.localScale = Vector3.LerpUnclamped(Vector3.zero, _baseWrapperScale, t);
                }, Ease.OutBack, false);
                visualWrapper.localScale = _baseWrapperScale;
            }
            RefreshBadge();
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
    }
}
