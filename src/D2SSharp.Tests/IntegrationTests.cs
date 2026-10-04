using System.Text.Json;
using D2SSharp.Data;
using D2SSharp.Enums;
using D2SSharp.IO;
using D2SSharp.Model;
using Xunit;
using Xunit.Abstractions;

namespace D2SSharp.Tests;

public class IntegrationTests
{
    private readonly ITestOutputHelper _output;

    public IntegrationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    /// <summary>
    /// Tests round-trip for known saves with per-section comparison
    /// </summary>
    [Fact]
    public void RoundTrip_Known_Saves()
    {
        var data = File.ReadAllBytes(Path.Combine("Resources", "99", "Roka.d2s"));

        // === PHASE 1: Parse and track read positions ===
        var readPositions = new List<(string Name, int ByteOffset)>();
        var reader = new BitReader(data);

        // Header
        uint magic = reader.ReadUInt32();
        Assert.Equal(D2Save.Magic, magic);
        uint version = reader.ReadUInt32();
        uint fileSize = reader.ReadUInt32();
        uint checksum = reader.ReadUInt32();
        readPositions.Add(("Header", reader.BytePosition));

        // Character (319 bytes for v<=103, 387 bytes for v>=104)
        var character = Character.Read(ref reader, version);
        readPositions.Add(("Character", reader.BytePosition));

        // Quests (298 bytes)
        var quests = QuestSection.Read(ref reader);
        readPositions.Add(("Quests", reader.BytePosition));

        // Waypoints (80 bytes)
        var waypoints = WaypointSection.Read(ref reader);
        readPositions.Add(("Waypoints", reader.BytePosition));

        // PlayerIntro (52 bytes)
        var playerIntro = PlayerIntroSection.Read(ref reader);
        readPositions.Add(("PlayerIntro", reader.BytePosition));

        // Stats (variable)
        var stats = PlayerStats.Read(ref reader, TxtFileExternalData.Default, version);
        readPositions.Add(("Stats", reader.BytePosition));

        // Skills (variable)
        var skills = SkillsSection.Read(ref reader, character.Class, character.NumSkills);
        readPositions.Add(("Skills", reader.BytePosition));

        // Items (variable)
        var items = ItemsSection.Read(ref reader, TxtFileExternalData.Default, version);
        readPositions.Add(("Items", reader.BytePosition));

        // Corpses (variable)
        var corpses = CorpseSection.Read(ref reader, TxtFileExternalData.Default, version);
        readPositions.Add(("Corpses", reader.BytePosition));

        // Expansion sections
        MercItemsSection? mercItems = null;
        IronGolemSection? ironGolem = null;
        if (character.Flags.HasFlag(CharacterFlags.Expansion))
        {
            mercItems = MercItemsSection.Read(ref reader, TxtFileExternalData.Default, character.MercData.HasMerc, version);
            readPositions.Add(("MercItems", reader.BytePosition));

            ironGolem = IronGolemSection.Read(ref reader, TxtFileExternalData.Default, version);
            readPositions.Add(("IronGolem", reader.BytePosition));
        }

        _output.WriteLine("=== READ POSITIONS ===");
        int prevPos = 0;
        foreach (var (name, pos) in readPositions)
        {
            _output.WriteLine($"  {name}: offset {pos} (size {pos - prevPos} bytes)");
            prevPos = pos;
        }

        // === PHASE 2: Write each section and compare ===
        var estimatedSize = data.Length * 2; // Safe buffer
        var buf = new byte[estimatedSize];
        var writer = new BitWriter(buf);

        var writePositions = new List<(string Name, int ByteOffset)>();

        // Header
        writer.WriteUInt32(D2Save.Magic);
        writer.WriteUInt32(version);
        writer.WriteUInt32(0); // FileSize placeholder
        writer.WriteUInt32(0); // Checksum placeholder
        writePositions.Add(("Header", writer.BytesWritten));

        // Character
        character.Write(ref writer, version);
        writePositions.Add(("Character", writer.BytesWritten));

        // Quests
        quests.Write(ref writer);
        writePositions.Add(("Quests", writer.BytesWritten));

        // Waypoints
        waypoints.Write(ref writer);
        writePositions.Add(("Waypoints", writer.BytesWritten));

        // PlayerIntro
        playerIntro.Write(ref writer);
        writePositions.Add(("PlayerIntro", writer.BytesWritten));

        // Stats
        stats.Write(ref writer, TxtFileExternalData.Default, version);
        writePositions.Add(("Stats", writer.BytesWritten));

        // Skills
        skills.Write(ref writer);
        writePositions.Add(("Skills", writer.BytesWritten));

        // Items
        items.Write(ref writer, TxtFileExternalData.Default, version);
        writePositions.Add(("Items", writer.BytesWritten));

        // Corpses
        corpses.Write(ref writer, TxtFileExternalData.Default, version);
        writePositions.Add(("Corpses", writer.BytesWritten));

        // Expansion sections
        if (character.Flags.HasFlag(CharacterFlags.Expansion))
        {
            (mercItems ?? new MercItemsSection()).Write(ref writer, TxtFileExternalData.Default, character.MercData.HasMerc, version);
            writePositions.Add(("MercItems", writer.BytesWritten));

            (ironGolem ?? new IronGolemSection()).Write(ref writer, TxtFileExternalData.Default, version);
            writePositions.Add(("IronGolem", writer.BytesWritten));
        }

        int bytesWritten = writer.BytesWritten;

        // Update file size and checksum
        BitConverter.TryWriteBytes(buf.AsSpan(8, 4), (uint)bytesWritten);
        ChecksumCalculator.Update(buf.AsSpan(0, bytesWritten));

        _output.WriteLine("");
        _output.WriteLine("=== WRITE POSITIONS ===");
        prevPos = 0;
        foreach (var (name, pos) in writePositions)
        {
            _output.WriteLine($"  {name}: offset {pos} (size {pos - prevPos} bytes)");
            prevPos = pos;
        }

        // === PHASE 3: Section-by-section comparison ===
        _output.WriteLine("");
        _output.WriteLine("=== SECTION COMPARISON ===");

        bool allMatch = true;
        int prevReadPos = 0;
        int prevWritePos = 0;

        for (int i = 0; i < readPositions.Count; i++)
        {
            var (name, readEnd) = readPositions[i];
            var (_, writeEnd) = writePositions[i];

            int readSize = readEnd - prevReadPos;
            int writeSize = writeEnd - prevWritePos;

            bool sizeMatch = readSize == writeSize;
            bool contentMatch = false;

            if (sizeMatch)
            {
                var originalSection = data.AsSpan(prevReadPos, readSize);
                var writtenSection = buf.AsSpan(prevWritePos, writeSize);
                contentMatch = originalSection.SequenceEqual(writtenSection);
            }

            string status = sizeMatch && contentMatch ? "OK" : "MISMATCH";
            _output.WriteLine($"  {name}: {status} (read {readSize} bytes @ {prevReadPos}, wrote {writeSize} bytes @ {prevWritePos})");

            if (!sizeMatch || !contentMatch)
            {
                allMatch = false;
                _output.WriteLine($"    SIZE DIFFERENCE: expected {readSize}, got {writeSize}");

                if (sizeMatch)
                {
                    // Find first differing byte
                    var originalSection = data.AsSpan(prevReadPos, readSize);
                    var writtenSection = buf.AsSpan(prevWritePos, writeSize);

                    for (int j = 0; j < readSize; j++)
                    {
                        if (originalSection[j] != writtenSection[j])
                        {
                            int contextStart = Math.Max(0, j - 8);
                            int contextEnd = Math.Min(readSize, j + 8);

                            _output.WriteLine($"    First diff at section offset {j} (file offset {prevReadPos + j}):");
                            _output.WriteLine($"      Expected: {FormatBytes(originalSection.Slice(contextStart, contextEnd - contextStart))}");
                            _output.WriteLine($"      Got:      {FormatBytes(writtenSection.Slice(contextStart, contextEnd - contextStart))}");
                            _output.WriteLine($"      Diff pos: {new string(' ', (j - contextStart) * 3)}^^");
                            break;
                        }
                    }
                }
                else
                {
                    // Show starts of both sections
                    int showBytes = Math.Min(32, Math.Min(readSize, writeSize));
                    if (showBytes > 0)
                    {
                        _output.WriteLine($"    Expected start: {FormatBytes(data.AsSpan(prevReadPos, showBytes))}");
                        _output.WriteLine($"    Got start:      {FormatBytes(buf.AsSpan(prevWritePos, showBytes))}");
                    }
                }
            }

            prevReadPos = readEnd;
            prevWritePos = writeEnd;
        }

        _output.WriteLine("");
        _output.WriteLine($"=== TOTAL: expected {data.Length} bytes, wrote {bytesWritten} bytes ===");

        var save = D2Save.Read(data);
        _output.WriteLine($"Character: {save.Character.Preview.Name}, Level: {save.Character.Level}, Class: {save.Character.Class}, Version: {save.Version}");
        _output.WriteLine($"Items: {save.Items.Count}");


        Assert.True(allMatch, "Round-trip produced different bytes in one or more sections");
        Assert.Equal(data.Length, bytesWritten);
    }

