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
        Tin = 0,
        Iron = 1,
        Cobalt = 2,
        Crystal = 3,
        Uranium = 4,
        Unobtainium = 5,
        Copper = 6,
        FrostStar = 7,
        Magmaite = 8,
        CelestialPrismatic = 9
    }

    public enum OreRarity
    {
        Common = 0,      // ○
        Uncommon = 1,    // ◆
        Rare = 2,        // ▲
        EpicMythic = 3,  // ★
        RelicExotic = 4  // ✦
    }

    public enum RockArchetype
    {
        Pebble = 0,
        IronBoulder = 1,
        BasaltColumn = 2,
        CrystalSpire = 3,
        VolcanicMagma = 4,
        FrostStarCluster = 5,
        CelestialPrismatic = 6
    }

    [Flags]
    public enum OreProcessFlags
    {
        None = 0,
        Washed = 1 << 0,
        Smelted = 1 << 1,
        Forged = 1 << 2,
        RuneInfused = 1 << 3,
        Duplicated = 1 << 4
    }

    public enum MachineRole
    {
        Hopper,
        OreWasher,
        BlastSmelter,
        ForgePress,
        CryoRuneInfuser,
        QuantumDuplicator,
        TurboRoller,
        BiomeAutoMiner,
        Seller,
        CoreExtractor
    }

    public enum BuildableMachineType
    {
        None = 0,
        OreWasher = 1,
        BlastSmelter = 2,
        ForgePress = 3,
        CryoRuneInfuser = 4,
        QuantumDuplicator = 5,
        TurboRoller = 6,
        BiomeAutoMiner = 7,
        CoreExtractor = 8
    }

    public enum ChunkStage
    {
        Raw = 0,
        Cleaned = 1,
        MoltenIngot = 2,
        ForgedBlank = 3,
        RuneInfused = 4
    }

    public struct PickaxeSpec
    {
        public int Tier;
        public string Name;
        public int Power;
        public float SpeedMultiplier;
        public int Cost;
        public string BonusDesc;
    }

    public static class PickaxeCatalog
    {
        private static readonly PickaxeSpec[] Specs =
        {
            new PickaxeSpec { Tier = 1, Name = "Iron Pickaxe", Power = 10, SpeedMultiplier = 1.00f, Cost = 0, BonusDesc = "Starter Pickaxe (1.0x speed)" },
            new PickaxeSpec { Tier = 2, Name = "Stonewake Hammer-Pick", Power = 22, SpeedMultiplier = 1.00f, Cost = 600, BonusDesc = "+20% Breakable Rock DMG" },
            new PickaxeSpec { Tier = 3, Name = "Cobalt Crystal Pickaxe", Power = 40, SpeedMultiplier = 1.10f, Cost = 2200, BonusDesc = "1.10x speed; breaches Frozen Gate" },
            new PickaxeSpec { Tier = 4, Name = "Frostspire Prismatic Pickaxe", Power = 65, SpeedMultiplier = 1.15f, Cost = 6500, BonusDesc = "1.15x speed; +25% Rare Luck" },
            new PickaxeSpec { Tier = 5, Name = "Abyssal Dragon-Head Pickaxe", Power = 95, SpeedMultiplier = 1.20f, Cost = 16000, BonusDesc = "1.20x speed; +35% Boss DMG" },
            new PickaxeSpec { Tier = 6, Name = "Heavenly Core Relic Pickaxe", Power = 140, SpeedMultiplier = 1.30f, Cost = 12000, BonusDesc = "1.30x speed; +50% Luck + AoE Spark (Requires T5 + $12k + 3\u2726)" }
        };

        public static PickaxeSpec GetSpec(int tier)
        {
            int idx = Mathf.Clamp(tier - 1, 0, Specs.Length - 1);
            return Specs[idx];
        }

        public static Color GetSmearColor(int tier)
        {
            return tier switch
            {
                1 => Palette.SmearT1,
                2 => Palette.SmearT2,
                3 => Palette.SmearT3,
                4 => Palette.SmearT4,
                5 => Palette.SmearT5,
                _ => Palette.SmearT6
            };
        }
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
                OreType.Copper => 22,
                OreType.Iron => 40,
                OreType.Cobalt => 85,
                OreType.Crystal => 150,
                OreType.FrostStar => 220,
                OreType.Uranium => 360,
                OreType.Magmaite => 480,
                OreType.Unobtainium => 750,
                OreType.CelestialPrismatic => 1100,
                _ => 15
            };
        }

        public static float GetValueMultiplier(OreType type) => GetBaseValue(type) / 15f;

        public static OreRarity GetRarity(OreType type)
        {
            return type switch
            {
                OreType.Tin or OreType.Copper => OreRarity.Common,
                OreType.Iron or OreType.Cobalt => OreRarity.Uncommon,
                OreType.Crystal or OreType.FrostStar => OreRarity.Rare,
                OreType.Uranium or OreType.Magmaite => OreRarity.EpicMythic,
                OreType.Unobtainium or OreType.CelestialPrismatic => OreRarity.RelicExotic,
                _ => OreRarity.Common
            };
        }

        public static Color GetRarityColor(OreRarity rarity)
        {
            return rarity switch
            {
                OreRarity.Common => Palette.TierCommon,
                OreRarity.Uncommon => Palette.TierUncommon,
                OreRarity.Rare => Palette.TierRare,
                OreRarity.EpicMythic => Palette.TierEpicMythic,
                OreRarity.RelicExotic => Palette.TierRelicExotic,
                _ => Palette.TierCommon
            };
        }

        public static string GetRarityLabel(OreRarity rarity)
        {
            return rarity switch
            {
                OreRarity.Common => "COMMON",
                OreRarity.Uncommon => "UNCOMMON",
                OreRarity.Rare => "RARE",
                OreRarity.EpicMythic => "EPIC / MYTHIC",
                OreRarity.RelicExotic => "RELIC / EXOTIC",
                _ => "COMMON"
            };
        }

        public static string GetRarityGlyph(OreRarity rarity)
        {
            return rarity switch
            {
                OreRarity.Common => "\u25CB",      // ○
                OreRarity.Uncommon => "\u25C6",    // ◆
                OreRarity.Rare => "\u25B2",        // ▲
                OreRarity.EpicMythic => "\u2605",  // ★
                _ => "\u2726"                      // ✦
            };
        }

        public static RockArchetype GetRockArchetypeForOre(OreType type)
        {
            return type switch
            {
                OreType.Tin or OreType.Copper => RockArchetype.Pebble,
                OreType.Iron => RockArchetype.IronBoulder,
                OreType.Cobalt => RockArchetype.BasaltColumn,
                OreType.Crystal => RockArchetype.CrystalSpire,
                OreType.FrostStar => RockArchetype.FrostStarCluster,
                OreType.CelestialPrismatic => RockArchetype.CelestialPrismatic,
                _ => RockArchetype.VolcanicMagma
            };
        }

        public static string GetRockDisplayName(RockArchetype arch)
        {
            return arch switch
            {
                RockArchetype.Pebble => "Pebble",
                RockArchetype.IronBoulder => "Iron Boulder",
                RockArchetype.BasaltColumn => "Cobalt Basalt",
                RockArchetype.CrystalSpire => "Crystal Spire",
                RockArchetype.FrostStarCluster => "Frost Star Cluster",
                RockArchetype.CelestialPrismatic => "Celestial Prismatic",
                RockArchetype.VolcanicMagma => "Volcanic Magma",
                _ => "Rock"
            };
        }

        public static (float hp, int requiredPower) GetRockStats(RockArchetype arch)
        {
            return arch switch
            {
                RockArchetype.Pebble => (20f, 5),
                RockArchetype.IronBoulder => (45f, 10),
                RockArchetype.BasaltColumn => (85f, 20),
                RockArchetype.CrystalSpire => (125f, 25),
                RockArchetype.FrostStarCluster => (165f, 40),
                RockArchetype.VolcanicMagma => (220f, 55),
                RockArchetype.CelestialPrismatic => (290f, 95),
                _ => (20f, 5)
            };
        }

        public static int GetRequiredPower(RockArchetype arch) => GetRockStats(arch).requiredPower;

        public static OreType RollLoot(RockArchetype arch, float luckBonus = 0f)
        {
            float r = Mathf.Clamp01(UnityEngine.Random.value + luckBonus * 0.35f);
            return arch switch
            {
                RockArchetype.Pebble => r < 0.55f ? OreType.Tin : (r < 0.88f ? OreType.Copper : OreType.Iron),
                RockArchetype.IronBoulder => r < 0.60f ? OreType.Iron : (r < 0.85f ? OreType.Copper : OreType.Cobalt),
                RockArchetype.BasaltColumn => r < 0.62f ? OreType.Cobalt : (r < 0.88f ? OreType.Crystal : OreType.Iron),
                RockArchetype.CrystalSpire => r < 0.62f ? OreType.Crystal : (r < 0.88f ? OreType.FrostStar : OreType.Cobalt),
                RockArchetype.FrostStarCluster => r < 0.72f ? OreType.FrostStar : (r < 0.90f ? OreType.Crystal : OreType.CelestialPrismatic),
                RockArchetype.VolcanicMagma => r < 0.42f ? OreType.Uranium : (r < 0.78f ? OreType.Magmaite : OreType.Unobtainium),
                RockArchetype.CelestialPrismatic => r < 0.75f ? OreType.CelestialPrismatic : OreType.Unobtainium,
                _ => OreType.Tin
            };
        }

        public static int GetRequiredPower(OreType type)
        {
            return type switch
            {
                OreType.Tin => 5,
                OreType.Copper => 8,
                OreType.Iron => 10,
                OreType.Cobalt => 20,
                OreType.Crystal => 25,
                OreType.FrostStar => 40,
                OreType.Uranium => 55,
                OreType.Magmaite => 65,
                OreType.Unobtainium => 85,
                OreType.CelestialPrismatic => 95,
                _ => 5
            };
        }

        public static string GetRequiredPickaxeName(int requiredPower)
        {
            if (requiredPower >= 95) return "T6 Heavenly Relic (Power 140) or T5 (95)";
            if (requiredPower >= 65) return "T5 Abyssal Dragon (Power 95)";
            if (requiredPower >= 40) return "T4 Frostspire (Power 65)";
            if (requiredPower >= 22) return "T3 Cobalt Crystal (Power 40)";
            if (requiredPower >= 10) return "T2 Stonewake Hammer (Power 22)";
            return "T1 Iron Pickaxe (Power 10)";
        }

        public static string GetDisplayName(OreType type)
        {
            return type switch
            {
                OreType.FrostStar => "Frost Star",
                OreType.CelestialPrismatic => "Celestial Prismatic",
                _ => type.ToString()
            };
        }

        /// <summary>
        /// Colorblind dual-coding rarity glyph: ○ Common, ◆ Uncommon, ▲ Rare, ★ Epic/Mythic, ✦ Relic/Exotic.
        /// </summary>
        public static string GetRarityGlyph(OreType type) => GetRarityGlyph(GetRarity(type));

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
                OreType.Copper => Palette.Copper,
                OreType.Iron => Palette.Iron,
                OreType.Cobalt => Palette.Cobalt,
                OreType.Crystal => Palette.Crystal,
                OreType.FrostStar => Palette.FrostStar,
                OreType.Uranium => Palette.Uranium,
                OreType.Magmaite => Palette.Magma,
                OreType.Unobtainium => Palette.Unobtainium,
                OreType.CelestialPrismatic => Palette.CelestialPrismatic,
                _ => Palette.Tin
            };
        }
    }

    public struct BuildableMachineSpec
    {
        public BuildableMachineType Type;
        public string DisplayName;
        public int Cost;
        public int EssenceCost;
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
                Type = BuildableMachineType.OreWasher,
                DisplayName = "Ore Washer",
                Cost = 400,
                EssenceCost = 0,
                EffectLabel = "\u00D71.2 Clean",
                Role = MachineRole.OreWasher,
                ValueMultiplier = 1.2f,
                BeltSpeedBoost = 1f,
                IsVictoryMachine = false
            },
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.BlastSmelter,
                DisplayName = "Blast Smelter",
                Cost = 850,
                EssenceCost = 0,
                EffectLabel = "\u00D71.35 Hot 8s",
                Role = MachineRole.BlastSmelter,
                ValueMultiplier = 1.35f,
                BeltSpeedBoost = 1f,
                IsVictoryMachine = false
            },
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.ForgePress,
                DisplayName = "Forge Press",
                Cost = 1600,
                EssenceCost = 0,
                EffectLabel = "\u00D71.5 Forge",
                Role = MachineRole.ForgePress,
                ValueMultiplier = 1.5f,
                BeltSpeedBoost = 1f,
                IsVictoryMachine = false
            },
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.CryoRuneInfuser,
                DisplayName = "Cryo Infuser",
                Cost = 3200,
                EssenceCost = 0,
                EffectLabel = "\u00D71.6 Rune",
                Role = MachineRole.CryoRuneInfuser,
                ValueMultiplier = 1.6f,
                BeltSpeedBoost = 1f,
                IsVictoryMachine = false
            },
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.QuantumDuplicator,
                DisplayName = "Duplicator",
                Cost = 5500,
                EssenceCost = 0,
                EffectLabel = "1\u21922 Clone",
                Role = MachineRole.QuantumDuplicator,
                ValueMultiplier = 1.0f,
                BeltSpeedBoost = 1f,
                IsVictoryMachine = false
            },
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.TurboRoller,
                DisplayName = "Turbo Roller",
                Cost = 750,
                EssenceCost = 0,
                EffectLabel = "1.6\u00D7 +4s",
                Role = MachineRole.TurboRoller,
                ValueMultiplier = 1.0f,
                BeltSpeedBoost = 1.6f,
                IsVictoryMachine = false
            },
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.BiomeAutoMiner,
                DisplayName = "Auto-Miner",
                Cost = 4500,
                EssenceCost = 0,
                EffectLabel = "Early Drill",
                Role = MachineRole.BiomeAutoMiner,
                ValueMultiplier = 1.0f,
                BeltSpeedBoost = 1f,
                IsVictoryMachine = false
            },
            new BuildableMachineSpec
            {
                Type = BuildableMachineType.CoreExtractor,
                DisplayName = "Core Extractor",
                Cost = 35000,
                EssenceCost = 5,
                EffectLabel = "[WIN] 5\u2726",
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
