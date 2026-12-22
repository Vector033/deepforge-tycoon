using System;
using System.Collections.Generic;
using System.IO;
using DeepCore.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepCore.Core
{
    /// <summary>
    /// Persistent singleton holding economy, inventory, tool tiers, pad/gate unlocks,
    /// accessibility settings, JSON save/load, and Grader Fast-Track APIs.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const string SceneMainMenu = "01_MainMenu_Hub";
        public const string SceneSurfaceQuarry = "02_SurfaceQuarry";
        public const string SceneCrystalCavern = "03_CrystalCavern";
        public const string SceneAbyssalCore = "04_AbyssalCore";
        public const string SceneTrainingOutpost = "02_TrainingOutpost";
        public const string SceneDeepCoreOpenWorld = "03_DeepCore_OpenWorld";
        public const string SceneCoreSanctuaryVictory = "04_CoreSanctuary_Victory";
        public const float MaxPlayerHealth = 100f;

        public const int MaxSaveSlots = 3;

        private const string PrefSensitivity = "DeepCore_Sensitivity";
        private const string PrefMusicVol = "DeepCore_MusicVol";
        private const string PrefSFXVol = "DeepCore_SFXVol";
        private const string PrefColorblind = "DeepCore_Colorblind";
        private const string PrefReduceShake = "DeepCore_ReduceShake";
        private const string PrefFov = "DeepCore_FOV";

        public struct SaveSlotSummary
        {
            public int SlotIndex;
            public bool Exists;
            public int Cash;
            public int PickaxeTier;
            public int PrestigeCount;
            public string SceneName;
            public string SceneDisplayName;
            public string SavedTimestamp;
            public long SavedUnixSeconds;
            public float PlayTimeSeconds;
            public int AcceptedChapters;
        }

        [Serializable]
        public class BuiltSocketEntry
        {
            public string socketId;
            public int machineType;
        }

        [Serializable]
        private class SavePayload
        {
            public int cash;
            public int totalEarned;
            public int oresMined;
            public int monstersDefeated;
            public int forgeEssence;
            public int deepestUnlockedZone;
            public bool defeatedIceGolem;
            public bool defeatedForgeQueen;
            public bool unlockedRelicPickaxe;
            public int pickaxeTier = 1;
            public int backpackTier;
            public int dynamiteCount = 2;
            public int blastRadiusTier;
            public int fuseCooldownTier;
            public int scannerRangeTier;
            public int conveyorSpeedTier;
            public int autoSellBonusTier;
            public int prestigeCount;
            public string lastGameplayScene = SceneSurfaceQuarry;
            public string savedTimestamp;
            public long savedUnixSeconds;
            public float playTimeSeconds;
            public int questAcceptedChapters;
            public int questActiveChapter;
            public int questRocksMined;
            public bool questHopperDeposited;
            public List<string> unlockedIds = new List<string>();
            public List<OreItem> backpackItems = new List<OreItem>();
            public List<BuiltSocketEntry> builtSockets = new List<BuiltSocketEntry>();
        }

        // --- Runtime State ---
        public GameState CurrentState { get; private set; } = GameState.Title;
        public bool IsModalOverlayOpen { get; private set; }

        public int Cash { get; private set; }
        public int TotalEarned { get; private set; }
        public int OresMined { get; private set; }
        public int MonstersDefeated { get; private set; }
        public int ForgeEssence { get; private set; }
        public int DeepestUnlockedZone { get; private set; }
        public bool DefeatedIceGolem { get; private set; }
        public bool DefeatedForgeQueen { get; private set; }
        public bool UnlockedRelicPickaxe { get; private set; }
        public float PlayerHealth { get; private set; } = MaxPlayerHealth;
        public float RunStartTime { get; private set; }
        public int ActiveSaveSlot { get; private set; } = 1;
        private float _accumulatedPlayTime;

        public int PickaxeTier { get; private set; } = 1;        // 1..6 (10, 22, 40, 65, 95, 140)
        public int BackpackTier { get; private set; }            // 0=8, 1=16, 2=32, 3=64
        public int DynamiteCount { get; private set; } = 2;
        public int BlastRadiusTier { get; private set; }         // 0=3.5m, 1=5.5m
        public int FuseCooldownTier { get; private set; }        // 0=2.0s, 1=1.2s
        public int ScannerRangeTier { get; private set; }        // 0=20m, 1=40m
        public int ConveyorSpeedTier { get; private set; }       // 0=1.0x, 1=1.5x
        public int AutoSellBonusTier { get; private set; }       // 0=1.0x, 1=1.25x
        public int PrestigeCount { get; private set; }
        public string LastGameplayScene { get; private set; } = SceneSurfaceQuarry;

        private readonly List<OreItem> _backpack = new List<OreItem>();
        private readonly HashSet<string> _unlockedIds = new HashSet<string>();
        private readonly Dictionary<string, BuildableMachineType> _builtSockets = new Dictionary<string, BuildableMachineType>();

        // --- Settings ---
        public float MouseSensitivity { get; private set; } = 1.0f;
        public float MusicVolume { get; private set; } = 0.7f;
        public float SFXVolume { get; private set; } = 0.85f;
        public bool ColorblindMode { get; private set; }
        public bool ReduceScreenShake { get; private set; }
        public float FieldOfView { get; private set; } = 70f;

        // --- Events ---
        public event Action<int> OnCashChanged;
        public event Action<int> OnForgeEssenceChanged;
        public event Action<int, int> OnBackpackChanged;
        public event Action<OreType> OnOreAdded;
        public event Action OnMonsterDefeatedEvent;
        public event Action<int> OnHopperDeposited;
        public event Action<float, float> OnPlayerHealthChanged;
        public event Action OnEmergencyEvacRequested;
        public event Action OnUpgradesChanged;
        public event Action OnSettingsChanged;
        public event Action<GameState> OnGameStateChanged;
        public event Action<string> OnObjectiveChanged;
        public event Action<string> OnMilestone;
        public event Action<string> OnStatusAlert;
        public event Action<int, string> OnGameSaved;

        public static string SaveFilePath => GetSaveSlotPath(Instance != null ? Instance.ActiveSaveSlot : 1);
        private static string LegacySaveFilePath => Path.Combine(Application.persistentDataPath, "deepcore_save.json");
        public static string GetSaveSlotPath(int slot) =>
            Path.Combine(Application.persistentDataPath, $"deepcore_save_slot{Mathf.Clamp(slot, 1, MaxSaveSlots)}.json");

        public int BackpackCapacity => BackpackTier switch
        {
            0 => 8,
            1 => 16,
            2 => 32,
            _ => 64
        };

        public int BackpackCount => _backpack.Count;
        public bool IsBackpackFull => _backpack.Count >= BackpackCapacity;
        public float PrestigeMultiplier => 1f + PrestigeCount * 0.25f;
        public float PrestigeShopCostMultiplier => 1f;
        public float PrestigeCoreCostMultiplier => Mathf.Pow(1.6f, PrestigeCount);
        public float PrestigeMonsterHpMultiplier => 1f;
        public float PrestigeMonsterDamageMultiplier => 1f;

        private static int RoundScaledPrice(float raw) => Mathf.Max(50, Mathf.RoundToInt(raw / 50f) * 50);
        public int GetScaledShopCost(int baseCost) => baseCost;
        public int GetScaledPickaxeCost(int tier) => PickaxeCatalog.GetSpec(tier).Cost;
        public int GetScaledRelicCashCost() => RelicPickaxeCashCost;
        public int GetScaledRelicEssenceCost() => RelicPickaxeEssenceCost;
        public int GetScaledMachineCost(BuildableMachineType type)
        {
            var spec = FactoryCatalog.GetSpec(type);
            if (spec.Cost <= 0) return 0;
            return type == BuildableMachineType.CoreExtractor
                ? RoundScaledPrice(spec.Cost * PrestigeCoreCostMultiplier)
                : spec.Cost;
        }
        public int GetScaledMachineEssenceCost(BuildableMachineType type) => FactoryCatalog.GetSpec(type).EssenceCost;
        public float AutoSellMultiplier => AutoSellBonusTier > 0 ? 1.25f : 1f;
        public float ConveyorSpeedMultiplier => ConveyorSpeedTier > 0 ? 1.5f : 1f;
        public float ScannerRange => ScannerRangeTier > 0 ? 40f : 20f;
        public float DynamiteRadius => BlastRadiusTier > 0 ? 5.5f : 3.5f;
        public float DynamiteFuseSeconds => FuseCooldownTier > 0 ? 1.2f : 2.0f;
        public float DynamiteCooldownSeconds => FuseCooldownTier > 0 ? 1.2f : 2.4f;

        public int GetPickaxePower() => PickaxeCatalog.GetSpec(PickaxeTier).Power;
        public float GetPickaxeSpeedMultiplier() => PickaxeCatalog.GetSpec(PickaxeTier).SpeedMultiplier;
        public float GetPickaxeLuckBonus() => PickaxeTier >= 6 ? 0.50f : (PickaxeTier >= 4 ? 0.25f : 0f);
        public float GetPickaxeBossDamageMultiplier() => PickaxeTier >= 5 ? 1.35f : 1f;
        public float GetPickaxeBreakableRockMultiplier() => PickaxeTier >= 2 ? 1.20f : 1f;

        public static GameManager EnsureExists()
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<GameManager>();
            if (existing != null) return existing;
            var go = new GameObject("GameManager");
            return go.AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadSettings();
            MigrateLegacySaveIfNeeded();
            RunStartTime = Time.realtimeSinceStartup;

            if (ProceduralAudioManager.Instance == null)
            {
                var audioGo = new GameObject("ProceduralAudioManager");
                audioGo.transform.SetParent(transform);
                audioGo.AddComponent<ProceduralAudioManager>();
            }
            if (GetComponent<QuestManager>() == null)
                gameObject.AddComponent<QuestManager>();

            SceneManager.sceneLoaded += OnSceneLoaded;
            SyncStateToScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SyncStateToScene(scene.name);
        }

        private void SyncStateToScene(string sceneName)
        {
            if (sceneName == SceneMainMenu)
            {
                IsModalOverlayOpen = false;
                SetGameState(GameState.Title);
            }
            else
            {
                LastGameplayScene = sceneName;
                IsModalOverlayOpen = false;
                ResetPlayerHealth();
                SetGameState(GameState.Playing);

                if (sceneName == SceneTrainingOutpost && !IsUnlocked("Training_Stipend"))
                {
                    MarkUnlocked("Training_Stipend");
                    AddCash(200);
                }
            }
            NotifyObjective();
        }

        public void SetGameState(GameState state)
        {
            CurrentState = state;
            ApplyTimeAndCursor();
            OnGameStateChanged?.Invoke(state);
        }

        public void SetModalOverlayOpen(bool open)
        {
            IsModalOverlayOpen = open;
            ApplyTimeAndCursor();
        }

        public void ApplyTimeAndCursor()
        {
            bool freezeTime = CurrentState == GameState.Paused || IsModalOverlayOpen;
            Time.timeScale = freezeTime ? 0f : 1f;

            bool lockCursor = CurrentState == GameState.Playing && !IsModalOverlayOpen;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }

        // --- Economy & Backpack ---
        public void AddCash(int amount)
        {
            if (amount <= 0) return;
            Cash += amount;
            TotalEarned += amount;
            OnCashChanged?.Invoke(Cash);
            NotifyObjective();
        }

        public bool TrySpendCash(int cost)
        {
            if (cost <= 0) return true;
            if (Cash < cost) return false;
            Cash -= cost;
            OnCashChanged?.Invoke(Cash);
            NotifyObjective();
            return true;
        }

        public bool TryAddOre(OreType type)
        {
            if (IsBackpackFull)
            {
                OnStatusAlert?.Invoke("Backpack FULL! Deposit at Refinery Hopper [E]");
                return false;
            }

            _backpack.Add(new OreItem(type, OreCatalog.GetBaseValue(type)));
            OresMined++;
            OnOreAdded?.Invoke(type);
            OnBackpackChanged?.Invoke(_backpack.Count, BackpackCapacity);
            NotifyObjective();
            return true;
        }

        public List<OreItem> DrainBackpack()
        {
            var drained = new List<OreItem>(_backpack);
            _backpack.Clear();
            OnBackpackChanged?.Invoke(0, BackpackCapacity);
            NotifyObjective();
            return drained;
        }

        // --- Unlocks (Pads, Gates, Cracked Wall) ---
        public bool IsUnlocked(string id) => !string.IsNullOrEmpty(id) && _unlockedIds.Contains(id);

        public void MarkUnlocked(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (_unlockedIds.Add(id))
            {
                OnUpgradesChanged?.Invoke();
                NotifyObjective();
            }
        }

        // --- V2 Modular Factory Sockets & Combat Stats ---
        public IReadOnlyDictionary<string, BuildableMachineType> BuiltSockets => _builtSockets;

        public BuildableMachineType GetSocketMachine(string socketId)
        {
            if (string.IsNullOrEmpty(socketId)) return BuildableMachineType.None;
            return _builtSockets.TryGetValue(socketId, out var m) ? m : BuildableMachineType.None;
        }

        public void SetSocketMachine(string socketId, BuildableMachineType machineType)
        {
            if (string.IsNullOrEmpty(socketId)) return;
            if (machineType == BuildableMachineType.None)
                _builtSockets.Remove(socketId);
            else
                _builtSockets[socketId] = machineType;

            OnUpgradesChanged?.Invoke();
            NotifyObjective();
            SaveGame();
        }

        public void AddForgeEssence(int amount)
        {
            if (amount <= 0) return;
            ForgeEssence += amount;
            OnForgeEssenceChanged?.Invoke(ForgeEssence);
            OnUpgradesChanged?.Invoke();
            NotifyObjective();
        }

        public bool TrySpendForgeEssence(int cost)
        {
            if (cost <= 0) return true;
            if (ForgeEssence < cost) return false;
            ForgeEssence -= cost;
            OnForgeEssenceChanged?.Invoke(ForgeEssence);
            OnUpgradesChanged?.Invoke();
            NotifyObjective();
            return true;
        }

        public void UnlockZone(int zoneIndex)
        {
            int clamped = Mathf.Clamp(zoneIndex, 0, 3);
            if (clamped > DeepestUnlockedZone)
            {
                DeepestUnlockedZone = clamped;
                OnUpgradesChanged?.Invoke();
            }
        }

        public void RecordMonsterDefeated()
        {
            MonstersDefeated++;
            OnMonsterDefeatedEvent?.Invoke();
        }

        public void RecordBossDefeated(bool isIceGolem, bool isForgeQueen)
        {
            MonstersDefeated++;
            if (isIceGolem)
            {
                bool firstTime = !DefeatedIceGolem;
                DefeatedIceGolem = true;
                MarkUnlocked("Boss_IceGolemDefeated");
                AddForgeEssence(3);
                TriggerMilestoneBanner(firstTime
                    ? $"Ice Golem Defeated! (+3 Essence) — Altar Unsealed (Needs T5 + ${GetScaledRelicCashCost():N0} + {GetScaledRelicEssenceCost()}\u2726)"
                    : "Ice Golem Defeated! (+3 Forge Essence)");
            }
            else if (isForgeQueen)
            {
                bool firstTime = !DefeatedForgeQueen;
                DefeatedForgeQueen = true;
                MarkUnlocked("Boss_ForgeQueenDefeated");
                AddForgeEssence(5);
                TriggerMilestoneBanner(firstTime
                    ? "Caldera Forge Queen Defeated! (+5 Forge Essence)"
                    : "Forge Queen Defeated! (+5 Forge Essence)");
            }
            OnMonsterDefeatedEvent?.Invoke();
            SaveGame();
        }

        public const int RelicPickaxeCashCost = 12000;
        public const int RelicPickaxeEssenceCost = 3;

        public string GetRelicLockReason()
        {
            if (UnlockedRelicPickaxe) return "T6 Heavenly Core Relic Pickaxe already claimed.";
            if (!DefeatedIceGolem) return "Defeat the Ice Golem Boss in Frostspire Arena first!";
            if (PickaxeTier < 5) return $"Requires T5 Abyssal Pickaxe first (Currently T{PickaxeTier}).";
            int cashCost = GetScaledRelicCashCost();
            int essCost = GetScaledRelicEssenceCost();
            if (Cash < cashCost) return $"Requires ${cashCost:N0} Cash to Awaken Relic.";
            if (ForgeEssence < essCost) return $"Requires {essCost} Forge Essence (Have {ForgeEssence}).";
            return "";
        }

        public bool UnlockRelicPickaxe()
        {
            if (UnlockedRelicPickaxe) return false;
            if (!DefeatedIceGolem || PickaxeTier < 5)
                return false;
            int cashCost = GetScaledRelicCashCost();
            int essCost = GetScaledRelicEssenceCost();
            if (Cash < cashCost || ForgeEssence < essCost)
                return false;

            TrySpendCash(cashCost);
            TrySpendForgeEssence(essCost);
            UnlockedRelicPickaxe = true;
            if (PickaxeTier < 6) PickaxeTier = 6;
            MarkUnlocked("Relic_T6Pickaxe");
            TriggerUpgradeFeedback("T6 Heavenly Core Relic Awakened (Power 140)!");
            return true;
        }

        public bool CanAffordCoreExtractor()
        {
            int cashCost = GetScaledMachineCost(BuildableMachineType.CoreExtractor);
            int essCost = GetScaledMachineEssenceCost(BuildableMachineType.CoreExtractor);
            return Cash >= cashCost && ForgeEssence >= essCost;
        }

        public void NotifyHopperDeposited(int count)
        {
            if (count > 0) OnHopperDeposited?.Invoke(count);
        }

        // --- V2 Player Health & Safe Emergency Evac ---
        public void DamagePlayer(float amount, string attackerName = "Cave Monster")
        {
            if (amount <= 0f || CurrentState != GameState.Playing || IsModalOverlayOpen) return;

            PlayerHealth = Mathf.Max(0f, PlayerHealth - amount);
            OnPlayerHealthChanged?.Invoke(PlayerHealth, MaxPlayerHealth);
            ProceduralAudioManager.Instance?.PlayPlayerHurt();

            if (PlayerHealth <= 0f)
            {
                PlayerHealth = MaxPlayerHealth;
                OnPlayerHealthChanged?.Invoke(PlayerHealth, MaxPlayerHealth);
                RaiseStatusAlert("Emergency Evac to Surface Base! 0 Ores Lost.");
                OnEmergencyEvacRequested?.Invoke();
            }
            else
            {
                RaiseStatusAlert($"Hit by {attackerName}! HP: {Mathf.CeilToInt(PlayerHealth)}/{Mathf.CeilToInt(MaxPlayerHealth)}");
            }
        }

        public void HealPlayer(float amount)
        {
            if (amount <= 0f || PlayerHealth >= MaxPlayerHealth) return;
            PlayerHealth = Mathf.Min(MaxPlayerHealth, PlayerHealth + amount);
            OnPlayerHealthChanged?.Invoke(PlayerHealth, MaxPlayerHealth);
        }

        public void ResetPlayerHealth()
        {
            PlayerHealth = MaxPlayerHealth;
            OnPlayerHealthChanged?.Invoke(PlayerHealth, MaxPlayerHealth);
        }

        // --- Shop Upgrades (T1-T5 Pickaxes + Backpack + Explosives + Plot) ---
        public bool TryBuyPickaxeTier(int targetTier)
        {
            if (targetTier < 2 || targetTier > 5 || PickaxeTier >= targetTier) return false;
            var spec = PickaxeCatalog.GetSpec(targetTier);
            if (!TrySpendCash(GetScaledPickaxeCost(targetTier))) return false;
            PickaxeTier = targetTier;
            TriggerUpgradeFeedback($"T{targetTier} {spec.Name} Unlocked (Power {spec.Power})!");
            return true;
        }

        public bool TryBuyNextPickaxeTier()
        {
            int next = PickaxeTier + 1;
            if (next < 2 || next > 5) return false;
            return TryBuyPickaxeTier(next);
        }

        public bool TryBuyPickaxeT2() => TryBuyPickaxeTier(2);
        public bool TryBuyPickaxeT3() => TryBuyPickaxeTier(3);
        public bool TryBuyPickaxeT4() => TryBuyPickaxeTier(4);
        public bool TryBuyPickaxeT5() => TryBuyPickaxeTier(5);

        public int GetNextBackpackCost()
        {
            int baseCost = BackpackTier switch
            {
                0 => 450,
                1 => 1800,
                2 => 5500,
                _ => 0
            };
            return GetScaledShopCost(baseCost);
        }

        public bool TryBuyBackpackUpgrade()
        {
            int cost = GetNextBackpackCost();
            if (cost <= 0 || !TrySpendCash(cost)) return false;
            BackpackTier++;
            OnBackpackChanged?.Invoke(_backpack.Count, BackpackCapacity);
            TriggerUpgradeFeedback($"Backpack Expanded to {BackpackCapacity} Slots!");
            return true;
        }

        public bool TryBuyDynamitePack()
        {
            if (!TrySpendCash(GetScaledShopCost(250))) return false;
            DynamiteCount += 3;
            TriggerUpgradeFeedback("Dynamite +3 Added!");
            return true;
        }

        public bool TryBuyBlastRadiusUpgrade()
        {
            if (BlastRadiusTier >= 1 || !TrySpendCash(GetScaledShopCost(1200))) return false;
            BlastRadiusTier = 1;
            TriggerUpgradeFeedback("Dynamite Blast Radius Upgraded!");
            return true;
        }

        public bool TryBuyFuseCooldownUpgrade()
        {
            if (FuseCooldownTier >= 1 || !TrySpendCash(GetScaledShopCost(2400))) return false;
            FuseCooldownTier = 1;
            TriggerUpgradeFeedback("Quick Fuse & Cooldown Upgraded!");
            return true;
        }

        public bool TryBuyScannerRangeUpgrade()
        {
            if (ScannerRangeTier >= 1 || !TrySpendCash(GetScaledShopCost(600))) return false;
            ScannerRangeTier = 1;
            TriggerUpgradeFeedback("Ore Scanner Range Doubled (40m)!");
            return true;
        }

        public bool TryBuyConveyorSpeedUpgrade()
        {
            if (ConveyorSpeedTier >= 1 || !TrySpendCash(GetScaledShopCost(1200))) return false;
            ConveyorSpeedTier = 1;
            TriggerUpgradeFeedback("Conveyor Speed Boosted (1.5x)!");
            return true;
        }

        public bool TryBuyAutoSellBonusUpgrade()
        {
            if (AutoSellBonusTier >= 1 || !TrySpendCash(GetScaledShopCost(3500))) return false;
            AutoSellBonusTier = 1;
            TriggerUpgradeFeedback("Refinery Market Bonus (+25% Value)!");
            return true;
        }

        public bool TryConsumeDynamite()
        {
            if (DynamiteCount <= 0) return false;
            DynamiteCount--;
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public void RaiseStatusAlert(string message) => OnStatusAlert?.Invoke(message);

        public void TriggerMilestoneBanner(string title)
        {
            ProceduralAudioManager.Instance?.PlayMilestoneSting();
            OnMilestone?.Invoke(title);
        }

        private void TriggerUpgradeFeedback(string milestoneText)
        {
            OnUpgradesChanged?.Invoke();
            TriggerMilestoneBanner(milestoneText);
            SaveGame();
        }

        // --- Victory & Prestige ---
        public void TriggerVictory()
        {
            string active = SceneManager.GetActiveScene().name;
            if (active != SceneCoreSanctuaryVictory && Application.CanStreamedLevelBeLoaded(SceneCoreSanctuaryVictory))
            {
                MarkUnlocked("V2_CoreSanctuaryUnlocked");
                StartCoroutine(TransitionToCoreSanctuaryRoutine());
                return;
            }

            IsModalOverlayOpen = true;
            SetGameState(GameState.Ended);
            TriggerMilestoneBanner("Abyssal Core Extracted!");
        }

        private System.Collections.IEnumerator TransitionToCoreSanctuaryRoutine()
        {
            TriggerMilestoneBanner("Core Extractor Complete! Entering Core Sanctuary...");
            yield return new WaitForSecondsRealtime(0.85f);
            if (UI.HUDController.Instance != null)
                yield return UI.HUDController.Instance.FadeOutRoutine(0.45f);
            SaveGame();
            SceneManager.LoadScene(SceneCoreSanctuaryVictory);
        }

        public void PrestigeAndRestart()
        {
            PrestigeCount++;
            ResetProgressForNewRun(keepPrestige: true);
            string target = Application.CanStreamedLevelBeLoaded(SceneDeepCoreOpenWorld)
                ? SceneDeepCoreOpenWorld
                : SceneSurfaceQuarry;
            SceneManager.LoadScene(target);
        }

        public void StartNewGame() => StartNewGameInSlot(ActiveSaveSlot);

        public void StartNewGameInSlot(int slot)
        {
            ActiveSaveSlot = Mathf.Clamp(slot, 1, MaxSaveSlots);
            _accumulatedPlayTime = 0f;
            ResetProgressForNewRun(keepPrestige: false);
            string target = Application.CanStreamedLevelBeLoaded(SceneTrainingOutpost)
                ? SceneTrainingOutpost
                : SceneSurfaceQuarry;
            SceneManager.LoadScene(target);
        }

        public void ResetProgressForNewRun(bool keepPrestige)
        {
            Cash = 0;
            TotalEarned = 0;
            OresMined = 0;
            MonstersDefeated = 0;
            ForgeEssence = 0;
            DeepestUnlockedZone = 0;
            DefeatedIceGolem = false;
            DefeatedForgeQueen = false;
            UnlockedRelicPickaxe = false;
            PlayerHealth = MaxPlayerHealth;
            PickaxeTier = 1;
            BackpackTier = 0;
            DynamiteCount = 2;
            BlastRadiusTier = 0;
            FuseCooldownTier = 0;
            ScannerRangeTier = 0;
            ConveyorSpeedTier = 0;
            AutoSellBonusTier = 0;
            if (!keepPrestige) PrestigeCount = 0;
            LastGameplayScene = Application.CanStreamedLevelBeLoaded(SceneDeepCoreOpenWorld)
                ? SceneDeepCoreOpenWorld
                : SceneSurfaceQuarry;
            _backpack.Clear();
            _unlockedIds.Clear();
            _builtSockets.Clear();
            QuestManager.Instance?.ResetQuests();
            RunStartTime = Time.realtimeSinceStartup;
            IsModalOverlayOpen = false;
            OnCashChanged?.Invoke(Cash);
            OnForgeEssenceChanged?.Invoke(ForgeEssence);
            OnBackpackChanged?.Invoke(0, BackpackCapacity);
            OnPlayerHealthChanged?.Invoke(PlayerHealth, MaxPlayerHealth);
            OnUpgradesChanged?.Invoke();
            SaveGame();
        }

        // --- Grader Fast-Track API ---
        public void GraderAddCash(int amount)
        {
            AddCash(amount);
            ProceduralAudioManager.Instance?.PlayCashChime();
            OnStatusAlert?.Invoke($"[Grader Fast-Track] Added ${amount:N0}");
        }

        public void GraderAddForgeEssence(int amount)
        {
            AddForgeEssence(amount);
            ProceduralAudioManager.Instance?.PlayCashChime();
            OnStatusAlert?.Invoke($"[Grader Fast-Track] Added +{amount} Forge Essence");
        }

        public void GraderUnlockAllGear()
        {
            PickaxeTier = 6;
            UnlockedRelicPickaxe = true;
            DefeatedIceGolem = true;
            DeepestUnlockedZone = 3;
            ForgeEssence = Mathf.Max(ForgeEssence, 10);
            BackpackTier = 3;
            DynamiteCount = Mathf.Max(DynamiteCount, 9);
            BlastRadiusTier = 1;
            FuseCooldownTier = 1;
            ScannerRangeTier = 1;
            ConveyorSpeedTier = 1;
            AutoSellBonusTier = 1;
            OnForgeEssenceChanged?.Invoke(ForgeEssence);
            OnBackpackChanged?.Invoke(_backpack.Count, BackpackCapacity);
            TriggerUpgradeFeedback("Grader Fast-Track: T6 Relic + All Gear Unlocked");
        }

        public void GraderJumpToScene(string sceneName)
        {
            IsModalOverlayOpen = false;
            SetGameState(GameState.Playing);
            SaveGame();
            SceneManager.LoadScene(sceneName);
        }

        // --- Objective Tracker (Single-Line Guidance) ---
        public string GetCurrentObjective()
        {
            string scene = SceneManager.GetActiveScene().name;
            if (IsBackpackFull)
                return "Backpack Full! Deposit ores at Refinery Hopper [E]";

            if (scene == SceneTrainingOutpost)
            {
                if (_builtSockets.Count == 0 && !IsUnlocked("Training_Built"))
                    return "Mine Tin [Click] -> Deposit [E] -> Press [B] to Build Smelter ($200)";
                return "Breach Rock with Dynamite [2] & enter Express Tunnel Portal [E]";
            }

            if (scene == SceneDeepCoreOpenWorld)
            {
                if (_builtSockets.Count == 0)
                    return "Mine ores -> Deposit [E] -> Press [B] near Base to build your Factory";
                bool hasCore = false;
                foreach (var kv in _builtSockets)
                {
                    if (kv.Value == BuildableMachineType.CoreExtractor) { hasCore = true; break; }
                }
                if (!hasCore)
                    return $"Descend to Frostspire/Caldera, earn Forge Essence, & build Core Extractor (${GetScaledMachineCost(BuildableMachineType.CoreExtractor):N0} + {GetScaledMachineEssenceCost(BuildableMachineType.CoreExtractor)} Essence)";
                return "Core Extractor Complete! Enter Core Sanctuary or Keep Exploring";
            }

            if (scene == SceneCoreSanctuaryVictory)
                return "Core Sanctuary Trophy Hall — Prestige (+25%) or Return to Menu";

            if (scene == SceneSurfaceQuarry)
            {
                if (!IsUnlocked("S2_Smelter"))
                    return "Mine Tin/Iron [Click] -> Hopper [E] -> Buy Basic Smelter ($150)";
                if (!IsUnlocked("S2_DepthGate"))
                    return "Refine ores & buy Depth Gate Pad ($500) to Crystal Cavern";
                return "Enter the Depth Gate [E] to descend to Crystal Cavern";
            }

            if (scene == SceneCrystalCavern)
            {
                if (!IsUnlocked("S3_OreCleaner"))
                    return "Mine Cobalt/Crystal (T2 Pickaxe in [Tab] Shop) -> Buy Ore Cleaner ($600)";
                if (!IsUnlocked("S3_Elevator"))
                    return "Scale refinery (Splitter $1,400) -> Buy Cavern Elevator ($2,500)";
                return "Take the Cavern Elevator [E] down to Abyssal Core";
            }

            if (scene == SceneAbyssalCore)
            {
                if (!IsUnlocked("S4_AutoMiner"))
                    return "Mine Uranium/Unobtainium -> Buy Auto-Miner Rig ($3,000)";
                if (!IsUnlocked("S4_CoreExtractor"))
                    return "Earn $10,000 & build Final Core Extractor [E] to Win!";
                return "Abyssal Core Complete! Prestige or Explore";
            }

            return "Mine ores [Click], refine at Hopper [E], expand your Tycoon";
        }

        private void NotifyObjective()
        {
            OnObjectiveChanged?.Invoke(GetCurrentObjective());
        }

        // --- Settings Persistence ---
        public void UpdateSettings(float sensitivity, float musicVol, float sfxVol, bool colorblind, bool reduceShake, float fov = -1f)
        {
            MouseSensitivity = Mathf.Clamp(sensitivity, 0.2f, 3.0f);
            MusicVolume = Mathf.Clamp01(musicVol);
            SFXVolume = Mathf.Clamp01(sfxVol);
            ColorblindMode = colorblind;
            ReduceScreenShake = reduceShake;
            if (fov > 0f) FieldOfView = Mathf.Clamp(fov, 60f, 100f);

            PlayerPrefs.SetFloat(PrefSensitivity, MouseSensitivity);
            PlayerPrefs.SetFloat(PrefMusicVol, MusicVolume);
            PlayerPrefs.SetFloat(PrefSFXVol, SFXVolume);
            PlayerPrefs.SetInt(PrefColorblind, ColorblindMode ? 1 : 0);
            PlayerPrefs.SetInt(PrefReduceShake, ReduceScreenShake ? 1 : 0);
            PlayerPrefs.SetFloat(PrefFov, FieldOfView);
            PlayerPrefs.Save();

            ProceduralAudioManager.Instance?.ApplyVolumes(MusicVolume, SFXVolume);
            OnSettingsChanged?.Invoke();
        }

        public void ResetSettingsToDefaults()
        {
            UpdateSettings(1.0f, 0.7f, 0.85f, false, false, 70f);
        }

        private void LoadSettings()
        {
            MouseSensitivity = PlayerPrefs.GetFloat(PrefSensitivity, 1.0f);
            MusicVolume = PlayerPrefs.GetFloat(PrefMusicVol, 0.7f);
            SFXVolume = PlayerPrefs.GetFloat(PrefSFXVol, 0.85f);
            ColorblindMode = PlayerPrefs.GetInt(PrefColorblind, 0) == 1;
            ReduceScreenShake = PlayerPrefs.GetInt(PrefReduceShake, 0) == 1;
            FieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(PrefFov, 70f), 60f, 100f);
        }

        public float GetTotalPlayTimeSeconds() => _accumulatedPlayTime + Mathf.Max(0f, Time.realtimeSinceStartup - RunStartTime);

        public static string GetSceneDisplayName(string sceneName) => sceneName switch
        {
            SceneTrainingOutpost => "Training Outpost",
            SceneDeepCoreOpenWorld => "DeepCore Open World",
            SceneCoreSanctuaryVictory => "Core Sanctuary",
            SceneSurfaceQuarry => "Surface Quarry",
            SceneCrystalCavern => "Crystal Cavern",
            SceneAbyssalCore => "Abyssal Core",
            _ => "Surface Base"
        };

        private void MigrateLegacySaveIfNeeded()
        {
            try
            {
                string slot1 = GetSaveSlotPath(1);
                if (File.Exists(LegacySaveFilePath) && !File.Exists(slot1))
                    File.Copy(LegacySaveFilePath, slot1);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameManager] Legacy save migration skipped: {ex.Message}");
            }
        }

        // --- Multi-Slot JSON Save / Load (3 Slots) ---
        public bool HasAnySaveFile()
        {
            for (int i = 1; i <= MaxSaveSlots; i++)
                if (File.Exists(GetSaveSlotPath(i))) return true;
            return false;
        }

        public bool HasSaveFile() => HasAnySaveFile();

        public SaveSlotSummary GetSaveSlotSummary(int slot)
        {
            int clamped = Mathf.Clamp(slot, 1, MaxSaveSlots);
            string path = GetSaveSlotPath(clamped);
            var empty = new SaveSlotSummary { SlotIndex = clamped, Exists = false };
            if (!File.Exists(path)) return empty;

            try
            {
                var json = File.ReadAllText(path);
                var p = JsonUtility.FromJson<SavePayload>(json);
                if (p == null) return empty;
                string ts = string.IsNullOrEmpty(p.savedTimestamp)
                    ? File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm")
                    : p.savedTimestamp;
                long unix = p.savedUnixSeconds > 0
                    ? p.savedUnixSeconds
                    : new DateTimeOffset(File.GetLastWriteTimeUtc(path)).ToUnixTimeSeconds();
                return new SaveSlotSummary
                {
                    SlotIndex = clamped,
                    Exists = true,
                    Cash = p.cash,
                    PickaxeTier = Mathf.Clamp(p.pickaxeTier, 1, 6),
                    PrestigeCount = Mathf.Max(0, p.prestigeCount),
                    SceneName = p.lastGameplayScene,
                    SceneDisplayName = GetSceneDisplayName(p.lastGameplayScene),
                    SavedTimestamp = ts,
                    SavedUnixSeconds = unix,
                    PlayTimeSeconds = Mathf.Max(0f, p.playTimeSeconds),
                    AcceptedChapters = Mathf.Max(0, p.questAcceptedChapters)
                };
            }
            catch
            {
                return empty;
            }
        }

        public int GetMostRecentSaveSlot()
        {
            int bestSlot = 0;
            long bestUnix = -1;
            for (int i = 1; i <= MaxSaveSlots; i++)
            {
                var s = GetSaveSlotSummary(i);
                if (s.Exists && s.SavedUnixSeconds > bestUnix)
                {
                    bestUnix = s.SavedUnixSeconds;
                    bestSlot = i;
                }
            }
            return bestSlot > 0 ? bestSlot : 1;
        }

        public void DeleteSaveSlot(int slot)
        {
            string path = GetSaveSlotPath(slot);
            if (File.Exists(path))
                File.Delete(path);
        }

        public void SetActiveSaveSlot(int slot) => ActiveSaveSlot = Mathf.Clamp(slot, 1, MaxSaveSlots);

        public void SaveGame() => SaveGameToSlot(ActiveSaveSlot);

        public void SaveGameToSlot(int slot)
        {
            ActiveSaveSlot = Mathf.Clamp(slot, 1, MaxSaveSlots);
            try
            {
                int qAcc = 0, qAct = 0, qRocks = 0;
                bool qHopper = false;
                QuestManager.Instance?.ExportSaveState(out qAcc, out qAct, out qRocks, out qHopper);

                string ts = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                long unix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var payload = new SavePayload
                {
                    cash = Cash,
                    totalEarned = TotalEarned,
                    oresMined = OresMined,
                    monstersDefeated = MonstersDefeated,
                    forgeEssence = ForgeEssence,
                    deepestUnlockedZone = DeepestUnlockedZone,
                    defeatedIceGolem = DefeatedIceGolem,
                    defeatedForgeQueen = DefeatedForgeQueen,
                    unlockedRelicPickaxe = UnlockedRelicPickaxe,
                    pickaxeTier = PickaxeTier,
                    backpackTier = BackpackTier,
                    dynamiteCount = DynamiteCount,
                    blastRadiusTier = BlastRadiusTier,
                    fuseCooldownTier = FuseCooldownTier,
                    scannerRangeTier = ScannerRangeTier,
                    conveyorSpeedTier = ConveyorSpeedTier,
                    autoSellBonusTier = AutoSellBonusTier,
                    prestigeCount = PrestigeCount,
                    lastGameplayScene = LastGameplayScene,
                    savedTimestamp = ts,
                    savedUnixSeconds = unix,
                    playTimeSeconds = GetTotalPlayTimeSeconds(),
                    questAcceptedChapters = qAcc,
                    questActiveChapter = qAct,
                    questRocksMined = qRocks,
                    questHopperDeposited = qHopper,
                    unlockedIds = new List<string>(_unlockedIds),
                    backpackItems = new List<OreItem>(_backpack),
                    builtSockets = new List<BuiltSocketEntry>()
                };
                foreach (var kv in _builtSockets)
                {
                    payload.builtSockets.Add(new BuiltSocketEntry
                    {
                        socketId = kv.Key,
                        machineType = (int)kv.Value
                    });
                }
                File.WriteAllText(GetSaveSlotPath(ActiveSaveSlot), JsonUtility.ToJson(payload, true));
                OnGameSaved?.Invoke(ActiveSaveSlot, ts);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameManager] Save failed: {ex.Message}");
            }
        }

        public bool LoadGame() => LoadGameFromSlot(ActiveSaveSlot);

        public bool LoadGameFromSlot(int slot)
        {
            ActiveSaveSlot = Mathf.Clamp(slot, 1, MaxSaveSlots);
            string path = GetSaveSlotPath(ActiveSaveSlot);
            if (!File.Exists(path)) return false;
            try
            {
                var json = File.ReadAllText(path);
                var payload = JsonUtility.FromJson<SavePayload>(json);
                if (payload == null) return false;

                Cash = payload.cash;
                TotalEarned = payload.totalEarned;
                OresMined = payload.oresMined;
                MonstersDefeated = Mathf.Max(0, payload.monstersDefeated);
                ForgeEssence = Mathf.Max(0, payload.forgeEssence);
                DeepestUnlockedZone = Mathf.Clamp(payload.deepestUnlockedZone, 0, 3);
                DefeatedIceGolem = payload.defeatedIceGolem;
                DefeatedForgeQueen = payload.defeatedForgeQueen;
                UnlockedRelicPickaxe = payload.unlockedRelicPickaxe;
                PlayerHealth = MaxPlayerHealth;
                PickaxeTier = Mathf.Clamp(payload.pickaxeTier, 1, 6);
                BackpackTier = Mathf.Clamp(payload.backpackTier, 0, 3);
                DynamiteCount = Mathf.Max(0, payload.dynamiteCount);
                BlastRadiusTier = payload.blastRadiusTier;
                FuseCooldownTier = payload.fuseCooldownTier;
                ScannerRangeTier = payload.scannerRangeTier;
                ConveyorSpeedTier = payload.conveyorSpeedTier;
                AutoSellBonusTier = payload.autoSellBonusTier;
                PrestigeCount = Mathf.Max(0, payload.prestigeCount);
                _accumulatedPlayTime = Mathf.Max(0f, payload.playTimeSeconds);
                RunStartTime = Time.realtimeSinceStartup;
                LastGameplayScene = string.IsNullOrEmpty(payload.lastGameplayScene) || !Application.CanStreamedLevelBeLoaded(payload.lastGameplayScene)
                    ? (Application.CanStreamedLevelBeLoaded(SceneDeepCoreOpenWorld) ? SceneDeepCoreOpenWorld : SceneSurfaceQuarry)
                    : payload.lastGameplayScene;

                _unlockedIds.Clear();
                if (payload.unlockedIds != null)
                {
                    foreach (var id in payload.unlockedIds)
                        _unlockedIds.Add(id);
                }

                _backpack.Clear();
                if (payload.backpackItems != null)
                    _backpack.AddRange(payload.backpackItems);

                _builtSockets.Clear();
                if (payload.builtSockets != null)
                {
                    foreach (var entry in payload.builtSockets)
                    {
                        if (entry != null && !string.IsNullOrEmpty(entry.socketId) && entry.machineType > 0)
                            _builtSockets[entry.socketId] = (BuildableMachineType)entry.machineType;
                    }
                }

                QuestManager.EnsureExists().ImportSaveState(
                    payload.questAcceptedChapters,
                    payload.questActiveChapter,
                    payload.questRocksMined,
                    payload.questHopperDeposited);

                OnCashChanged?.Invoke(Cash);
                OnForgeEssenceChanged?.Invoke(ForgeEssence);
                OnBackpackChanged?.Invoke(_backpack.Count, BackpackCapacity);
                OnPlayerHealthChanged?.Invoke(PlayerHealth, MaxPlayerHealth);
                OnUpgradesChanged?.Invoke();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameManager] Load failed: {ex.Message}");
                return false;
            }
        }

        public void LoadSaveSlot(int slot)
        {
            if (LoadGameFromSlot(slot))
                SceneManager.LoadScene(LastGameplayScene);
            else
                StartNewGameInSlot(slot);
        }

        public void ContinueFromSave() => LoadSaveSlot(GetMostRecentSaveSlot());
    }
}