    private static string FormatBytes(ReadOnlySpan<byte> bytes)
    {
        return string.Join(" ", bytes.ToArray().Select(b => b.ToString("X2")));
    }

    [Fact]
    public void RoundTrip_Stash_Saves()
    {
        var data = File.ReadAllBytes(Path.Combine("Resources", "99", "SharedStashSoftCoreV2.d2i"));

        // Read stash
        var stash = D2StashSave.Read(data);
        Assert.NotEmpty(stash);

        // Write stash back
        var buffer = new byte[data.Length * 2];
        var writer = new BitWriter(buffer);
        stash.Write(ref writer);
        int written = writer.BytesWritten;

        // Compare
        Assert.Equal(data.Length, written);
        Assert.True(buffer.AsSpan(0, written).SequenceEqual(data), "Round-trip produced different bytes");
    }

    /// <summary>
    /// Tests for checksum
    /// </summary>
    [Fact]
    public void Verify_Checksum()
    {
        var data = File.ReadAllBytes(Path.Combine("Resources", "99", "Roka.d2s"));
        Assert.True(D2Save.VerifyChecksum(data));
    }

    /// <summary>
    /// Tests round-trip via JSON serialization
    /// </summary>
    [Fact]
    public void RoundTrip_Json_Serialization()
    {
        var data = File.ReadAllBytes(Path.Combine("Resources", "99", "Roka.d2s"));

        // Read save file
        var save = D2Save.Read(data);

        // Serialize to JSON
        var jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            IncludeFields = true
        };
        var json = JsonSerializer.Serialize(save, jsonOptions);
        _output.WriteLine($"JSON length: {json.Length} characters");

