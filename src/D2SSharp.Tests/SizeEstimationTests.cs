using System.Globalization;
using System.Text;
using D2SSharp.Enums;
using D2SSharp.Model;
using Xunit;
using Xunit.Abstractions;

namespace D2SSharp.Tests;

/// <summary>
/// Tests for save file size estimation to ensure buffers are large enough.
/// </summary>
public class SizeEstimationTests
{
    private readonly ITestOutputHelper _output;

    // 16 Unicode code points from Mathematical Alphanumeric Symbols (U+1D400+)
    // Each is 4 bytes in UTF-8: 16 code points × 4 bytes = 64 bytes (max allowed)
    // Note: These are surrogate pairs in UTF-16, so string.Length == 32
    private const string LongPersonalizedName = "𝐀𝐁𝐂𝐃𝐄𝐅𝐆𝐇𝐈𝐉𝐊𝐋𝐌𝐍𝐎𝐏";

    public SizeEstimationTests(ITestOutputHelper output)
    {
        _output = output;
        // Verify name is exactly at 64 byte limit (16 Unicode code points × 4 bytes)
        int codePoints = new StringInfo(LongPersonalizedName).LengthInTextElements;
        System.Diagnostics.Debug.Assert(codePoints == 16,
            $"Expected 16 Unicode code points, got {codePoints}");
        System.Diagnostics.Debug.Assert(Encoding.UTF8.GetByteCount(LongPersonalizedName) == 64,
            $"Expected 64 bytes, got {Encoding.UTF8.GetByteCount(LongPersonalizedName)}");
    }

