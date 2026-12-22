using System.Collections;
using System.Collections.Generic;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.UI;
using UnityEngine;

namespace DeepCore.Tycoon
{
    /// <summary>
    /// Staged Forge processing station on a ConveyorSpine (Plate 12):
    /// Hopper, OreWasher (x1.4), BlastSmelter (x1.8 + 8s HeatTimer / -30% Slag if unwashed),
    /// ForgePress (heat-gated x2.2 + 0.12s ram slam), CryoRuneInfuser (x2.5 + Forge Essence on Rare+),
    /// QuantumDuplicator (1x-capped physical clone), TurboRoller (1.6x speed + 4s HeatTimer),
    /// BiomeAutoMiner (zone-scaled feed), AssaySellerVault (+25% Masterwork Synergy), CoreExtractor.
    /// </summary>
    public class RefineryMachine : MonoBehaviour
    {
        [SerializeField] private MachineRole role = MachineRole.Hopper;
        [SerializeField] private ConveyorSpine targetSpine;
        [SerializeField] private float valueMultiplier = 1.8f;
        [SerializeField] private float triggerRadius = 0.85f;
        [SerializeField] private Transform processAnchor;
        [SerializeField] private Transform animatedChildWrapper;

        [Header("AutoMiner Settings")]
        [SerializeField] private OreType autoMinerOre = OreType.Tin;
        [SerializeField] private float autoMinerInterval = 4.0f;
        [SerializeField] private int autoMinerStartWaypoint = 0;

        [Header("Conveyor Boost (Optional)")]
        [SerializeField] private float spineSpeedBoostOnEnable = 1f;

        [Header("VFX")]
        [SerializeField] private Material particleChipsMaterial;

        private readonly Queue<OreItem> _hopperQueue = new Queue<OreItem>();
        private float _ejectTimer;
        private float _autoMinerTimer;
        private int _autoMinerCycleIndex;
        private ParticleSystem _ambientVfx;
        private ParticleSystem _burstVfx;

        // V3.1 Articulated Child Pivots
        private Transform _washerDrumL;
        private Transform _washerDrumR;
        private Transform _smelterBellows;
        private Transform _pressRam;
        private Transform _infuserEmitter;
        private Transform _duplicatorPrism;
        private Vector3 _pressRamBasePos;
        private Quaternion _bellowsBaseRot = Quaternion.identity;
        private Coroutine _pressSlamRoutine;

        public MachineRole Role => role;
        public float TriggerRadius => triggerRadius;
        public Vector3 ProcessPoint => processAnchor != null ? processAnchor.position : transform.position + Vector3.up * 0.45f;

        private void Awake()
        {
            CacheChildPivots();
            EnsureRoleParticles();
        }

        private void OnEnable()
        {
            if (targetSpine != null)
            {
                targetSpine.RegisterStation(this);
                if (role == MachineRole.TurboRoller)
                    targetSpine.RegisterSpeedBoost(this, Mathf.Max(1.6f, spineSpeedBoostOnEnable));
                else if (spineSpeedBoostOnEnable > 1f)
                    targetSpine.RegisterSpeedBoost(this, spineSpeedBoostOnEnable);
            }
            if (_ambientVfx != null && !_ambientVfx.isPlaying)
                _ambientVfx.Play();
        }

        private void OnDisable()
        {
            if (targetSpine != null)
                targetSpine.UnregisterStation(this);
            if (_ambientVfx != null && _ambientVfx.isPlaying)
                _ambientVfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            AnimatePivots(dt);

            if (role == MachineRole.Hopper && _hopperQueue.Count > 0 && targetSpine != null)
            {
                _ejectTimer -= dt;
                if (_ejectTimer <= 0f)
                {
                    _ejectTimer = 0.16f;
                    var item = _hopperQueue.Dequeue();
                    targetSpine.SpawnChunk(item.Type, item.BaseValue, 0);
                }
            }

            if (role == MachineRole.BiomeAutoMiner && targetSpine != null)
            {
                _autoMinerTimer += dt;
                if (_autoMinerTimer >= autoMinerInterval)
                {
                    _autoMinerTimer = 0f;
                    OreType ore = PickZoneAutoMinerOre();
                    targetSpine.SpawnChunk(ore, OreCatalog.GetBaseValue(ore), autoMinerStartWaypoint);
                }
            }
        }

