using System;
using System.Collections.Generic;
using DeepCore.Tycoon;
using DeepCore.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepCore.Core
{
    /// <summary>
    /// 4-Chapter progressive questline feeding the left HUD checklist (auto-strikethrough),
    /// Top Compass waypoint, and animated floor wayfinding chevrons.
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        public static QuestManager Instance { get; private set; }

        public struct QuestStepData
        {
            public string Label;
            public int Current;
            public int Target;
            public bool IsDone => Current >= Target;
        }

        public struct QuestChapterData
        {
            public string Title;
            public QuestStepData[] Steps;
            public bool IsComplete
            {
                get
                {
                    if (Steps == null) return false;
                    for (int i = 0; i < Steps.Length; i++)
                    {
                        if (!Steps[i].IsDone) return false;
                    }
                    return true;
                }
            }
        }

        public int ActiveChapterIndex { get; private set; }
        public int AcceptedChapterCount { get; private set; }
        public Vector3 CurrentWaypointPosition { get; private set; }
        public Vector3 CurrentFinalTargetPosition { get; private set; }
        public string CurrentWaypointLabel { get; private set; } = "";
        public bool HasWaypoint { get; private set; }

        public bool IsQuestsSuppressed => GameManager.Instance != null && GameManager.Instance.PrestigeCount >= 1;

        public bool HasQuestOfferForForeman
        {
            get
            {
                if (IsQuestsSuppressed) return false;
                var chapters = GetChaptersSnapshot();
                if (AcceptedChapterCount <= 0) return true;
                return ActiveChapterIndex < chapters.Length - 1 && chapters[ActiveChapterIndex].IsComplete;
            }
        }

        public event Action OnQuestUpdated;

        private bool _notifiedCurrentComplete;
        private int _rocksMined;
        private bool _hopperDeposited;
        private bool _builtWasher;
        private bool _builtSmelter;
        private bool _builtPress;
        private bool _enteredCrystalCavern;
        private bool _defeatedCrawler;
        private bool _enteredFrostspire;
        private bool _defeatedIceGolem;
        private bool _claimedRelicPickaxe;
        private bool _enteredCaldera;
        private bool _defeatedForgeQueen;
        private bool _builtCoreExtractor;

        private float _waypointRefreshTimer;
        private Transform _playerTransform;
        private readonly List<Vector3> _routeDistScratch = new List<Vector3>(12);

        public static QuestManager EnsureExists()
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<QuestManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }
            var gm = GameManager.EnsureExists();
            var qm = gm.GetComponent<QuestManager>();
            if (qm == null) qm = gm.gameObject.AddComponent<QuestManager>();
            Instance = qm;
            return qm;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            var gm = GameManager.EnsureExists();
            gm.OnCashChanged += HandleCashChanged;
            gm.OnOreAdded += HandleOreAdded;
            gm.OnHopperDeposited += HandleHopperDeposited;
            gm.OnUpgradesChanged += HandleUpgradesChanged;
            gm.OnMonsterDefeatedEvent += HandleMonsterDefeated;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            SyncFromManagerState();
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnCashChanged -= HandleCashChanged;
                GameManager.Instance.OnOreAdded -= HandleOreAdded;
                GameManager.Instance.OnHopperDeposited -= HandleHopperDeposited;
                GameManager.Instance.OnUpgradesChanged -= HandleUpgradesChanged;
                GameManager.Instance.OnMonsterDefeatedEvent -= HandleMonsterDefeated;
            }
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            if (_playerTransform == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _playerTransform = p.transform;
            }

            if (_playerTransform != null && SceneManager.GetActiveScene().name == GameManager.SceneDeepCoreOpenWorld)
            {
                Vector3 p = _playerTransform.position;
                if (!_enteredCrystalCavern && p.y <= -24f && p.x < 94f)
                {
                    _enteredCrystalCavern = true;
                    gm.UnlockZone(2);
                    EvaluateChapterAdvance();
                }
                if (!_enteredFrostspire && p.x >= 96f && p.y <= -26f && p.y >= -44f)
                {
                    _enteredFrostspire = true;
                    gm.UnlockZone(2);
                    EvaluateChapterAdvance();
                }
                if (!_enteredCaldera && p.y <= -46f)
                {
                    _enteredCaldera = true;
                    gm.UnlockZone(3);
                    EvaluateChapterAdvance();
                }
            }
            else if (_playerTransform != null && !_enteredCrystalCavern &&
                     SceneManager.GetActiveScene().name == GameManager.SceneCrystalCavern)
            {
                _enteredCrystalCavern = true;
                gm.UnlockZone(2);
                EvaluateChapterAdvance();
            }

            _waypointRefreshTimer -= Time.unscaledDeltaTime;
            if (_waypointRefreshTimer <= 0f)
            {
                _waypointRefreshTimer = 0.20f;
                RefreshWaypointTarget();
            }
        }

        public void ResetQuests()
        {
            _notifiedCurrentComplete = false;
            _rocksMined = 0;
            _hopperDeposited = false;
            _builtWasher = false;
            _builtSmelter = false;
            _builtPress = false;
            _enteredCrystalCavern = false;
            _defeatedCrawler = false;
            _enteredFrostspire = false;
            _defeatedIceGolem = false;
            _claimedRelicPickaxe = false;
            _enteredCaldera = false;
            _defeatedForgeQueen = false;
            _builtCoreExtractor = false;
            ActiveChapterIndex = 0;
            AcceptedChapterCount = 0;
            RefreshWaypointTarget();
            OnQuestUpdated?.Invoke();
        }

        public void ExportSaveState(out int accepted, out int active, out int rocks, out bool hopper)
        {
            accepted = AcceptedChapterCount;
            active = ActiveChapterIndex;
            rocks = _rocksMined;
            hopper = _hopperDeposited;
        }

        public void ImportSaveState(int accepted, int active, int rocks, bool hopper)
        {
            AcceptedChapterCount = Mathf.Max(0, accepted);
            ActiveChapterIndex = Mathf.Max(0, active);
            _rocksMined = Mathf.Max(0, rocks);
            _hopperDeposited = hopper;
            _notifiedCurrentComplete = false;
            SyncFromManagerState();
            RefreshWaypointTarget();
            OnQuestUpdated?.Invoke();
        }

        public void RecordTalkedToMoro()
        {
            if (IsQuestsSuppressed) return;
            var chapters = GetChaptersSnapshot();

            if (AcceptedChapterCount <= 0)
            {
                AcceptedChapterCount = 1;
                ActiveChapterIndex = 0;
                _notifiedCurrentComplete = false;
                GameManager.Instance?.TriggerMilestoneBanner($"Quest Accepted: {chapters[0].Title}");
            }
            else if (ActiveChapterIndex < chapters.Length - 1 && chapters[ActiveChapterIndex].IsComplete)
            {
                ActiveChapterIndex++;
                AcceptedChapterCount = Mathf.Max(AcceptedChapterCount, ActiveChapterIndex + 1);
                _notifiedCurrentComplete = false;
                GameManager.Instance?.TriggerMilestoneBanner($"Quest Accepted: {chapters[ActiveChapterIndex].Title}");
            }

            EvaluateChapterAdvance();
        }

        public void RecordRockMined(RockArchetype archetype)
        {
            _rocksMined++;
            EvaluateChapterAdvance();
        }

        public void RecordZoneEntered(string zoneName)
        {
            if (string.IsNullOrEmpty(zoneName)) return;
            if (zoneName.Contains("Crystal"))
                _enteredCrystalCavern = true;
            if (zoneName.Contains("Frostspire"))
                _enteredFrostspire = true;
            if (zoneName.Contains("Caldera") || zoneName.Contains("Abyss"))
                _enteredCaldera = true;
            EvaluateChapterAdvance();
        }

        private void HandleOreAdded(OreType type)
        {
            if (type == OreType.Uranium || type == OreType.Magmaite || type == OreType.Unobtainium)
                _enteredCaldera = true;
            EvaluateChapterAdvance();
        }

        private void HandleHopperDeposited(int count)
        {
            if (count > 0)
            {
                _hopperDeposited = true;
                EvaluateChapterAdvance();
            }
        }

        private void HandleMonsterDefeated()
        {
            _defeatedCrawler = true;
            EvaluateChapterAdvance();
        }

        private void HandleCashChanged(int _) => EvaluateChapterAdvance();

        private void HandleUpgradesChanged()
        {
            SyncFromManagerState();
            EvaluateChapterAdvance();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _playerTransform = null;
            if (scene.name == GameManager.SceneCrystalCavern)
                _enteredCrystalCavern = true;

            if (scene.name != GameManager.SceneMainMenu && scene.name != GameManager.SceneCoreSanctuaryVictory)
                WayfindingChevronPath.EnsureExists();

            SyncFromManagerState();
            RefreshWaypointTarget();
            OnQuestUpdated?.Invoke();
        }

        private void SyncFromManagerState()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (gm.IsUnlocked("S2_Smelter") || gm.IsUnlocked("Training_Built"))
            {
                _builtWasher = true;
                _builtSmelter = true;
                _builtPress = true;
            }

            if (gm.IsUnlocked("S4_CoreExtractor"))
                _builtCoreExtractor = true;

            foreach (var kv in gm.BuiltSockets)
            {
                if (kv.Value == BuildableMachineType.OreWasher) _builtWasher = true;
                if (kv.Value == BuildableMachineType.BlastSmelter) _builtSmelter = true;
                if (kv.Value == BuildableMachineType.ForgePress) _builtPress = true;
                if (kv.Value == BuildableMachineType.CoreExtractor) _builtCoreExtractor = true;
            }

            if (gm.MonstersDefeated > 0) _defeatedCrawler = true;
            if (gm.DefeatedIceGolem) _defeatedIceGolem = true;
            if (gm.UnlockedRelicPickaxe) _claimedRelicPickaxe = true;
            if (gm.DefeatedForgeQueen) _defeatedForgeQueen = true;
        }

        public QuestChapterData[] GetChaptersSnapshot()
        {
            var gm = GameManager.Instance;
            int cash = gm != null ? gm.Cash : 0;
            int earned = gm != null ? gm.TotalEarned : 0;
            int cashProgress = Mathf.Max(cash, earned);

            int relicCash = gm != null ? gm.GetScaledRelicCashCost() : GameManager.RelicPickaxeCashCost;
            int relicEss = gm != null ? gm.GetScaledRelicEssenceCost() : GameManager.RelicPickaxeEssenceCost;
            int coreCash = gm != null ? gm.GetScaledMachineCost(BuildableMachineType.CoreExtractor) : FactoryCatalog.GetCost(BuildableMachineType.CoreExtractor);
            int coreEss = gm != null ? gm.GetScaledMachineEssenceCost(BuildableMachineType.CoreExtractor) : FactoryCatalog.GetSpec(BuildableMachineType.CoreExtractor).EssenceCost;

            return new[]
            {
                new QuestChapterData
                {
                    Title = "Ch.1: Surface Mining",
                    Steps = new[]
                    {
                        new QuestStepData { Label = "Mine Rocks", Current = Mathf.Min(_rocksMined, 3), Target = 3 },
                        new QuestStepData { Label = "Deposit in Hopper [E]", Current = _hopperDeposited ? 1 : 0, Target = 1 }
                    }
                },
                new QuestChapterData
                {
                    Title = "Ch.2: Staged Forge Mastery",
                    Steps = new[]
                    {
                        new QuestStepData { Label = "Build Ore Washer [1]", Current = _builtWasher ? 1 : 0, Target = 1 },
                        new QuestStepData { Label = "Build Blast Smelter [2]", Current = _builtSmelter ? 1 : 0, Target = 1 },
                        new QuestStepData { Label = "Build Forge Press [3]", Current = _builtPress ? 1 : 0, Target = 1 },
                        new QuestStepData { Label = "Earn $400", Current = Mathf.Min(cashProgress, 400), Target = 400 }
                    }
                },
                new QuestChapterData
                {
                    Title = "Ch.3: Crystal Cavern",
                    Steps = new[]
                    {
                        new QuestStepData { Label = "Enter Crystal Cavern (Layer 2)", Current = _enteredCrystalCavern ? 1 : 0, Target = 1 },
                        new QuestStepData { Label = "Defeat Crystal Crawler", Current = _defeatedCrawler ? 1 : 0, Target = 1 }
                    }
                },
                new QuestChapterData
                {
                    Title = "Ch.4: Frostspire Vault & Altar",
                    Steps = new[]
                    {
                        new QuestStepData { Label = "Enter Frostspire Vault (Layer 2B)", Current = _enteredFrostspire ? 1 : 0, Target = 1 },
                        new QuestStepData { Label = "Defeat Ice Golem Boss", Current = _defeatedIceGolem ? 1 : 0, Target = 1 },
                        new QuestStepData { Label = $"Awaken T6 Relic (T5 + ${relicCash / 1000}k + {relicEss}\u2726)", Current = _claimedRelicPickaxe ? 1 : 0, Target = 1 }
                    }
                },
                new QuestChapterData
                {
                    Title = "Ch.5: Abyssal Caldera & Core",
                    Steps = new[]
                    {
                        new QuestStepData { Label = "Enter Abyssal Caldera (Layer 3)", Current = _enteredCaldera ? 1 : 0, Target = 1 },
                        new QuestStepData { Label = "Defeat Caldera Forge Queen", Current = _defeatedForgeQueen ? 1 : 0, Target = 1 },
                        new QuestStepData { Label = $"Build Core Extractor (${coreCash / 1000}k + {coreEss}\u2726)", Current = _builtCoreExtractor ? 1 : 0, Target = 1 }
                    }
                }
            };
        }

        public string GetQuestChecklistRichText()
        {
            if (IsQuestsSuppressed) return "";
            var chapters = GetChaptersSnapshot();
            string goldHex = ColorUtility.ToHtmlStringRGB(Palette.BronzeGold);
            string brightHex = ColorUtility.ToHtmlStringRGB(Palette.BronzeBright);
            string mutedHex = ColorUtility.ToHtmlStringRGB(Palette.RarityCommon);
            string whiteHex = ColorUtility.ToHtmlStringRGB(Palette.TextPrimary);

            var lines = new List<string>();
            if (AcceptedChapterCount <= 0)
            {
                lines.Add($"<color=#{brightHex}><b>\u2726 New Quest Available</b></color>");
                lines.Add($"<color=#{whiteHex}>  \u25C7 Talk to Foreman Moro [E]: 0/1</color>");
                return string.Join("\n", lines);
            }

            int idx = Mathf.Clamp(ActiveChapterIndex, 0, chapters.Length - 1);
            var ch = chapters[idx];
            lines.Add($"<color=#{goldHex}><b>\u2726 {ch.Title}</b></color>");
            for (int s = 0; s < ch.Steps.Length; s++)
            {
                var st = ch.Steps[s];
                if (st.IsDone)
                    lines.Add($"<color=#{mutedHex}><s>  \u25C7 {st.Label}: {st.Current}/{st.Target}</s></color>");
                else
                    lines.Add($"<color=#{whiteHex}>  \u25C7 {st.Label}: {st.Current}/{st.Target}</color>");
            }

            if (ch.IsComplete && idx < chapters.Length - 1)
                lines.Add($"<color=#{brightHex}><b>  \u25C7 Return to Foreman Moro [E] (Next Quest)</b></color>");

            return string.Join("\n", lines);
        }

        private void EvaluateChapterAdvance()
        {
            var chapters = GetChaptersSnapshot();
            if (AcceptedChapterCount > 0 && ActiveChapterIndex < chapters.Length)
            {
                if (chapters[ActiveChapterIndex].IsComplete)
                {
                    if (ActiveChapterIndex == chapters.Length - 1)
                    {
                        ActiveChapterIndex = chapters.Length;
                    }
                    else if (!_notifiedCurrentComplete)
                    {
                        _notifiedCurrentComplete = true;
                        GameManager.Instance?.TriggerMilestoneBanner(
                            $"{chapters[ActiveChapterIndex].Title} Complete! Talk to Foreman Moro [E]");
                    }
                }
            }

            RefreshWaypointTarget();
            OnQuestUpdated?.Invoke();
        }

        public void RefreshWaypointTarget()
        {
            string scene = SceneManager.GetActiveScene().name;
            if (IsQuestsSuppressed || scene == GameManager.SceneMainMenu || scene == GameManager.SceneCoreSanctuaryVictory)
            {
                HasWaypoint = false;
                CurrentWaypointLabel = "";
                return;
            }

            Vector3 origin = _playerTransform != null ? _playerTransform.position : Vector3.zero;
            var chapters = GetChaptersSnapshot();

            // Must talk to Foreman Moro to accept Ch.1 and to turn in / accept each subsequent chapter!
            if (AcceptedChapterCount <= 0 || (ActiveChapterIndex < chapters.Length - 1 && chapters[ActiveChapterIndex].IsComplete))
            {
                if (TryFindForeman(out Vector3 pForeman))
                {
                    string lbl = AcceptedChapterCount <= 0 ? "Foreman Moro [!] Quest" : "Foreman Moro [!] Next Quest";
                    SetWaypoint(pForeman, lbl);
                    return;
                }
            }

            int idx = Mathf.Clamp(ActiveChapterIndex, 0, chapters.Length - 1);
            var ch = chapters[idx];

            // Determine active sub-step target for the single accepted chapter
            if (idx == 0)
            {
                if (!ch.Steps[0].IsDone && TryFindNearestOre(origin, null, out Vector3 p1, out string l1))
                {
                    SetWaypoint(p1, l1);
                    return;
                }
                if (!ch.Steps[1].IsDone && TryFindMachine(MachineRole.Hopper, out Vector3 p2))
                {
                    SetWaypoint(p2, "Refinery Hopper");
                    return;
                }
            }
            else if (idx == 1)
            {
                if ((!ch.Steps[0].IsDone || !ch.Steps[1].IsDone || !ch.Steps[2].IsDone) && TryFindEmptySocket(origin, out Vector3 ps))
                {
                    SetWaypoint(ps, "Staged Forge Socket [B]");
                    return;
                }
                if (!ch.Steps[3].IsDone && TryFindMachine(MachineRole.Hopper, out Vector3 ph))
                {
                    SetWaypoint(ph, "Refinery Hopper");
                    return;
                }
            }
            else if (idx == 2)
            {
                if (!ch.Steps[0].IsDone)
                {
                    if (TryFindNearestMonster(origin, MonsterArchetype.CrystalCrawler, out Vector3 pm))
                    {
                        SetWaypoint(pm, "Crystal Cavern");
                        return;
                    }
                    if (TryFindPortal(out Vector3 pp))
                    {
                        SetWaypoint(pp, "Crystal Cavern");
                        return;
                    }
                }
                if (!ch.Steps[1].IsDone && TryFindNearestMonster(origin, MonsterArchetype.CrystalCrawler, out Vector3 pc))
                {
                    SetWaypoint(pc, "Crystal Crawler");
                    return;
                }
            }
            else if (idx == 3)
            {
                if (!ch.Steps[1].IsDone && TryFindNearestMonster(origin, MonsterArchetype.IceGolem, out Vector3 pIce))
                {
                    SetWaypoint(pIce, "Ice Golem Arena");
                    return;
                }
                if (!ch.Steps[2].IsDone && TryFindAltar(out Vector3 pAlt))
                {
                    SetWaypoint(pAlt, "Fallen Forge Altar");
                    return;
                }
                if (!ch.Steps[0].IsDone && TryFindNearestOre(origin, RockArchetype.FrostStarCluster, out Vector3 pFrost, out _))
                {
                    SetWaypoint(pFrost, "Frostspire Vault");
                    return;
                }
            }
            else if (idx == 4)
            {
                if (!ch.Steps[1].IsDone && TryFindNearestMonster(origin, MonsterArchetype.CalderaForgeQueen, out Vector3 pQueen))
                {
                    SetWaypoint(pQueen, "Caldera Forge Queen");
                    return;
                }
                if (!ch.Steps[0].IsDone && TryFindNearestOre(origin, RockArchetype.VolcanicMagma, out Vector3 pMag, out _))
                {
                    SetWaypoint(pMag, "Abyssal Caldera");
                    return;
                }
                if (TryFindEmptySocket(origin, out Vector3 pCore))
                {
                    SetWaypoint(pCore, "Core Extractor [B]");
                    return;
                }
            }

            if (TryFindNearestOre(origin, null, out Vector3 fallbackPos, out string fallbackLabel))
                SetWaypoint(fallbackPos, fallbackLabel);
            else
                HasWaypoint = false;
        }

        private void SetWaypoint(Vector3 finalPos, string finalLabel)
        {
            HasWaypoint = true;
            CurrentFinalTargetPosition = finalPos;

            Vector3 playerPos = _playerTransform != null ? _playerTransform.position : Vector3.zero;
            Vector3 guidedPos = finalPos;
            string guidedLabel = finalLabel;

            if (SceneManager.GetActiveScene().name == GameManager.SceneDeepCoreOpenWorld)
            {
                var route = new List<Vector3>(8);
                BuildOpenWorldWalkableRoute(playerPos, finalPos, route, out string stageHint);
                if (route.Count >= 2)
                {
                    guidedPos = route[1];
                    if (!string.IsNullOrEmpty(stageHint) && Vector3.Distance(guidedPos, finalPos) > 6f)
                        guidedLabel = $"{stageHint} -> {finalLabel}";
                }
            }

            CurrentWaypointPosition = guidedPos;
            CurrentWaypointLabel = guidedLabel;
        }

        /// <summary>
        /// Builds a walkable multi-segment polyline from start -> finalTarget that follows
        /// Surface walkways (routing around the Central Modular Factory) and descending/ascending
        /// mine ramps across Depths 1, 2, and 3 so floor chevrons never point through cliffs or belts.
        /// </summary>
        /// <summary>
        /// Computes live walkable polyline distance from player's current position to the final quest target
        /// so HUD compass distance counts down monotonically toward 0m as the player moves closer.
        /// </summary>
        public float GetLiveRouteDistance(Vector3 originFallback)
        {
            if (!HasWaypoint) return 0f;
            Vector3 start = _playerTransform != null ? _playerTransform.position : originFallback;
            GetWalkableWaypointPath(start, _routeDistScratch);
            if (_routeDistScratch.Count < 2)
                return Vector3.Distance(start, CurrentFinalTargetPosition);

            float total = 0f;
            for (int i = 1; i < _routeDistScratch.Count; i++)
                total += Vector3.Distance(_routeDistScratch[i - 1], _routeDistScratch[i]);
            return total;
        }

        public void GetWalkableWaypointPath(Vector3 start, List<Vector3> outPoints)
        {
            outPoints.Clear();
            if (!HasWaypoint) return;

            string scene = SceneManager.GetActiveScene().name;
            if (scene == GameManager.SceneDeepCoreOpenWorld)
            {
                BuildOpenWorldWalkableRoute(start, CurrentFinalTargetPosition, outPoints, out _);
                return;
            }

            outPoints.Add(start);
            if (scene == GameManager.SceneTrainingOutpost)
                AppendBoxDetourIfNeeded(start, CurrentFinalTargetPosition, -8.5f, -1.6f, -6.9f, 8.9f, -0.4f, 0f, outPoints);
            outPoints.Add(CurrentFinalTargetPosition);
        }

        private static int ClassifyOpenWorldZone(Vector3 p)
        {
            if (p.y > -5f) return 0;              // Layer 0: Surface Valley Hub (Y ~ 0)
            if (p.y > -23f) return 1;             // Layer 1: Ruined Quarry Shaft (Y ~ -18)
            if (p.y > -42f && p.x >= 94f) return 4; // Layer 2B: Frostspire Vault (Y ~ -36, X >= 94)
            if (p.y > -42f) return 2;             // Layer 2: Crystal Cavern (Y ~ -30)
            return 3;                             // Layer 3: Abyssal Magma Caldera (Y ~ -56)
        }

        private static void BuildOpenWorldWalkableRoute(Vector3 start, Vector3 finalTarget, List<Vector3> outPoints, out string firstStageHint)
        {
            outPoints.Clear();
            outPoints.Add(start);
            firstStageHint = "";

            int startZone = ClassifyOpenWorldZone(start);
            int targetZone = ClassifyOpenWorldZone(finalTarget);

            // Key verified walkable corridor checkpoints in 03_DeepCore_OpenWorld (5-Zone Seamless Layout):
            Vector3 mineArchEntry = new Vector3(0f, 0.05f, 21.5f);
            Vector3 d1RampBottom = new Vector3(0f, -17.95f, 78.5f);
            Vector3 d1ToD2Start = new Vector3(13.0f, -17.95f, 87.0f);
            Vector3 d2RampBottom = new Vector3(50.5f, -29.95f, 87.0f);
            Vector3 d2FrozenGate = new Vector3(88.5f, -29.95f, 87.0f);
            Vector3 d2bLakeEntry = new Vector3(111.5f, -35.95f, 87.0f);
            Vector3 d2bAltarSteps = new Vector3(129.5f, -35.95f, 104.0f);
            Vector3 d2ToD3Start = new Vector3(68.0f, -29.95f, 66.0f);
            Vector3 d3RampBottom = new Vector3(68.0f, -55.95f, -12.5f);
            Vector3 d3CalderaRingN = new Vector3(68.0f, -55.95f, -23.5f);
            Vector3 d3NorthBridge = new Vector3(68.0f, -55.95f, -31.5f);

            var checkpoints = new List<(Vector3 pos, string hint)>(8);
            bool needLayer2 = targetZone == 2 || targetZone == 3 || targetZone == 4;

            if (startZone == 4 && targetZone != 4)
            {
                // Exiting Layer 2B back to Crystal Cavern, then continue routing from Layer 2
                checkpoints.Add((d2bLakeEntry, "West Frozen Gate"));
                checkpoints.Add((d2FrozenGate, "Crystal Cavern"));
                startZone = 2;
                start = d2FrozenGate;
            }

            if (startZone < targetZone)
            {
                if (startZone == 0)
                {
                    if (start.z < 20.5f)
                        checkpoints.Add((mineArchEntry, "Mine Entrance"));
                    checkpoints.Add((d1RampBottom, "Upper Shaft"));
                }
                else if (startZone == 1 && start.z < 75f)
                {
                    checkpoints.Add((d1RampBottom, "Upper Shaft"));
                }

                if (startZone <= 1 && needLayer2)
                {
                    checkpoints.Add((d1ToD2Start, "East Ramp"));
                    checkpoints.Add((d2RampBottom, "Crystal Cavern"));
                }
                else if (startZone == 2 && start.x < 48.5f)
                {
                    checkpoints.Add((d2RampBottom, "Crystal Cavern"));
                }

                if (targetZone == 4)
                {
                    checkpoints.Add((d2FrozenGate, "East Frozen Gate"));
                    checkpoints.Add((d2bLakeEntry, "Frostspire Vault"));
                    if (finalTarget.z > 106f)
                        checkpoints.Add((d2bAltarSteps, "Fallen Forge Altar"));
                }
                else if (targetZone == 3)
                {
                    if (startZone < 2 || start.z > 67.5f)
                        checkpoints.Add((d2ToD3Start, "South Ramp"));
                    checkpoints.Add((d3RampBottom, "Abyssal Caldera"));
                    checkpoints.Add((d3CalderaRingN, "Caldera Ring"));
                    if (finalTarget.z < -28f && finalTarget.z > -50f && Mathf.Abs(finalTarget.x - 68f) < 14f)
                        checkpoints.Add((d3NorthBridge, "North Basalt Bridge"));
                }
            }
            else if (startZone == 4 && targetZone == 4)
            {
                if (finalTarget.z > 106f && start.z < 103f)
                    checkpoints.Add((d2bAltarSteps, "Fallen Forge Altar"));
            }
            else if (startZone == 2 && targetZone == 4)
            {
                checkpoints.Add((d2FrozenGate, "East Frozen Gate"));
                checkpoints.Add((d2bLakeEntry, "Frostspire Vault"));
                if (finalTarget.z > 106f)
                    checkpoints.Add((d2bAltarSteps, "Fallen Forge Altar"));
            }
            else if (startZone > targetZone)
            {
                // Ascending back toward Surface Base or shallower layer
                if (startZone == 3)
                {
                    if (start.z < -28f && Mathf.Abs(start.x - 68f) < 14f)
                        checkpoints.Add((d3NorthBridge, "North Basalt Bridge"));
                    if (start.z < -13.5f)
                        checkpoints.Add((d3RampBottom, "North Ramp / [H] Recall"));
                    checkpoints.Add((d2ToD3Start, "Crystal Cavern Up"));
                }
                if ((startZone >= 2 || startZone == 4) && targetZone <= 1)
                {
                    if (startZone != 4 && (startZone > 2 || start.x > 52f))
                        checkpoints.Add((d2RampBottom, "West Ramp Up"));
                    else if (startZone == 4)
                        checkpoints.Add((d2RampBottom, "West Ramp Up"));
                    checkpoints.Add((d1ToD2Start, "Upper Shaft Up"));
                }
                if (startZone >= 1 && targetZone == 0)
                {
                    if (startZone > 1 || start.z > 80f)
                        checkpoints.Add((d1RampBottom, "Surface Ramp Up"));
                    checkpoints.Add((mineArchEntry, "Surface Valley"));
                }
            }
            else if (startZone == 1 && start.z < 75f)
            {
                checkpoints.Add((d1RampBottom, "Upper Shaft"));
            }
            else if (startZone == 2 && start.x < 48.5f)
            {
                checkpoints.Add((d2RampBottom, "Crystal Cavern"));
            }
            else if (startZone == 3)
            {
                if (start.z > -11f)
                    checkpoints.Add((d3RampBottom, "Abyssal Caldera"));
                if (finalTarget.z < -28f && finalTarget.z > -50f && Mathf.Abs(finalTarget.x - 68f) < 14f && start.z > -27f)
                {
                    checkpoints.Add((d3CalderaRingN, "Caldera Ring"));
                    checkpoints.Add((d3NorthBridge, "North Basalt Bridge"));
                }
            }

            // Route cleanly around the Central Modular Factory pad on Surface Valley (X in [-12.2, 5.2], Z in [-10.0, 11.8])
            Vector3 firstGoal = checkpoints.Count > 0 ? checkpoints[0].pos : finalTarget;
            if (startZone == 0 && firstGoal.y > -2f)
            {
                bool targetIsFactory = PointInsideRect(firstGoal, -12.6f, 5.4f, -10.5f, 12.0f);
                if (!targetIsFactory)
                {
                    AppendSurfaceFactoryDetour(start, firstGoal, outPoints);
                }
            }

            for (int i = 0; i < checkpoints.Count; i++)
            {
                if (Vector3.Distance(outPoints[outPoints.Count - 1], checkpoints[i].pos) > 2.2f)
                {
                    if (string.IsNullOrEmpty(firstStageHint))
                        firstStageHint = checkpoints[i].hint;
                    outPoints.Add(checkpoints[i].pos);
                }
            }

            if (Vector3.Distance(outPoints[outPoints.Count - 1], finalTarget) > 0.5f)
                outPoints.Add(finalTarget);
        }

        private static void AppendSurfaceFactoryDetour(Vector3 start, Vector3 goal, List<Vector3> outPoints)
        {
            const float minX = -11.6f;
            const float maxX = 4.2f;
            const float minZ = -9.6f;
            const float maxZ = 11.4f;

            if (!SegmentIntersectsRect2D(start, goal, minX, maxX, minZ, maxZ))
                return;

            // Choose the shorter open corridor around the Factory: East walkway (X=+6.4) vs North plaza (Z=+13.6) vs South plaza (Z=-11.8)
            Vector3 eastNorth = new Vector3(6.6f, 0.05f, 13.6f);
            Vector3 eastSouth = new Vector3(6.6f, 0.05f, -11.8f);
            Vector3 westNorth = new Vector3(-13.4f, 0.05f, 13.6f);

            // If player is West of factory heading North/East -> go via North-West -> North plaza
            if (start.x < -10.5f)
            {
                outPoints.Add(westNorth);
                return;
            }

            // If player is South of factory heading North to Mine Entrance -> swing via East walkway
            if (start.z < -8.0f && goal.z > 11.5f)
            {
                outPoints.Add(eastSouth);
                outPoints.Add(eastNorth);
                return;
            }

            // General detour via closer East corner
            float dNorth = Vector3.Distance(start, eastNorth) + Vector3.Distance(eastNorth, goal);
            float dSouth = Vector3.Distance(start, eastSouth) + Vector3.Distance(eastSouth, goal);
            outPoints.Add(dNorth <= dSouth ? eastNorth : eastSouth);
        }

        private static void AppendBoxDetourIfNeeded(
            Vector3 start, Vector3 goal,
            float minX, float maxX, float minZ, float maxZ,
            float safeX, float y, List<Vector3> outPoints)
        {
            if (PointInsideRect(goal, minX - 0.5f, maxX + 0.5f, minZ - 0.5f, maxZ + 0.5f))
                return;
            if (!SegmentIntersectsRect2D(start, goal, minX, maxX, minZ, maxZ))
                return;
            float midZ = Mathf.Clamp((start.z + goal.z) * 0.5f, minZ, maxZ);
            outPoints.Add(new Vector3(safeX, y + 0.05f, midZ));
        }

        private static bool PointInsideRect(Vector3 p, float minX, float maxX, float minZ, float maxZ)
        {
            return p.x >= minX && p.x <= maxX && p.z >= minZ && p.z <= maxZ;
        }

        private static bool SegmentIntersectsRect2D(Vector3 a, Vector3 b, float minX, float maxX, float minZ, float maxZ)
        {
            // Liang-Barsky 2D segment-AABB intersection on XZ
            float dx = b.x - a.x;
            float dz = b.z - a.z;
            float t0 = 0f;
            float t1 = 1f;

            float[] p = { -dx, dx, -dz, dz };
            float[] q = { a.x - minX, maxX - a.x, a.z - minZ, maxZ - a.z };

            for (int i = 0; i < 4; i++)
            {
                if (Mathf.Abs(p[i]) < 1e-5f)
                {
                    if (q[i] < 0f) return false;
                }
                else
                {
                    float r = q[i] / p[i];
                    if (p[i] < 0f)
                    {
                        if (r > t1) return false;
                        if (r > t0) t0 = r;
                    }
                    else
                    {
                        if (r < t0) return false;
                        if (r < t1) t1 = r;
                    }
                }
            }
            return t0 <= t1;
        }

        private static bool TryFindForeman(out Vector3 pos)
        {
            var moro = FindAnyObjectByType<NPCGuideForeman>();
            if (moro != null)
            {
                pos = moro.transform.position;
                return true;
            }
            pos = Vector3.zero;
            return false;
        }

        private static bool TryFindMachine(MachineRole role, out Vector3 pos)
        {
            foreach (var m in FindObjectsByType<RefineryMachine>())
            {
                if (m != null && m.Role == role)
                {
                    pos = m.transform.position;
                    return true;
                }
            }
            pos = Vector3.zero;
            return false;
        }

        private static bool TryFindEmptySocket(Vector3 origin, out Vector3 pos)
        {
            float best = float.MaxValue;
            pos = Vector3.zero;
            bool found = false;
            foreach (var s in FindObjectsByType<FactoryBuildSocket>())
            {
                if (s == null) continue;
                float d = Vector3.Distance(origin, s.transform.position);
                if (d < best)
                {
                    best = d;
                    pos = s.transform.position;
                    found = true;
                }
            }
            return found;
        }

        private static bool TryFindNearestOre(Vector3 origin, RockArchetype? filter, out Vector3 pos, out string label)
        {
            float best = float.MaxValue;
            pos = Vector3.zero;
            label = "Ore Rock";
            bool found = false;
            foreach (var n in FindObjectsByType<OreNode>())
            {
                if (n == null || n.IsDepleted) continue;
                if (filter.HasValue && n.Archetype != filter.Value) continue;
                float d = Vector3.Distance(origin, n.transform.position);
                if (d < best)
                {
                    best = d;
                    pos = n.transform.position;
                    label = n.DisplayTitle;
                    found = true;
                }
            }
            return found;
        }

        private static bool TryFindNearestMonster(Vector3 origin, MonsterArchetype arch, out Vector3 pos)
        {
            float best = float.MaxValue;
            pos = Vector3.zero;
            bool found = false;
            foreach (var m in FindObjectsByType<CaveMonsterAI>())
            {
                if (m == null || m.IsDefeated || m.Archetype != arch) continue;
                float d = Vector3.Distance(origin, m.transform.position);
                if (d < best)
                {
                    best = d;
                    pos = m.transform.position;
                    found = true;
                }
            }
            return found;
        }

        private static bool TryFindAltar(out Vector3 pos)
        {
            var altar = FindAnyObjectByType<FallenForgeAltar>();
            if (altar != null)
            {
                pos = altar.transform.position;
                return true;
            }
            pos = Vector3.zero;
            return false;
        }

        private static bool TryFindPortal(out Vector3 pos)
        {
            var portal = FindAnyObjectByType<ScenePortal>();
            if (portal != null)
            {
                pos = portal.transform.position;
                return true;
            }
            pos = Vector3.zero;
            return false;
        }
    }
}
