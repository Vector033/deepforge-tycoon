using System;
using TMPro;
using UnityEngine;

namespace DeepCore.Core
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        Ended
    }

    public enum OreType
    {
        Tin,
        Iron,
        Cobalt,
        Crystal,
        Uranium,
        Unobtainium
    }

    public enum MachineRole
    {
        Hopper,
        Cleaner,
        Smelter,
        Splitter,
        Seller,
        AutoMiner,
        TurboBoost,
        CoreExtractor
    }

    public enum BuildableMachineType
    {
        None = 0,
        Cleaner = 1,
        Smelter = 2,
        Splitter = 3,
        TurboBoost = 4,
        AutoMiner = 5,
        CoreExtractor = 6
    }

    public enum ChunkStage
    {
        Raw = 0,
        Cleaned = 1,
        Ingot = 2
    }

    [Serializable]
    public struct OreItem
    {
        public OreType Type;
        public int BaseValue;

        public OreItem(OreType type, int baseValue)
        {
            Type = type;
            BaseValue = baseValue;
        }
    }

    public static class OreCatalog
    {
        public static int GetBaseValue(OreType type)
        {
            return type switch
            {
                OreType.Tin => 15,
                OreType.Iron => 30,
                OreType.Cobalt => 80,
                OreType.Crystal => 150,
                OreType.Uranium => 350,
                OreType.Unobtainium => 700,
                _ => 15
            };
        }

        public static int GetRequiredPower(OreType type)
        {
            return type switch
            {
                OreType.Tin => 5,
                OreType.Iron => 10,
                OreType.Cobalt => 20,
                OreType.Crystal => 25,
                OreType.Uranium => 50,
                OreType.Unobtainium => 75,
                _ => 5
            };
        }

        public static string GetRequiredPickaxeName(int requiredPower)
        {
            if (requiredPower >= 50) return "Core Pickaxe (Power 80)";
            if (requiredPower > 10) return "Crystal Pickaxe (Power 25)";
            return "Iron Pickaxe (Power 10)";
        }

        public static string GetDisplayName(OreType type) => type.ToString();

        /// <summary>
        /// Colorblind dual-coding rarity glyph: ○ Tier 1, ◆ Tier 2, ★ Tier 3.
        /// </summary>
        public static string GetRarityGlyph(OreType type)
        {
            return type switch
            {
                OreType.Tin or OreType.Iron => "\u25CB",       // ○
                OreType.Cobalt or OreType.Crystal => "\u25C6", // ◆
                OreType.Uranium or OreType.Unobtainium => "\u2605", // ★
                _ => "\u25CB"
            };
        }

        public static void ApplyWorldOutline(TMP_Text tmp, float width = 0.08f)
        {
            if (tmp == null) return;
            var mat = tmp.fontMaterial;
            if (mat == null) return;
            mat.DisableKeyword("OUTLINE_ON");
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, Palette.DarkInk);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.5f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.5f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, Mathf.Clamp(width * 3f, 0.1f, 0.5f));
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.15f);
        }

        public static Color GetColor(OreType type)
        {
            return type switch
            {
                OreType.Tin => Palette.Tin,
                OreType.Iron => Palette.Iron,
                OreType.Cobalt => Palette.Cobalt,
                OreType.Crystal => Palette.Crystal,
                OreType.Uranium => Palette.Uranium,
                OreType.Unobtainium => Palette.Unobtainium,
                _ => Palette.Tin
            };
        }
    }

    public struct BuildableMachineSpec
    {
        public BuildableMachineType Type;
        public string DisplayName;
        public int Cost;
        public string EffectLabel;
        public MachineRole Role;
        public float ValueMultiplier;
        public float BeltSpeedBoost;
        public bool IsVictoryMachine;
    }

    public static class FactoryCatalog
    {
        private static readonly BuildableMachineSpec[] Specs =
        {
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.Cleaner,
                DisplayName = "Ore Cleaner",
                Cost = 350,
                EffectLabel = "\u00D71.5",
                Role = MachineRole.Cleaner,
                ValueMultiplier = 1.5f,
                BeltSpeedBoost = 1f,
                IsVictoryMachine = false
            },
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.Smelter,
                DisplayName = "Smelter",
                Cost = 200,
                EffectLabel = "\u00D72.0",
                Role = MachineRole.Smelter,
                ValueMultiplier = 2.0f,
                BeltSpeedBoost = 1f,
                IsVictoryMachine = false
            },
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.Splitter,
                DisplayName = "Crystal Splitter",
                Cost = 800,
                EffectLabel = "\u00D72.0",
                Role = MachineRole.Splitter,
                ValueMultiplier = 2.0f,
                BeltSpeedBoost = 1f,
                IsVictoryMachine = false
            },
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.TurboBoost,
                DisplayName = "Turbo Boost",
                Cost = 300,
                EffectLabel = "1.5\u00D7",
                Role = MachineRole.TurboBoost,
                ValueMultiplier = 1.0f,
                BeltSpeedBoost = 1.5f,
                IsVictoryMachine = false
            },
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.AutoMiner,
                DisplayName = "Auto-Miner",
                Cost = 2200,
                EffectLabel = "Auto",
                Role = MachineRole.AutoMiner,
                ValueMultiplier = 1.0f,
                BeltSpeedBoost = 1f,
                IsVictoryMachine = false
            },
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.CoreExtractor,
                DisplayName = "Core Extractor",
                Cost = 10000,
                EffectLabel = "[WIN]",
                Role = MachineRole.CoreExtractor,
                ValueMultiplier = 1.0f,
                BeltSpeedBoost = 1f,
                IsVictoryMachine = true
            }
        };

        public static int Count => Specs.Length;

        public static BuildableMachineSpec GetSpec(BuildableMachineType type)
        {
            for (int i = 0; i < Specs.Length; i++)
            {
                if (Specs[i].Type == type)
                    return Specs[i];
            }
            return default;
        }

        public static BuildableMachineSpec GetByIndex(int index)
        {
            if (index < 0 || index >= Specs.Length) return default;
            return Specs[index];
        }

        public static int GetCost(BuildableMachineType type) => GetSpec(type).Cost;
    }
}