        public void Configure(MachineRole machineRole, ConveyorSpine spine, float mult = 1.8f, float speedBoost = 1f)
        {
            if (targetSpine != null && targetSpine != spine)
                targetSpine.UnregisterStation(this);

            role = machineRole;
            targetSpine = spine;
            valueMultiplier = mult;
            spineSpeedBoostOnEnable = speedBoost;

            if (isActiveAndEnabled && targetSpine != null)
            {
                targetSpine.RegisterStation(this);
                if (role == MachineRole.TurboRoller)
                    targetSpine.RegisterSpeedBoost(this, Mathf.Max(1.6f, spineSpeedBoostOnEnable));
                else if (spineSpeedBoostOnEnable > 1f)
                    targetSpine.RegisterSpeedBoost(this, spineSpeedBoostOnEnable);
            }
            CacheChildPivots();
            EnsureRoleParticles();
        }

        public void SetParticleChipsMaterial(Material mat)
        {
            particleChipsMaterial = mat;
            EnsureRoleParticles();
        }

        public void SetAnimatedWrapper(Transform wrapper)
        {
            animatedChildWrapper = wrapper;
            CacheChildPivots();
        }

        public void InteractHopper()
        {
            if (role != MachineRole.Hopper || GameManager.Instance == null) return;

            var items = GameManager.Instance.DrainBackpack();
            if (items.Count == 0)
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                GameManager.Instance.RaiseStatusAlert("Backpack is empty! Mine some ores first.");
                return;
            }

            foreach (var item in items)
                _hopperQueue.Enqueue(item);

            GameManager.Instance.NotifyHopperDeposited(items.Count);
            ProceduralAudioManager.Instance?.PlayUIClick();
            GameManager.Instance.RaiseStatusAlert($"Deposited {items.Count} ores into Refinery!");
            if (animatedChildWrapper != null)
                StartCoroutine(Ease.PunchScale(animatedChildWrapper, Vector3.one, 1.08f, 0.18f, false));
        }

        /// <summary>
        /// Processes a conveyor chunk according to Plate 12 Staged Forge rules.
        /// Returns true if the chunk was consumed (Seller).
        /// </summary>
        public bool ProcessChunk(OreChunk chunk)
        {
            if (chunk == null) return false;

            switch (role)
            {
                case MachineRole.OreWasher:
                    if (!chunk.HasFlag(OreProcessFlags.Washed))
                        chunk.UpgradeProcess(OreProcessFlags.Washed, ChunkStage.Cleaned, valueMultiplier > 0f ? valueMultiplier : 1.2f);
                    return false;

                case MachineRole.BlastSmelter:
                    if (chunk.HasFlag(OreProcessFlags.Smelted))
                    {
                        // Anti-stacking rule: extra Smelters refresh HeatTimer only
                        chunk.SetHeat(8.0f);
                        return false;
                    }

                    bool isWashed = chunk.HasFlag(OreProcessFlags.Washed);
                    float smeltMult = isWashed ? 1.35f : 0.95f; // -30% Slag penalty if unwashed
                    chunk.UpgradeProcess(OreProcessFlags.Smelted, ChunkStage.MoltenIngot, smeltMult);
                    chunk.SetHeat(8.0f);
                    if (!isWashed)
                    {
                        EmitSlagSmoke();
                        HUDController.Instance?.SpawnFloatingText(ProcessPoint + Vector3.up * 0.9f, "SLAG -30%", Palette.SmokeGray);
                    }
                    return false;

                case MachineRole.ForgePress:
                    if (chunk.HasFlag(OreProcessFlags.Forged))
                        return false;

                    if (chunk.HasFlag(OreProcessFlags.Smelted) && chunk.HeatTimer > 0f)
                    {
                        chunk.UpgradeProcess(OreProcessFlags.Forged, ChunkStage.ForgedBlank, 1.5f);
                        TriggerPressSlam();
                    }
                    else
                    {
                        HUDController.Instance?.SpawnFloatingText(ProcessPoint + Vector3.up * 0.95f, "NEEDS HOT INGOT", Palette.Warning);
                    }
                    return false;

                case MachineRole.CryoRuneInfuser:
                    if (chunk.HasFlag(OreProcessFlags.RuneInfused))
                        return false;

                    if (chunk.HasFlag(OreProcessFlags.Forged))
                    {
                        chunk.UpgradeProcess(OreProcessFlags.RuneInfused, ChunkStage.RuneInfused, 1.6f);
                        if (OreCatalog.GetRarity(chunk.Type) >= OreRarity.Rare)
                        {
                            GameManager.Instance?.AddForgeEssence(1);
                            HUDController.Instance?.SpawnFloatingText(ProcessPoint + Vector3.up * 1.1f, "+1 \u2726 ESSENCE", Palette.EssenceViolet);
                        }
                    }
                    else
                    {
                        chunk.UpgradeProcess(OreProcessFlags.RuneInfused, ChunkStage.RuneInfused, 1.15f);
                    }
                    return false;

                case MachineRole.QuantumDuplicator:
                    if (chunk.HasFlag(OreProcessFlags.Duplicated) || targetSpine == null)
                        return false;

                    targetSpine.SpawnDuplicateOnSpine(chunk, 0.28f);
                    if (_burstVfx != null) _burstVfx.Emit(12);
                    return false;

                case MachineRole.TurboRoller:
                    chunk.AddHeat(4.0f);
                    return false;

                case MachineRole.Seller:
                    int earned = chunk.FinalSellValue;
                    GameManager.Instance?.AddCash(earned);
                    ProceduralAudioManager.Instance?.PlayCashChime(ProcessPoint);
                    HUDController.Instance?.SpawnFloatingCash(ProcessPoint + Vector3.up * 0.8f, earned);
                    if (chunk.HasMasterworkSynergy)
                        HUDController.Instance?.SpawnFloatingText(ProcessPoint + Vector3.up * 1.45f, "+15% MASTERWORK SYNERGY", Palette.BronzeBright);
                    if (_burstVfx != null) _burstVfx.Emit(14);
                    return true;

                default:
                    return false;
            }
        }

