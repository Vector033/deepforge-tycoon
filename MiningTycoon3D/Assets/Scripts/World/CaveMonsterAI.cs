using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.Player;
using DeepCore.UI;
using TMPro;
using UnityEngine;

namespace DeepCore.World
{
    public enum MonsterArchetype
    {
        CrystalCrawler,
        MagmaGolem
    }

    /// <summary>
    /// Cave monster AI with patrol, 10m aggro, 0.75s glowing red Telegraph Ring + charge SFX
    /// before lunging, Pickaxe/Dynamite damage + knockback + world-space Pill HP bar,
    /// direct bonus ore drop on defeat, and Mine Collapse respawn.
    /// </summary>
    public class CaveMonsterAI : MonoBehaviour
    {
        private enum AIState
        {
            Patrol,
            Chase,
            Telegraph,
            Lunge,
            Cooldown
        }

        [Header("Archetype & Stats")]
        [SerializeField] private MonsterArchetype archetype = MonsterArchetype.CrystalCrawler;
        [SerializeField] private float maxHP = 60f;
        [SerializeField] private float attackDamage = 20f;
        [SerializeField] private OreType dropOre = OreType.Crystal;
        [SerializeField] private float aggroRange = 10f;
        [SerializeField] private float attackRange = 2.6f;
        [SerializeField] private float patrolRadius = 4.2f;
        [SerializeField] private float maxLeashDistance = 18f;
        [SerializeField] private float moveSpeed = 3.8f;
        [SerializeField] private float lungeSpeed = 10.5f;
        [SerializeField] private float telegraphDuration = 0.75f;
        [SerializeField] private bool isTrainingDummy;

        [Header("Visuals & Hierarchy")]
        [SerializeField] private Transform visualWrapper;
        [SerializeField] private Collider bodyCollider;
        [SerializeField] private Material particleChipsMaterial;
        [SerializeField] private TMP_Text hpPillText;

        private AIState _state = AIState.Patrol;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Vector3 _patrolTarget;
        private Vector3 _lungeDir;
        private Vector3 _knockbackVel;
        private float _currentHP;
        private float _stateTimer;
        private bool _isDefeated;
        private bool _dealtLungeDamage;

        private Transform _playerTransform;
        private PlayerFPSController _playerFps;
        private Transform _cameraTransform;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private GameObject _telegraphRing;
        private Material _telegraphMat;
        private Coroutine _hitFlashRoutine;
        private Vector3 _baseScale = Vector3.one;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public string MonsterTitle => archetype == MonsterArchetype.MagmaGolem ? "Magma Golem" : "Crystal Crawler";
        public float CurrentHP => _currentHP;
        public float MaxHP => maxHP;
        public bool IsDefeated => _isDefeated;

        private void Awake()
        {
            _homePosition = transform.position;
            _homeRotation = transform.rotation;

            if (visualWrapper == null && transform.childCount > 0)
                visualWrapper = transform.GetChild(0);
            if (visualWrapper != null)
                _baseScale = visualWrapper.localScale;
            if (bodyCollider == null)
                bodyCollider = GetComponent<Collider>();

            _renderers = visualWrapper != null
                ? visualWrapper.GetComponentsInChildren<Renderer>(true)
                : GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();

            ApplyArchetypeDefaultsIfUnset();
            _currentHP = maxHP;

            EnsureTelegraphRing();
            EnsureHpPill();
            PickNextPatrolTarget();
        }

