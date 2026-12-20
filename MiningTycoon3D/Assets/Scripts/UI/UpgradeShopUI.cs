using System;
using DeepCore.Audio;
using DeepCore.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeepCore.UI
{
    /// <summary>
    /// [Tab] Upgrade Shop UI enforcing Hick's Law: strictly 3 Tabs x max 3 Cards per tab.
    /// Runs smoothly on unscaled time while paused.
    /// </summary>
    public class UpgradeShopUI : MonoBehaviour
    {
        [Serializable]
        public class UpgradeCardSlot
        {
            public GameObject root;
            public TMP_Text titleText;
            public TMP_Text descText;
            public TMP_Text costText;
            public Button buyButton;
            public Image buyButtonImage;
        }

        [Header("Panel & Tabs")]
        [SerializeField] private GameObject shopRoot;
        [SerializeField] private Transform panelScaleWrapper;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text cashBalanceText;
        [SerializeField] private Button[] tabButtons = new Button[3];
        [SerializeField] private Image[] tabButtonImages = new Image[3];
        [SerializeField] private UpgradeCardSlot[] cards = new UpgradeCardSlot[3];

        private int _activeTab;
        public bool IsOpen => shopRoot != null && shopRoot.activeSelf;
        public int LastClosedFrame { get; private set; } = -1;

        private void Awake()
        {
            if (shopRoot != null) shopRoot.SetActive(false);
            if (closeButton != null) closeButton.onClick.AddListener(CloseShop);

            for (int i = 0; i < tabButtons.Length; i++)
            {
                int tabIndex = i;
                if (tabButtons[i] != null)
                    tabButtons[i].onClick.AddListener(() => SelectTab(tabIndex));
            }
        }

        private void OnEnable()
        {
            var gm = GameManager.EnsureExists();
            gm.OnCashChanged += OnStateDirty;
            gm.OnUpgradesChanged += RefreshCards;
            gm.OnSettingsChanged += RefreshCards;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnCashChanged -= OnStateDirty;
                GameManager.Instance.OnUpgradesChanged -= RefreshCards;
                GameManager.Instance.OnSettingsChanged -= RefreshCards;
            }
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (IsOpen && GameInput.WasPausePressed())
            {
                CloseShop();
                return;
            }

            if (GameInput.WasShopTogglePressed() && gm.CurrentState == GameState.Playing)
            {
                if (IsOpen) CloseShop();
                else OpenShop();
            }
        }

        public void OpenShop()
        {
            if (shopRoot == null || GameManager.Instance == null) return;
            ProceduralAudioManager.Instance?.PlayUIClick();
            shopRoot.SetActive(true);
            GameManager.Instance.SetModalOverlayOpen(true);
            SelectTab(_activeTab);

            if (panelScaleWrapper != null)
            {
                StartCoroutine(Ease.Tween(0.22f, t =>
                {
                    if (panelScaleWrapper != null)
                        panelScaleWrapper.localScale = Vector3.LerpUnclamped(Vector3.one * 0.9f, Vector3.one, t);
                }, Ease.OutBack, true));
            }
        }

        public void CloseShop()
        {
            if (shopRoot == null) return;
            ProceduralAudioManager.Instance?.PlayUIClick();
            shopRoot.SetActive(false);
            LastClosedFrame = Time.frameCount;
            GameManager.Instance?.SetModalOverlayOpen(false);
        }

        public void SelectTab(int tabIndex)
        {
            _activeTab = Mathf.Clamp(tabIndex, 0, 2);
            ProceduralAudioManager.Instance?.PlayUIClick();

            for (int i = 0; i < tabButtonImages.Length; i++)
            {
                if (tabButtonImages[i] != null)
                    tabButtonImages[i].color = (i == _activeTab) ? Palette.Amber : Palette.CardBg;
            }

            RefreshCards();
        }

        private void OnStateDirty(int _)
        {
            if (IsOpen) RefreshCards();
        }

        public void RefreshCards()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (cashBalanceText != null)
                cashBalanceText.text = $"Balance: ${gm.Cash:N0}";

            if (_activeTab == 0) PopulateGearTab(gm);
            else if (_activeTab == 1) PopulateExplosivesTab(gm);
            else PopulatePlotTab(gm);
        }

        private void PopulateGearTab(GameManager gm)
        {
            SetupCard(0,
                "Crystal Pickaxe (T2)",
                "Power 25 — Mines Cobalt & Crystal veins",
                300,
                gm.PickaxeTier >= 2,
                () => { if (!gm.TryBuyPickaxeT2()) ProceduralAudioManager.Instance?.PlayBuzzerError(); });

            SetupCard(1,
                "Core Pickaxe (T3)",
                "Power 80 — Mines Uranium & Unobtainium",
                1800,
                gm.PickaxeTier >= 3,
                () => { if (!gm.TryBuyPickaxeT3()) ProceduralAudioManager.Instance?.PlayBuzzerError(); });

            int bpCost = gm.GetNextBackpackCost();
            bool bpMaxed = bpCost <= 0;
            string bpDesc = bpMaxed
                ? $"Max Capacity Reached ({gm.BackpackCapacity} Ores)"
                : $"Expand Capacity ({gm.BackpackCapacity} -> {gm.BackpackCapacity * 2} Ores)";

            SetupCard(2,
                "Backpack Expansion",
                bpDesc,
                bpCost,
                bpMaxed,
                () => { if (!gm.TryBuyBackpackUpgrade()) ProceduralAudioManager.Instance?.PlayBuzzerError(); });
        }

        private void PopulateExplosivesTab(GameManager gm)
        {
            SetupCard(0,
                "Dynamite Pack x3",
                $"Owned: {gm.DynamiteCount} — AoE mining & Cracked Wall breach",
                120,
                false,
                () => { if (!gm.TryBuyDynamitePack()) ProceduralAudioManager.Instance?.PlayBuzzerError(); });

            SetupCard(1,
                "Blast Radius+",
                "Increases Dynamite explosion radius (3.5m -> 5.5m)",
                450,
                gm.BlastRadiusTier >= 1,
                () => { if (!gm.TryBuyBlastRadiusUpgrade()) ProceduralAudioManager.Instance?.PlayBuzzerError(); });

            SetupCard(2,
                "Quick Fuse & Cooldown",
                "Faster detonation (2.0s -> 1.2s) & half cooldown",
                900,
                gm.FuseCooldownTier >= 1,
                () => { if (!gm.TryBuyFuseCooldownUpgrade()) ProceduralAudioManager.Instance?.PlayBuzzerError(); });
        }

        private void PopulatePlotTab(GameManager gm)
        {
            SetupCard(0,
                "Scanner Range+",
                "Doubles [3] Ore Scanner radius (20m -> 40m)",
                250,
                gm.ScannerRangeTier >= 1,
                () => { if (!gm.TryBuyScannerRangeUpgrade()) ProceduralAudioManager.Instance?.PlayBuzzerError(); });

            SetupCard(1,
                "Conveyor Speed+",
                "Accelerates all refinery conveyor belts by 1.5x",
                400,
                gm.ConveyorSpeedTier >= 1,
                () => { if (!gm.TryBuyConveyorSpeedUpgrade()) ProceduralAudioManager.Instance?.PlayBuzzerError(); });

            SetupCard(2,
                "Auto-Sell Bonus+",
                "Adds +25% market value to every refined ore sold",
                1200,
                gm.AutoSellBonusTier >= 1,
                () => { if (!gm.TryBuyAutoSellBonusUpgrade()) ProceduralAudioManager.Instance?.PlayBuzzerError(); });
        }

        private void SetupCard(int index, string title, string desc, int cost, bool owned, Action onBuy)
        {
            if (index < 0 || index >= cards.Length) return;
            var card = cards[index];
            if (card == null || card.root == null) return;

            card.root.SetActive(true);
            if (card.titleText != null) card.titleText.text = title;
            if (card.descText != null) card.descText.text = desc;

            bool cb = GameManager.Instance != null && GameManager.Instance.ColorblindMode;
            bool canAfford = !owned && GameManager.Instance != null && GameManager.Instance.Cash >= cost;
            if (card.costText != null)
            {
                if (owned) card.costText.text = cb ? "\u2713 OWNED" : "OWNED";
                else if (canAfford) card.costText.text = cb ? $"\u2713 BUY ${cost:N0}" : $"BUY ${cost:N0}";
                else card.costText.text = cb ? $"\u2715 ${cost:N0}" : $"${cost:N0}";
            }

            if (card.buyButtonImage != null)
            {
                card.buyButtonImage.color = owned
                    ? Palette.Locked
                    : (canAfford ? Palette.Affordable : Palette.Unaffordable);
            }

            if (card.buyButton != null)
            {
                card.buyButton.interactable = !owned;
                card.buyButton.onClick.RemoveAllListeners();
                card.buyButton.onClick.AddListener(() =>
                {
                    onBuy?.Invoke();
                    RefreshCards();
                });
            }
        }
    }
}