        public OreType PickZoneAutoMinerOre()
        {
            // Early-zone passive feed only (Tin/Copper/Iron) so deep gems & bosses remain manual milestones
            _autoMinerCycleIndex++;
            return (_autoMinerCycleIndex % 5 == 0)
                ? OreType.Iron
                : ((_autoMinerCycleIndex % 2 == 0) ? OreType.Copper : OreType.Tin);
        }

        private void CacheChildPivots()
        {
            _washerDrumL = FindChildRecursive(transform, "Washer_DrumL");
            _washerDrumR = FindChildRecursive(transform, "Washer_DrumR");
            _smelterBellows = FindChildRecursive(transform, "Smelter_Bellows");
            _pressRam = FindChildRecursive(transform, "Press_Ram");
            _infuserEmitter = FindChildRecursive(transform, "Infuser_Emitter");
            _duplicatorPrism = FindChildRecursive(transform, "Duplicator_Prism");

            if (_pressRam != null) _pressRamBasePos = _pressRam.localPosition;
            if (_smelterBellows != null) _bellowsBaseRot = _smelterBellows.localRotation;
        }

        private void AnimatePivots(float dt)
        {
            if (role == MachineRole.OreWasher)
            {
                if (_washerDrumL != null) _washerDrumL.Rotate(Vector3.forward, 260f * dt, Space.Self);
                if (_washerDrumR != null) _washerDrumR.Rotate(Vector3.forward, -260f * dt, Space.Self);
            }
            else if (role == MachineRole.BlastSmelter && _smelterBellows != null)
            {
                float pump = Mathf.Sin(Time.time * 4.5f) * 14f;
                _smelterBellows.localRotation = _bellowsBaseRot * Quaternion.Euler(0f, 0f, pump);
            }
            else if (role == MachineRole.CryoRuneInfuser && _infuserEmitter != null)
            {
                _infuserEmitter.Rotate(Vector3.up, 110f * dt, Space.Self);
            }
            else if (role == MachineRole.QuantumDuplicator)
            {
                Transform t = _duplicatorPrism != null ? _duplicatorPrism : animatedChildWrapper;
                if (t != null) t.Rotate(Vector3.up, 130f * dt, Space.Self);
            }
            else if (animatedChildWrapper != null)
            {
                if (role == MachineRole.BiomeAutoMiner)
                    animatedChildWrapper.Rotate(Vector3.up, 200f * dt, Space.Self);
                else if (role == MachineRole.TurboRoller)
                    animatedChildWrapper.Rotate(Vector3.up, 90f * dt, Space.Self);
                else if (role == MachineRole.CoreExtractor)
                    animatedChildWrapper.Rotate(Vector3.up, 55f * dt, Space.Self);
            }
        }

        private void TriggerPressSlam()
        {
            if (_burstVfx != null) _burstVfx.Emit(16);
            ProceduralAudioManager.Instance?.PlayPickaxeClink(2, true);
            if (_pressRam == null) return;
            if (_pressSlamRoutine != null) StopCoroutine(_pressSlamRoutine);
            _pressSlamRoutine = StartCoroutine(PressSlamRoutine());
        }