        private void Start()
        {
            CachePlayer();
            RefreshHpPill();
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (_isDefeated || gm == null || gm.CurrentState != GameState.Playing || gm.IsModalOverlayOpen)
                return;

            CachePlayer();
            float dt = Time.deltaTime;

            if (_knockbackVel.sqrMagnitude > 0.01f)
            {
                Vector3 kbStep = _knockbackVel * dt;
                kbStep.y = 0f;
                transform.position += kbStep;
                _knockbackVel = Vector3.Lerp(_knockbackVel, Vector3.zero, dt * 8f);
            }

            if (isTrainingDummy)
            {
                UpdateDummyBehaviour(dt);
                return;
            }

            float distToPlayer = _playerTransform != null
                ? Vector3.Distance(FlatPos(transform.position), FlatPos(_playerTransform.position))
                : float.MaxValue;
            bool verticalNear = _playerTransform != null && Mathf.Abs(_playerTransform.position.y - transform.position.y) < 4.5f;
            float distFromHome = Vector3.Distance(FlatPos(transform.position), FlatPos(_homePosition));

            switch (_state)
            {
                case AIState.Patrol:
                    PatrolTick(dt);
                    if (verticalNear && distToPlayer <= aggroRange && distFromHome < maxLeashDistance)
                        _state = AIState.Chase;
                    break;

                case AIState.Chase:
                    if (!verticalNear || _playerTransform == null || distFromHome > maxLeashDistance || distToPlayer > aggroRange * 1.45f)
                    {
                        _state = AIState.Patrol;
                        PickNextPatrolTarget();
                        break;
                    }
                    if (distToPlayer <= attackRange)
                    {
                        StartTelegraph();
                        break;
                    }
                    MoveToward(FlatPos(_playerTransform.position), moveSpeed, dt);
                    break;

                case AIState.Telegraph:
                    _stateTimer -= dt;
                    FaceTarget(FlatPos(_playerTransform != null ? _playerTransform.position : transform.position + transform.forward), dt * 10f);
                    UpdateTelegraphPulse();
                    if (_stateTimer <= 0f)
                        StartLunge();
                    break;

                case AIState.Lunge:
                    _stateTimer -= dt;
                    transform.position += _lungeDir * (lungeSpeed * dt);
                    if (!_dealtLungeDamage && _playerTransform != null &&
                        Vector3.Distance(FlatPos(transform.position), FlatPos(_playerTransform.position)) <= attackRange + 0.4f &&
                        Mathf.Abs(_playerTransform.position.y - transform.position.y) < 3.0f)
                    {
                        _dealtLungeDamage = true;
                        GameManager.Instance?.DamagePlayer(attackDamage, MonsterTitle);
                        _playerFps?.TriggerCameraShake(0.14f, 0.18f);
                    }
                    if (_stateTimer <= 0f)
                    {
                        _state = AIState.Cooldown;
                        _stateTimer = 1.15f;
                    }
                    break;

                case AIState.Cooldown:
                    _stateTimer -= dt;
                    if (_playerTransform != null)
                        FaceTarget(FlatPos(_playerTransform.position), dt * 6f);
                    if (_stateTimer <= 0f)
                        _state = AIState.Chase;
                    break;
            }

            AnimateIdleBob(dt);
        }

        private void LateUpdate()
        {
            if (_isDefeated || hpPillText == null) return;
            if (_cameraTransform == null && Camera.main != null)
                _cameraTransform = Camera.main.transform;

            if (_cameraTransform != null && hpPillText.gameObject.activeInHierarchy)
            {
                Vector3 dir = hpPillText.transform.position - _cameraTransform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    hpPillText.transform.rotation = Quaternion.LookRotation(dir);
            }
        }

        public void Configure(MonsterArchetype type, Material chipsMat = null, bool trainingDummy = false)
        {
            archetype = type;
            isTrainingDummy = trainingDummy;
            if (chipsMat != null) particleChipsMaterial = chipsMat;

            if (type == MonsterArchetype.MagmaGolem)
            {
                maxHP = 140f;
                attackDamage = 30f;
                dropOre = OreType.Unobtainium;
                moveSpeed = 2.4f;
                lungeSpeed = 8.2f;
                attackRange = 3.0f;
            }
            else
            {
                maxHP = 60f;
                attackDamage = 20f;
                dropOre = OreType.Crystal;
                moveSpeed = 3.8f;
                lungeSpeed = 10.5f;
                attackRange = 2.6f;
            }

            _currentHP = maxHP;
            RefreshHpPill();
        }

        public void TakeDamage(float damage, Vector3 knockbackDir, float knockbackForce = 4.5f, bool fromExplosion = false)
        {
            if (_isDefeated) return;

            _currentHP = Mathf.Max(0f, _currentHP - damage);
            knockbackDir.y = 0f;
            if (knockbackDir.sqrMagnitude > 0.001f)
                _knockbackVel = knockbackDir.normalized * (fromExplosion ? knockbackForce * 1.4f : knockbackForce);

            ProceduralAudioManager.Instance?.PlayMonsterHit();
            SpawnParticles(transform.position + Vector3.up * 0.9f, Palette.TelegraphRed, 10);
            RefreshHpPill();

            if (_hitFlashRoutine != null) StopCoroutine(_hitFlashRoutine);
            _hitFlashRoutine = StartCoroutine(HitFlashRoutine());

            if (_state == AIState.Patrol && _playerTransform != null)
                _state = AIState.Chase;

            if (_currentHP <= 0f)
                Defeat();
        }

