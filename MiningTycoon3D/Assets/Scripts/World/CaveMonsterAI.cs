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
        CrystalCrawler = 0,
        MagmaGolem = 1,
        IceGolem = 2,
        CalderaForgeQueen = 3
    }

    /// <summary>
    /// Cave monster & Boss AI with patrol, aggro, glowing red Telegraph Ring / Queen front sector,
    /// Boss weakpoint exposure (IceGolem Frost Star chest 1.4x; Forge Queen 2.2s Crucible Core recoil 1.5x),
    /// HUD Boss HP Bar integration, Pickaxe/Dynamite damage + knockback, ore/essence drop, and collapse respawn.
    /// </summary>
    public class CaveMonsterAI : MonoBehaviour
    {
        private enum AIState
        {
            Patrol,
            Chase,
            Telegraph,
            Lunge,
            ExposedRecoil,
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

        // V3 Articulated Child Pivots (null-safe)
        private Transform _crawlerBody;
        private Transform _crawlerLegsLeft;
        private Transform _crawlerLegsRight;
        private Transform _crawlerMandibleLeft;
        private Transform _crawlerMandibleRight;
        private Transform _golemTorso;
        private Transform _golemLeftArm;
        private Transform _golemRightArm;
        private Transform _golemLeftLeg;
        private Transform _golemRightLeg;

        // V3.1 Boss Child Pivots (null-safe)
        private Transform _iceTorso;
        private Transform _iceHalo;
        private Transform _iceLeftArm;
        private Transform _iceRightArm;
        private Transform _iceLeftLeg;
        private Transform _iceRightLeg;
        private Transform _queenThorax;
        private Transform _queenCore;
        private Transform _queenPincerL;
        private Transform _queenPincerR;
        private Transform _queenLegsL;
        private Transform _queenLegsR;

        private Quaternion _crawlerBodyBaseRot, _crawlerLegsLBaseRot, _crawlerLegsRBaseRot, _crawlerMandLBaseRot, _crawlerMandRBaseRot;
        private Quaternion _golemTorsoBaseRot, _golemLArmBaseRot, _golemRArmBaseRot, _golemLLegBaseRot, _golemRLegBaseRot;
        private Quaternion _iceTorsoBaseRot, _iceLArmBaseRot, _iceRArmBaseRot, _iceLLegBaseRot, _iceRLegBaseRot;
        private Quaternion _queenThoraxBaseRot, _queenPincerLBaseRot, _queenPincerRBaseRot, _queenLegsLBaseRot, _queenLegsRBaseRot;
        private float _walkCyclePhase;
        private float _recoilTimer;
        private bool _isSlamming;
        private GameObject _frontSectorTelegraph;
        private Material _frontSectorMat;
        private float _baseMaxHP;
        private float _baseAttackDamage;
        private bool _baseStatsCached;

        private static Material _sharedShockwaveMat;
        private static Material _sharedIceShockwaveMat;
        private static Mesh _sharedDebrisMesh;
        private static Material _sharedDebrisMat;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public int RequiredPickaxeTier => archetype switch
        {
            MonsterArchetype.CrystalCrawler => 2,
            MonsterArchetype.MagmaGolem => 3,
            MonsterArchetype.IceGolem => 4,
            MonsterArchetype.CalderaForgeQueen => 5,
            _ => 1
        };

        public MonsterArchetype Archetype => archetype;
        public bool IsBoss => archetype == MonsterArchetype.IceGolem || archetype == MonsterArchetype.CalderaForgeQueen;
        public bool IsWeakpointExposed => archetype == MonsterArchetype.CalderaForgeQueen && _state == AIState.ExposedRecoil;
        public string MonsterTitle => archetype switch
        {
            MonsterArchetype.MagmaGolem => "Magma Golem",
            MonsterArchetype.IceGolem => "Ice Golem — Frostspire Warden",
            MonsterArchetype.CalderaForgeQueen => "Caldera Forge Queen",
            _ => "Crystal Crawler"
        };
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

            CacheArticulatedPivots();
            EnsureTelegraphRing();
            EnsureHpPill();
            PickNextPatrolTarget();
        }

        private void Start()
        {
            CachePlayer();
            ApplyPrestigeDifficultyScaling();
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
                    {
                        if (archetype == MonsterArchetype.MagmaGolem || archetype == MonsterArchetype.IceGolem)
                            StartGolemShockwaveSlam();
                        else if (archetype == MonsterArchetype.CalderaForgeQueen)
                            StartQueenPincerSweep();
                        else
                            StartLunge();
                    }
                    break;

                case AIState.Lunge:
                    _stateTimer -= dt;
                    if (archetype == MonsterArchetype.CrystalCrawler)
                    {
                        transform.position += _lungeDir * (lungeSpeed * dt);
                        if (!_dealtLungeDamage && _playerTransform != null &&
                            Vector3.Distance(FlatPos(transform.position), FlatPos(_playerTransform.position)) <= attackRange + 0.4f &&
                            Mathf.Abs(_playerTransform.position.y - transform.position.y) < 3.0f)
                        {
                            _dealtLungeDamage = true;
                            if (_playerFps == null || !_playerFps.IsInvulnerable)
                            {
                                GameManager.Instance?.DamagePlayer(attackDamage, MonsterTitle);
                                _playerFps?.TriggerCameraShake(0.14f, 0.18f);
                            }
                        }
                    }
                    else if (archetype == MonsterArchetype.CalderaForgeQueen)
                    {
                        if (!_dealtLungeDamage && _playerTransform != null &&
                            Mathf.Abs(_playerTransform.position.y - transform.position.y) < 3.5f)
                        {
                            Vector3 toPlayer = _playerTransform.position - transform.position;
                            toPlayer.y = 0f;
                            float dist = toPlayer.magnitude;
                            float angle = dist > 0.01f ? Vector3.Angle(transform.forward, toPlayer / dist) : 0f;
                            if (dist <= attackRange + 1.0f && angle <= 75f)
                            {
                                _dealtLungeDamage = true;
                                if (_playerFps == null || !_playerFps.IsInvulnerable)
                                {
                                    GameManager.Instance?.DamagePlayer(attackDamage, MonsterTitle);
                                    _playerFps?.TriggerCameraShake(0.20f, 0.24f);
                                }
                            }
                        }
                    }
                    if (_stateTimer <= 0f)
                    {
                        _isSlamming = false;
                        if (archetype == MonsterArchetype.CalderaForgeQueen)
                        {
                            _state = AIState.ExposedRecoil;
                            _stateTimer = 2.2f;
                        }
                        else
                        {
                            _state = AIState.Cooldown;
                            _stateTimer = (archetype == MonsterArchetype.MagmaGolem || archetype == MonsterArchetype.IceGolem) ? 1.35f : 1.15f;
                        }
                    }
                    break;

                case AIState.ExposedRecoil:
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        _state = AIState.Cooldown;
                        _stateTimer = 0.75f;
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

            if (_recoilTimer > 0f) _recoilTimer = Mathf.Max(0f, _recoilTimer - dt);
            AnimateArticulatedRig(dt);
            SyncBossHudBar(distToPlayer, verticalNear);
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

            if (type == MonsterArchetype.IceGolem)
            {
                maxHP = 950f;
                attackDamage = 44f;
                dropOre = OreType.FrostStar;
                moveSpeed = 3.0f;
                lungeSpeed = 8.6f;
                attackRange = 3.8f;
                aggroRange = 16f;
                maxLeashDistance = 24f;
                telegraphDuration = 0.75f;
            }
            else if (type == MonsterArchetype.CalderaForgeQueen)
            {
                maxHP = 1600f;
                attackDamage = 52f;
                dropOre = OreType.Unobtainium;
                moveSpeed = 3.2f;
                lungeSpeed = 9.5f;
                attackRange = 4.4f;
                aggroRange = 18f;
                maxLeashDistance = 26f;
                telegraphDuration = 0.78f;
            }
            else if (type == MonsterArchetype.MagmaGolem)
            {
                maxHP = 380f;
                attackDamage = 38f;
                dropOre = OreType.Uranium;
                moveSpeed = 2.8f;
                lungeSpeed = 8.8f;
                attackRange = 3.2f;
                telegraphDuration = 0.72f;
            }
            else
            {
                maxHP = 140f;
                attackDamage = 26f;
                dropOre = OreType.Cobalt;
                moveSpeed = 4.3f;
                lungeSpeed = 11.2f;
                attackRange = 2.6f;
                telegraphDuration = 0.55f;
            }

            _baseMaxHP = maxHP;
            _baseAttackDamage = attackDamage;
            _baseStatsCached = true;
            ApplyPrestigeDifficultyScaling();
            RefreshHpPill();
        }

        private void ApplyPrestigeDifficultyScaling()
        {
            if (!_baseStatsCached)
            {
                _baseMaxHP = maxHP;
                _baseAttackDamage = attackDamage;
                _baseStatsCached = true;
            }
            if (isTrainingDummy)
            {
                _currentHP = maxHP;
                return;
            }
            var gm = GameManager.Instance;
            float hpMult = gm != null ? gm.PrestigeMonsterHpMultiplier : 1f;
            float dmgMult = gm != null ? gm.PrestigeMonsterDamageMultiplier : 1f;
            maxHP = Mathf.Round(_baseMaxHP * hpMult);
            attackDamage = Mathf.Round(_baseAttackDamage * dmgMult);
            _currentHP = maxHP;
        }

        public void TakeDamage(float damage, Vector3 knockbackDir, float knockbackForce = 4.5f, bool fromExplosion = false, bool isCrit = false, Vector3? hitPoint = null, int attackerPickaxeTier = 0)
        {
            if (_isDefeated) return;

            bool armored = !isTrainingDummy && !fromExplosion && attackerPickaxeTier > 0 && attackerPickaxeTier < RequiredPickaxeTier;
            if (armored)
            {
                damage = Mathf.Max(1f, damage * 0.15f);
                ProceduralAudioManager.Instance?.PlayBuzzerError();
            }

            bool weakpointHit = false;
            if (!armored && archetype == MonsterArchetype.IceGolem && hitPoint.HasValue)
            {
                Vector3 toHit = hitPoint.Value - transform.position;
                Vector3 flatToHit = new Vector3(toHit.x, 0f, toHit.z);
                if (flatToHit.sqrMagnitude > 0.01f && Vector3.Dot(flatToHit.normalized, transform.forward) > 0.35f && toHit.y >= 1.2f && toHit.y <= 2.9f)
                {
                    damage *= 1.4f;
                    weakpointHit = true;
                }
            }
            else if (!armored && archetype == MonsterArchetype.CalderaForgeQueen && _state == AIState.ExposedRecoil)
            {
                damage *= 1.5f;
                weakpointHit = true;
            }

            bool showCrit = !armored && (isCrit || weakpointHit);
            _currentHP = Mathf.Max(0f, _currentHP - damage);
            _recoilTimer = armored ? 0.06f : 0.16f;
            knockbackDir.y = 0f;
            float kbScale = armored ? 0.15f : (IsBoss ? 0.20f : 0.40f);
            if (knockbackDir.sqrMagnitude > 0.001f)
                _knockbackVel = knockbackDir.normalized * (fromExplosion ? knockbackForce * 1.4f : knockbackForce) * kbScale;

            ProceduralAudioManager.Instance?.PlayMonsterHit(transform.position, archetype == MonsterArchetype.CrystalCrawler);
            SpawnParticles(hitPoint ?? (transform.position + Vector3.up * 0.9f), armored ? Palette.Warning : (weakpointHit ? Palette.CritGold : Palette.TelegraphRed), showCrit ? 14 : 8);
            FloatingDamagePopup.Spawn(hitPoint ?? (transform.position + Vector3.up * 1.35f), Mathf.Max(1, Mathf.RoundToInt(damage)), showCrit);
            if (armored)
            {
                FloatingDamagePopup.SpawnCustom((hitPoint ?? transform.position) + Vector3.up * 1.95f,
                    $"ARMORED! NEED T{RequiredPickaxeTier}+",
                    Palette.Warning, 1.05f, 1.8f);
            }
            else if (weakpointHit)
            {
                FloatingDamagePopup.SpawnCustom((hitPoint ?? transform.position) + Vector3.up * 1.95f,
                    archetype == MonsterArchetype.IceGolem ? "FROST CORE 1.4x!" : "CRUCIBLE CORE 1.5x!",
                    Palette.CritGold, 1.15f, 2.5f);
            }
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
            ApplyPrestigeDifficultyScaling();
            _state = AIState.Patrol;
            _knockbackVel = Vector3.zero;
            transform.position = _homePosition;
            transform.rotation = _homeRotation;

            SetEmissionBoost(Palette.Clear, 0f);
            if (_telegraphRing != null) _telegraphRing.SetActive(false);
            if (_frontSectorTelegraph != null) _frontSectorTelegraph.SetActive(false);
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
            AnimateArticulatedRig(dt);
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
            ProceduralAudioManager.Instance?.PlayMonsterTelegraph(transform.position, archetype == MonsterArchetype.CrystalCrawler);

            if (archetype == MonsterArchetype.CalderaForgeQueen && _frontSectorTelegraph != null)
            {
                _frontSectorTelegraph.SetActive(true);
                _frontSectorTelegraph.transform.localScale = new Vector3(attackRange * 1.85f, 0.04f, attackRange * 1.35f);
            }
            else if (_telegraphRing != null)
            {
                _telegraphRing.SetActive(true);
                _telegraphRing.transform.localScale = new Vector3(attackRange * 1.4f, 0.03f, attackRange * 1.4f);
            }
        }

        private void UpdateTelegraphPulse()
        {
            float p = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.1f, telegraphDuration));
            if (archetype == MonsterArchetype.CalderaForgeQueen && _frontSectorTelegraph != null)
            {
                float s = Mathf.Lerp(attackRange * 1.4f, attackRange * 2.1f, p);
                _frontSectorTelegraph.transform.localScale = new Vector3(s, 0.04f, s * 0.8f);
                return;
            }

            if (_telegraphRing == null) return;
            float scale = Mathf.Lerp(attackRange * 1.15f, attackRange * 1.9f, p);
            _telegraphRing.transform.localScale = new Vector3(scale, 0.035f, scale);
        }

        private void StartLunge()
        {
            if (_telegraphRing != null) _telegraphRing.SetActive(false);
            if (_frontSectorTelegraph != null) _frontSectorTelegraph.SetActive(false);
            _state = AIState.Lunge;
            _stateTimer = 0.24f;
            _isSlamming = false;
            Vector3 dir = _playerTransform != null
                ? FlatPos(_playerTransform.position) - FlatPos(transform.position)
                : transform.forward;
            _lungeDir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(_lungeDir);
        }

        private void StartQueenPincerSweep()
        {
            if (_telegraphRing != null) _telegraphRing.SetActive(false);
            if (_frontSectorTelegraph != null) _frontSectorTelegraph.SetActive(false);
            _state = AIState.Lunge;
            _stateTimer = 0.36f;
            _isSlamming = true;
            _dealtLungeDamage = false;
            _lungeDir = Vector3.zero;
            ProceduralAudioManager.Instance?.PlayGolemShockwave(transform.position);
        }

        private void StartGolemShockwaveSlam()
        {
            if (_telegraphRing != null) _telegraphRing.SetActive(false);
            if (_frontSectorTelegraph != null) _frontSectorTelegraph.SetActive(false);
            _state = AIState.Lunge;
            _stateTimer = 0.42f;
            _isSlamming = true;
            _dealtLungeDamage = false;
            _lungeDir = Vector3.zero;
            ProceduralAudioManager.Instance?.PlayGolemShockwave(transform.position);
            _playerFps?.TriggerCameraShake(0.16f, 0.24f);
            StartCoroutine(GolemShockwaveRingRoutine(archetype == MonsterArchetype.IceGolem));
        }

        private IEnumerator GolemShockwaveRingRoutine(bool isIce)
        {
            float maxRadius = attackRange * 1.9f;
            const float duration = 0.42f;

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = isIce ? "IceGolemShockwaveRing" : "GolemMagmaShockwaveRing";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.position = transform.position + Vector3.up * 0.12f;
            ring.transform.localScale = new Vector3(0.8f, 0.04f, 0.8f);

            var r = ring.GetComponent<Renderer>();
            r.sharedMaterial = GetShockwaveMaterial(isIce);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float radius = Mathf.Lerp(0.8f, maxRadius, Ease.OutCubic(t));
                ring.transform.localScale = new Vector3(radius * 2f, 0.04f * (1f - t * 0.5f), radius * 2f);

                if (!_dealtLungeDamage && _playerTransform != null &&
                    Mathf.Abs(_playerTransform.position.y - transform.position.y) < 2.2f)
                {
                    float dist = Vector3.Distance(FlatPos(transform.position), FlatPos(_playerTransform.position));
                    if (dist <= radius + 0.35f)
                    {
                        _dealtLungeDamage = true;
                        if (_playerFps == null || !_playerFps.IsInvulnerable)
                        {
                            GameManager.Instance?.DamagePlayer(attackDamage, MonsterTitle);
                            _playerFps?.TriggerCameraShake(0.18f, 0.22f);
                        }
                    }
                }

                yield return null;
            }

            if (ring != null) Destroy(ring);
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

        private void AnimateArticulatedRig(float dt)
        {
            bool walking = _state == AIState.Patrol || _state == AIState.Chase;
            if (walking)
                _walkCyclePhase += dt * (_state == AIState.Chase ? 11f : 6f);

            float recoilPitch = _recoilTimer > 0f ? -Mathf.Sin((_recoilTimer / 0.16f) * Mathf.PI) * 18f : 0f;

            if (archetype == MonsterArchetype.CrystalCrawler)
            {
                float legSwing = walking ? Mathf.Sin(_walkCyclePhase) * 18f : 0f;
                if (_crawlerLegsLeft != null)
                    _crawlerLegsLeft.localRotation = Quaternion.Slerp(_crawlerLegsLeft.localRotation, _crawlerLegsLBaseRot * Quaternion.Euler(legSwing, 0f, -legSwing * 0.3f), dt * 14f);
                if (_crawlerLegsRight != null)
                    _crawlerLegsRight.localRotation = Quaternion.Slerp(_crawlerLegsRight.localRotation, _crawlerLegsRBaseRot * Quaternion.Euler(-legSwing, 0f, -legSwing * 0.3f), dt * 14f);

                float bodyPitch = recoilPitch;
                float mandibleYaw = 0f;
                if (_state == AIState.Telegraph)
                {
                    float p = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.1f, telegraphDuration));
                    bodyPitch += Mathf.Lerp(-6f, -20f, Ease.OutCubic(p));
                    mandibleYaw = Mathf.Lerp(12f, 44f, Ease.OutCubic(p));
                }
                else if (_state == AIState.Lunge)
                {
                    bodyPitch += 14f;
                    mandibleYaw = -12f; // Snap jaws shut
                }

                if (_crawlerBody != null)
                    _crawlerBody.localRotation = Quaternion.Slerp(_crawlerBody.localRotation, _crawlerBodyBaseRot * Quaternion.Euler(bodyPitch, 0f, 0f), dt * 16f);
                if (_crawlerMandibleLeft != null)
                    _crawlerMandibleLeft.localRotation = Quaternion.Slerp(_crawlerMandibleLeft.localRotation, _crawlerMandLBaseRot * Quaternion.Euler(0f, -mandibleYaw, 0f), dt * 18f);
                if (_crawlerMandibleRight != null)
                    _crawlerMandibleRight.localRotation = Quaternion.Slerp(_crawlerMandibleRight.localRotation, _crawlerMandRBaseRot * Quaternion.Euler(0f, mandibleYaw, 0f), dt * 18f);
            }
            else if (archetype == MonsterArchetype.IceGolem)
            {
                if (_iceHalo != null) _iceHalo.Rotate(Vector3.up, 42f * dt, Space.Self);
                float legStride = walking ? Mathf.Sin(_walkCyclePhase) * 22f : 0f;
                if (_iceLeftLeg != null)
                    _iceLeftLeg.localRotation = Quaternion.Slerp(_iceLeftLeg.localRotation, _iceLLegBaseRot * Quaternion.Euler(legStride, 0f, 0f), dt * 12f);
                if (_iceRightLeg != null)
                    _iceRightLeg.localRotation = Quaternion.Slerp(_iceRightLeg.localRotation, _iceRLegBaseRot * Quaternion.Euler(-legStride, 0f, 0f), dt * 12f);

                float armPitch = walking ? -legStride * 0.4f : 0f;
                float torsoPitch = recoilPitch;
                if (_state == AIState.Telegraph)
                {
                    float p = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.1f, telegraphDuration));
                    armPitch = Mathf.Lerp(0f, -150f, Ease.OutCubic(p));
                    torsoPitch += Mathf.Lerp(0f, -14f, Ease.OutCubic(p));
                }
                else if (_isSlamming)
                {
                    armPitch = 40f;
                    torsoPitch += 24f;
                }
                if (_iceLeftArm != null)
                    _iceLeftArm.localRotation = Quaternion.Slerp(_iceLeftArm.localRotation, _iceLArmBaseRot * Quaternion.Euler(armPitch, 0f, 0f), dt * 16f);
                if (_iceRightArm != null)
                    _iceRightArm.localRotation = Quaternion.Slerp(_iceRightArm.localRotation, _iceRArmBaseRot * Quaternion.Euler(armPitch, 0f, 0f), dt * 16f);
                if (_iceTorso != null)
                    _iceTorso.localRotation = Quaternion.Slerp(_iceTorso.localRotation, _iceTorsoBaseRot * Quaternion.Euler(torsoPitch, 0f, 0f), dt * 14f);
            }
            else if (archetype == MonsterArchetype.CalderaForgeQueen)
            {
                if (_queenCore != null)
                {
                    float spin = _state == AIState.ExposedRecoil ? 240f : 65f;
                    _queenCore.Rotate(Vector3.up, spin * dt, Space.Self);
                }

                float legSwing = walking ? Mathf.Sin(_walkCyclePhase) * 16f : 0f;
                if (_queenLegsL != null)
                    _queenLegsL.localRotation = Quaternion.Slerp(_queenLegsL.localRotation, _queenLegsLBaseRot * Quaternion.Euler(legSwing, 0f, 0f), dt * 14f);
                if (_queenLegsR != null)
                    _queenLegsR.localRotation = Quaternion.Slerp(_queenLegsR.localRotation, _queenLegsRBaseRot * Quaternion.Euler(-legSwing, 0f, 0f), dt * 14f);

                float pincerYaw = 0f;
                float thoraxPitch = recoilPitch;
                if (_state == AIState.Telegraph)
                {
                    pincerYaw = 38f;
                    thoraxPitch -= 12f;
                }
                else if (_isSlamming)
                {
                    pincerYaw = -36f;
                    thoraxPitch += 16f;
                }
                else if (_state == AIState.ExposedRecoil)
                {
                    pincerYaw = 52f;
                    thoraxPitch -= 22f;
                }

                if (_queenPincerL != null)
                    _queenPincerL.localRotation = Quaternion.Slerp(_queenPincerL.localRotation, _queenPincerLBaseRot * Quaternion.Euler(0f, -pincerYaw, 0f), dt * 16f);
                if (_queenPincerR != null)
                    _queenPincerR.localRotation = Quaternion.Slerp(_queenPincerR.localRotation, _queenPincerRBaseRot * Quaternion.Euler(0f, pincerYaw, 0f), dt * 16f);
                if (_queenThorax != null)
                    _queenThorax.localRotation = Quaternion.Slerp(_queenThorax.localRotation, _queenThoraxBaseRot * Quaternion.Euler(thoraxPitch, 0f, 0f), dt * 14f);
            }
            else
            {
                float legStride = walking ? Mathf.Sin(_walkCyclePhase) * 24f : 0f;
                if (_golemLeftLeg != null)
                    _golemLeftLeg.localRotation = Quaternion.Slerp(_golemLeftLeg.localRotation, _golemLLegBaseRot * Quaternion.Euler(legStride, 0f, 0f), dt * 12f);
                if (_golemRightLeg != null)
                    _golemRightLeg.localRotation = Quaternion.Slerp(_golemRightLeg.localRotation, _golemRLegBaseRot * Quaternion.Euler(-legStride, 0f, 0f), dt * 12f);

                float armPitch = walking ? -legStride * 0.45f : 0f;
                float torsoPitch = recoilPitch;
                float torsoRoll = walking ? Mathf.Sin(_walkCyclePhase) * 5f : 0f;

                if (_state == AIState.Telegraph)
                {
                    float p = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.1f, telegraphDuration));
                    armPitch = Mathf.Lerp(0f, -145f, Ease.OutCubic(p));
                    torsoPitch += Mathf.Lerp(0f, -14f, Ease.OutCubic(p));
                }
                else if (_isSlamming)
                {
                    armPitch = 36f;
                    torsoPitch += 22f;
                }

                if (_golemLeftArm != null)
                    _golemLeftArm.localRotation = Quaternion.Slerp(_golemLeftArm.localRotation, _golemLArmBaseRot * Quaternion.Euler(armPitch, 0f, 0f), dt * 16f);
                if (_golemRightArm != null)
                    _golemRightArm.localRotation = Quaternion.Slerp(_golemRightArm.localRotation, _golemRArmBaseRot * Quaternion.Euler(armPitch, 0f, 0f), dt * 16f);
                if (_golemTorso != null)
                    _golemTorso.localRotation = Quaternion.Slerp(_golemTorso.localRotation, _golemTorsoBaseRot * Quaternion.Euler(torsoPitch, 0f, torsoRoll), dt * 14f);
            }

            if (visualWrapper != null)
            {
                float bob = walking ? Mathf.Abs(Mathf.Sin(_walkCyclePhase)) * 0.06f : Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 0.025f;
                visualWrapper.localPosition = new Vector3(0f, bob, 0f);
            }
        }

        private void Defeat()
        {
            _isDefeated = true;
            if (_telegraphRing != null) _telegraphRing.SetActive(false);
            if (_frontSectorTelegraph != null) _frontSectorTelegraph.SetActive(false);
            if (bodyCollider != null) bodyCollider.enabled = false;
            if (hpPillText != null) hpPillText.gameObject.SetActive(false);
            if (IsBoss) HUDController.Instance?.SetBossBar(false, "", 0f, "");

            ProceduralAudioManager.Instance?.PlayMonsterDefeat(transform.position, archetype == MonsterArchetype.CrystalCrawler);
            SpawnParticles(transform.position + Vector3.up * 0.9f, OreCatalog.GetColor(dropOre), IsBoss ? 36 : 24);
            SpawnDeathShatterDebris();

            int grant = IsBoss ? 2 : 1;
            OreMagnetChunk.SpawnBurst(transform.position, dropOre, visualCount: IsBoss ? 5 : 3, grantCount: grant);

            if (IsBoss)
                GameManager.Instance?.RecordBossDefeated(archetype == MonsterArchetype.IceGolem, archetype == MonsterArchetype.CalderaForgeQueen);
            else
                GameManager.Instance?.RecordMonsterDefeated();

            var arena = GetComponentInParent<BossArenaController>();
            arena?.NotifyBossDefeated(this);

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

            if (archetype == MonsterArchetype.CalderaForgeQueen)
            {
                _frontSectorTelegraph = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _frontSectorTelegraph.name = "QueenFrontSectorTelegraph";
                Destroy(_frontSectorTelegraph.GetComponent<Collider>());
                _frontSectorTelegraph.transform.SetParent(transform, false);
                _frontSectorTelegraph.transform.localPosition = new Vector3(0f, 0.08f, attackRange * 0.65f);
                _frontSectorTelegraph.transform.localScale = new Vector3(attackRange * 1.8f, 0.04f, attackRange * 1.3f);
                var sr = _frontSectorTelegraph.GetComponent<Renderer>();
                _frontSectorMat = new Material(_telegraphMat);
                sr.sharedMaterial = _frontSectorMat;
                _frontSectorTelegraph.SetActive(false);
            }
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
            int lvl = archetype switch
            {
                MonsterArchetype.CalderaForgeQueen => 5,
                MonsterArchetype.IceGolem => 4,
                MonsterArchetype.MagmaGolem => 2,
                _ => 1
            };
            hpPillText.color = ratio > 0.5f ? Palette.TextPrimary : (ratio > 0.25f ? Palette.Amber : Palette.TelegraphRed);
            hpPillText.text = $"[Lvl. {lvl}] {MonsterTitle} — {Mathf.CeilToInt(_currentHP)} HP\nv";
        }

        private void SyncBossHudBar(float distToPlayer, bool verticalNear)
        {
            if (!IsBoss) return;
            bool show = !_isDefeated && verticalNear && distToPlayer <= aggroRange + 4f;
            if (!show)
            {
                HUDController.Instance?.SetBossBar(false, "", 0f, "");
                return;
            }

            float ratio = maxHP > 0f ? _currentHP / maxHP : 0f;
            string sub = archetype == MonsterArchetype.IceGolem
                ? "WEAKPOINT: FROST STAR CHEST CORE (1.4x DMG)"
                : (_state == AIState.ExposedRecoil
                    ? "WEAKPOINT EXPOSED! CRUCIBLE CORE (1.5x DMG)"
                    : "DODGE PINCER SWEEP TO EXPOSE CRUCIBLE CORE");
            HUDController.Instance?.SetBossBar(true, MonsterTitle, ratio, sub, archetype == MonsterArchetype.IceGolem);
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
            if (isTrainingDummy)
            {
                _baseMaxHP = maxHP;
                _baseAttackDamage = attackDamage;
                _baseStatsCached = true;
                return;
            }
            if (archetype == MonsterArchetype.IceGolem && maxHP < 900f)
                Configure(MonsterArchetype.IceGolem, particleChipsMaterial, isTrainingDummy);
            else if (archetype == MonsterArchetype.CalderaForgeQueen && maxHP < 1500f)
                Configure(MonsterArchetype.CalderaForgeQueen, particleChipsMaterial, isTrainingDummy);
            else if (archetype == MonsterArchetype.MagmaGolem && maxHP < 350f)
                Configure(MonsterArchetype.MagmaGolem, particleChipsMaterial, isTrainingDummy);
            else if (archetype == MonsterArchetype.CrystalCrawler && maxHP < 120f)
                Configure(MonsterArchetype.CrystalCrawler, particleChipsMaterial, isTrainingDummy);
            else
            {
                _baseMaxHP = maxHP;
                _baseAttackDamage = attackDamage;
                _baseStatsCached = true;
            }
        }

        private void CacheArticulatedPivots()
        {
            Transform root = visualWrapper != null ? visualWrapper : transform;
            _crawlerBody = FindChildRecursive(root, "Crawler_Body");
            _crawlerLegsLeft = FindChildRecursive(root, "Crawler_LegsLeft");
            _crawlerLegsRight = FindChildRecursive(root, "Crawler_LegsRight");
            _crawlerMandibleLeft = FindChildRecursive(root, "Crawler_MandibleLeft");
            _crawlerMandibleRight = FindChildRecursive(root, "Crawler_MandibleRight");

            _golemTorso = FindChildRecursive(root, "Golem_Torso");
            _golemLeftArm = FindChildRecursive(root, "Golem_LeftArm");
            _golemRightArm = FindChildRecursive(root, "Golem_RightArm");
            _golemLeftLeg = FindChildRecursive(root, "Golem_LeftLeg");
            _golemRightLeg = FindChildRecursive(root, "Golem_RightLeg");

            _iceTorso = FindChildRecursive(root, "IceGolem_Torso");
            _iceHalo = FindChildRecursive(root, "IceGolem_Halo");
            _iceLeftArm = FindChildRecursive(root, "IceGolem_LeftArmHammer");
            _iceRightArm = FindChildRecursive(root, "IceGolem_RightArmHammer");
            _iceLeftLeg = FindChildRecursive(root, "IceGolem_LeftLeg");
            _iceRightLeg = FindChildRecursive(root, "IceGolem_RightLeg");

            _queenThorax = FindChildRecursive(root, "Queen_Thorax");
            _queenCore = FindChildRecursive(root, "Queen_CrucibleCore");
            _queenPincerL = FindChildRecursive(root, "Queen_PincerLeft");
            _queenPincerR = FindChildRecursive(root, "Queen_PincerRight");
            _queenLegsL = FindChildRecursive(root, "Queen_LegsLeft");
            _queenLegsR = FindChildRecursive(root, "Queen_LegsRight");

            if (_crawlerBody != null) _crawlerBodyBaseRot = _crawlerBody.localRotation;
            if (_crawlerLegsLeft != null) _crawlerLegsLBaseRot = _crawlerLegsLeft.localRotation;
            if (_crawlerLegsRight != null) _crawlerLegsRBaseRot = _crawlerLegsRight.localRotation;
            if (_crawlerMandibleLeft != null) _crawlerMandLBaseRot = _crawlerMandibleLeft.localRotation;
            if (_crawlerMandibleRight != null) _crawlerMandRBaseRot = _crawlerMandibleRight.localRotation;

            if (_golemTorso != null) _golemTorsoBaseRot = _golemTorso.localRotation;
            if (_golemLeftArm != null) _golemLArmBaseRot = _golemLeftArm.localRotation;
            if (_golemRightArm != null) _golemRArmBaseRot = _golemRightArm.localRotation;
            if (_golemLeftLeg != null) _golemLLegBaseRot = _golemLeftLeg.localRotation;
            if (_golemRightLeg != null) _golemRLegBaseRot = _golemRightLeg.localRotation;

            if (_iceTorso != null) _iceTorsoBaseRot = _iceTorso.localRotation;
            if (_iceLeftArm != null) _iceLArmBaseRot = _iceLeftArm.localRotation;
            if (_iceRightArm != null) _iceRArmBaseRot = _iceRightArm.localRotation;
            if (_iceLeftLeg != null) _iceLLegBaseRot = _iceLeftLeg.localRotation;
            if (_iceRightLeg != null) _iceRLegBaseRot = _iceRightLeg.localRotation;

            if (_queenThorax != null) _queenThoraxBaseRot = _queenThorax.localRotation;
            if (_queenPincerL != null) _queenPincerLBaseRot = _queenPincerL.localRotation;
            if (_queenPincerR != null) _queenPincerRBaseRot = _queenPincerR.localRotation;
            if (_queenLegsL != null) _queenLegsLBaseRot = _queenLegsL.localRotation;
            if (_queenLegsR != null) _queenLegsRBaseRot = _queenLegsR.localRotation;
        }

        private void SpawnDeathShatterDebris()
        {
            if (_sharedDebrisMesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _sharedDebrisMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);
            }
            if (_sharedDebrisMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                _sharedDebrisMat = new Material(sh) { name = "Mat_MonsterDebris_Runtime" };
                _sharedDebrisMat.SetColor("_BaseColor", Palette.PureWhite);
            }

            Color mainCol = archetype == MonsterArchetype.MagmaGolem ? Palette.Basalt : Palette.DeepSlate;
            Color accentCol = archetype == MonsterArchetype.MagmaGolem ? Palette.Magma : Palette.Crystal;

            for (int i = 0; i < 6; i++)
            {
                var shard = new GameObject($"MonsterDebris_{i}");
                shard.transform.position = transform.position + Vector3.up * Random.Range(0.4f, 1.3f);
                shard.transform.rotation = Random.rotation;
                Vector3 baseS = new Vector3(Random.Range(0.18f, 0.36f), Random.Range(0.18f, 0.34f), Random.Range(0.18f, 0.36f));
                shard.transform.localScale = baseS;

                shard.AddComponent<MeshFilter>().sharedMesh = _sharedDebrisMesh;
                var mr = shard.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _sharedDebrisMat;
                mr.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", i % 2 == 0 ? mainCol : accentCol);
                _mpb.SetColor(EmissionColorId, i % 2 == 0 ? Palette.Clear : Palette.Hdr(accentCol, 1.6f));
                mr.SetPropertyBlock(_mpb);

                Vector2 dir2 = Random.insideUnitCircle.normalized * Random.Range(2.4f, 5.2f);
                Vector3 vel = new Vector3(dir2.x, Random.Range(3.6f, 6.2f), dir2.y);
                StartCoroutine(DebrisTumbleRoutine(shard.transform, vel, baseS));
            }
        }

        private static IEnumerator DebrisTumbleRoutine(Transform t, Vector3 vel, Vector3 startScale)
        {
            const float dur = 0.9f;
            float elapsed = 0f;
            Vector3 spin = new Vector3(Random.Range(-420f, 420f), Random.Range(-420f, 420f), Random.Range(-420f, 420f));
            while (elapsed < dur && t != null)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                vel += Vector3.up * (-16f * dt);
                t.position += vel * dt;
                t.Rotate(spin * dt, Space.Self);
                float p = Mathf.Clamp01(elapsed / dur);
                if (p > 0.5f)
                    t.localScale = Vector3.Lerp(startScale, Vector3.zero, (p - 0.5f) / 0.5f);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        private static Material GetShockwaveMaterial(bool isIce)
        {
            if (isIce)
            {
                if (_sharedIceShockwaveMat != null) return _sharedIceShockwaveMat;
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                _sharedIceShockwaveMat = new Material(shader) { name = "Mat_IceShockwaveRing_Runtime" };
                _sharedIceShockwaveMat.SetColor("_BaseColor", Palette.WithAlpha(Palette.GlacialIce, 0.78f));
                _sharedIceShockwaveMat.SetFloat("_Surface", 1f);
                _sharedIceShockwaveMat.SetFloat("_Blend", 2f);
                _sharedIceShockwaveMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _sharedIceShockwaveMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                _sharedIceShockwaveMat.SetFloat("_ZWrite", 0f);
                _sharedIceShockwaveMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _sharedIceShockwaveMat.EnableKeyword("_EMISSION");
                _sharedIceShockwaveMat.SetColor(EmissionColorId, Palette.Hdr(Palette.GlacialIce, 2.2f));
                _sharedIceShockwaveMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                return _sharedIceShockwaveMat;
            }

            if (_sharedShockwaveMat != null) return _sharedShockwaveMat;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _sharedShockwaveMat = new Material(sh) { name = "Mat_ShockwaveRing_Runtime" };
            _sharedShockwaveMat.SetColor("_BaseColor", Palette.WithAlpha(Palette.ShockwaveOrange, 0.78f));
            _sharedShockwaveMat.SetFloat("_Surface", 1f);
            _sharedShockwaveMat.SetFloat("_Blend", 2f);
            _sharedShockwaveMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _sharedShockwaveMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            _sharedShockwaveMat.SetFloat("_ZWrite", 0f);
            _sharedShockwaveMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _sharedShockwaveMat.EnableKeyword("_EMISSION");
            _sharedShockwaveMat.SetColor(EmissionColorId, Palette.Hdr(Palette.ShockwaveOrange, 2.2f));
            _sharedShockwaveMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return _sharedShockwaveMat;
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                var c = root.GetChild(i);
                if (c.name == targetName) return c;
                var found = FindChildRecursive(c, targetName);
                if (found != null) return found;
            }
            return null;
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