        private IEnumerator PressSlamRoutine()
        {
            Vector3 slamPos = _pressRamBasePos + Vector3.down * 0.45f;
            yield return Ease.Tween(0.12f, t =>
            {
                if (_pressRam != null)
                    _pressRam.localPosition = Vector3.Lerp(_pressRamBasePos, slamPos, t);
            }, Ease.Linear, false);

            yield return new WaitForSeconds(0.05f);

            yield return Ease.Tween(0.22f, t =>
            {
                if (_pressRam != null)
                    _pressRam.localPosition = Vector3.Lerp(slamPos, _pressRamBasePos, t);
            }, Ease.OutCubic, false);

            if (_pressRam != null) _pressRam.localPosition = _pressRamBasePos;
        }

        private void EmitSlagSmoke()
        {
            var go = new GameObject("SlagPuffVFX");
            go.transform.position = ProcessPoint + Vector3.up * 0.4f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = 0.7f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            main.gravityModifier = -0.35f;
            main.startColor = Palette.SmokeGray;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = particleChipsMaterial != null
                ? particleChipsMaterial
                : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { color = Palette.PureWhite };

            ps.Emit(10);
            Destroy(go, 1.4f);
        }

        private void EnsureRoleParticles()
        {
            if (role == MachineRole.Hopper || role == MachineRole.BiomeAutoMiner) return;

            if (role == MachineRole.Seller || role == MachineRole.ForgePress || role == MachineRole.QuantumDuplicator)
            {
                if (_burstVfx == null)
                {
                    Color burstCol = role == MachineRole.Seller
                        ? Palette.GoldCoin
                        : (role == MachineRole.ForgePress ? Palette.HeatMolten : Palette.EssenceViolet);
                    _burstVfx = CreateParticleEmitter($"{role}BurstVFX", burstCol, 0f, 0.55f, 3.2f, 5.8f, 0.14f, 0.24f, 1.4f, 0.35f, false);
                }
                if (role == MachineRole.Seller) return;
            }

            if (_ambientVfx != null) return;

            if (role == MachineRole.BlastSmelter)
                _ambientVfx = CreateParticleEmitter("SmelterSmokeEmbersVFX", Palette.Magma, 7f, 1.1f, 0.9f, 1.8f, 0.12f, 0.26f, -0.35f, 0.32f, true);
            else if (role == MachineRole.OreWasher)
                _ambientVfx = CreateParticleEmitter("WasherMistVFX", Palette.CleanerMist, 9f, 0.7f, 0.8f, 1.6f, 0.10f, 0.20f, 0.5f, 0.45f, true);
            else if (role == MachineRole.CryoRuneInfuser)
                _ambientVfx = CreateParticleEmitter("InfuserCryoVFX", Palette.GlacialIce, 8f, 0.8f, 0.9f, 1.8f, 0.10f, 0.20f, -0.15f, 0.45f, true);
            else if (role == MachineRole.TurboRoller)
                _ambientVfx = CreateParticleEmitter("TurboSparksVFX", Palette.Amber, 6f, 0.45f, 1.6f, 2.8f, 0.08f, 0.15f, 0.2f, 0.35f, true);
            else if (role == MachineRole.CoreExtractor)
                _ambientVfx = CreateParticleEmitter("CoreMotesVFX", Palette.Unobtainium, 8f, 1.2f, 0.7f, 1.5f, 0.10f, 0.22f, -0.25f, 0.65f, true);
        }

        private ParticleSystem CreateParticleEmitter(
            string goName,
            Color color,
            float rateOverTime,
            float lifetime,
            float minSpeed,
            float maxSpeed,
            float minSize,
            float maxSize,
            float gravity,
            float radius,
            bool loop)
        {
            Transform existing = transform.Find(goName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(goName);
            if (existing == null)
            {
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, role == MachineRole.BlastSmelter ? 1.55f : 0.85f, 0f);
            }

            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = loop;
            main.duration = Mathf.Max(0.5f, lifetime);
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.gravityModifier = gravity;
            main.maxParticles = 48;
            main.startColor = color;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = rateOverTime;

            var shape = ps.shape;
            shape.shapeType = role == MachineRole.BlastSmelter ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            if (role == MachineRole.BlastSmelter) shape.angle = 18f;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var pr = go.GetComponent<ParticleSystemRenderer>();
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

            if (loop && isActiveAndEnabled) ps.Play();
            return ps;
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
    }
}
