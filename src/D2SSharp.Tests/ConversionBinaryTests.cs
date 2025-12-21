using D2SSharp.Data;
using D2SSharp.Enums;
using D2SSharp.IO;
using D2SSharp.Model;
using Xunit;
using Xunit.Abstractions;

namespace D2SSharp.Tests;

/// <summary>
/// Tests for converting save files between different versions (1.14/96 vs D2R/97+).
/// Uses binary section-by-section comparison to identify byte-level differences.
/// </summary>
public class ConversionBinaryTests
{
    private readonly ITestOutputHelper _output;

    public ConversionBinaryTests(ITestOutputHelper output)
    {
        _output = output;
    }

    /// <summary>
    /// Tests converting a 1.14 (version 96) save to D2R format (version 97+).
    /// Compares section-by-section and item-by-item at the binary level.
    /// </summary>
    [Fact]
    public void Convert_114_To_D2R()
    {
        var externalData = new TxtFileExternalData();

        // Load old save (version 96)
        var oldData = File.ReadAllBytes(Path.Combine("Resources", "96", "Soska.d2s"));
        _output.WriteLine($"=== CONVERTING 1.14 -> D2R (Binary) ===");
        _output.WriteLine($"Source (1.14): {oldData.Length} bytes");

        // Load expected new format save
        var expectedData = File.ReadAllBytes(Path.Combine("Resources", "99", "Soska.d2s"));
        _output.WriteLine($"Expected (D2R): {expectedData.Length} bytes");

        // Parse source save
        var oldSave = D2Save.Read(oldData, externalData);
        var expectedSave = D2Save.Read(expectedData, externalData);

        _output.WriteLine($"");
        _output.WriteLine($"Source: {oldSave.Character.Name}, Level {oldSave.Character.Level}, Version {oldSave.Version}, Items: {oldSave.Items.Count}");
        _output.WriteLine($"Expected: {expectedSave.Character.Name}, Level {expectedSave.Character.Level}, Version {expectedSave.Version}, Items: {expectedSave.Items.Count}");

        // Copy LastSaveTime from expected to enable accurate section comparison
        oldSave.Character.LastSaveTime = expectedSave.Character.LastSaveTime;

        // Write converted save with target version (triggers format conversion)
        var buffer = new byte[expectedData.Length * 2];
        int written = oldSave.Write(buffer, externalData, expectedSave.Version);
        var convertedData = buffer.AsSpan(0, written).ToArray();

        _output.WriteLine($"Converted: {written} bytes");
        _output.WriteLine($"");

        // Section comparison
        var sectionDiffs = CompareSections("Expected", expectedData, externalData, expectedSave.Version,
                                            "Converted", convertedData, externalData, expectedSave.Version);

        // Item comparison
        _output.WriteLine($"");
        var itemDiffs = CompareItemsBinary(expectedSave.Items, oldSave.Items, externalData, expectedSave.Version);

        var totalDiffs = sectionDiffs + itemDiffs;
        _output.WriteLine($"");
        _output.WriteLine($"=== TOTAL DIFFERENCES: {totalDiffs} ===");

        Assert.Equal(0, totalDiffs);
    }

    /// <summary>
    /// Tests converting a D2R format (version 97+) save back to 1.14 format (version 96).
    /// Compares section-by-section and item-by-item at the binary level.
    /// </summary>
    [Fact]
    public void Convert_D2R_To_114()
    {
        var externalData = new TxtFileExternalData();

        // Load new D2R save
        var newData = File.ReadAllBytes(Path.Combine("Resources", "99", "Soska.d2s"));
        _output.WriteLine($"=== CONVERTING D2R -> 1.14 (Binary) ===");
        _output.WriteLine($"Source (D2R): {newData.Length} bytes");

        // Load expected old format save (version 96)
        var expectedData = File.ReadAllBytes(Path.Combine("Resources", "96", "Soska.d2s"));
        _output.WriteLine($"Expected (1.14): {expectedData.Length} bytes");

        // Parse source save
        var newSave = D2Save.Read(newData, externalData);
        var expectedSave = D2Save.Read(expectedData, externalData);

        _output.WriteLine($"");
        _output.WriteLine($"Source: {newSave.Character.Name}, Level {newSave.Character.Level}, Version {newSave.Version}, Items: {newSave.Items.Count}");
        _output.WriteLine($"Expected: {expectedSave.Character.Name}, Level {expectedSave.Character.Level}, Version {expectedSave.Version}, Items: {expectedSave.Items.Count}");

        // Copy LastSaveTime from expected to enable accurate section comparison
        newSave.Character.LastSaveTime = expectedSave.Character.LastSaveTime;

        // Write converted save with target version (triggers format conversion)
        var buffer = new byte[expectedData.Length * 2];
        int written = newSave.Write(buffer, externalData, expectedSave.Version);
        var convertedData = buffer.AsSpan(0, written).ToArray();

        _output.WriteLine($"Converted: {written} bytes");
        _output.WriteLine($"");

        // Section comparison (informational - sections will differ due to format differences)
        var sectionDiffs = CompareSections("Expected", expectedData, externalData, expectedSave.Version,
                                            "Converted", convertedData, externalData, expectedSave.Version);

        // Item comparison (ignore BodyLocation for stored items - D2R doesn't preserve it)
        _output.WriteLine($"");
        var itemDiffs = CompareItemsBinary(expectedSave.Items, newSave.Items, externalData, expectedSave.Version,
                                            ignoreStoredBodyLocation: true);

        var totalDiffs = sectionDiffs + itemDiffs;
        _output.WriteLine($"");
        _output.WriteLine($"=== TOTAL DIFFERENCES: {totalDiffs} ===");

        Assert.Equal(0, totalDiffs);
    }

