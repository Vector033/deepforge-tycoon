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
        [SerializeField] private GameObject dynamiteHandModel;
        [SerializeField] private GameObject scannerHandModel;
        [SerializeField] private GameObject dynamiteProjectileVisualPrefab;

        [Header("Materials")]
        [SerializeField] private Material particleChipsMaterial;
        [SerializeField] private Material scannerPulseMaterial;
        [SerializeField] private Material dynamiteFuseMaterial;

        [Header("Tuning")]
        [SerializeField] private float mineRange = 3.8f;
        [SerializeField] private float interactRange = 4.0f;

        public int ActiveSlot { get; private set; } = 1; // 1=Pickaxe, 2=Dynamite, 3=Scanner

        private float _pickaxeCooldown;
        private float _dynamiteCooldown;
        private float _scannerCooldown;
        private int _comboCount;
        private float _comboResetTimer;
        private bool _hitstopActive;
        private Coroutine _swingRoutine;
        private Quaternion _wrapperBaseRot = Quaternion.identity;

        private void Awake()
        {
            if (playerCamera == null) playerCamera = Camera.main;
            if (fpsController == null) fpsController = GetComponentInParent<PlayerFPSController>();
            if (toolSwingWrapper != null) _wrapperBaseRot = toolSwingWrapper.localRotation;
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
            bool inBuildMode = FactoryBuildManager.Instance != null && FactoryBuildManager.Instance.IsBuildModeActive;
            if (!inBuildMode)
            {
                HandleHotbarSelection();
                UpdateTargetingHUD();

                if (GameInput.WasPrimaryAttackPressed())
                    UseActiveTool();
            }

            if (GameInput.WasInteractPressed())
                TryInteract();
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
            if (pickaxeT3Model != null) pickaxeT3Model.SetActive(ActiveSlot == 1 && tier >= 3);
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
                if (_comboResetTimer <= 0f) _comboCount = 0;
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
            _pickaxeCooldown = 0.24f;
            PlaySwingAnimation();

            if (playerCamera == null) return;
            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (!Physics.Raycast(ray, out RaycastHit hit, mineRange, ~0, QueryTriggerInteraction.Ignore))
                return;

            int power = GameManager.Instance != null ? GameManager.Instance.GetPickaxePower() : 10;

            var monster = hit.collider.GetComponentInParent<CaveMonsterAI>();
            if (monster != null && !monster.IsDefeated)
            {
                Vector3 kbDir = monster.transform.position - transform.position;
                monster.TakeDamage(power * 1.4f, kbDir, 5.2f, fromExplosion: false);
                fpsController?.TriggerCameraShake(0.08f, 0.1f);
                TriggerHitstop(0.05f);
                return;
            }

            var breakableRock = hit.collider.GetComponentInParent<BreakableRockBlock>();
            if (breakableRock != null && !breakableRock.IsBroken)
            {
                if (!breakableRock.CanBreakWithPickaxe(power))
                {
                    ProceduralAudioManager.Instance?.PlayBuzzerError();
                    GameManager.Instance?.RaiseStatusAlert($"Locked! {breakableRock.GetLockReason()}");
                    fpsController?.TriggerCameraShake(0.04f, 0.08f);
                    return;
                }

                ProceduralAudioManager.Instance?.PlayPickaxeClink(_comboCount);
                _comboCount = Mathf.Min(_comboCount + 1, 8);
                _comboResetTimer = 1.4f;
                bool rockBroken = breakableRock.ApplyDamage(power, hit.point);
                fpsController?.TriggerCameraShake(rockBroken ? 0.1f : 0.05f, 0.1f);
                TriggerHitstop(0.05f);
                return;
            }

            var crackedWall = hit.collider.GetComponentInParent<CrackedWall>();
            if (crackedWall != null)
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                GameManager.Instance?.RaiseStatusAlert("Cracked Wall — Throw Dynamite [2] to breach!");
                return;
            }

            var node = hit.collider.GetComponentInParent<OreNode>();
            if (node == null || node.IsDepleted) return;

            if (!node.CanMine(power))
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                GameManager.Instance?.RaiseStatusAlert($"Locked! {node.GetLockReason()}");
                fpsController?.TriggerCameraShake(0.04f, 0.08f);
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.IsBackpackFull)
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                GameManager.Instance.RaiseStatusAlert("Backpack FULL! Deposit at Refinery Hopper [E]");
                return;
            }

            ProceduralAudioManager.Instance?.PlayPickaxeClink(_comboCount);
            _comboCount = Mathf.Min(_comboCount + 1, 8);
            _comboResetTimer = 1.4f;

            bool shattered = node.ApplyDamage(power, hit.point);
            fpsController?.TriggerCameraShake(shattered ? 0.1f : 0.05f, 0.1f);
            TriggerHitstop(0.05f);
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
                    var portal = hit.collider.GetComponentInParent<ScenePortal>();
                    if (portal != null) interactPrompt = portal.GetPromptText();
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

                    var portal = hit.collider.GetComponentInParent<ScenePortal>();
                    if (portal != null) { portal.TryUsePortal(); return; }

                    var pedestal = hit.collider.GetComponentInParent<CoreSanctuaryPedestal>();
                    if (pedestal != null) { pedestal.Interact(); return; }

                    var machine = hit.collider.GetComponentInParent<RefineryMachine>();
                    if (machine != null && machine.Role == MachineRole.Hopper) { machine.InteractHopper(); return; }
                }
            }

            var nearby = FindBestNearbyInteractable(out _);
            if (nearby is TycoonPad nearPad) nearPad.TryPurchase();
            else if (nearby is ScenePortal nearPortal) nearPortal.TryUsePortal();
            else if (nearby is CoreSanctuaryPedestal nearPedestal) nearPedestal.Interact();
            else if (nearby is RefineryMachine nearHopper) nearHopper.InteractHopper();
        }

        private MonoBehaviour FindBestNearbyInteractable(out string prompt)
        {
            prompt = "";
            float bestDist = 2.6f;
            MonoBehaviour best = null;
            Vector3 p = transform.position;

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

        private void PlaySwingAnimation()
        {
            if (toolSwingWrapper == null) return;
            if (_swingRoutine != null) StopCoroutine(_swingRoutine);
            _swingRoutine = StartCoroutine(SwingRoutine());
        }

        private IEnumerator SwingRoutine()
        {
            Quaternion downRot = _wrapperBaseRot * Quaternion.Euler(52f, -15f, 12f);
            yield return Ease.Tween(0.075f, t =>
            {
                if (toolSwingWrapper != null)
                    toolSwingWrapper.localRotation = Quaternion.Slerp(_wrapperBaseRot, downRot, t);
            }, Ease.OutCubic, false);

            yield return Ease.Tween(0.11f, t =>
            {
                if (toolSwingWrapper != null)
                    toolSwingWrapper.localRotation = Quaternion.Slerp(downRot, _wrapperBaseRot, t);
            }, Ease.OutBack, false);

            if (toolSwingWrapper != null)
                toolSwingWrapper.localRotation = _wrapperBaseRot;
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
