using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.UI;
using TMPro;
using UnityEngine;

namespace DeepCore.World
{
    /// <summary>
    /// Fallen Forge Altar in Layer 2B: spins T6 Heavenly Core Relic Pickaxe between twin carved stone hands.
    /// Unlocks once Ice Golem is defeated; [E] awards T6 Pickaxe (Power 140) + milestone fanfare.
    /// </summary>
    public class FallenForgeAltar : MonoBehaviour
    {
        [SerializeField] private Transform relicPickaxePivot;
        [SerializeField] private GameObject relicAuraLight;
        [SerializeField] private TMP_Text altarSignText;
        [SerializeField] private Material particleChipsMaterial;

        private Transform _playerCam;
        private Vector3 _relicBaseLocalPos;
        private bool _hasBasePos;

        private void Awake()
        {
            if (relicPickaxePivot != null)
            {
                _relicBaseLocalPos = relicPickaxePivot.localPosition;
                _hasBasePos = true;
            }
            EnsureSignText();
        }

        private void OnEnable()
        {
            var gm = GameManager.EnsureExists();
            gm.OnUpgradesChanged += RefreshAltarState;
            RefreshAltarState();
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnUpgradesChanged -= RefreshAltarState;
        }

        private void Update()
        {
            if (relicPickaxePivot != null && relicPickaxePivot.gameObject.activeSelf)
            {
                relicPickaxePivot.Rotate(Vector3.up, 48f * Time.deltaTime, Space.World);
                if (_hasBasePos)
                    relicPickaxePivot.localPosition = _relicBaseLocalPos + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.14f);
            }
        }

        private void LateUpdate()
        {
            if (_playerCam == null && Camera.main != null) _playerCam = Camera.main.transform;
            if (_playerCam != null && altarSignText != null && altarSignText.gameObject.activeInHierarchy)
            {
                Vector3 dir = altarSignText.transform.position - _playerCam.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    altarSignText.transform.rotation = Quaternion.LookRotation(dir);
            }
        }

        public void Configure(Transform pickaxePivot, GameObject auraLight = null, Material chipsMat = null)
        {
            relicPickaxePivot = pickaxePivot;
            if (relicPickaxePivot != null)
            {
                _relicBaseLocalPos = relicPickaxePivot.localPosition;
                _hasBasePos = true;
            }
            relicAuraLight = auraLight;
            if (chipsMat != null) particleChipsMaterial = chipsMat;
            RefreshAltarState();
        }

        public string GetPromptText()
        {
            var gm = GameManager.Instance;
            if (gm == null) return "";
            if (gm.UnlockedRelicPickaxe) return "T6 Heavenly Core Relic Awakened";
            string lockReason = gm.GetRelicLockReason();
            if (!string.IsNullOrEmpty(lockReason))
                return $"[LOCKED] {lockReason}";
            return $"[E] Awaken T6 Heavenly Core Relic (${gm.GetScaledRelicCashCost():N0} + {gm.GetScaledRelicEssenceCost()}\u2726)";
        }

        public void Interact()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (gm.UnlockedRelicPickaxe)
            {
                gm.RaiseStatusAlert("T6 Heavenly Core Relic Pickaxe already equipped!");
                return;
            }

            if (gm.UnlockRelicPickaxe())
            {
                SpawnClaimBurst();
                RefreshAltarState();
            }
            else
            {
                ProceduralAudioManager.Instance?.PlayBuzzerError();
                gm.RaiseStatusAlert(gm.GetRelicLockReason());
            }
        }

        public void RefreshAltarState()
        {
            var gm = GameManager.Instance;
            bool defeatedBoss = gm != null && gm.DefeatedIceGolem;
            int cashCost = gm != null ? gm.GetScaledRelicCashCost() : GameManager.RelicPickaxeCashCost;
            int essCost = gm != null ? gm.GetScaledRelicEssenceCost() : GameManager.RelicPickaxeEssenceCost;
            bool ready = gm != null && gm.DefeatedIceGolem && gm.PickaxeTier >= 5 &&
                         gm.Cash >= cashCost &&
                         gm.ForgeEssence >= essCost;
            bool claimed = gm != null && gm.UnlockedRelicPickaxe;

            if (relicPickaxePivot != null)
                relicPickaxePivot.gameObject.SetActive(!claimed);
            if (relicAuraLight != null)
                relicAuraLight.SetActive(defeatedBoss && !claimed);

            if (altarSignText != null)
            {
                if (claimed)
                {
                    altarSignText.color = Palette.Affordable;
                    altarSignText.text = "\u2726 T6 HEAVENLY RELIC AWAKENED\nPOWER 140  |  +50% LUCK  |  AOE SPARK";
                }
                else if (ready)
                {
                    altarSignText.color = Palette.CelestialPrismatic;
                    altarSignText.text = $"\u2726 FALLEN FORGE ALTAR READY!\n[E] AWAKEN T6 RELIC (${cashCost:N0} + {essCost}\u2726)";
                }
                else if (defeatedBoss)
                {
                    altarSignText.color = Palette.Amber;
                    altarSignText.text = $"ALTAR UNSEALED (T6 RELIC)\nREQUIRES T5 PICKAXE + ${cashCost:N0} + {essCost}\u2726";
                }
                else
                {
                    altarSignText.color = Palette.GlacialIce;
                    altarSignText.text = $"FALLEN FORGE ALTAR (T6 RELIC)\nDEFEAT ICE GOLEM + T5 PICK + ${cashCost:N0} + {essCost}\u2726";
                }
            }
        }

        private void EnsureSignText()
        {
            if (altarSignText == null)
            {
                var go = new GameObject("AltarSignText");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 5.15f, 0f);
                altarSignText = go.AddComponent<TextMeshPro>();
                altarSignText.fontSize = 1.55f;
                altarSignText.alignment = TextAlignmentOptions.Center;
                altarSignText.fontStyle = FontStyles.Bold;
                altarSignText.textWrappingMode = TextWrappingModes.NoWrap;
                go.GetComponent<RectTransform>().sizeDelta = new Vector2(6.5f, 1.4f);
            }
            OreCatalog.ApplyWorldOutline(altarSignText, 0.11f);
            WorldPillBackdrop.Attach(altarSignText, 0.50f, 0.24f, 2.2f);
        }

        private void SpawnClaimBurst()
        {
            var go = new GameObject("AltarRelicBurstVFX");
            go.transform.position = relicPickaxePivot != null ? relicPickaxePivot.position : (transform.position + Vector3.up * 2.5f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.7f;
            main.startLifetime = 0.75f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 8.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.36f);
            main.gravityModifier = 0.35f;
            main.startColor = Palette.CelestialPrismatic;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = particleChipsMaterial != null
                ? particleChipsMaterial
                : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { color = Palette.PureWhite };

            ps.Emit(28);
            Destroy(go, 1.8f);
        }
    }
}