    #region Section Comparison

    private int CompareSections(string name1, byte[] data1, IExternalData ext1, uint version1,
                                 string name2, byte[] data2, IExternalData ext2, uint version2)
    {
        _output.WriteLine($"=== SECTION COMPARISON: {name1} vs {name2} ===");

        var positions1 = ParseSectionPositions(data1, ext1, version1);
        var positions2 = ParseSectionPositions(data2, ext2, version2);

        _output.WriteLine($"");
        _output.WriteLine($"{"Section",-15} {name1,12} {name2,12} {"Diff",8} {"Status",-10}");
        _output.WriteLine(new string('-', 60));

        int differences = 0;
        int prev1 = 0, prev2 = 0;

        for (int i = 0; i < Math.Min(positions1.Count, positions2.Count); i++)
        {
            var (sectionName, pos1) = positions1[i];
            var (_, pos2) = positions2[i];

            int size1 = pos1 - prev1;
            int size2 = pos2 - prev2;
            int diff = size2 - size1;
            string diffStr = diff == 0 ? "=" : (diff > 0 ? $"+{diff}" : diff.ToString());

            bool sizeMatch = size1 == size2;
            bool contentMatch = false;
            string status;

            if (sizeMatch)
            {
                var section1 = data1.AsSpan(prev1, size1);
                var section2 = data2.AsSpan(prev2, size2);
                contentMatch = section1.SequenceEqual(section2);
                status = contentMatch ? "OK" : "CONTENT";
            }
            else
            {
                status = "SIZE";
            }

            _output.WriteLine($"{sectionName,-15} {size1,12} {size2,12} {diffStr,8} {status,-10}");

            if (!sizeMatch || !contentMatch)
            {
                // Items section is compared separately via item-by-item comparison
                // Header checksum will always differ (recalculated on write)
                bool isIgnored = sectionName == "Items" || sectionName == "Header";
                if (!isIgnored)
                    differences++;

                if (sizeMatch && !contentMatch)
                {
                    // Find and report first difference
                    var section1 = data1.AsSpan(prev1, size1);
                    var section2 = data2.AsSpan(prev2, size2);
                    for (int j = 0; j < size1; j++)
                    {
                        if (section1[j] != section2[j])
                        {
                            string ignoreReason = isIgnored
                                ? (sectionName == "Items"
                                    ? " (ignored: items compared separately, ordering may differ)"
                                    : " (ignored: checksum differs due to item ordering)")
                                : "";
                            _output.WriteLine($"  ^ First diff at offset {j}: 0x{section1[j]:X2} vs 0x{section2[j]:X2}{ignoreReason}");
                            break;
                        }
                    }
                }
            }

            prev1 = pos1;
            prev2 = pos2;
        }

        _output.WriteLine(new string('-', 60));
        _output.WriteLine($"{"TOTAL",-15} {data1.Length,12} {data2.Length,12} {data2.Length - data1.Length,8}");

        return differences;
    }

