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

    public static IEnumerable<object[]> ExternalDataProviders =>
    [
        [new TxtFileExternalData()]
    ];

    /// <summary>
    /// Tests round-trip for known saves with per-section comparison
    /// </summary>
    [Theory]
    [MemberData(nameof(ExternalDataProviders))]
    public void RoundTrip_Known_Saves(IExternalData externalData)
    {
        _output.WriteLine($"Testing with {externalData.GetType().Name}");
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

        // Character (319 bytes)
        var character = Character.Read(ref reader);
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
        var stats = PlayerStats.Read(ref reader, externalData, version);
        readPositions.Add(("Stats", reader.BytePosition));

        // Skills (variable)
        var skills = SkillsSection.Read(ref reader, character.Class, character.NumSkills);
        readPositions.Add(("Skills", reader.BytePosition));

        // Items (variable)
        var items = ItemsSection.Read(ref reader, externalData, version);
        readPositions.Add(("Items", reader.BytePosition));

        // Corpses (variable)
        var corpses = CorpseSection.Read(ref reader, externalData, version);
        readPositions.Add(("Corpses", reader.BytePosition));

        // Expansion sections
        MercItemsSection? mercItems = null;
        IronGolemSection? ironGolem = null;
        if (character.Flags.HasFlag(CharacterFlags.Expansion))
        {
            mercItems = MercItemsSection.Read(ref reader, externalData, character.MercData.HasMerc, version);
            readPositions.Add(("MercItems", reader.BytePosition));

            ironGolem = IronGolemSection.Read(ref reader, externalData, version);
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
        character.Write(ref writer);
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
        stats.Write(ref writer, externalData, version);
        writePositions.Add(("Stats", writer.BytesWritten));

        // Skills
        skills.Write(ref writer);
        writePositions.Add(("Skills", writer.BytesWritten));

        // Items
        items.Write(ref writer, externalData, version);
        writePositions.Add(("Items", writer.BytesWritten));

        // Corpses
        corpses.Write(ref writer, externalData, version);
        writePositions.Add(("Corpses", writer.BytesWritten));

        // Expansion sections
        if (character.Flags.HasFlag(CharacterFlags.Expansion))
        {
            (mercItems ?? new MercItemsSection()).Write(ref writer, externalData, character.MercData.HasMerc, version);
            writePositions.Add(("MercItems", writer.BytesWritten));

            (ironGolem ?? new IronGolemSection()).Write(ref writer, externalData, version);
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

        var save = D2Save.Read(data, externalData);
        _output.WriteLine($"Character: {save.Character.Preview.Name}, Level: {save.Character.Level}, Class: {save.Character.Class}, Version: {save.Version}");
        _output.WriteLine($"Items: {save.Items.Count}");


        Assert.True(allMatch, "Round-trip produced different bytes in one or more sections");
        Assert.Equal(data.Length, bytesWritten);
    }

    private static string FormatBytes(ReadOnlySpan<byte> bytes)
    {
        return string.Join(" ", bytes.ToArray().Select(b => b.ToString("X2")));
    }

    [Theory]
    [MemberData(nameof(ExternalDataProviders))]
    public void RoundTrip_Stash_Saves(IExternalData externalData)
    {
        _output.WriteLine($"Testing with {externalData.GetType().Name}");
        var data = File.ReadAllBytes(Path.Combine("Resources", "99", "SharedStashSoftCoreV2.d2i"));

        // Read stash
        var stash = D2StashSave.Read(data, externalData, saveVersion: 99);
        Assert.NotEmpty(stash);

        // Write stash back
        var buffer = new byte[data.Length * 2];
        var writer = new BitWriter(buffer);
        stash.Write(ref writer, externalData, saveVersion: 99);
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
    [Theory]
    [MemberData(nameof(ExternalDataProviders))]
    public void RoundTrip_Json_Serialization(IExternalData externalData)
    {
        _output.WriteLine($"Testing with {externalData.GetType().Name}");
        var data = File.ReadAllBytes(Path.Combine("Resources", "99", "Roka.d2s"));

        // Read save file
        var save = D2Save.Read(data, externalData);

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
        int written = restored.Write(buffer, externalData);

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
        // Use embedded data (handles version 96)
        var externalData = new TxtFileExternalData();
        _output.WriteLine($"Testing: {fileName}");

        var filePath = Path.Combine("Resources", "96", fileName);
        var data = File.ReadAllBytes(filePath);
        _output.WriteLine($"Loaded save: {data.Length} bytes");

        // Read save file
        var save = D2Save.Read(data, externalData);
        _output.WriteLine($"Character: {save.Character.Name}, Level: {save.Character.Level}, Class: {save.Character.Class}, Version: {save.Version}");
        _output.WriteLine($"Items: {save.Items.Count}");

        // Write back to bytes
        var buffer = new byte[data.Length * 2];
        int written = save.Write(buffer, externalData);

        // Compare
        _output.WriteLine($"Original: {data.Length} bytes, Written: {written} bytes");
        Assert.Equal(data.Length, written);
        Assert.True(buffer.AsSpan(0, written).SequenceEqual(data), $"Version 96 save '{fileName}' round-trip produced different bytes");
    }
}