    /// <summary>
    /// Stress test for size estimation with maximum items.
    /// Creates a character with:
    /// - 10x10 stash full of rings (100 items)
    /// - 10x4 inventory full of rings (40 items)
    /// - All items are 8-stat rare rings
    /// - All items are personalized with a 60-byte UTF-8 name
    /// </summary>
    [Fact]
    public void EstimateSize_MaximumRarePersonalizedRings_SufficientBuffer()
    {
        var save = CreateBaseSave();

        // Fill stash (10x10 grid) with rare personalized rings
        for (int y = 0; y < 10; y++)
        {
            for (int x = 0; x < 10; x++)
            {
                save.Items.Add(CreateRarePersonalizedRing(StorePage.Stash, x, y, LongPersonalizedName));
            }
        }

        // Fill inventory (10x4 grid) with rare personalized rings
        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 10; x++)
            {
                save.Items.Add(CreateRarePersonalizedRing(StorePage.Inventory, x, y, LongPersonalizedName));
            }
        }

        _output.WriteLine($"Total items: {save.Items.Count}");
        _output.WriteLine($"Stash items: 100, Inventory items: 40");

        // Get estimated size
        int estimatedSize = save.EstimateSize();
        _output.WriteLine($"Estimated size: {estimatedSize} bytes");

        // Write to buffer
        var buffer = new byte[estimatedSize];
        int actualSize = save.Write(buffer);
        _output.WriteLine($"Actual size: {actualSize} bytes");
        _output.WriteLine($"Buffer utilization: {(double)actualSize / estimatedSize:P1}");

        // Verify the estimate was sufficient
        Assert.True(actualSize <= estimatedSize,
            $"Estimated size ({estimatedSize}) was smaller than actual size ({actualSize})");
    }

    /// <summary>
    /// Stress test with socketed items containing rare jewels.
    /// Uses 1x2 personalized wands socketed with rare jewels that have 8 stats each.
    /// Uses D2R format (version 99) for more realistic stress testing.
    /// </summary>
    [Fact]
    public void EstimateSize_SocketedItems_SufficientBuffer()
    {
        var save = CreateBaseSave();
        save.Version = 99; // D2R format

        // Fill with socketed personalized wands containing rare jewels
        // Wands are 1x2, so we can fit 50 in the 10x10 stash
        for (int i = 0; i < 50; i++)
        {
            var wand = CreateSocketedPersonalizedWand(StorePage.Stash, i % 10, i / 10 * 2, LongPersonalizedName);
            save.Items.Add(wand);
        }

        _output.WriteLine($"Total parent items: {save.Items.Count}");
        int totalSocketedItems = save.Items.Sum(item => item.Sockets.Count);
        _output.WriteLine($"Total socketed jewels: {totalSocketedItems}");

        int estimatedSize = save.EstimateSize();
        _output.WriteLine($"Estimated size: {estimatedSize} bytes");

        var buffer = new byte[estimatedSize];
        int actualSize = save.Write(buffer);
        _output.WriteLine($"Actual size: {actualSize} bytes");
        _output.WriteLine($"Buffer utilization: {(double)actualSize / estimatedSize:P1}");

        Assert.True(actualSize <= estimatedSize,
            $"Estimated size ({estimatedSize}) was smaller than actual size ({actualSize})");
    }

    /// <summary>
    /// Extreme stress test combining all factors:
    /// - Maximum items in all storage locations
    /// - All rare with 8 stats
    /// - All personalized with 60-byte UTF-8 names
    /// </summary>
    [Fact]
    public void EstimateSize_ExtremeStress_SufficientBuffer()
    {
        var save = CreateBaseSave();

        // Fill stash completely (10x10)
        for (int y = 0; y < 10; y++)
        {
            for (int x = 0; x < 10; x++)
            {
                save.Items.Add(CreateRarePersonalizedRing(StorePage.Stash, x, y, LongPersonalizedName));
            }
        }

        // Fill inventory completely (10x4)
        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 10; x++)
            {
                save.Items.Add(CreateRarePersonalizedRing(StorePage.Inventory, x, y, LongPersonalizedName));
            }
        }

        // Fill cube (3x4 = 12 slots)
        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                save.Items.Add(CreateRarePersonalizedRing(StorePage.Cube, x, y, LongPersonalizedName));
            }
        }

        _output.WriteLine($"Total items: {save.Items.Count}");
        _output.WriteLine($"  Stash: 100, Inventory: 40, Cube: 12");

        int estimatedSize = save.EstimateSize();
        _output.WriteLine($"Estimated size: {estimatedSize} bytes");

        var buffer = new byte[estimatedSize];
        int actualSize = save.Write(buffer);
        _output.WriteLine($"Actual size: {actualSize} bytes");
        _output.WriteLine($"Buffer utilization: {(double)actualSize / estimatedSize:P1}");
        _output.WriteLine($"Headroom: {estimatedSize - actualSize} bytes ({(double)(estimatedSize - actualSize) / estimatedSize:P1})");

        Assert.True(actualSize <= estimatedSize,
            $"Estimated size ({estimatedSize}) was smaller than actual size ({actualSize})");
    }

    #region Helper Methods

    private static D2Save CreateBaseSave()
    {
        var stats = new PlayerStats();
        stats.SetStat(StatId.Strength, 100);
        stats.SetStat(StatId.Dexterity, 100);
        stats.SetStat(StatId.Vitality, 100);
        stats.SetStat(StatId.Energy, 100);
        stats.SetStat(StatId.Level, 99);
        stats.SetStat(StatId.Experience, 3520485254);
        stats.SetStat(StatId.Gold, 0);
        stats.SetStat(StatId.StashGold, 2500000);

        // Initialize skill hotkeys array with Skill objects
        var skillHotkeys = new Skill[16];
        for (int i = 0; i < 16; i++)
            skillHotkeys[i] = new Skill();

        return new D2Save
        {
            Version = 96, // Use version 96 for simpler item encoding
            Character = new Character
            {
                Name = "TestChar",
                Class = CharacterClass.Amazon,
                Level = 99,
                Flags = CharacterFlags.Expansion,
                NumSkills = 30,
                SkillHotkeys = skillHotkeys
            },
            Quests = new QuestSection(),
            Waypoints = new WaypointSection(),
            PlayerIntro = new PlayerIntroSection(),
            Stats = stats,
            Skills = new SkillsSection
            {
                CharacterClass = CharacterClass.Amazon,
                SkillLevels = new byte[30]
            },
            Items = new ItemsSection(),
            Corpses = new CorpseSection(),
            MercItems = new MercItemsSection(),
            IronGolem = new IronGolemSection()
        };
    }

    private static Item CreateRarePersonalizedRing(StorePage page, int x, int y, string personalizedName)
    {
        return new Item
        {
            Flags = ItemFlags.Identified | ItemFlags.Personalized,
            Version = 96,
            Position = new ItemPosition
            {
                Mode = ItemMode.Stored,
                StorePage = page,
                InvX = (byte)x,
                InvY = (byte)y
            },
            ItemCodeString = "rin ",
            ItemSeed = 0x12345678,
            ItemLevel = 99,
            Quality = ItemQuality.Rare,
            PersonalizedName = personalizedName,
            QualityData = new RareCraftQualityData
            {
                RarePrefixId = 50,
                RareSuffixId = 60,
                Prefixes = [100, 150, 200],
                Suffixes = [50, 75, 100]
            },
            Stats =
            [
                // 4 attributes (displays as "+X to all attributes")
                new Stat { Id = StatId.Strength, Value = 20 },
                new Stat { Id = StatId.Dexterity, Value = 20 },
                new Stat { Id = StatId.Vitality, Value = 20 },
                new Stat { Id = StatId.Energy, Value = 20 },
                // 4 resists (displays as "+X% to all resistances")
                new Stat { Id = StatId.FireResist, Value = 30 },
                new Stat { Id = StatId.LightningResist, Value = 30 },
                new Stat { Id = StatId.ColdResist, Value = 30 },
                new Stat { Id = StatId.PoisonResist, Value = 30 },
                // Fire damage (displays as "+X-Y fire damage")
                new Stat { Id = StatId.FireMinDamage, Value = 10 },
                new Stat { Id = StatId.FireMaxDamage, Value = 20 },
                // Lightning damage (displays as "+X-Y lightning damage")
                new Stat { Id = StatId.LightningMinDamage, Value = 1 },
                new Stat { Id = StatId.LightningMaxDamage, Value = 30 },
                // Cold damage (displays as "+X-Y cold damage")
                new Stat { Id = StatId.ColdMinDamage, Value = 10 },
                new Stat { Id = StatId.ColdMaxDamage, Value = 20 },
                new Stat { Id = StatId.ColdLength, Value = 100 },
                // Poison damage (displays as "+X poison damage over Y seconds")
                new Stat { Id = StatId.PoisonMinDamage, Value = 50 },
                new Stat { Id = StatId.PoisonMaxDamage, Value = 50 },
                new Stat { Id = StatId.PoisonLength, Value = 150 }
            ]
        };
    }

    private static Item CreateSocketedPersonalizedWand(StorePage page, int x, int y, string personalizedName)
    {
        return new Item
        {
            Flags = ItemFlags.Identified | ItemFlags.Socketed | ItemFlags.Personalized,
            Version = 99,
            Position = new ItemPosition
            {
                Mode = ItemMode.Stored,
                StorePage = page,
                InvX = (byte)x,
                InvY = (byte)y
            },
            ItemCodeString = "wnd ", // Wand (1x2)
            ItemSeed = 0x87654321,
            ItemLevel = 99,
            Quality = ItemQuality.Rare,
            QualityData = new RareCraftQualityData
            {
                RarePrefixId = 50,
                RareSuffixId = 60,
                Prefixes = [100, 150, 200],
                Suffixes = [50, 75, 100]
            },
            PersonalizedName = personalizedName,
            MaxDurability = 40,
            Durability = 40,
            Stats =
            [
                // 4 attributes (displays as "+X to all attributes")
                new Stat { Id = StatId.Strength, Value = 20 },
                new Stat { Id = StatId.Dexterity, Value = 20 },
                new Stat { Id = StatId.Vitality, Value = 20 },
                new Stat { Id = StatId.Energy, Value = 20 },
                // 4 resists (displays as "+X% to all resistances")
                new Stat { Id = StatId.FireResist, Value = 30 },
                new Stat { Id = StatId.LightningResist, Value = 30 },
                new Stat { Id = StatId.ColdResist, Value = 30 },
                new Stat { Id = StatId.PoisonResist, Value = 30 },
                // Fire damage (displays as "+X-Y fire damage")
                new Stat { Id = StatId.FireMinDamage, Value = 10 },
                new Stat { Id = StatId.FireMaxDamage, Value = 20 },
                // Lightning damage (displays as "+X-Y lightning damage")
                new Stat { Id = StatId.LightningMinDamage, Value = 1 },
                new Stat { Id = StatId.LightningMaxDamage, Value = 30 },
                // Cold damage (displays as "+X-Y cold damage")
                new Stat { Id = StatId.ColdMinDamage, Value = 10 },
                new Stat { Id = StatId.ColdMaxDamage, Value = 20 },
                new Stat { Id = StatId.ColdLength, Value = 100 },
                // Poison damage (displays as "+X poison damage over Y seconds")
                new Stat { Id = StatId.PoisonMinDamage, Value = 50 },
                new Stat { Id = StatId.PoisonMaxDamage, Value = 50 },
                new Stat { Id = StatId.PoisonLength, Value = 150 }
            ],
            Sockets =
            [
                CreateRareJewel(),
                CreateRareJewel()
            ]
        };
    }

    private static Item CreateRareJewel()
    {
        return new Item
        {
            Flags = ItemFlags.Identified,
            Version = 99,
            Position = new ItemPosition
            {
                Mode = ItemMode.Stored,
                StorePage = StorePage.Null,
                InvX = 0,
                InvY = 0
            },
            ItemCodeString = "jew ",
            ItemSeed = 0xDEADBEEF,
            ItemLevel = 99,
            Quality = ItemQuality.Rare,
            QualityData = new RareCraftQualityData
            {
                RarePrefixId = 50,
                RareSuffixId = 60,
                Prefixes = [100, 150, 200],
                Suffixes = [50, 75, 100]
            },
            Stats =
            [
                // 4 attributes (displays as "+X to all attributes")
                new Stat { Id = StatId.Strength, Value = 15 },
                new Stat { Id = StatId.Dexterity, Value = 15 },
                new Stat { Id = StatId.Vitality, Value = 15 },
                new Stat { Id = StatId.Energy, Value = 15 },
                // 4 resists (displays as "+X% to all resistances")
                new Stat { Id = StatId.FireResist, Value = 30 },
                new Stat { Id = StatId.LightningResist, Value = 30 },
                new Stat { Id = StatId.ColdResist, Value = 30 },
                new Stat { Id = StatId.PoisonResist, Value = 30 },
                // Fire damage (displays as "+X-Y fire damage")
                new Stat { Id = StatId.FireMinDamage, Value = 5 },
                new Stat { Id = StatId.FireMaxDamage, Value = 10 },
                // Lightning damage (displays as "+X-Y lightning damage")
                new Stat { Id = StatId.LightningMinDamage, Value = 1 },
                new Stat { Id = StatId.LightningMaxDamage, Value = 15 },
                // Cold damage (displays as "+X-Y cold damage")
                new Stat { Id = StatId.ColdMinDamage, Value = 5 },
                new Stat { Id = StatId.ColdMaxDamage, Value = 10 },
                new Stat { Id = StatId.ColdLength, Value = 50 },
                // Poison damage (displays as "+X poison damage over Y seconds")
                new Stat { Id = StatId.PoisonMinDamage, Value = 25 },
                new Stat { Id = StatId.PoisonMaxDamage, Value = 25 },
                new Stat { Id = StatId.PoisonLength, Value = 75 }
            ]
        };
    }

    #endregion
}