    private List<(string Name, int ByteOffset)> ParseSectionPositions(byte[] data, IExternalData externalData, uint version)
    {
        var positions = new List<(string Name, int ByteOffset)>();
        var reader = new BitReader(data);

        // Header
        reader.ReadUInt32(); // magic
        reader.ReadUInt32(); // version
        reader.ReadUInt32(); // fileSize
        reader.ReadUInt32(); // checksum
        positions.Add(("Header", reader.BytePosition));

        // Character (319 bytes)
        var character = Character.Read(ref reader);
        positions.Add(("Character", reader.BytePosition));

        // Quests (298 bytes)
        QuestSection.Read(ref reader);
        positions.Add(("Quests", reader.BytePosition));

        // Waypoints (80 bytes)
        WaypointSection.Read(ref reader);
        positions.Add(("Waypoints", reader.BytePosition));

        // PlayerIntro (52 bytes)
        PlayerIntroSection.Read(ref reader);
        positions.Add(("PlayerIntro", reader.BytePosition));

        // Stats (variable)
        PlayerStats.Read(ref reader, externalData, version);
        positions.Add(("Stats", reader.BytePosition));

        // Skills (variable)
        SkillsSection.Read(ref reader, character.Class, character.NumSkills);
        positions.Add(("Skills", reader.BytePosition));

        // Items (variable)
        ItemsSection.Read(ref reader, externalData, version);
        positions.Add(("Items", reader.BytePosition));

        // Corpses (variable)
        CorpseSection.Read(ref reader, externalData, version);
        positions.Add(("Corpses", reader.BytePosition));

        // Expansion sections
        if (character.Flags.HasFlag(CharacterFlags.Expansion))
        {
            MercItemsSection.Read(ref reader, externalData, character.MercData.HasMerc, version);
            positions.Add(("MercItems", reader.BytePosition));

            IronGolemSection.Read(ref reader, externalData, version);
            positions.Add(("IronGolem", reader.BytePosition));
        }

        return positions;
    }

    #endregion

    #region Item Binary Comparison

    private int CompareItemsBinary(ItemsSection expected, ItemsSection converted, IExternalData externalData, uint version, bool ignoreStoredBodyLocation = false)
    {
        _output.WriteLine($"=== ITEM BINARY COMPARISON ===");
        _output.WriteLine($"Expected: {expected.Count} items, Converted: {converted.Count} items");
        if (ignoreStoredBodyLocation)
            _output.WriteLine($"(Ignoring BodyLocation differences for stored items)");
        _output.WriteLine($"");

        // Build position-based lookup
        var expectedByPos = BuildItemPositionLookup(expected);
        var convertedByPos = BuildItemPositionLookup(converted);

        var allPositions = expectedByPos.Keys.Union(convertedByPos.Keys).OrderBy(k => k).ToList();

        int matched = 0;
        int different = 0;
        int onlyInExpected = 0;
        int onlyInConverted = 0;

        foreach (var position in allPositions)
        {
            var expItems = expectedByPos.GetValueOrDefault(position, []);
            var convItems = convertedByPos.GetValueOrDefault(position, []);

            // Match by item code within position
            var expByCode = expItems.GroupBy(i => i.ItemCodeString).ToDictionary(g => g.Key, g => g.ToList());
            var convByCode = convItems.GroupBy(i => i.ItemCodeString).ToDictionary(g => g.Key, g => g.ToList());

            foreach (var code in expByCode.Keys.Union(convByCode.Keys))
            {
                var expWithCode = expByCode.GetValueOrDefault(code, []);
                var convWithCode = convByCode.GetValueOrDefault(code, []);

                int pairs = Math.Min(expWithCode.Count, convWithCode.Count);

                for (int i = 0; i < pairs; i++)
                {
                    var expItem = expWithCode[i];
                    var convItem = convWithCode[i];

                    // For stored items, normalize BodyLocation if ignoring differences
                    var origExpBodyLoc = expItem.Position.BodyLocation;
                    var origConvBodyLoc = convItem.Position.BodyLocation;
                    if (ignoreStoredBodyLocation && expItem.Position.Mode != ItemMode.Equipped)
                    {
                        expItem.Position.BodyLocation = BodyLocation.None;
                        convItem.Position.BodyLocation = BodyLocation.None;
                    }

                    var expBytes = SerializeItem(expItem, externalData, version);
                    var convBytes = SerializeItem(convItem, externalData, version);

                    // Restore original values
                    expItem.Position.BodyLocation = origExpBodyLoc;
                    convItem.Position.BodyLocation = origConvBodyLoc;

                    if (expBytes.SequenceEqual(convBytes))
                    {
                        matched++;
                    }
                    else
                    {
                        different++;
                        _output.WriteLine($"  DIFFERENT: {position} - {code}");
                        _output.WriteLine($"    Expected:  {expBytes.Length} bytes");
                        _output.WriteLine($"    Converted: {convBytes.Length} bytes");

                        // Find first difference
                        int minLen = Math.Min(expBytes.Length, convBytes.Length);
                        for (int j = 0; j < minLen; j++)
                        {
                            if (expBytes[j] != convBytes[j])
                            {
                                _output.WriteLine($"    First diff at byte {j}: 0x{expBytes[j]:X2} vs 0x{convBytes[j]:X2}");
                                _output.WriteLine($"    Expected bytes:  {FormatBytes(expBytes.Skip(j).Take(16))}");
                                _output.WriteLine($"    Converted bytes: {FormatBytes(convBytes.Skip(j).Take(16))}");
                                break;
                            }
                        }

                        // Show property differences for context
                        ShowItemDifferences(expItem, convItem);
                    }
                }

                for (int i = pairs; i < expWithCode.Count; i++)
                {
                    _output.WriteLine($"  ONLY IN EXPECTED: {position} - {code}");
                    onlyInExpected++;
                }

                for (int i = pairs; i < convWithCode.Count; i++)
                {
                    _output.WriteLine($"  ONLY IN CONVERTED: {position} - {code}");
                    onlyInConverted++;
                }
            }
        }

        _output.WriteLine($"");
        _output.WriteLine($"=== ITEM BINARY SUMMARY ===");
        _output.WriteLine($"  Matched (identical bytes): {matched}");
        _output.WriteLine($"  Different: {different}");
        _output.WriteLine($"  Only in Expected: {onlyInExpected}");
        _output.WriteLine($"  Only in Converted: {onlyInConverted}");

        return different + onlyInExpected + onlyInConverted;
    }

