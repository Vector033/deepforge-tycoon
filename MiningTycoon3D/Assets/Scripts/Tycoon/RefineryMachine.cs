using System.Collections;
using System.Collections.Generic;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.UI;
using UnityEngine;

namespace DeepCore.Tycoon
{
    /// <summary>
    /// Refinery processing station on a ConveyorSpine: Hopper, Cleaner (x1.5), Smelter (x2.0),
    /// Splitter/Multiplier (x2.0), Seller (+$), and AutoMiner spawner.
    /// </summary>
    public class RefineryMachine : MonoBehaviour
    {
        [SerializeField] private MachineRole role = MachineRole.Hopper;
        [SerializeField] private ConveyorSpine targetSpine;
        [SerializeField] private float valueMultiplier = 2f;
        [SerializeField] private float triggerRadius = 0.85f;
        [SerializeField] private Transform processAnchor;
        [SerializeField] private Transform animatedChildWrapper;

        [Header("AutoMiner Settings")]
        [SerializeField] private OreType autoMinerOre = OreType.Uranium;
        [SerializeField] private float autoMinerInterval = 2.5f;
        [SerializeField] private int autoMinerStartWaypoint = 0;

        [Header("Conveyor Boost (Optional)")]
        [SerializeField] private float spineSpeedBoostOnEnable = 1f;

        [Header("VFX")]
        [SerializeField] private Material particleChipsMaterial;

        private readonly Queue<OreItem> _hopperQueue = new Queue<OreItem>();
        private float _ejectTimer;
        private float _autoMinerTimer;
        private ParticleSystem _ambientVfx;
        private ParticleSystem _burstVfx;

        public MachineRole Role => role;
        public float TriggerRadius => triggerRadius;
        public Vector3 ProcessPoint => processAnchor != null ? processAnchor.position : transform.position + Vector3.up * 0.45f;

        private void Awake()
        {
            EnsureRoleParticles();
        }

        private void OnEnable()
        {
            if (targetSpine != null)
            {
                targetSpine.RegisterStation(this);
                if (role == MachineRole.TurboBoost)
                    targetSpine.RegisterSpeedBoost(this, Mathf.Max(1.5f, spineSpeedBoostOnEnable));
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
            if (animatedChildWrapper != null)
            {
                if (role == MachineRole.AutoMiner)
                    animatedChildWrapper.Rotate(Vector3.up, 180f * Time.deltaTime, Space.Self);
                else if (role == MachineRole.Splitter || role == MachineRole.TurboBoost)
                    animatedChildWrapper.Rotate(Vector3.up, 90f * Time.deltaTime, Space.Self);
                else if (role == MachineRole.CoreExtractor)
                    animatedChildWrapper.Rotate(Vector3.up, 55f * Time.deltaTime, Space.Self);
            }

            if (role == MachineRole.Hopper && _hopperQueue.Count > 0 && targetSpine != null)
            {
                _ejectTimer -= Time.deltaTime;
                if (_ejectTimer <= 0f)
                {
                    _ejectTimer = 0.16f;
                    var item = _hopperQueue.Dequeue();
                    targetSpine.SpawnChunk(item.Type, item.BaseValue, 0);
                }
            }

            if (role == MachineRole.AutoMiner && targetSpine != null)
            {
                _autoMinerTimer += Time.deltaTime;
                if (_autoMinerTimer >= autoMinerInterval)
                {
                    _autoMinerTimer = 0f;
                    targetSpine.SpawnChunk(autoMinerOre, OreCatalog.GetBaseValue(autoMinerOre), autoMinerStartWaypoint);
                }
            }
        }

        public void Configure(MachineRole machineRole, ConveyorSpine spine, float mult = 2f, float speedBoost = 1f)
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
                if (role == MachineRole.TurboBoost)
                    targetSpine.RegisterSpeedBoost(this, Mathf.Max(1.5f, spineSpeedBoostOnEnable));
                else if (spineSpeedBoostOnEnable > 1f)
                    targetSpine.RegisterSpeedBoost(this, spineSpeedBoostOnEnable);
            }
            EnsureRoleParticles();
        }