        public void RespawnOnCollapse()
        {
            StopAllCoroutines();
            _isDefeated = false;
            _currentHP = maxHP;
            _state = AIState.Patrol;
            _knockbackVel = Vector3.zero;
            transform.position = _homePosition;
            transform.rotation = _homeRotation;

            SetEmissionBoost(Palette.Clear, 0f);
            if (_telegraphRing != null) _telegraphRing.SetActive(false);
            if (bodyCollider != null) bodyCollider.enabled = true;
            if (visualWrapper != null)
            {
                visualWrapper.gameObject.SetActive(true);
                visualWrapper.localScale = _baseScale;
            }

            PickNextPatrolTarget();
            RefreshHpPill();
        }

        private void UpdateDummyBehaviour(float dt)
        {
            if (_playerTransform == null) return;
            float dist = Vector3.Distance(FlatPos(transform.position), FlatPos(_playerTransform.position));
            if (_state == AIState.Telegraph)
            {
                _stateTimer -= dt;
                UpdateTelegraphPulse();
                if (_stateTimer <= 0f)
                {
                    if (_telegraphRing != null) _telegraphRing.SetActive(false);
                    _state = AIState.Cooldown;
                    _stateTimer = 2.0f;
                }
            }
            else if (_state == AIState.Cooldown)
            {
                _stateTimer -= dt;
                if (_stateTimer <= 0f) _state = AIState.Patrol;
            }
            else if (dist <= attackRange + 1.2f)
            {
                StartTelegraph();
            }
            else
            {
                FaceTarget(FlatPos(_playerTransform.position), dt * 4f);
            }
            AnimateIdleBob(dt);
        }

        private void PatrolTick(float dt)
        {
            Vector3 target = FlatPos(_patrolTarget);
            if (Vector3.Distance(FlatPos(transform.position), target) <= 0.45f)
            {
                _stateTimer -= dt;
                if (_stateTimer <= 0f)
                    PickNextPatrolTarget();
            }
            else
            {
                MoveToward(target, moveSpeed * 0.55f, dt);
            }
        }

        private void PickNextPatrolTarget()
        {
            Vector2 offset = Random.insideUnitCircle * patrolRadius;
            _patrolTarget = _homePosition + new Vector3(offset.x, 0f, offset.y);
            _stateTimer = Random.Range(0.8f, 1.8f);
        }

        private void StartTelegraph()
        {
            _state = AIState.Telegraph;
            _stateTimer = telegraphDuration;
            _dealtLungeDamage = false;
            ProceduralAudioManager.Instance?.PlayMonsterTelegraph();

            if (_telegraphRing != null)
            {
                _telegraphRing.SetActive(true);
                _telegraphRing.transform.localScale = new Vector3(attackRange * 1.4f, 0.03f, attackRange * 1.4f);
            }
        }

