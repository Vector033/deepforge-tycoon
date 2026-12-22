using System.Collections;
using DeepCore.Audio;
using DeepCore.Core;
using DeepCore.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepCore.World
{
    /// <summary>
    /// Foreman Moro NPC blacksmith guide: periodic hammer-tap animation on Moro_RightArmHammer,
    /// head tracking toward player within 7m on Moro_Head, and [E] chapter-contextual dialogue.
    /// </summary>
    public class NPCGuideForeman : MonoBehaviour
    {
        [Header("Articulated Child Pivots")]
        [SerializeField] private Transform headPivot;
        [SerializeField] private Transform rightArmHammerPivot;
        [SerializeField] private TMP_Text nameBillboard;
        [SerializeField] private float lookRange = 7.0f;
        [SerializeField] private float tapInterval = 2.6f;

        private Transform _playerCam;
        private Quaternion _headBaseRot = Quaternion.identity;
        private Quaternion _armBaseRot = Quaternion.identity;
        private float _tapTimer;
        private bool _isHammering;

        private void Awake()
        {
            if (headPivot == null) headPivot = FindChildRecursive(transform, "Moro_Head");
            if (rightArmHammerPivot == null) rightArmHammerPivot = FindChildRecursive(transform, "Moro_RightArmHammer");

            if (headPivot != null) _headBaseRot = headPivot.localRotation;
            if (rightArmHammerPivot != null) _armBaseRot = rightArmHammerPivot.localRotation;

            EnsureNameBillboard();
        }

        private void OnEnable()
        {
            var qm = QuestManager.EnsureExists();
            qm.OnQuestUpdated += RefreshBillboardLabel;
            RefreshBillboardLabel();
        }

        private void OnDisable()
        {
            if (QuestManager.Instance != null)
                QuestManager.Instance.OnQuestUpdated -= RefreshBillboardLabel;
        }

        private void Start()
        {
            if (Camera.main != null) _playerCam = Camera.main.transform;
            _tapTimer = 0.8f;
            RefreshBillboardLabel();

            if (SceneManager.GetActiveScene().name == GameManager.SceneCoreSanctuaryVictory)
                GameManager.Instance?.RaiseStatusAlert("Foreman Moro: \"Magnificent work, miner! The Core Sanctuary is yours!\"");
        }

        private void Update()
        {
            if (_playerCam == null && Camera.main != null)
                _playerCam = Camera.main.transform;

            UpdateHeadTracking();
            UpdateHammerIdle();
        }

        private void LateUpdate()
        {
            if (nameBillboard != null && _playerCam != null && nameBillboard.gameObject.activeInHierarchy)
            {
                Vector3 dir = nameBillboard.transform.position - _playerCam.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    nameBillboard.transform.rotation = Quaternion.LookRotation(dir);
            }
        }

        public string GetPromptText()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.PrestigeCount >= 1)
                return "[E] Talk to Foreman Moro";
            var qm = QuestManager.Instance;
            if (qm != null && qm.HasQuestOfferForForeman)
                return qm.AcceptedChapterCount <= 0
                    ? "[E] Accept First Quest from Foreman Moro"
                    : "[E] Turn In & Accept Next Quest (Foreman Moro)";
            return "[E] Talk to Foreman Moro";
        }

        private void RefreshBillboardLabel()
        {
            if (nameBillboard == null) return;
            if (SceneManager.GetActiveScene().name == GameManager.SceneCoreSanctuaryVictory)
            {
                nameBillboard.color = Palette.BronzeBright;
                nameBillboard.text = "\u2726 Foreman Moro\n[E] Victory Guide";
                return;
            }
            var gm = GameManager.Instance;
            if (gm != null && gm.PrestigeCount >= 1)
            {
                nameBillboard.color = Palette.BronzeGold;
                nameBillboard.text = "\u2726 Foreman Moro\n[E] Prestige Veteran";
                return;
            }
            var qm = QuestManager.Instance;
            bool offer = qm == null || qm.HasQuestOfferForForeman;
            nameBillboard.color = offer ? Palette.BronzeBright : Palette.BronzeGold;
            nameBillboard.text = offer
                ? "\u2726 Foreman Moro\n[!] NEW QUEST [E]"
                : "\u2726 Foreman Moro\n[E] Quest Guide";
        }

        public void Interact()
        {
            QuestManager.EnsureExists().RecordTalkedToMoro();
            ProceduralAudioManager.Instance?.PlayForemanTalk(transform.position);

            GetChapterDialogue(out string header, out string body);
            if (NPCDialogUI.Instance != null)
            {
                NPCDialogUI.Instance.OpenDialog(header, body);
            }
            else
            {
                GameManager.Instance?.RaiseStatusAlert($"{header}: {body}");
            }
        }

        private void GetChapterDialogue(out string header, out string body)
        {
            header = "\u2726 Foreman Moro";
            if (SceneManager.GetActiveScene().name == GameManager.SceneCoreSanctuaryVictory)
            {
                body = "Magnificent work, miner! You conquered DeepCore's depths and forged the Core Extractor.\n" +
                       "Step onto the Prestige Pedestal (+25% permanent Ore Value) whenever you're ready for a new run!";
                return;
            }
            var gm = GameManager.Instance;
            if (gm != null && gm.PrestigeCount >= 1)
            {
                int coreCash = gm.GetScaledMachineCost(BuildableMachineType.CoreExtractor);
                int coreEss = gm.GetScaledMachineEssenceCost(BuildableMachineType.CoreExtractor);
                body = $"Prestige {gm.PrestigeCount} Freeplay (+{gm.PrestigeCount * 25}% Ore Value)! No tutorial quests needed now.\n" +
                       $"Shop prices & monsters stay standard; build the Core Extractor (${coreCash:N0} + {coreEss} Essence) whenever you're ready!";
                return;
            }

            int chapter = QuestManager.Instance != null ? QuestManager.Instance.ActiveChapterIndex : 0;

            body = chapter switch
            {
                0 => "Welcome to DeepCore, miner! Swing your Pickaxe [LMB] with a 3-hit combo to shatter rocks,\n" +
                     "gather 3 ores, and deposit them at the Refinery Hopper [E] behind me.",
                1 => "Master the Staged Forge! Press [B] and build [1] Ore Washer -> [2] Blast Smelter -> [3] Forge Press.\n" +
                     "Wash first to avoid -30% Slag, and press ingots while HOT (8s) for ~4.5x+ Masterwork Synergy!",
                2 => "The Crystal Cavern lies deep down the shaft (Layer 2). Watch red floor telegraphs and press [Q] to Dash!\n" +
                     "Look East for the Blast-Proof Frozen Gate — earn a T3 Cobalt Pickaxe in [Tab] Shop to breach it.",
                3 => "Inside Frostspire Vault (Layer 2B), defeat the Ice Golem by striking its glowing Frost Star Chest Core!\n" +
                     "Awaken the T6 Heavenly Relic at the Altar using a T5 Abyssal Pickaxe, $12,000 Cash, and 3 Forge Essence.",
                4 => "Descend South to the Abyssal Caldera (Layer 3). Cross the basalt bridges, dodge the Forge Queen's pincers\n" +
                     "to strike her exposed Crucible Core, and build the Core Extractor ($35,000 + 5 Forge Essence)!",
                _ => "You've mastered DeepCore's Staged Forge and conquered both Bosses! Ascend via Core Sanctuary\n" +
                     "for +25% permanent Prestige value anytime."
            };
        }

        private void UpdateHeadTracking()
        {
            if (headPivot == null || _playerCam == null) return;

            float dist = Vector3.Distance(transform.position, _playerCam.position);
            Quaternion targetRot = _headBaseRot;

            if (dist <= lookRange)
            {
                Vector3 worldDir = (_playerCam.position - headPivot.position).normalized;
                Vector3 localDir = transform.InverseTransformDirection(worldDir);
                float yaw = Mathf.Clamp(Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg, -55f, 55f);
                float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -0.8f, 0.8f)) * Mathf.Rad2Deg, -18f, 18f);
                targetRot = _headBaseRot * Quaternion.Euler(pitch, yaw, 0f);
            }

            headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, targetRot, Time.deltaTime * 6f);
        }

        private void UpdateHammerIdle()
        {
            if (rightArmHammerPivot == null || _isHammering) return;

            _tapTimer -= Time.deltaTime;
            if (_tapTimer <= 0f)
            {
                _tapTimer = tapInterval;
                StartCoroutine(HammerTapRoutine());
            }
        }

        private IEnumerator HammerTapRoutine()
        {
            _isHammering = true;
            Quaternion raiseRot = _armBaseRot * Quaternion.Euler(-48f, 0f, 0f);
            Quaternion strikeRot = _armBaseRot * Quaternion.Euler(26f, 0f, 0f);

            // Anticipation raise
            yield return Ease.Tween(0.18f, t =>
            {
                if (rightArmHammerPivot != null)
                    rightArmHammerPivot.localRotation = Quaternion.Slerp(_armBaseRot, raiseRot, t);
            }, Ease.OutCubic, false);

            // Crisp anvil strike
            yield return Ease.Tween(0.08f, t =>
            {
                if (rightArmHammerPivot != null)
                    rightArmHammerPivot.localRotation = Quaternion.Slerp(raiseRot, strikeRot, t);
            }, Ease.Linear, false);

            // Follow-through settle
            yield return Ease.Tween(0.24f, t =>
            {
                if (rightArmHammerPivot != null)
                    rightArmHammerPivot.localRotation = Quaternion.SlerpUnclamped(strikeRot, _armBaseRot, t);
            }, Ease.OutBack, false);

            if (rightArmHammerPivot != null)
                rightArmHammerPivot.localRotation = _armBaseRot;
            _isHammering = false;
        }

        private void EnsureNameBillboard()
        {
            if (nameBillboard == null)
            {
                var go = new GameObject("ForemanNameTag");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 2.25f, 0f);
                nameBillboard = go.AddComponent<TextMeshPro>();
                nameBillboard.fontSize = 1.45f;
                nameBillboard.alignment = TextAlignmentOptions.Center;
                nameBillboard.fontStyle = FontStyles.Bold;
                nameBillboard.color = Palette.BronzeGold;
                nameBillboard.text = "\u2726 Foreman Moro\n[E] Guide";
                nameBillboard.textWrappingMode = TextWrappingModes.NoWrap;
                var rt = go.GetComponent<RectTransform>();
                if (rt != null) rt.sizeDelta = new Vector2(4.2f, 1.2f);
            }

            OreCatalog.ApplyWorldOutline(nameBillboard, 0.11f);
            WorldPillBackdrop.Attach(nameBillboard, 0.44f, 0.22f, 1.7f);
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