        public void SetParticleChipsMaterial(Material mat)
        {
            particleChipsMaterial = mat;
            EnsureRoleParticles();
        }

        public void SetAnimatedWrapper(Transform wrapper) => animatedChildWrapper = wrapper;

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

            ProceduralAudioManager.Instance?.PlayUIClick();
            GameManager.Instance.RaiseStatusAlert($"Deposited {items.Count} ores into Refinery!");
            if (animatedChildWrapper != null)
                StartCoroutine(Ease.PunchScale(animatedChildWrapper, Vector3.one, 1.08f, 0.18f, false));
        }

        /// <summary>
        /// Processes a conveyor chunk. Returns true if the chunk was consumed (Seller).
        /// </summary>
        public bool ProcessChunk(OreChunk chunk)
        {
            if (chunk == null) return false;

            switch (role)
            {
                case MachineRole.Cleaner:
                    chunk.UpgradeStage(ChunkStage.Cleaned, valueMultiplier > 0f ? valueMultiplier : 1.5f);
                    return false;

                case MachineRole.Smelter:
                    chunk.UpgradeStage(ChunkStage.Ingot, valueMultiplier > 0f ? valueMultiplier : 2.0f);
                    return false;

                case MachineRole.Splitter:
                    chunk.ApplyMultiplierOnly(valueMultiplier > 0f ? valueMultiplier : 2.0f);
                    return false;

                case MachineRole.Seller:
                    int earned = chunk.FinalSellValue;
                    GameManager.Instance?.AddCash(earned);
                    ProceduralAudioManager.Instance?.PlayCashChime();
                    HUDController.Instance?.SpawnFloatingCash(ProcessPoint + Vector3.up * 0.8f, earned);
                    if (_burstVfx != null) _burstVfx.Emit(14);
                    return true;

                default:
                    return false;
            }
        }

        private void EnsureRoleParticles()
        {
            if (role == MachineRole.Hopper || role == MachineRole.AutoMiner) return;

            if (role == MachineRole.Seller)
            {
                if (_burstVfx == null)
                    _burstVfx = CreateParticleEmitter("SellerCoinBurstVFX", Palette.GoldCoin, 0f, 0.55f, 3.2f, 5.8f, 0.14f, 0.24f, 1.4f, 0.35f, false);
                return;
            }

            if (_ambientVfx != null) return;

            if (role == MachineRole.Smelter)
            {
                _ambientVfx = CreateParticleEmitter("SmelterSmokeEmbersVFX", Palette.Magma, 7f, 1.1f, 0.9f, 1.8f, 0.12f, 0.26f, -0.35f, 0.32f, true);
            }
            else if (role == MachineRole.Cleaner)
            {
                _ambientVfx = CreateParticleEmitter("CleanerMistVFX", Palette.CleanerMist, 9f, 0.7f, 0.8f, 1.6f, 0.10f, 0.20f, 0.5f, 0.45f, true);
            }
            else if (role == MachineRole.TurboBoost)
            {
                _ambientVfx = CreateParticleEmitter("TurboSparksVFX", Palette.Cobalt, 6f, 0.45f, 1.6f, 2.8f, 0.08f, 0.15f, 0.2f, 0.35f, true);
            }
            else if (role == MachineRole.CoreExtractor)
            {
                _ambientVfx = CreateParticleEmitter("CoreMotesVFX", Palette.Unobtainium, 8f, 1.2f, 0.7f, 1.5f, 0.10f, 0.22f, -0.25f, 0.65f, true);
            }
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
                go.transform.localPosition = new Vector3(0f, role == MachineRole.Smelter ? 1.55f : 0.85f, 0f);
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
            shape.shapeType = role == MachineRole.Smelter ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            if (role == MachineRole.Smelter) shape.angle = 18f;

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
    }
}
