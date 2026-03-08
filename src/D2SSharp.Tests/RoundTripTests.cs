using D2SSharp.Data;
using D2SSharp.Enums;
using D2SSharp.IO;
using D2SSharp.Model;
using Xunit;

namespace D2SSharp.Tests;

/// <summary>
/// Round-trip tests to verify that reading and writing produces identical output.
/// </summary>
public class RoundTripTests
{

    /// <summary>
    /// Tests round-trip for a minimal item (compact format).
    /// </summary>
    [Fact]
    public void RoundTrip_CompactItem_Gold()
    {
        var item = CreateGoldItem(1000);
        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for a large gold amount.
    /// </summary>
    [Fact]
    public void RoundTrip_CompactItem_LargeGold()
    {
        var item = CreateGoldItem(100000);
        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for a simple armor item.
    /// </summary>
    [Fact]
    public void RoundTrip_CompleteItem_Armor()
    {
        var item = CreateArmorItem("cap ", defense: 10, maxDur: 20, dur: 15);
        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for a weapon item.
    /// </summary>
    [Fact]
    public void RoundTrip_CompleteItem_Weapon()
    {
        var item = CreateWeaponItem("axe ", maxDur: 30, dur: 25);
        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for a socketed item.
    /// </summary>
    [Fact]
    public void RoundTrip_CompleteItem_Socketed()
    {
        var item = CreateArmorItem("cap ", defense: 10, maxDur: 20, dur: 15);
        item.Flags |= ItemFlags.Socketed;

        // Add socketed gems
        item.Sockets = [CreateCompactItem("gcr "), CreateCompactItem("gcb ")];

        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for a magic item with stats.
    /// </summary>
    [Fact]
    public void RoundTrip_CompleteItem_Magic()
    {
        var item = CreateArmorItem("cap ", defense: 15, maxDur: 24, dur: 24);
        item.Quality = ItemQuality.Magic;
        item.Flags |= ItemFlags.Identified;
        item.QualityData = new MagicQualityData { PrefixId = 100, SuffixId = 50 };
        item.Stats.Add(new Stat { Id = StatId.FireResist, Value = 20 }); // fire resist
        item.Stats.Add(new Stat { Id = StatId.IncreasedAttackSpeed, Value = 10 }); // IAS
        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for a rare item.
    /// </summary>
    [Fact]
    public void RoundTrip_CompleteItem_Rare()
    {
        var item = CreateArmorItem("cap ", defense: 20, maxDur: 30, dur: 30);
        item.Quality = ItemQuality.Rare;
        item.Flags |= ItemFlags.Identified;
        item.QualityData = new RareCraftQualityData
        {
            RarePrefixId = 50,
            RareSuffixId = 60,
            Prefixes = [100, 0, 200],
            Suffixes = [50, 75, 0]
        };
        item.Stats.Add(new Stat { Id = StatId.FireResist, Value = 30 });
        item.Stats.Add(new Stat { Id = StatId.LightningResist, Value = 25 });
        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for an item with cold damage (paired stats).
    /// </summary>
    [Fact]
    public void RoundTrip_CompleteItem_ColdDamage()
    {
        var item = CreateWeaponItem("axe ", maxDur: 40, dur: 40);
        item.Quality = ItemQuality.Magic;
        item.Flags |= ItemFlags.Identified;
        item.QualityData = new MagicQualityData { PrefixId = 100, SuffixId = 0 };

        // Cold damage is a paired stat: coldmindam triggers coldmaxdam and coldlength
        item.Stats.Add(new Stat { Id = StatId.ColdMinDamage, Value = 5 });
        item.Stats.Add(new Stat { Id = StatId.ColdMaxDamage, Value = 10 });
        item.Stats.Add(new Stat { Id = StatId.ColdLength, Value = 50 });

        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for an item with poison damage (paired stats).
    /// </summary>
    [Fact]
    public void RoundTrip_CompleteItem_PoisonDamage()
    {
        var item = CreateWeaponItem("dgr ", maxDur: 30, dur: 30);
        item.Quality = ItemQuality.Magic;
        item.Flags |= ItemFlags.Identified;
        item.QualityData = new MagicQualityData { PrefixId = 150, SuffixId = 0 };

        // Poison damage is a paired stat
        item.Stats.Add(new Stat { Id = StatId.PoisonMinDamage, Value = 10 });
        item.Stats.Add(new Stat { Id = StatId.PoisonMaxDamage, Value = 20 });
        item.Stats.Add(new Stat { Id = StatId.PoisonLength, Value = 100 });

        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for a personalized item.
    /// </summary>
    [Fact]
    public void RoundTrip_CompleteItem_Personalized()
    {
        var item = CreateArmorItem("cap ", defense: 25, maxDur: 35, dur: 35);
        item.Quality = ItemQuality.Unique;
        item.Flags |= ItemFlags.Identified | ItemFlags.Personalized;
        item.PersonalizedName = "TestName";
        item.QualityData = new SetUniqueQualityData { SetUniqueFileIndex = 5 };
        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for a runeword item.
    /// </summary>
    [Fact]
    public void RoundTrip_CompleteItem_Runeword()
    {
        var item = CreateWeaponItem("2hs ", maxDur: 50, dur: 50);
        item.Quality = ItemQuality.Normal;
        item.Flags |= ItemFlags.Identified | ItemFlags.Runeword | ItemFlags.Socketed;
        item.RunewordId = 27; // "Spirit"

        // Add runes
        item.Sockets =
        [
            CreateCompactItem("r07 "), // Tal
            CreateCompactItem("r09 "), // Thul
            CreateCompactItem("r11 "), // Ort
            CreateCompactItem("r14 ")  // Amn
        ];

        // Runeword stats
        item.RunewordStats =
        [
            new Stat { Id = StatId.FireResist, Value = 35 },
            new Stat { Id = StatId.LightningResist, Value = 35 },
            new Stat { Id = StatId.ColdResist, Value = 35 },
            new Stat { Id = StatId.PoisonResist, Value = 35 }
        ];

        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for an item with realm data.
    /// </summary>
    [Fact]
    public void RoundTrip_CompleteItem_RealmData()
    {
        var item = CreateArmorItem("cap ", defense: 10, maxDur: 20, dur: 15);
        // Old format RealmData: 2 x uint32
        item.RealmData = [0x12345678, 0xABCDEF01];
        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for an item with StorePage.Null (e.g., socketed items).
    /// Regression test for bug where raw StorePage 0 was read as Null but written as 7.
    /// </summary>
    [Fact]
    public void RoundTrip_CompleteItem_StorePageNull()
    {
        // Create an item with StorePage.Null (like a gem inside a socket)
        var item = new Item
        {
            Flags = ItemFlags.Identified,
            Version = 96,
            Position = new ItemPosition
            {
                Mode = ItemMode.Stored,
                StorePage = StorePage.Null, // This is the key: raw value 0 in file
                InvX = 0,
                InvY = 0
            },
            ItemCodeString = "gcr ", // Ruby
            ItemSeed = 0x12345678,
            ItemLevel = 50,
            Quality = ItemQuality.Normal,
        };
        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Tests round-trip for a set item with set bonuses.
    /// </summary>
    [Fact]
    public void RoundTrip_CompleteItem_SetWithBonuses()
    {
        var item = CreateArmorItem("cap ", defense: 30, maxDur: 40, dur: 40);
        item.Quality = ItemQuality.Set;
        item.Flags |= ItemFlags.Identified;
        item.QualityData = new SetUniqueQualityData { SetUniqueFileIndex = 10 };
        item.SetItemMask = 0b00101; // Bits 0 and 2 set

        // Main stats
        item.Stats.Add(new Stat { Id = StatId.FireResist, Value = 15 });

        // Set bonus lists (for bits 0 and 2)
        item.SetBonusStats.Add([new Stat { Id = StatId.LightningResist, Value = 10 }]);
        item.SetBonusStats.Add([new Stat { Id = StatId.ColdResist, Value = 10 }]);

        AssertItemRoundTrip(item);
    }

    /// <summary>
    /// Fuzz test: generates many random items and tests round-trip.
    /// </summary>
    [Theory]
    [InlineData(100)]
    public void FuzzTest_RandomItems(int count)
    {
        var random = new Random(42); // Fixed seed for reproducibility

        for (int i = 0; i < count; i++)
        {
            var item = GenerateRandomItem(random);
            try
            {
                AssertItemRoundTrip(item);
            }
            catch (Exception ex)
            {
                throw new Exception($"Round-trip failed for item {i}: {item.ItemCodeString}", ex);
            }
        }
    }

    /// <summary>
    /// Tests round-trip for an ItemsSection with multiple items.
    /// </summary>
    [Fact]
    public void RoundTrip_ItemsSection()
    {
        var section = new ItemsSection();
        section.Add(CreateGoldItem(5000));
        section.Add(CreateArmorItem("cap ", 10, 20, 15));
        section.Add(CreateWeaponItem("axe ", 30, 25));

        var socketedItem = CreateArmorItem("hlm ", 15, 25, 20);
        socketedItem.Flags |= ItemFlags.Socketed;
        socketedItem.Sockets = [CreateCompactItem("gcr "), CreateCompactItem("gcb ")];
        section.Add(socketedItem);

        AssertItemsSectionRoundTrip(section);
    }

    /// <summary>
    /// Tests round-trip for an IronGolemSection with a socketed item.
    /// Regression test for bug where socketed items in golem weren't being read.
    /// </summary>
    [Fact]
    public void RoundTrip_IronGolemSection_SocketedItem()
    {
        // Create a socketed weapon for the golem (e.g., a runeword base)
        var golemItem = CreateWeaponItem("2hs ", maxDur: 50, dur: 50);
        golemItem.Flags |= ItemFlags.Socketed;
        golemItem.Sockets =
        [
            CreateCompactItem("r08 "), // Dol
            CreateCompactItem("r03 "), // Tir
            CreateCompactItem("r07 "), // Tal
            CreateCompactItem("r12 ")  // Sol
        ];

        var section = new IronGolemSection { GolemItem = golemItem };
        AssertIronGolemSectionRoundTrip(section);
    }

    /// <summary>
    /// Tests round-trip for an IronGolemSection without a golem.
    /// </summary>
    [Fact]
    public void RoundTrip_IronGolemSection_NoGolem()
    {
        var section = new IronGolemSection { GolemItem = null };
        AssertIronGolemSectionRoundTrip(section);
    }

    /// <summary>
    /// Tests round-trip for a CorpseSection with socketed items.
    /// Verifies socketed items on corpses are correctly read/written.
    /// </summary>
    [Fact]
    public void RoundTrip_CorpseSection_SocketedItem()
    {
        // Create a socketed armor on the corpse
        var socketedArmor = CreateArmorItem("plt ", defense: 100, maxDur: 60, dur: 55);
        socketedArmor.Flags |= ItemFlags.Socketed;
        socketedArmor.Sockets =
        [
            CreateCompactItem("gcr "), // Ruby
            CreateCompactItem("gcb "), // Sapphire
        ];

        var corpse = new Corpse
        {
            Unknown = 1,
            X = 5000,
            Y = 5000,
            Items = [socketedArmor, CreateWeaponItem("axe ", maxDur: 30, dur: 25)]
        };

        var section = new CorpseSection();
        section.Add(corpse);
        AssertCorpseSectionRoundTrip(section);
    }

    /// <summary>
    /// Tests round-trip for an empty CorpseSection.
    /// </summary>
    [Fact]
    public void RoundTrip_CorpseSection_Empty()
    {
        var section = new CorpseSection();
        AssertCorpseSectionRoundTrip(section);
    }

    #region Helper Methods

    private Item CreateGoldItem(uint amount)
    {
        return new Item
        {
            Flags = ItemFlags.CompactSave,
            Version = 96, // Use old format (no Huffman encoding)
            Position = new ItemPosition { Mode = ItemMode.Stored, StorePage = StorePage.Inventory, InvX = 0, InvY = 0 },
            ItemCode = 0x20646c67, // 'gld '
            GoldAmount = amount,
            ItemLevel = 1,
            Quality = ItemQuality.Normal
        };
    }

    private Item CreateCompactItem(string code)
    {
        return new Item
        {
            Flags = ItemFlags.CompactSave,
            Version = 96, // Use old format (no Huffman encoding)
            Position = new ItemPosition { Mode = ItemMode.Stored, StorePage = StorePage.Inventory, InvX = 0, InvY = 0 },
            ItemCodeString = code,
            ItemLevel = 1,
            Quality = ItemQuality.Normal
        };
    }

    private Item CreateArmorItem(string code, int defense, int maxDur, int dur)
    {
        return new Item
        {
            Flags = ItemFlags.Identified,
            Version = 96, // Use old format (no Huffman encoding)
            Position = new ItemPosition { Mode = ItemMode.Stored, StorePage = StorePage.Inventory, InvX = 0, InvY = 0 },
            ItemCodeString = code,
            ItemSeed = 0x12345678,
            ItemLevel = 50,
            Quality = ItemQuality.Normal,
            Defense = defense,
            MaxDurability = maxDur,
            Durability = dur
        };
    }

    private Item CreateWeaponItem(string code, int maxDur, int dur)
    {
        return new Item
        {
            Flags = ItemFlags.Identified,
            Version = 96, // Use old format (no Huffman encoding)
            Position = new ItemPosition { Mode = ItemMode.Stored, StorePage = StorePage.Inventory, InvX = 0, InvY = 0 },
            ItemCodeString = code,
            ItemSeed = 0x87654321,
            ItemLevel = 50,
            Quality = ItemQuality.Normal,
            MaxDurability = maxDur,
            Durability = dur
        };
    }

    private Item GenerateRandomItem(Random random)
    {
        bool compact = random.Next(2) == 0;

        if (compact)
        {
            // Generate compact item (gold or gem/rune)
            if (random.Next(2) == 0)
            {
                return CreateGoldItem((uint)random.Next(1, 1000000));
            }

            string[] compactCodes = ["gcr ", "gcb ", "gcg ", "gcy ", "gcv ", "gcw ", "r01 ", "r05 ", "r10 "];
            return CreateCompactItem(compactCodes[random.Next(compactCodes.Length)]);
        }

        // Generate complete item
        string[] armorCodes = ["cap ", "hlm ", "fhl ", "lea ", "hla ", "qui ", "buc ", "sml "];
        string[] weaponCodes = ["axe ", "2ax ", "ssd ", "lsd ", "bsw ", "sbw ", "hbw "];

        bool isArmor = random.Next(2) == 0;
        string code = isArmor
            ? armorCodes[random.Next(armorCodes.Length)]
            : weaponCodes[random.Next(weaponCodes.Length)];

        var item = isArmor
            ? CreateArmorItem(code, random.Next(1, 100), random.Next(1, 255), random.Next(1, 255))
            : CreateWeaponItem(code, random.Next(1, 255), random.Next(1, 255));

        // Random quality
        var qualities = new[] { ItemQuality.Normal, ItemQuality.Magic, ItemQuality.Rare };
        item.Quality = qualities[random.Next(qualities.Length)];

        if (item.Quality == ItemQuality.Magic)
        {
            item.QualityData = new MagicQualityData
            {
                PrefixId = (ushort)random.Next(0, 500),
                SuffixId = (ushort)random.Next(0, 500)
            };
        }
        else if (item.Quality == ItemQuality.Rare)
        {
            item.Flags |= ItemFlags.Identified;
            item.QualityData = new RareCraftQualityData
            {
                RarePrefixId = (byte)random.Next(1, 200),
                RareSuffixId = (byte)random.Next(1, 200),
                Prefixes = [(ushort)random.Next(0, 500), (ushort)random.Next(0, 500), 0],
                Suffixes = [(ushort)random.Next(0, 500), 0, 0]
            };
        }

        // Random stats
        int numStats = random.Next(0, 5);
        StatId[] statIds = [StatId.FireResist, StatId.LightningResist, StatId.ColdResist, StatId.PoisonResist, StatId.IncreasedAttackSpeed, StatId.RequirementPercent];
        for (int i = 0; i < numStats; i++)
        {
            StatId statId = statIds[random.Next(statIds.Length)];
            int value = random.Next(1, 50);
            item.Stats.Add(new Stat { Id = statId, Value = value });
        }

        // Occasionally add realm data (old format: 2 x uint32)
        if (random.Next(5) == 0)
        {
            item.RealmData = [(uint)random.Next(), (uint)random.Next()];
        }

        return item;
    }

    private void AssertItemRoundTrip(Item item)
    {
        // Write item to buffer
        var writeBuffer = new byte[8192];
        var writer = new BitWriter(writeBuffer);
        item.Write(ref writer, TxtFileExternalData.Default, D2Save.CurrentVersion);
        int writtenBytes = writer.BytesWritten;

        // Read item back
        var readBuffer = writeBuffer.AsSpan(0, writtenBytes);
        var reader = new BitReader(readBuffer);
        var readItem = Item.Read(ref reader, TxtFileExternalData.Default, D2Save.CurrentVersion);

        // Write the read item again
        var rewriteBuffer = new byte[8192];
        var rewriter = new BitWriter(rewriteBuffer);
        readItem.Write(ref rewriter, TxtFileExternalData.Default, D2Save.CurrentVersion);
        int rewrittenBytes = rewriter.BytesWritten;

        // Compare
        Assert.Equal(writtenBytes, rewrittenBytes);
        Assert.True(writeBuffer.AsSpan(0, writtenBytes).SequenceEqual(rewriteBuffer.AsSpan(0, rewrittenBytes)),
            "Round-trip produced different bytes");
    }

    private void AssertItemsSectionRoundTrip(ItemsSection section)
    {
        // Write section to buffer
        var writeBuffer = new byte[65536];
        var writer = new BitWriter(writeBuffer);
        section.Write(ref writer, TxtFileExternalData.Default, D2Save.CurrentVersion);
        int writtenBytes = writer.BytesWritten;

        // Read section back
        var readBuffer = writeBuffer.AsSpan(0, writtenBytes);
        var reader = new BitReader(readBuffer);
        var readSection = ItemsSection.Read(ref reader, TxtFileExternalData.Default, D2Save.CurrentVersion);

        // Write the read section again
        var rewriteBuffer = new byte[65536];
        var rewriter = new BitWriter(rewriteBuffer);
        readSection.Write(ref rewriter, TxtFileExternalData.Default, D2Save.CurrentVersion);
        int rewrittenBytes = rewriter.BytesWritten;

        // Compare
        Assert.Equal(writtenBytes, rewrittenBytes);
        Assert.True(writeBuffer.AsSpan(0, writtenBytes).SequenceEqual(rewriteBuffer.AsSpan(0, rewrittenBytes)),
            "Round-trip produced different bytes");
    }

    private void AssertIronGolemSectionRoundTrip(IronGolemSection section)
    {
        // Write section to buffer
        var writeBuffer = new byte[65536];
        var writer = new BitWriter(writeBuffer);
        section.Write(ref writer, TxtFileExternalData.Default, D2Save.CurrentVersion);
        int writtenBytes = writer.BytesWritten;

        // Read section back
        var readBuffer = writeBuffer.AsSpan(0, writtenBytes);
        var reader = new BitReader(readBuffer);
        var readSection = IronGolemSection.Read(ref reader, TxtFileExternalData.Default, D2Save.CurrentVersion);

        // Verify socketed items were read correctly
        if (section.GolemItem != null)
        {
            Assert.NotNull(readSection.GolemItem);
            Assert.Equal(section.GolemItem.Sockets.Count, readSection.GolemItem.Sockets.Count);
            for (int i = 0; i < section.GolemItem.Sockets.Count; i++)
            {
                var originalSocket = section.GolemItem.Sockets[i];
                var readSocket = readSection.GolemItem.Sockets[i];
                if (originalSocket != null)
                {
                    Assert.NotNull(readSocket);
                    Assert.Equal(originalSocket.ItemCodeString, readSocket.ItemCodeString);
                }
            }
        }

        // Write the read section again
        var rewriteBuffer = new byte[65536];
        var rewriter = new BitWriter(rewriteBuffer);
        readSection.Write(ref rewriter, TxtFileExternalData.Default, D2Save.CurrentVersion);
        int rewrittenBytes = rewriter.BytesWritten;

        // Compare
        Assert.Equal(writtenBytes, rewrittenBytes);
        Assert.True(writeBuffer.AsSpan(0, writtenBytes).SequenceEqual(rewriteBuffer.AsSpan(0, rewrittenBytes)),
            "Round-trip produced different bytes");
    }

    private void AssertCorpseSectionRoundTrip(CorpseSection section)
    {
        // Write section to buffer
        var writeBuffer = new byte[65536];
        var writer = new BitWriter(writeBuffer);
        section.Write(ref writer, TxtFileExternalData.Default, D2Save.CurrentVersion);
        int writtenBytes = writer.BytesWritten;

        // Read section back
        var readBuffer = writeBuffer.AsSpan(0, writtenBytes);
        var reader = new BitReader(readBuffer);
        var readSection = CorpseSection.Read(ref reader, TxtFileExternalData.Default, D2Save.CurrentVersion);

        // Verify corpse count and socketed items
        Assert.Equal(section.Count, readSection.Count);
        for (int c = 0; c < section.Count; c++)
        {
            var originalCorpse = section[c];
            var readCorpse = readSection[c];
            Assert.Equal(originalCorpse.Items.Count, readCorpse.Items.Count);

            for (int i = 0; i < originalCorpse.Items.Count; i++)
            {
                var originalItem = originalCorpse.Items[i];
                var readItem = readCorpse.Items[i];
                Assert.Equal(originalItem.Sockets.Count, readItem.Sockets.Count);

                for (int s = 0; s < originalItem.Sockets.Count; s++)
                {
                    var originalSocket = originalItem.Sockets[s];
                    var readSocket = readItem.Sockets[s];
                    if (originalSocket != null)
                    {
                        Assert.NotNull(readSocket);
                        Assert.Equal(originalSocket.ItemCodeString, readSocket.ItemCodeString);
                    }
                }
            }
        }

        // Write the read section again
        var rewriteBuffer = new byte[65536];
        var rewriter = new BitWriter(rewriteBuffer);
        readSection.Write(ref rewriter, TxtFileExternalData.Default, D2Save.CurrentVersion);
        int rewrittenBytes = rewriter.BytesWritten;

        // Compare
        Assert.Equal(writtenBytes, rewrittenBytes);
        Assert.True(writeBuffer.AsSpan(0, writtenBytes).SequenceEqual(rewriteBuffer.AsSpan(0, rewrittenBytes)),
            "Round-trip produced different bytes");
    }

    #endregion
}