    private Dictionary<string, List<Item>> BuildItemPositionLookup(ItemsSection items)
    {
        var lookup = new Dictionary<string, List<Item>>();

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var key = GetPositionKey(item);
            if (!lookup.ContainsKey(key))
                lookup[key] = [];
            lookup[key].Add(item);
        }

        return lookup;
    }

    private static string GetPositionKey(Item item)
    {
        var pos = item.Position;
        if (pos.Mode == ItemMode.OnGround || pos.Mode == ItemMode.Dropping)
            return $"Ground({pos.GroundX},{pos.GroundY})";

        if (pos.Mode == ItemMode.Equipped)
            return $"Equipped/{pos.BodyLocation}";

        return $"{pos.Mode}/{pos.StorePage}({pos.InvX},{pos.InvY})";
    }

    private byte[] SerializeItem(Item item, IExternalData externalData, uint version)
    {
        var buffer = new byte[2048];
        var writer = new BitWriter(buffer);
        item.Write(ref writer, externalData, version);
        return buffer.AsSpan(0, writer.BytesWritten).ToArray();
    }

    private void ShowItemDifferences(Item expected, Item converted)
    {
        var diffs = new List<string>();

        if (expected.Flags != converted.Flags)
            diffs.Add($"Flags: {expected.Flags} vs {converted.Flags}");
        if (expected.Version != converted.Version)
            diffs.Add($"Version: {expected.Version} vs {converted.Version}");
        if (expected.Position.BodyLocation != converted.Position.BodyLocation)
            diffs.Add($"BodyLocation: {expected.Position.BodyLocation} vs {converted.Position.BodyLocation} (known format diff)");
        if (expected.ItemSeed != converted.ItemSeed)
            diffs.Add($"Seed: {expected.ItemSeed} vs {converted.ItemSeed}");
        if (expected.ItemLevel != converted.ItemLevel)
            diffs.Add($"Level: {expected.ItemLevel} vs {converted.ItemLevel}");
        if (expected.Quality != converted.Quality)
            diffs.Add($"Quality: {expected.Quality} vs {converted.Quality}");
        if (expected.Defense != converted.Defense)
            diffs.Add($"Defense: {expected.Defense} vs {converted.Defense}");
        if (expected.MaxDurability != converted.MaxDurability)
            diffs.Add($"MaxDur: {expected.MaxDurability} vs {converted.MaxDurability}");
        if (expected.Durability != converted.Durability)
            diffs.Add($"Dur: {expected.Durability} vs {converted.Durability}");
        if (expected.Stats.Count != converted.Stats.Count)
            diffs.Add($"Stats: {expected.Stats.Count} vs {converted.Stats.Count}");
        if (expected.Sockets.Count != converted.Sockets.Count)
            diffs.Add($"Sockets: {expected.Sockets.Count} vs {converted.Sockets.Count}");

        if (diffs.Count > 0)
        {
            foreach (var diff in diffs)
            {
                _output.WriteLine($"      {diff}");
            }
        }
    }

    private static string FormatBytes(IEnumerable<byte> bytes)
    {
        return string.Join(" ", bytes.Select(b => b.ToString("X2")));
    }

    #endregion
}
