using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.UI;
using TMPro;
using UnityEngine;

namespace DeepCore.World
{
    /// <summary>
    /// Diggable cave rock barrier blocking secret ore pockets.
    /// Breakable with matching Pickaxe power or Dynamite [2]; shatters with URP debris burst
    /// and fully restores on every Mine Collapse cycle.
    /// </summary>
    public class BreakableRockBlock : MonoBehaviour
    {
        [Header("Rock Definition")]
        [SerializeField] private string displayName = "Weak Rock Barrier";
        [SerializeField] private float maxHP = 45f;
        [SerializeField] private int requiredPickaxePower = 10;
        [SerializeField] private bool dynamiteOnly;
        [SerializeField] private bool dynamiteImmune;

        [Header("Visuals")]
        [SerializeField] private Transform visualWrapper;
        [SerializeField] private Collider rockCollider;
        [SerializeField] private Material particleChipsMaterial;
        [SerializeField] private TMP_Text signifierText;

        private float _currentHP;
        private bool _isBroken;
        private Vector3 _baseScale = Vector3.one;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private Coroutine _hitRoutine;
        private Transform _playerCam;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public string DisplayName => displayName;
        public float CurrentHP => _currentHP;
        public float MaxHP => maxHP;
        public int RequiredPower => requiredPickaxePower;
        public bool DynamiteOnly => dynamiteOnly;
        public bool IsBroken => _isBroken;

        private void Awake()
        {
            if (visualWrapper == null && transform.childCount > 0)
                visualWrapper = transform.GetChild(0);
            if (visualWrapper != null)
                _baseScale = visualWrapper.localScale;
            if (rockCollider == null)
                rockCollider = GetComponent<Collider>();

            _renderers = visualWrapper != null
                ? visualWrapper.GetComponentsInChildren<Renderer>(true)
                : GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();
            _currentHP = maxHP;

            if (signifierText != null)
            {
                OreCatalog.ApplyWorldOutline(signifierText, 0.11f);
                WorldPillBackdrop.Attach(signifierText, 0.45f, 0.22f, 1.8f);
            }
        }

        private void LateUpdate()
        {
            if (_isBroken || signifierText == null || !signifierText.gameObject.activeInHierarchy) return;
            if (_playerCam == null && Camera.main != null) _playerCam = Camera.main.transform;
            if (_playerCam != null)
            {
                Vector3 dir = signifierText.transform.position - _playerCam.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    signifierText.transform.rotation = Quaternion.LookRotation(dir);
            }
        }

        public void Configure(string rockName, float hp, int reqPower, bool onlyDynamite = false, Material chipsMat = null, bool immuneToDynamite = false)
        {
            displayName = rockName;
            maxHP = hp;
            _currentHP = hp;
            requiredPickaxePower = reqPower;
            dynamiteOnly = onlyDynamite;
            dynamiteImmune = immuneToDynamite;
            if (chipsMat != null) particleChipsMaterial = chipsMat;
        }

        public bool CanBreakWithPickaxe(int pickaxePower) =>
            !_isBroken && !dynamiteOnly && pickaxePower >= requiredPickaxePower;

        public string GetLockReason() => dynamiteOnly
            ? "Requires Dynamite [2] to breach"
            : dynamiteImmune
                ? $"Blast-Proof! Requires {OreCatalog.GetRequiredPickaxeName(requiredPickaxePower)}"
                : $"Requires {OreCatalog.GetRequiredPickaxeName(requiredPickaxePower)} or Dynamite [2]";

        public bool ApplyDamage(float damage, Vector3 hitPoint, bool fromExplosion = false)
        {
            if (_isBroken) return false;
            if (!fromExplosion && dynamiteOnly) return false;
            if (fromExplosion && dynamiteImmune)
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                FloatingDamagePopup.SpawnCustom(hitPoint + Vector3.up * 1.1f,
                    $"BLAST-PROOF! NEEDS {OreCatalog.GetRequiredPickaxeName(requiredPickaxePower).ToUpperInvariant()}",
                    Palette.GlacialIce, 0.95f, 1.8f);
                return false;
            }

            _currentHP = Mathf.Max(0f, _currentHP - (fromExplosion ? maxHP + 10f : damage));
            PlayHitFeedback(hitPoint);

            if (_currentHP <= 0f)
            {
                Shatter();
                return true;
            }
            return false;
        }

        public void RestoreOnCollapse()
        {
            StopAllCoroutines();
            _isBroken = false;
            _currentHP = maxHP;
            SetEmissionBoost(Palette.Clear, 0f);

            if (rockCollider != null) rockCollider.enabled = true;
            if (visualWrapper != null)
            {
                visualWrapper.gameObject.SetActive(true);
                visualWrapper.localScale = _baseScale;
            }
            if (signifierText != null) signifierText.gameObject.SetActive(true);
        }

        private void PlayHitFeedback(Vector3 hitPoint)
        {
            SpawnDebrisBurst(hitPoint, 8);
            if (_hitRoutine != null) StopCoroutine(_hitRoutine);
            _hitRoutine = StartCoroutine(HitFlashRoutine());
        }

        private IEnumerator HitFlashRoutine()
        {
            SetEmissionBoost(Palette.PureWhite, 1.5f);
            if (visualWrapper != null)
                yield return Ease.PunchScale(visualWrapper, _baseScale, 0.90f, 0.11f, false);
            else
                yield return new WaitForSeconds(0.08f);
            SetEmissionBoost(Palette.Clear, 0f);
        }

        private void Shatter()
        {
            _isBroken = true;
            ProceduralAudioManager.Instance?.PlayOreShatter(transform.position);
            SpawnDebrisBurst(transform.position + Vector3.up * 1.1f, 24);
            GameManager.Instance?.RaiseStatusAlert($"Breached {displayName}!");

            if (rockCollider != null) rockCollider.enabled = false;
            if (signifierText != null) signifierText.gameObject.SetActive(false);
            StartCoroutine(CollapseScaleRoutine());
        }

        private IEnumerator CollapseScaleRoutine()
        {
            if (visualWrapper != null)
            {
                yield return Ease.Tween(0.20f, t =>
                {
                    if (visualWrapper != null)
                        visualWrapper.localScale = Vector3.Lerp(_baseScale, Vector3.zero, t);
                }, Ease.OutCubic, false);
                visualWrapper.gameObject.SetActive(false);
            }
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

        private void SpawnDebrisBurst(Vector3 pos, int count)
        {
            var go = new GameObject("RockDebrisVFX");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = 0.65f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            main.gravityModifier = 1.6f;
            main.startColor = Palette.SoftRock;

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

            ps.Emit(count);
            Destroy(go, 1.8f);
        }
    }
}