        // Deserialize from JSON
        var restored = JsonSerializer.Deserialize<D2Save>(json, jsonOptions);
        Assert.NotNull(restored);

        // Write back to bytes
        var buffer = new byte[data.Length * 2];
        int written = restored.Write(buffer);

        // Compare
        _output.WriteLine($"Original: {data.Length} bytes, Written: {written} bytes");
        Assert.Equal(data.Length, written);
        Assert.True(buffer.AsSpan(0, written).SequenceEqual(data), "JSON round-trip produced different bytes");
    }

    /// <summary>
    /// Tests round-trip for a modded save file using modded txt data files.
    /// </summary>
    [Fact]
    public void RoundTrip_Modded_Save()
    {
        // Load external data from modded txt files (contains version subdirectory 99)
        var externalData = new TxtFileExternalData(Path.Combine("Resources", "Modded", "Txt"));
        _output.WriteLine("Loaded modded TxtFileExternalData");

        var data = File.ReadAllBytes(Path.Combine("Resources", "Modded", "Watcher.d2s"));
        _output.WriteLine($"Loaded modded save: {data.Length} bytes");

        // Read save file
        var save = D2Save.Read(data, externalData);
        _output.WriteLine($"Character: {save.Character.Preview.Name}, Level: {save.Character.Level}, Class: {save.Character.Class}, Version: {save.Version}");
        _output.WriteLine($"Items: {save.Items.Count}");

        // Write back to bytes
        var buffer = new byte[data.Length * 2];
        int written = save.Write(buffer, externalData);

        // Compare
        _output.WriteLine($"Original: {data.Length} bytes, Written: {written} bytes");
        Assert.Equal(data.Length, written);
        Assert.True(buffer.AsSpan(0, written).SequenceEqual(data), "Modded save round-trip produced different bytes");
    }

    /// <summary>
    /// Tests round-trip for 1.14 (version 96) save files using embedded txt data.
    /// </summary>
    [Fact]
    public void RoundTrip_96_Save()
    {
        var fileName = "Soska.d2s";
        _output.WriteLine($"Testing: {fileName}");

        var filePath = Path.Combine("Resources", "96", fileName);
        var data = File.ReadAllBytes(filePath);
        _output.WriteLine($"Loaded save: {data.Length} bytes");

        // Read save file
        var save = D2Save.Read(data);
        _output.WriteLine($"Character: {save.Character.Name}, Level: {save.Character.Level}, Class: {save.Character.Class}, Version: {save.Version}");
        _output.WriteLine($"Items: {save.Items.Count}");

        // Write back to bytes
        var buffer = new byte[data.Length * 2];
        int written = save.Write(buffer);

        // Compare
        _output.WriteLine($"Original: {data.Length} bytes, Written: {written} bytes");
        Assert.Equal(data.Length, written);
        Assert.True(buffer.AsSpan(0, written).SequenceEqual(data), $"Version 96 save '{fileName}' round-trip produced different bytes");
    }

    /// <summary>
    /// Tests round-trip for version 105 save files.
    /// </summary>
    [Theory]
    [InlineData("Roka.d2s")]
    [InlineData("Soska.d2s")]
    [InlineData("ChaosSC.d2s")]
    public void RoundTrip_105_Save(string fileName)
    {
        var filePath = Path.Combine("Resources", "105", fileName);
        var data = File.ReadAllBytes(filePath);

        // Read save file
        var save = D2Save.Read(data);
        _output.WriteLine($"Character: {save.Character.Preview.Name}, Level: {save.Character.Level}, Class: {save.Character.Class}, Version: {save.Version}");
        _output.WriteLine($"Items: {save.Items.Count}");

        // Verify v105-specific fields
        Assert.Equal(105u, save.Version);
        Assert.False(string.IsNullOrEmpty(save.Character.Preview.Name), "v105 name should be in Preview");

        // Write back and verify byte-exact round-trip
        var buffer = new byte[data.Length * 2];
        int written = save.Write(buffer);

        _output.WriteLine($"Original: {data.Length} bytes, Written: {written} bytes");
        Assert.Equal(data.Length, written);
        Assert.True(buffer.AsSpan(0, written).SequenceEqual(data), $"Version 105 save '{fileName}' round-trip produced different bytes");
    }

    /// <summary>
    /// Tests that ChaosSC.d2s (Warlock class) has a populated DemonSection.
    /// </summary>
    [Fact]
    public void V105_DemonSection_ChaosSC()
    {
        var data = File.ReadAllBytes(Path.Combine("Resources", "105", "ChaosSC.d2s"));
        var save = D2Save.Read(data);

        Assert.Equal(Enums.GameVersion.ReignOfTheWarlock, save.Character.Preview.GameVersion);
        Assert.Equal(Enums.CharacterClass.Warlock, save.Character.Class);
        Assert.NotNull(save.Demon);
        Assert.True(save.Demon.HasDemon);
        Assert.NotNull(save.Demon.DemonData);
        Assert.True(save.Demon.DemonData.Stats.Count > 0, "Demon should have stats");

        _output.WriteLine($"DemonType: {save.Demon.DemonData.DemonType}");
        _output.WriteLine($"ClassId: {save.Demon.DemonData.ClassId}");
        _output.WriteLine($"Stats: {save.Demon.DemonData.Stats.Count}");
    }

    /// <summary>
    /// Tests round-trip for version 105 shared stash file.
    /// </summary>
    [Fact]
    public void RoundTrip_105_Stash()
    {
        var data = File.ReadAllBytes(Path.Combine("Resources", "105", "SharedStashSoftCoreV2.d2i"));
        _output.WriteLine($"Loaded stash: {data.Length} bytes");

        // Read stash
        var stash = D2StashSave.Read(data);
        Assert.NotEmpty(stash);
        _output.WriteLine($"Tabs: {stash.Count}");
        for (int t = 0; t < stash.Count; t++)
        {
            var tab = stash[t];
            _output.WriteLine($"  Tab[{t}]: SaveVersion={tab.SaveVersion} StashFormat={tab.StashFormat} items={tab.Items.Count}");
            foreach (var item in tab.Items)
                _output.WriteLine($"    {item.ItemCodeString} quality={item.Quality} flags=0x{(uint)item.Flags:X8}");
        }

        // Write stash back
        var buffer = new byte[data.Length * 2];
        var writer = new BitWriter(buffer);
        stash.Write(ref writer);
        int written = writer.BytesWritten;

        // Compare
        _output.WriteLine($"Original: {data.Length} bytes, Written: {written} bytes");
        Assert.Equal(data.Length, written);
        Assert.True(buffer.AsSpan(0, written).SequenceEqual(data), "v105 stash round-trip produced different bytes");
    }

    /// <summary>
    /// Tests converting v99 save to v105 and back.
    /// </summary>
    [Fact]
    public void Convert_99_To_105_RoundTrip()
    {
        var data = File.ReadAllBytes(Path.Combine("Resources", "99", "Roka.d2s"));
        var original = D2Save.Read(data);
        var originalName = original.Character.Preview.Name;

        _output.WriteLine($"Original: v{original.Version}, Name: {originalName}");

        // Convert to v105
        var buffer105 = new byte[data.Length * 2];
        int written105 = original.Write(buffer105, targetVersion: 105);
        _output.WriteLine($"Converted to v105: {written105} bytes");

        // Read back the v105 save
        var save105 = D2Save.Read(buffer105.AsSpan(0, written105));
        Assert.Equal(105u, save105.Version);
        Assert.Equal(originalName, save105.Character.Preview.Name);

        _output.WriteLine($"v105: Name={save105.Character.Preview.Name}, Level={save105.Character.Level}, Class={save105.Character.Class}");

        // Convert back to v99
        var buffer99 = new byte[written105 * 2];
        int written99 = save105.Write(buffer99, targetVersion: 99);
        _output.WriteLine($"Converted back to v99: {written99} bytes");

        // Read back and verify fields preserved
        var restored = D2Save.Read(buffer99.AsSpan(0, written99));
        Assert.Equal(99u, restored.Version);
        Assert.Equal(originalName, restored.Character.Preview.Name);
        Assert.Equal(save105.Character.Level, restored.Character.Level);
        Assert.Equal(save105.Character.Class, restored.Character.Class);
    }

    /// <summary>
    /// Tests that expansion sections (MercItems, IronGolem) survive v99→v105→v99 conversion.
    /// The v104+ format moves the Expansion flag from CharacterFlags to GameVersion;
    /// the reader/writer must use GameVersion for v104+ to avoid losing expansion sections.
    /// </summary>
    [Fact]
    public void Convert_99_To_105_PreservesExpansionSections()
    {
        var data = File.ReadAllBytes(Path.Combine("Resources", "99", "Roka.d2s"));
        var original = D2Save.Read(data);

        Assert.True(original.Character.Flags.HasFlag(Enums.CharacterFlags.Expansion), "Source save should be expansion");
        Assert.NotNull(original.MercItems);
        Assert.NotNull(original.IronGolem);
        _output.WriteLine($"Original v{original.Version}: Expansion={original.Character.Flags.HasFlag(Enums.CharacterFlags.Expansion)}, MercItems={original.MercItems != null}, IronGolem={original.IronGolem != null}");

        // Convert to v105
        var buffer105 = new byte[data.Length * 2];
        int written105 = original.Write(buffer105, targetVersion: 105);

        // Read back — must still have expansion sections
        var save105 = D2Save.Read(buffer105.AsSpan(0, written105));
        Assert.Equal(Enums.GameVersion.Expansion, save105.Character.Preview.GameVersion);
        Assert.NotNull(save105.MercItems);
        Assert.NotNull(save105.IronGolem);
        _output.WriteLine($"v105: GameVersion={save105.Character.Preview.GameVersion}, MercItems={save105.MercItems != null}, IronGolem={save105.IronGolem != null}");

        // Convert back to v99
        var buffer99 = new byte[written105 * 2];
        int written99 = save105.Write(buffer99, targetVersion: 99);

        // Read back — must still have expansion sections and flag restored
        var restored = D2Save.Read(buffer99.AsSpan(0, written99));
        Assert.True(restored.Character.Flags.HasFlag(Enums.CharacterFlags.Expansion), "Restored save should have Expansion flag");
        Assert.NotNull(restored.MercItems);
        Assert.NotNull(restored.IronGolem);
        _output.WriteLine($"Restored v{restored.Version}: Expansion={restored.Character.Flags.HasFlag(Enums.CharacterFlags.Expansion)}, MercItems={restored.MercItems != null}, IronGolem={restored.IronGolem != null}");
    }

    /// <summary>
    /// Tests round-trip for the modern v105 shared stash file with chronicle and advanced stash tabs.
    /// </summary>
    [Fact]
    public void RoundTrip_105_ModernStash()
    {
        var data = File.ReadAllBytes(Path.Combine("Resources", "105", "ModernSharedStashSoftCoreV2.d2i"));
        _output.WriteLine($"Loaded modern stash: {data.Length} bytes");

        // Read stash
        var stash = D2StashSave.Read(data);
        Assert.Equal(11, stash.Count);

        for (int t = 0; t < stash.Count; t++)
        {
            var tab = stash[t];
            _output.WriteLine($"  Tab[{t}]: SaveVersion={tab.SaveVersion} StashFormat={tab.StashFormat} TabType={tab.TabType} items={tab.Items.Count}");
        }

        // Verify tab types
        Assert.Equal(StashTabType.Normal, stash[0].TabType);
        Assert.Equal(StashTabType.AdvancedStash, stash[9].TabType);
        Assert.Equal(StashTabType.Chronicle, stash[10].TabType);

        // Verify chronicle tab
        var chronicle = stash[10].Chronicle;
        Assert.NotNull(chronicle);
        Assert.Equal(ChronicleSection.Magic, 0xC0EAEDC0u);
        Assert.Equal(1, chronicle.Version);
        Assert.Empty(chronicle.SetEntries);
        Assert.Empty(chronicle.UniqueEntries);
        Assert.Empty(chronicle.RunewordEntries);

        // Verify trailing data is preserved (64 bytes of stale buffer from writer bug)
        Assert.Equal(64, chronicle.TrailingData.Length);

        // Write stash back
        var buffer = new byte[data.Length * 2];
        var writer = new BitWriter(buffer);
        stash.Write(ref writer);
        int written = writer.BytesWritten;

        // Compare
        _output.WriteLine($"Original: {data.Length} bytes, Written: {written} bytes");
        Assert.Equal(data.Length, written);
        Assert.True(buffer.AsSpan(0, written).SequenceEqual(data), "Modern v105 stash round-trip produced different bytes");
    }

    /// <summary>
    /// Tests converting stash tabs between v99 and v105 formats.
    /// </summary>
    [Fact]
    public void Convert_Stash_99_To_105_RoundTrip()
    {
        var data = File.ReadAllBytes(Path.Combine("Resources", "99", "SharedStashSoftCoreV2.d2i"));
        var original = D2StashSave.Read(data);

        _output.WriteLine($"Original: {original.Count} tabs");

        // Convert to v105
        var buffer105 = new byte[data.Length * 2];
        var writer105 = new BitWriter(buffer105);
        original.Write(ref writer105, targetVersion: 105);
        int written105 = writer105.BytesWritten;

        _output.WriteLine($"Converted to v105: {written105} bytes");

        // Read back the v105 stash
        var stash105 = D2StashSave.Read(buffer105.AsSpan(0, written105));
        Assert.Equal(original.Count, stash105.Count);

        // Verify all tabs have v105 format and StashFormat 2
        foreach (var tab in stash105)
        {
            Assert.Equal(105u, tab.SaveVersion);
            Assert.Equal(2u, tab.StashFormat);
        }

        // Convert back to v99
        var buffer99 = new byte[written105 * 2];
        var writer99 = new BitWriter(buffer99);
        stash105.Write(ref writer99, targetVersion: 99);
        int written99 = writer99.BytesWritten;

        _output.WriteLine($"Converted back to v99: {written99} bytes");

        // Read back and verify item counts and StashFormat preserved
        var restored = D2StashSave.Read(buffer99.AsSpan(0, written99));
        Assert.Equal(original.Count, restored.Count);

        for (int i = 0; i < original.Count; i++)
        {
            Assert.Equal(original[i].Items.Count, restored[i].Items.Count);
            Assert.Equal(1u, restored[i].StashFormat);
        }
    }
}