        private void UpdateTelegraphPulse()
        {
            if (_telegraphRing == null) return;
            float p = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.1f, telegraphDuration));
            float scale = Mathf.Lerp(attackRange * 1.15f, attackRange * 1.9f, p);
            _telegraphRing.transform.localScale = new Vector3(scale, 0.035f, scale);
        }

        private void StartLunge()
        {
            if (_telegraphRing != null) _telegraphRing.SetActive(false);
            _state = AIState.Lunge;
            _stateTimer = 0.24f;
            Vector3 dir = _playerTransform != null
                ? FlatPos(_playerTransform.position) - FlatPos(transform.position)
                : transform.forward;
            _lungeDir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(_lungeDir);
        }

        private void MoveToward(Vector3 flatTarget, float speed, float dt)
        {
            Vector3 dir = flatTarget - FlatPos(transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            Vector3 norm = dir.normalized;
            transform.position += norm * (speed * dt);
            FaceTarget(flatTarget, dt * 8f);
        }

        private void FaceTarget(Vector3 flatTarget, float lerpRate)
        {
            Vector3 dir = flatTarget - FlatPos(transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion q = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, q, Mathf.Clamp01(lerpRate));
            }
        }

        private void AnimateIdleBob(float dt)
        {
            if (visualWrapper == null) return;
            float freq = _state == AIState.Chase ? 11f : 4.5f;
            float amp = _state == AIState.Telegraph ? 0.08f : 0.04f;
            float y = Mathf.Abs(Mathf.Sin(Time.time * freq)) * amp;
            visualWrapper.localPosition = new Vector3(0f, y, 0f);
        }

        private void Defeat()
        {
            _isDefeated = true;
            if (_telegraphRing != null) _telegraphRing.SetActive(false);
            if (bodyCollider != null) bodyCollider.enabled = false;
            if (hpPillText != null) hpPillText.gameObject.SetActive(false);

            ProceduralAudioManager.Instance?.PlayMonsterDefeat();
            SpawnParticles(transform.position + Vector3.up * 0.9f, OreCatalog.GetColor(dropOre), 24);

            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.RecordMonsterDefeated();
                if (gm.TryAddOre(dropOre))
                    gm.RaiseStatusAlert($"Defeated {MonsterTitle}! Bonus {dropOre} added to Backpack!");
            }

            StartCoroutine(DefeatShrinkRoutine());
        }

        private IEnumerator DefeatShrinkRoutine()
        {
            if (visualWrapper != null)
            {
                yield return Ease.Tween(0.22f, t =>
                {
                    if (visualWrapper != null)
                        visualWrapper.localScale = Vector3.Lerp(_baseScale, Vector3.zero, t);
                }, Ease.OutCubic, false);
                visualWrapper.gameObject.SetActive(false);
            }
        }

        private IEnumerator HitFlashRoutine()
        {
            SetEmissionBoost(Palette.PureWhite, 1.8f);
            yield return new WaitForSeconds(0.10f);
            SetEmissionBoost(Palette.Clear, 0f);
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

        private void EnsureTelegraphRing()
        {
            _telegraphRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _telegraphRing.name = "AttackTelegraphRing";
            Destroy(_telegraphRing.GetComponent<Collider>());
            _telegraphRing.transform.SetParent(transform, false);
            _telegraphRing.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            _telegraphRing.transform.localScale = new Vector3(attackRange * 1.5f, 0.03f, attackRange * 1.5f);

            var r = _telegraphRing.GetComponent<Renderer>();
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            _telegraphMat = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
            _telegraphMat.SetFloat("_Surface", 1f);
            _telegraphMat.SetFloat("_Blend", 0f);
            _telegraphMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _telegraphMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _telegraphMat.SetFloat("_ZWrite", 0f);
            _telegraphMat.SetOverrideTag("RenderType", "Transparent");
            _telegraphMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _telegraphMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            _telegraphMat.SetColor("_BaseColor", Palette.TelegraphRing);
            _telegraphMat.color = Palette.TelegraphRing;
            r.sharedMaterial = _telegraphMat;

            _telegraphRing.SetActive(false);
        }

        private void EnsureHpPill()
        {
            if (hpPillText == null)
            {
                var go = new GameObject("MonsterHpPill");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, archetype == MonsterArchetype.MagmaGolem ? 2.95f : 1.75f, 0f);
                hpPillText = go.AddComponent<TextMeshPro>();
                hpPillText.fontSize = 1.45f;
                hpPillText.alignment = TextAlignmentOptions.Center;
                hpPillText.fontStyle = FontStyles.Bold;
                hpPillText.textWrappingMode = TextWrappingModes.NoWrap;
                var rt = go.GetComponent<RectTransform>();
                if (rt != null) rt.sizeDelta = new Vector2(4.2f, 1.1f);
            }

            OreCatalog.ApplyWorldOutline(hpPillText, 0.11f);
            WorldPillBackdrop.Attach(hpPillText, 0.44f, 0.22f, 1.7f);
        }

        private void RefreshHpPill()
        {
            if (hpPillText == null) return;
            hpPillText.gameObject.SetActive(!_isDefeated);
            if (_isDefeated) return;

            float ratio = maxHP > 0f ? _currentHP / maxHP : 0f;
            hpPillText.color = ratio > 0.5f ? Palette.TextPrimary : (ratio > 0.25f ? Palette.Amber : Palette.TelegraphRed);
            hpPillText.text = $"{MonsterTitle}\nHP {Mathf.CeilToInt(_currentHP)}/{Mathf.CeilToInt(maxHP)}";
        }

        private void SpawnParticles(Vector3 pos, Color color, int count)
        {
            var go = new GameObject("MonsterVFX");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.55f;
            main.startLifetime = 0.50f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.2f, 7.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            main.gravityModifier = 1.3f;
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

            ps.Emit(count);
            Destroy(go, 1.5f);
        }

        private void ApplyArchetypeDefaultsIfUnset()
        {
            if (archetype == MonsterArchetype.MagmaGolem && maxHP < 100f)
            {
                maxHP = 140f;
                attackDamage = 30f;
                dropOre = OreType.Unobtainium;
                moveSpeed = 2.4f;
                lungeSpeed = 8.2f;
                attackRange = 3.0f;
            }
        }

        private void CachePlayer()
        {
            if (_playerTransform == null)
            {
                var go = GameObject.FindGameObjectWithTag("Player");
                if (go != null)
                {
                    _playerTransform = go.transform;
                    _playerFps = go.GetComponent<PlayerFPSController>();
                }
            }
            if (_cameraTransform == null && Camera.main != null)
                _cameraTransform = Camera.main.transform;
        }

        private static Vector3 FlatPos(Vector3 p) => new Vector3(p.x, p.y, p.z);
    }
}
