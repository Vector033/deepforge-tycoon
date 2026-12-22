using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.Tycoon;
using DeepCore.UI;
using DeepCore.World;
using UnityEngine;

namespace DeepCore.Player
{
    /// <summary>
    /// Hotbar [1-3] controller:
    /// [1] Tiered Pickaxe (<100ms swing, 50ms hitstop, Anti-Affordance check),
    /// [2] Arc-Thrown AoE Dynamite,
    /// [3] 3D Pulse Ore Scanner (6s beacons),
    /// plus [E] world interaction with Hopper, TycoonPad, and ScenePortal.
    /// </summary>
    public class MiningToolController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private PlayerFPSController fpsController;
        [SerializeField] private Transform toolSwingWrapper;
        [SerializeField] private GameObject pickaxeT1Model;
        [SerializeField] private GameObject pickaxeT2Model;
        [SerializeField] private GameObject pickaxeT3Model;
        [SerializeField] private GameObject pickaxeT4Model;
        [SerializeField] private GameObject pickaxeT5Model;
        [SerializeField] private GameObject pickaxeT6Model;
        [SerializeField] private GameObject dynamiteHandModel;
        [SerializeField] private GameObject scannerHandModel;
        [SerializeField] private GameObject dynamiteProjectileVisualPrefab;

        [Header("Materials")]
        [SerializeField] private Material particleChipsMaterial;
        [SerializeField] private Material scannerPulseMaterial;
        [SerializeField] private Material dynamiteFuseMaterial;
        [SerializeField] private Material smearArcMaterial;

        [Header("Tuning")]
        [SerializeField] private float mineRange = 3.8f;
        [SerializeField] private float interactRange = 4.0f;

        public int ActiveSlot { get; private set; } = 1; // 1=Pickaxe, 2=Dynamite, 3=Scanner

        private float _pickaxeCooldown;
        private float _dynamiteCooldown;
        private float _scannerCooldown;
        private int _comboStep;
        private float _comboResetTimer;
        private bool _hitstopActive;
        private Coroutine _swingRoutine;
        private bool _isSwinging;
        private Vector3 _wrapperBasePos = new Vector3(0.36f, -0.30f, 0.54f);
        private Quaternion _wrapperBaseRot = Quaternion.identity;

        private static Material _sharedStarSparkMaterial;
        private static Texture2D _sharedStarSparkTex;
        private static Mesh _sharedSmearArcMesh;
        private Material _runtimeSmearMat;
        private GameObject _smearArcGo;
        private Renderer _smearArcRenderer;
        private Coroutine _smearRoutine;

        private void Awake()
        {
            if (playerCamera == null) playerCamera = Camera.main;
            if (fpsController == null) fpsController = GetComponentInParent<PlayerFPSController>();
            if (toolSwingWrapper != null)
            {
                _wrapperBasePos = toolSwingWrapper.localPosition;
                _wrapperBaseRot = toolSwingWrapper.localRotation;
            }
        }

        private void OnEnable()
        {
            var gm = GameManager.EnsureExists();
            gm.OnUpgradesChanged += RefreshEquippedVisuals;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnUpgradesChanged -= RefreshEquippedVisuals;
        }

        private void Start()
        {
            SelectSlot(1);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && (gm.CurrentState != GameState.Playing || gm.IsModalOverlayOpen))
                return;

            TickTimers();
            UpdateIdleHandSway();
            bool inBuildMode = FactoryBuildManager.Instance != null && FactoryBuildManager.Instance.IsBuildModeActive;
            if (!inBuildMode)
            {
                HandleHotbarSelection();
                UpdateTargetingHUD();

                if (GameInput.WasPrimaryAttackPressed())
                    UseActiveTool();
            }

            if (GameInput.WasInteractPressed())
            {
                if (NPCDialogUI.Instance == null || (!NPCDialogUI.Instance.IsOpen && NPCDialogUI.Instance.LastClosedFrame != Time.frameCount))
                    TryInteract();
            }
        }

        public void SelectSlot(int slot)
        {
            ActiveSlot = Mathf.Clamp(slot, 1, 3);
            RefreshEquippedVisuals();
            HUDController.Instance?.SetSelectedHotbarSlot(ActiveSlot);
        }

        public void RefreshEquippedVisuals()
        {
            int tier = GameManager.Instance != null ? GameManager.Instance.PickaxeTier : 1;
            if (pickaxeT1Model != null) pickaxeT1Model.SetActive(ActiveSlot == 1 && tier == 1);
            if (pickaxeT2Model != null) pickaxeT2Model.SetActive(ActiveSlot == 1 && tier == 2);
            if (pickaxeT3Model != null) pickaxeT3Model.SetActive(ActiveSlot == 1 && tier == 3);
            if (pickaxeT4Model != null) pickaxeT4Model.SetActive(ActiveSlot == 1 && tier == 4);
            if (pickaxeT5Model != null) pickaxeT5Model.SetActive(ActiveSlot == 1 && tier == 5);
            if (pickaxeT6Model != null) pickaxeT6Model.SetActive(ActiveSlot == 1 && tier >= 6);

            // Fallback if T4-T6 viewmodels are not yet assigned on an older scene rig
            if (ActiveSlot == 1 && tier >= 4 && pickaxeT4Model == null && pickaxeT5Model == null && pickaxeT6Model == null && pickaxeT3Model != null)
                pickaxeT3Model.SetActive(true);

            if (dynamiteHandModel != null) dynamiteHandModel.SetActive(ActiveSlot == 2);
            if (scannerHandModel != null) scannerHandModel.SetActive(ActiveSlot == 3);
        }

        private void TickTimers()
        {
            float dt = Time.deltaTime;
            if (_pickaxeCooldown > 0f) _pickaxeCooldown -= dt;
            if (_dynamiteCooldown > 0f) _dynamiteCooldown -= dt;
            if (_scannerCooldown > 0f) _scannerCooldown -= dt;

            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= dt;
                if (_comboResetTimer <= 0f) _comboStep = 0;
            }
        }

        private void HandleHotbarSelection()
        {
            if (GameInput.WasHotbar1Pressed()) SelectSlot(1);
            else if (GameInput.WasHotbar2Pressed()) SelectSlot(2);
            else if (GameInput.WasHotbar3Pressed()) SelectSlot(3);
            else
            {
                float scroll = GameInput.GetScrollDeltaY();
                if (scroll > 0.1f) SelectSlot(ActiveSlot == 1 ? 3 : ActiveSlot - 1);
                else if (scroll < -0.1f) SelectSlot(ActiveSlot == 3 ? 1 : ActiveSlot + 1);
            }
        }

        private void UseActiveTool()
        {
            switch (ActiveSlot)
            {
                case 1: UsePickaxe(); break;
                case 2: UseDynamite(); break;
                case 3: UseOreScanner(); break;
            }
        }

        private void UsePickaxe()
        {
            if (_pickaxeCooldown > 0f) return;

            var gm = GameManager.Instance;
            int tier = gm != null ? gm.PickaxeTier : 1;
            float speedMult = gm != null ? gm.GetPickaxeSpeedMultiplier() : 1f;
            float luckBonus = gm != null ? gm.GetPickaxeLuckBonus() : 0f;

            int step = _comboStep;
            _comboStep = (_comboStep + 1) % 3;
            _comboResetTimer = 0.85f;
            _pickaxeCooldown = (step == 2 ? 0.28f : 0.22f) / Mathf.Max(1f, speedMult);

            bool isCrit = step == 2;
            float comboMult = step == 0 ? 1.0f : (step == 1 ? 1.15f : 1.6f);

            PlayComboSwingAnimation(step, speedMult);
            TriggerSmearArcVfx(step, tier, isCrit);

            if (playerCamera == null) return;
            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (!Physics.Raycast(ray, out RaycastHit hit, mineRange, ~0, QueryTriggerInteraction.Ignore))
            {
                ProceduralAudioManager.Instance?.PlayPickaxeWhoosh(step, isCrit);
                return;
            }

            int power = gm != null ? gm.GetPickaxePower() : 10;

            var monster = hit.collider.GetComponentInParent<CaveMonsterAI>();
            if (monster != null && !monster.IsDefeated)
            {
                float bossMult = monster.IsBoss && gm != null ? gm.GetPickaxeBossDamageMultiplier() : 1f;
                float dmg = power * 1.4f * comboMult * bossMult;
                Vector3 kbDir = monster.transform.position - transform.position;
                ProceduralAudioManager.Instance?.PlayPickaxeClink(step, isCrit, hit.point);
                SpawnFourPointStarSparks(hit.point, isCrit || tier >= 6);
                monster.TakeDamage(dmg, kbDir, isCrit ? 6.8f : 5.2f, fromExplosion: false, isCrit: isCrit, hitPoint: hit.point, attackerPickaxeTier: tier);
                if (tier >= 6) ApplyT6AoeSpark(hit.point, power * 0.45f, monster, null);
                fpsController?.TriggerCameraShake(isCrit ? 0.12f : 0.06f, isCrit ? 0.14f : 0.09f);
                TriggerHitstop(isCrit ? 0.055f : 0.045f);
                return;
            }

            var breakableRock = hit.collider.GetComponentInParent<BreakableRockBlock>();
            if (breakableRock != null && !breakableRock.IsBroken)
            {
                if (!breakableRock.CanBreakWithPickaxe(power))
                {
                    ProceduralAudioManager.Instance?.PlayBuzzerError();
                    gm?.RaiseStatusAlert($"Locked! {breakableRock.GetLockReason()}");
                    fpsController?.TriggerCameraShake(0.04f, 0.08f);
                    return;
                }

                float rockMult = gm != null ? gm.GetPickaxeBreakableRockMultiplier() : 1f;
                float dmg = power * comboMult * rockMult;
                ProceduralAudioManager.Instance?.PlayPickaxeClink(step, isCrit, hit.point);
                SpawnFourPointStarSparks(hit.point, isCrit);
                FloatingDamagePopup.Spawn(hit.point + Vector3.up * 0.18f, Mathf.Max(1, Mathf.RoundToInt(dmg)), isCrit);
                bool rockBroken = breakableRock.ApplyDamage(dmg, hit.point);
                fpsController?.TriggerCameraShake(rockBroken || isCrit ? 0.11f : 0.05f, 0.10f);
                TriggerHitstop(isCrit ? 0.055f : 0.045f);
                return;
            }

            var crackedWall = hit.collider.GetComponentInParent<CrackedWall>();
            if (crackedWall != null)
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                gm?.RaiseStatusAlert("Cracked Wall — Throw Dynamite [2] to breach!");
                return;
            }

            var node = hit.collider.GetComponentInParent<OreNode>();
            if (node == null || node.IsDepleted) return;

            if (!node.CanMine(power))
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                gm?.RaiseStatusAlert($"Locked! {node.GetLockReason()}");
                fpsController?.TriggerCameraShake(0.04f, 0.08f);
                return;
            }

            if (gm != null && gm.IsBackpackFull)
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                gm.RaiseStatusAlert("Backpack FULL! Deposit at Refinery Hopper [E]");
                return;
            }

            float nodeDmg = power * comboMult;
            ProceduralAudioManager.Instance?.PlayPickaxeClink(step, isCrit, hit.point);
            SpawnFourPointStarSparks(hit.point, isCrit || tier >= 6);
            FloatingDamagePopup.Spawn(hit.point + Vector3.up * 0.22f, Mathf.Max(1, Mathf.RoundToInt(nodeDmg)), isCrit);

            bool shattered = node.ApplyDamage(nodeDmg, hit.point, fromExplosion: false, luckBonus: luckBonus);
            if (tier >= 6) ApplyT6AoeSpark(hit.point, power * 0.45f, null, node);
            fpsController?.TriggerCameraShake(shattered || isCrit ? 0.11f : 0.05f, isCrit ? 0.13f : 0.09f);
            TriggerHitstop(isCrit ? 0.055f : 0.045f);
        }

        private void ApplyT6AoeSpark(Vector3 center, float splashDmg, CaveMonsterAI excludeMonster, OreNode excludeNode)
        {
            float luck = GameManager.Instance != null ? GameManager.Instance.GetPickaxeLuckBonus() : 0.5f;
            int power = GameManager.Instance != null ? GameManager.Instance.GetPickaxePower() : 140;
            Collider[] nearby = Physics.OverlapSphere(center, 2.4f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nearby.Length; i++)
            {
                var c = nearby[i];
                if (c == null) continue;
                var m = c.GetComponentInParent<CaveMonsterAI>();
                if (m != null && m != excludeMonster && !m.IsDefeated)
                {
                    m.TakeDamage(splashDmg, m.transform.position - center, 3.0f, false, true, m.transform.position + Vector3.up, attackerPickaxeTier: 6);
                    continue;
                }
                var n = c.GetComponentInParent<OreNode>();
                if (n != null && n != excludeNode && !n.IsDepleted && n.CanMine(power))
                    n.ApplyDamage(splashDmg, n.transform.position + Vector3.up * 0.5f, false, luck);
            }
        }

        private void UseDynamite()
        {
            if (_dynamiteCooldown > 0f || GameManager.Instance == null) return;
            if (!GameManager.Instance.TryConsumeDynamite())
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                GameManager.Instance.RaiseStatusAlert("Out of Dynamite! Buy Pack x3 in [Tab] Shop.");
                return;
            }

            _dynamiteCooldown = GameManager.Instance.DynamiteCooldownSeconds;
            PlaySwingAnimation();

            Vector3 spawnPos = playerCamera != null
                ? playerCamera.transform.position + playerCamera.transform.forward * 0.8f
                : transform.position + transform.forward * 0.8f;

            var projGo = new GameObject("ThrownDynamite");
            projGo.transform.position = spawnPos;

            if (dynamiteProjectileVisualPrefab != null)
            {
                var vis = Instantiate(dynamiteProjectileVisualPrefab, projGo.transform);
                vis.transform.localPosition = Vector3.zero;
            }
            else
            {
                var vis = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(vis.GetComponent<Collider>());
                vis.transform.SetParent(projGo.transform);
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localScale = new Vector3(0.18f, 0.22f, 0.18f);
                var r = vis.GetComponent<Renderer>();
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh != null) r.sharedMaterial = new Material(sh) { color = Palette.Unaffordable };
            }

            Vector3 throwVel = playerCamera != null
                ? playerCamera.transform.forward * 11f + playerCamera.transform.up * 4.2f
                : transform.forward * 11f + Vector3.up * 4.2f;

            var proj = projGo.AddComponent<DynamiteProjectile>();
            proj.Launch(
                throwVel,
                GameManager.Instance.DynamiteFuseSeconds,
                GameManager.Instance.DynamiteRadius,
                GameManager.Instance.GetPickaxePower() + 15,
                particleChipsMaterial,
                dynamiteFuseMaterial,
                fpsController);
        }

        private void UseOreScanner()
        {
            if (_scannerCooldown > 0f) return;
            _scannerCooldown = 4.0f;
            PlaySwingAnimation();
            ProceduralAudioManager.Instance?.PlayScannerPing();

            float range = GameManager.Instance != null ? GameManager.Instance.ScannerRange : 20f;
            Vector3 origin = transform.position;
            StartCoroutine(SpawnScannerPulseSphereRoutine(origin, range));

            int foundOres = 0;
            var nodes = FindObjectsByType<OreNode>();
            foreach (var n in nodes)
            {
                if (n != null && !n.IsDepleted && Vector3.Distance(origin, n.transform.position) <= range)
                {
                    n.HighlightForScanner(6f);
                    foundOres++;
                }
            }

            int foundPads = 0;
            var pads = FindObjectsByType<TycoonPad>();
            foreach (var p in pads)
            {
                if (p != null && !p.IsPurchased && Vector3.Distance(origin, p.transform.position) <= range)
                {
                    p.HighlightForScanner(6f);
                    foundPads++;
                }
            }

            GameManager.Instance?.RaiseStatusAlert($"Scanner ({range:F0}m): {foundOres} Ores & {foundPads} Pads tagged (6s)");
        }

        private void UpdateTargetingHUD()
        {
            if (HUDController.Instance == null || playerCamera == null) return;

            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            bool hasHit = Physics.Raycast(ray, out RaycastHit hit, interactRange, ~0, QueryTriggerInteraction.Collide);

            // Reset default prompt/target
            string interactPrompt = "";
            bool hasOreTarget = false;
            string oreName = "";
            float oreRatio = 1f;
            bool oreLocked = false;
            string lockReason = "";

            if (hasHit)
            {
                var pad = hit.collider.GetComponentInParent<TycoonPad>();
                if (pad != null && !pad.IsPurchased)
                    interactPrompt = pad.GetPromptText();

                if (string.IsNullOrEmpty(interactPrompt))
                {
                    var foreman = hit.collider.GetComponentInParent<NPCGuideForeman>();
                    if (foreman != null) interactPrompt = foreman.GetPromptText();
                }

                if (string.IsNullOrEmpty(interactPrompt))
                {
                    var portal = hit.collider.GetComponentInParent<ScenePortal>();
                    if (portal != null) interactPrompt = portal.GetPromptText();
                }

                if (string.IsNullOrEmpty(interactPrompt))
                {
                    var altar = hit.collider.GetComponentInParent<FallenForgeAltar>();
                    if (altar != null) interactPrompt = altar.GetPromptText();
                }

                if (string.IsNullOrEmpty(interactPrompt))
                {
                    var recallPad = hit.collider.GetComponentInParent<RecallPad>();
                    if (recallPad != null) interactPrompt = recallPad.GetPromptText();
                }

                if (string.IsNullOrEmpty(interactPrompt))
                {
                    var pedestal = hit.collider.GetComponentInParent<CoreSanctuaryPedestal>();
                    if (pedestal != null) interactPrompt = pedestal.GetPromptText();
                }

                if (string.IsNullOrEmpty(interactPrompt))
                {
                    var machine = hit.collider.GetComponentInParent<RefineryMachine>();
                    if (machine != null && machine.Role == MachineRole.Hopper)
                    {
                        int count = GameManager.Instance != null ? GameManager.Instance.BackpackCount : 0;
                        interactPrompt = count > 0
                            ? $"[E] Deposit {count} Ores into Hopper"
                            : "Refinery Hopper (Mine ores to deposit)";
                    }
                }

                if (hit.distance <= mineRange)
                {
                    int power = GameManager.Instance != null ? GameManager.Instance.GetPickaxePower() : 10;
                    var monster = hit.collider.GetComponentInParent<CaveMonsterAI>();
                    if (monster != null && !monster.IsDefeated)
                    {
                        hasOreTarget = true;
                        oreName = monster.MonsterTitle;
                        oreRatio = monster.MaxHP > 0f ? monster.CurrentHP / monster.MaxHP : 1f;
                        oreLocked = false;
                        lockReason = "";
                    }
                    else if (hit.collider.GetComponentInParent<BreakableRockBlock>() is BreakableRockBlock rock && !rock.IsBroken)
                    {
                        hasOreTarget = true;
                        oreName = rock.DisplayName;
                        oreRatio = rock.MaxHP > 0f ? rock.CurrentHP / rock.MaxHP : 1f;
                        oreLocked = !rock.CanBreakWithPickaxe(power);
                        lockReason = oreLocked ? rock.GetLockReason() : "";
                    }
                    else
                    {
                        var node = hit.collider.GetComponentInParent<OreNode>();
                        if (node != null && !node.IsDepleted)
                        {
                            hasOreTarget = true;
                            oreName = node.DisplayTitle;
                            oreRatio = node.MaxHP > 0f ? node.CurrentHP / node.MaxHP : 1f;
                            oreLocked = !node.CanMine(power);
                            lockReason = oreLocked ? node.GetLockReason() : "";
                        }
                        else if (hit.collider.GetComponentInParent<CrackedWall>() != null)
                        {
                            hasOreTarget = true;
                            oreName = "Cracked Crystal Wall";
                            oreRatio = 1f;
                            oreLocked = true;
                            lockReason = "Requires Dynamite [2] to breach";
                        }
                    }
                }
            }

            // Proximity fallback for standing on a TycoonPad or next to Hopper
            if (string.IsNullOrEmpty(interactPrompt))
            {
                var nearby = FindBestNearbyInteractable(out string nearPrompt);
                if (nearby != null) interactPrompt = nearPrompt;
            }

            HUDController.Instance.SetTargetInfo(hasOreTarget, oreName, oreRatio, oreLocked, lockReason, interactPrompt);
        }

        private void TryInteract()
        {
            if (playerCamera != null)
            {
                Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (Physics.Raycast(ray, out RaycastHit hit, interactRange, ~0, QueryTriggerInteraction.Collide))
                {
                    var pad = hit.collider.GetComponentInParent<TycoonPad>();
                    if (pad != null && !pad.IsPurchased) { pad.TryPurchase(); return; }

                    var foreman = hit.collider.GetComponentInParent<NPCGuideForeman>();
                    if (foreman != null) { foreman.Interact(); return; }

                    var portal = hit.collider.GetComponentInParent<ScenePortal>();
                    if (portal != null) { portal.TryUsePortal(); return; }

                    var altar = hit.collider.GetComponentInParent<FallenForgeAltar>();
                    if (altar != null) { altar.Interact(); return; }

                    var recallPad = hit.collider.GetComponentInParent<RecallPad>();
                    if (recallPad != null) { recallPad.Interact(); return; }

                    var pedestal = hit.collider.GetComponentInParent<CoreSanctuaryPedestal>();
                    if (pedestal != null) { pedestal.Interact(); return; }

                    var machine = hit.collider.GetComponentInParent<RefineryMachine>();
                    if (machine != null && machine.Role == MachineRole.Hopper) { machine.InteractHopper(); return; }
                }
            }

            var nearby = FindBestNearbyInteractable(out _);
            if (nearby is TycoonPad nearPad) nearPad.TryPurchase();
            else if (nearby is NPCGuideForeman nearForeman) nearForeman.Interact();
            else if (nearby is ScenePortal nearPortal) nearPortal.TryUsePortal();
            else if (nearby is FallenForgeAltar nearAltar) nearAltar.Interact();
            else if (nearby is RecallPad nearRecall) nearRecall.Interact();
            else if (nearby is CoreSanctuaryPedestal nearPedestal) nearPedestal.Interact();
            else if (nearby is RefineryMachine nearHopper) nearHopper.InteractHopper();
        }

        private MonoBehaviour FindBestNearbyInteractable(out string prompt)
        {
            prompt = "";
            float bestDist = 2.6f;
            MonoBehaviour best = null;
            Vector3 p = transform.position;

            foreach (var foreman in FindObjectsByType<NPCGuideForeman>())
            {
                if (foreman == null) continue;
                float d = Vector3.Distance(p, foreman.transform.position);
                if (d < 3.2f && d < bestDist + 0.6f)
                {
                    bestDist = d;
                    best = foreman;
                    prompt = foreman.GetPromptText();
                }
            }

            foreach (var pad in FindObjectsByType<TycoonPad>())
            {
                if (pad == null || pad.IsPurchased) continue;
                float d = Vector3.Distance(p, pad.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = pad;
                    prompt = pad.GetPromptText();
                }
            }

            foreach (var portal in FindObjectsByType<ScenePortal>())
            {
                if (portal == null) continue;
                float d = Vector3.Distance(p, portal.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = portal;
                    prompt = portal.GetPromptText();
                }
            }

            foreach (var altar in FindObjectsByType<FallenForgeAltar>())
            {
                if (altar == null) continue;
                float d = Vector3.Distance(p, altar.transform.position);
                if (d < 3.8f && d < bestDist + 1.0f)
                {
                    bestDist = d;
                    best = altar;
                    prompt = altar.GetPromptText();
                }
            }

            foreach (var recallPad in FindObjectsByType<RecallPad>())
            {
                if (recallPad == null) continue;
                float d = Vector3.Distance(p, recallPad.transform.position);
                if (d < bestDist + 0.5f)
                {
                    bestDist = d;
                    best = recallPad;
                    prompt = recallPad.GetPromptText();
                }
            }

            foreach (var pedestal in FindObjectsByType<CoreSanctuaryPedestal>())
            {
                if (pedestal == null) continue;
                float d = Vector3.Distance(p, pedestal.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = pedestal;
                    prompt = pedestal.GetPromptText();
                }
            }

            foreach (var m in FindObjectsByType<RefineryMachine>())
            {
                if (m == null || m.Role != MachineRole.Hopper) continue;
                float d = Vector3.Distance(p, m.transform.position);
                if (d < bestDist + 0.5f)
                {
                    bestDist = d;
                    best = m;
                    int count = GameManager.Instance != null ? GameManager.Instance.BackpackCount : 0;
                    prompt = count > 0 ? $"[E] Deposit {count} Ores into Hopper" : "Refinery Hopper";
                }
            }

            return best;
        }

        private void UpdateIdleHandSway()
        {
            if (_isSwinging || toolSwingWrapper == null) return;
            Vector2 move = GameInput.GetMoveAxis();
            float speed = move.sqrMagnitude > 0.04f ? 8.2f : 1.9f;
            float ampX = move.sqrMagnitude > 0.04f ? 0.016f : 0.004f;
            float ampY = move.sqrMagnitude > 0.04f ? 0.014f : 0.006f;
            float t = Time.time * speed;
            Vector3 swayPos = _wrapperBasePos + new Vector3(Mathf.Cos(t * 0.5f) * ampX, Mathf.Sin(t) * ampY, 0f);
            toolSwingWrapper.localPosition = Vector3.Lerp(toolSwingWrapper.localPosition, swayPos, Time.deltaTime * 10f);
            toolSwingWrapper.localRotation = Quaternion.Slerp(toolSwingWrapper.localRotation, _wrapperBaseRot, Time.deltaTime * 10f);
        }

        private void PlaySwingAnimation() => PlayComboSwingAnimation(0, 1f);

        private void PlayComboSwingAnimation(int step, float speedMult = 1f)
        {
            if (toolSwingWrapper == null) return;
            if (_swingRoutine != null) StopCoroutine(_swingRoutine);
            _swingRoutine = StartCoroutine(ComboSwingRoutine(step, speedMult));
        }

        private IEnumerator ComboSwingRoutine(int step, float speedMult)
        {
            _isSwinging = true;
            Vector3 startPos = toolSwingWrapper.localPosition;
            Quaternion startRot = toolSwingWrapper.localRotation;

            Vector3 windPos;
            Vector3 strikePos;
            Quaternion windRot;
            Quaternion strikeRot;
            float inv = 1f / Mathf.Max(1f, speedMult);
            float windDur;
            float snapDur;
            float recDur;

            if (step == 0)
            {
                // Hit 1: Natural Right-Hand Diagonal Chop (up-right anticipation -> forward-down-left into crosshair)
                windPos = _wrapperBasePos + new Vector3(0.07f, 0.13f, -0.06f);
                strikePos = _wrapperBasePos + new Vector3(-0.17f, -0.11f, 0.17f);
                windRot = _wrapperBaseRot * Quaternion.Euler(-30f, 10f, -16f);
                strikeRot = _wrapperBaseRot * Quaternion.Euler(52f, -22f, 20f);
                windDur = 0.055f * inv; snapDur = 0.065f * inv; recDur = 0.13f * inv;
            }
            else if (step == 1)
            {
                // Hit 2: Backhand Cross Sweep (cock across left -> whip right-forward across center)
                windPos = _wrapperBasePos + new Vector3(-0.22f, 0.06f, -0.04f);
                strikePos = _wrapperBasePos + new Vector3(0.09f, -0.09f, 0.16f);
                windRot = _wrapperBaseRot * Quaternion.Euler(-16f, -30f, 28f);
                strikeRot = _wrapperBaseRot * Quaternion.Euler(44f, 22f, -22f);
                windDur = 0.055f * inv; snapDur = 0.065f * inv; recDur = 0.12f * inv;
            }
            else
            {
                // Hit 3: Heavy Overhead CRIT Slam (high vertical raise -> forceful straight downward cleave)
                windPos = _wrapperBasePos + new Vector3(-0.06f, 0.20f, -0.08f);
                strikePos = _wrapperBasePos + new Vector3(-0.08f, -0.18f, 0.21f);
                windRot = _wrapperBaseRot * Quaternion.Euler(-52f, -4f, 0f);
                strikeRot = _wrapperBaseRot * Quaternion.Euler(68f, -6f, 4f);
                windDur = 0.080f * inv; snapDur = 0.065f * inv; recDur = 0.15f * inv;
            }

            yield return Ease.Tween(windDur, t =>
            {
                if (toolSwingWrapper != null)
                {
                    toolSwingWrapper.localPosition = Vector3.Lerp(startPos, windPos, t);
                    toolSwingWrapper.localRotation = Quaternion.Slerp(startRot, windRot, t);
                }
            }, Ease.OutCubic, false);

            yield return Ease.Tween(snapDur, t =>
            {
                if (toolSwingWrapper != null)
                {
                    // Slight outward arc during strike snap for realistic wrist follow-through
                    float arcLift = Mathf.Sin(t * Mathf.PI) * 0.035f;
                    toolSwingWrapper.localPosition = Vector3.Lerp(windPos, strikePos, t) + new Vector3(0f, arcLift, 0.02f * Mathf.Sin(t * Mathf.PI));
                    toolSwingWrapper.localRotation = Quaternion.Slerp(windRot, strikeRot, t);
                }
            }, Ease.InQuad, false);

            yield return Ease.Tween(recDur, t =>
            {
                if (toolSwingWrapper != null)
                {
                    toolSwingWrapper.localPosition = Vector3.Lerp(strikePos, _wrapperBasePos, t);
                    toolSwingWrapper.localRotation = Quaternion.Slerp(strikeRot, _wrapperBaseRot, t);
                }
            }, Ease.OutCubic, false);

            if (toolSwingWrapper != null)
            {
                toolSwingWrapper.localPosition = _wrapperBasePos;
                toolSwingWrapper.localRotation = _wrapperBaseRot;
            }
            _isSwinging = false;
        }

        private void TriggerSmearArcVfx(int step, int tier, bool isCrit)
        {
            if (playerCamera == null) return;
            EnsureSmearArcVisual();
            if (_smearArcGo == null) return;

            Color arcCol = isCrit ? Palette.CritGold : PickaxeCatalog.GetSmearColor(tier);
            if (_runtimeSmearMat != null)
            {
                _runtimeSmearMat.SetColor("_BaseColor", Palette.WithAlpha(arcCol, 0.85f));
                _runtimeSmearMat.SetColor("_EmissionColor", Palette.Hdr(arcCol, isCrit ? 2.6f : 1.9f));
            }

            if (_smearRoutine != null) StopCoroutine(_smearRoutine);
            _smearRoutine = StartCoroutine(SmearArcRoutine(step));
        }

        private IEnumerator SmearArcRoutine(int step)
        {
            // Sync smear flash to exact downswing moment (after wind-up!)
            yield return new WaitForSeconds(step == 2 ? 0.065f : 0.045f);

            _smearArcGo.SetActive(true);
            Quaternion startRot;
            Quaternion endRot;
            if (step == 0)
            {
                // Hit 1: Top-Right -> Bottom-Left diagonal matching pickaxe path!
                startRot = Quaternion.Euler(0f, 0f, -38f) * Quaternion.Euler(0f, 48f, 0f);
                endRot = Quaternion.Euler(0f, 0f, -38f) * Quaternion.Euler(0f, -52f, 0f);
            }
            else if (step == 1)
            {
                // Hit 2: Left -> Right cross sweep matching backhand!
                startRot = Quaternion.Euler(0f, 0f, 24f) * Quaternion.Euler(0f, -50f, 0f);
                endRot = Quaternion.Euler(0f, 0f, 24f) * Quaternion.Euler(0f, 52f, 0f);
            }
            else
            {
                // Hit 3: Vertical Top -> Bottom overhead slam!
                startRot = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(0f, -48f, 0f);
                endRot = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(0f, 54f, 0f);
            }

            const float dur = 0.12f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                _smearArcGo.transform.localRotation = Quaternion.Slerp(startRot, endRot, Ease.OutCubic(t));
                float scale = Mathf.Sin(t * Mathf.PI) * 1.10f + 0.30f;
                _smearArcGo.transform.localScale = new Vector3(scale, scale, scale);
                yield return null;
            }
            _smearArcGo.SetActive(false);
        }

        private void EnsureSmearArcVisual()
        {
            if (_smearArcGo != null) return;
            Transform parent = playerCamera != null ? playerCamera.transform : transform;
            _smearArcGo = new GameObject("PickaxeSmearArcVFX");
            _smearArcGo.transform.SetParent(parent, false);
            _smearArcGo.transform.localPosition = new Vector3(0.06f, -0.10f, 0.92f);

            if (_sharedSmearArcMesh == null)
            {
                var mesh = new Mesh { name = "SmearArcCrescent" };
                const int segs = 12;
                var verts = new Vector3[(segs + 1) * 2];
                var uvs = new Vector2[(segs + 1) * 2];
                var tris = new int[segs * 6];
                for (int i = 0; i <= segs; i++)
                {
                    float u = i / (float)segs;
                    float ang = Mathf.Lerp(-68f, 68f, u) * Mathf.Deg2Rad;
                    float rOut = 0.62f;
                    float rIn = 0.44f - Mathf.Sin(u * Mathf.PI) * 0.10f;
                    verts[i * 2] = new Vector3(Mathf.Sin(ang) * rIn, Mathf.Cos(ang) * rIn * 0.42f, 0f);
                    verts[i * 2 + 1] = new Vector3(Mathf.Sin(ang) * rOut, Mathf.Cos(ang) * rOut * 0.42f, 0f);
                    uvs[i * 2] = new Vector2(u, 0f);
                    uvs[i * 2 + 1] = new Vector2(u, 1f);
                    if (i < segs)
                    {
                        int ti = i * 6;
                        int vi = i * 2;
                        tris[ti] = vi; tris[ti + 1] = vi + 1; tris[ti + 2] = vi + 2;
                        tris[ti + 3] = vi + 2; tris[ti + 4] = vi + 1; tris[ti + 5] = vi + 3;
                    }
                }
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.triangles = tris;
                mesh.RecalculateNormals();
                _sharedSmearArcMesh = mesh;
            }

            _smearArcGo.AddComponent<MeshFilter>().sharedMesh = _sharedSmearArcMesh;
            _smearArcRenderer = _smearArcGo.AddComponent<MeshRenderer>();
            _smearArcRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _smearArcRenderer.receiveShadows = false;

            if (smearArcMaterial != null)
            {
                _runtimeSmearMat = new Material(smearArcMaterial);
            }
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                _runtimeSmearMat = new Material(sh) { name = "Mat_SmearArc_Runtime" };
                _runtimeSmearMat.SetFloat("_Surface", 1f);
                _runtimeSmearMat.SetFloat("_Blend", 2f);
                _runtimeSmearMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _runtimeSmearMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                _runtimeSmearMat.SetFloat("_ZWrite", 0f);
                _runtimeSmearMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _runtimeSmearMat.EnableKeyword("_EMISSION");
                _runtimeSmearMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            _smearArcRenderer.sharedMaterial = _runtimeSmearMat;
            _smearArcGo.SetActive(false);
        }

        private void SpawnFourPointStarSparks(Vector3 pos, bool isCrit)
        {
            var go = new GameObject("StarImpactSparks");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.35f;
            main.startLifetime = isCrit ? 0.34f : 0.24f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(isCrit ? 4.2f : 2.8f, isCrit ? 8.8f : 5.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(isCrit ? 0.34f : 0.22f, isCrit ? 0.62f : 0.38f);
            main.gravityModifier = 0.15f;
            main.startColor = isCrit ? Palette.CritGold : Palette.PureWhite;
            main.maxParticles = 24;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1.1f, 1f, 0f));

            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.sharedMaterial = GetSharedStarSparkMaterial();

            ps.Emit(isCrit ? 14 : 7);
            Destroy(go, 0.9f);
        }

        private static Material GetSharedStarSparkMaterial()
        {
            if (_sharedStarSparkMaterial != null) return _sharedStarSparkMaterial;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) return null;

            var tex = GetSharedStarSparkTexture();
            _sharedStarSparkMaterial = new Material(shader) { name = "Mat_StarSpark_Runtime" };
            _sharedStarSparkMaterial.mainTexture = tex;
            _sharedStarSparkMaterial.SetTexture("_BaseMap", tex);
            _sharedStarSparkMaterial.SetColor("_BaseColor", Palette.PureWhite);
            _sharedStarSparkMaterial.SetFloat("_Surface", 1f);
            _sharedStarSparkMaterial.SetFloat("_Blend", 2f); // Additive
            _sharedStarSparkMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _sharedStarSparkMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            _sharedStarSparkMaterial.SetFloat("_ZWrite", 0f);
            _sharedStarSparkMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _sharedStarSparkMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return _sharedStarSparkMaterial;
        }

        private static Texture2D GetSharedStarSparkTexture()
        {
            if (_sharedStarSparkTex != null) return _sharedStarSparkTex;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs(x - half) / half;
                    float ny = Mathf.Abs(y - half) / half;
                    // Sharp 4-point star flare: high along X and Y axes + bright center core
                    float crossX = Mathf.Clamp01(1f - nx) * Mathf.Pow(Mathf.Clamp01(1f - ny * 4.5f), 1.6f);
                    float crossY = Mathf.Clamp01(1f - ny) * Mathf.Pow(Mathf.Clamp01(1f - nx * 4.5f), 1.6f);
                    float core = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx + ny * ny) * 2.2f), 1.5f);
                    float a = Mathf.Clamp01(Mathf.Max(core, Mathf.Max(crossX, crossY)));
                    byte ab = (byte)Mathf.RoundToInt(a * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, ab);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _sharedStarSparkTex = tex;
            return _sharedStarSparkTex;
        }

        private void TriggerHitstop(float duration)
        {
            if (_hitstopActive) return;
            StartCoroutine(HitstopRoutine(duration));
        }

        private IEnumerator HitstopRoutine(float duration)
        {
            _hitstopActive = true;
            if (GameManager.Instance != null && !GameManager.Instance.IsModalOverlayOpen && GameManager.Instance.CurrentState == GameState.Playing)
                Time.timeScale = 0.05f;

            yield return new WaitForSecondsRealtime(duration);

            if (GameManager.Instance != null && !GameManager.Instance.IsModalOverlayOpen && GameManager.Instance.CurrentState == GameState.Playing)
                Time.timeScale = 1f;
            _hitstopActive = false;
        }

        private IEnumerator SpawnScannerPulseSphereRoutine(Vector3 origin, float maxRadius)
        {
            var pulse = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pulse.name = "ScannerPulse";
            Destroy(pulse.GetComponent<Collider>());
            pulse.transform.position = origin;
            pulse.transform.localScale = Vector3.one * 0.5f;

            var r = pulse.GetComponent<Renderer>();
            if (scannerPulseMaterial != null)
            {
                r.sharedMaterial = scannerPulseMaterial;
            }
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh != null)
                    r.sharedMaterial = new Material(sh) { color = Palette.WithAlpha(Palette.Cobalt, 0.35f) };
            }

            yield return Ease.Tween(0.55f, t =>
            {
                if (pulse != null)
                    pulse.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, maxRadius * 0.6f, t);
            }, Ease.OutCubic, false);

            if (pulse != null) Destroy(pulse);
        }
    }
}
