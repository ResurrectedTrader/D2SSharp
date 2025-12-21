using System.Collections;
using System.Reflection;
using D2SSharp.Data;
using D2SSharp.Enums;
using D2SSharp.Model;
using Xunit;
using Xunit.Abstractions;

namespace D2SSharp.Tests;

/// <summary>
/// Tests for converting save files between different versions (1.14/96 vs D2R/97+).
/// Uses reflective comparison to identify all property differences.
/// </summary>
public class ConversionReflectiveTests
{
    private readonly ITestOutputHelper _output;

    // Properties to skip in reflective comparison
    private readonly HashSet<string> _ignoredPaths =
    [
        "Checksum",  // Differs due to item ordering
        "Items",     // Compared separately by position
    ];

    public ConversionReflectiveTests(ITestOutputHelper output)
    {
        _output = output;
    }

    /// <summary>
    /// Tests converting a 1.14 (version 96) save to D2R format (version 97+).
    /// </summary>
    [Fact]
    public void Convert_114_To_D2R()
    {
        var externalData = new TxtFileExternalData();

        // Load old save (version 96)
        var oldData = File.ReadAllBytes(Path.Combine("Resources", "96", "Soska.d2s"));
        _output.WriteLine($"=== CONVERTING 1.14 -> D2R ===");
        _output.WriteLine($"Source (1.14): {oldData.Length} bytes");

        // Load expected new format save
        var expectedData = File.ReadAllBytes(Path.Combine("Resources", "99", "Soska.d2s"));
        _output.WriteLine($"Expected (D2R): {expectedData.Length} bytes");

        // Parse both saves
        var oldSave = D2Save.Read(oldData, externalData);
        var expectedSave = D2Save.Read(expectedData, externalData);

        _output.WriteLine($"");
        _output.WriteLine($"Source: {oldSave.Character.Name}, Level {oldSave.Character.Level}, Version {oldSave.Version}, Items: {oldSave.Items.Count}");
        _output.WriteLine($"Expected: {expectedSave.Character.Name}, Level {expectedSave.Character.Level}, Version {expectedSave.Version}, Items: {expectedSave.Items.Count}");

        // Copy LastSaveTime from expected to enable accurate comparison
        oldSave.Character.LastSaveTime = expectedSave.Character.LastSaveTime;

        // Write converted save with target version (triggers format conversion)
        var buffer = new byte[expectedData.Length * 2];
        int written = oldSave.Write(buffer, externalData, expectedSave.Version);
        var convertedData = buffer.AsSpan(0, written).ToArray();

        _output.WriteLine($"Converted: {written} bytes");
        _output.WriteLine($"");

        // Parse converted save
        var convertedSave = D2Save.Read(convertedData, externalData);

        // Full reflective comparison (excluding items - those use position matching)
        _output.WriteLine($"=== SAVE COMPARISON (Expected vs Converted) ===");
        var modelDifferences = CompareSaves(expectedSave, convertedSave);
        _output.WriteLine($"");
        _output.WriteLine($"Model differences: {modelDifferences}");

        // Item-by-item comparison with position matching
        _output.WriteLine($"");
        var itemDifferences = CompareItemsByPosition(expectedSave.Items, convertedSave.Items);

        var totalDifferences = modelDifferences + itemDifferences;
        _output.WriteLine($"");
        _output.WriteLine($"=== TOTAL DIFFERENCES: {totalDifferences} ===");

        Assert.Equal(0, totalDifferences);
    }

    /// <summary>
    /// Tests converting a D2R format (version 97+) save back to 1.14 format (version 96).
    /// </summary>
    [Fact]
    public void Convert_D2R_To_114()
    {
        var externalData = new TxtFileExternalData();

        // Load new D2R save
        var newData = File.ReadAllBytes(Path.Combine("Resources", "99", "Soska.d2s"));
        _output.WriteLine($"=== CONVERTING D2R -> 1.14 ===");
        _output.WriteLine($"Source (D2R): {newData.Length} bytes");

        // Load expected old format save (version 96)
        var expectedData = File.ReadAllBytes(Path.Combine("Resources", "96", "Soska.d2s"));
        _output.WriteLine($"Expected (1.14): {expectedData.Length} bytes");

        // Parse both saves
        var newSave = D2Save.Read(newData, externalData);
        var expectedSave = D2Save.Read(expectedData, externalData);

        _output.WriteLine($"");
        _output.WriteLine($"Source: {newSave.Character.Name}, Level {newSave.Character.Level}, Version {newSave.Version}, Items: {newSave.Items.Count}");
        _output.WriteLine($"Expected: {expectedSave.Character.Name}, Level {expectedSave.Character.Level}, Version {expectedSave.Version}, Items: {expectedSave.Items.Count}");

        // Copy LastSaveTime from expected to enable accurate comparison
        newSave.Character.LastSaveTime = expectedSave.Character.LastSaveTime;

        // Write converted save with target version (triggers format conversion)
        var buffer = new byte[expectedData.Length * 2];
        int written = newSave.Write(buffer, externalData, expectedSave.Version);
        var convertedData = buffer.AsSpan(0, written).ToArray();

        _output.WriteLine($"Converted: {written} bytes");
        _output.WriteLine($"");

        // Parse converted save
        var convertedSave = D2Save.Read(convertedData, externalData);

        // Full reflective comparison (excluding items - those use position matching)
        _output.WriteLine($"=== SAVE COMPARISON (Expected vs Converted) ===");
        var modelDifferences = CompareSaves(expectedSave, convertedSave);
        _output.WriteLine($"");
        _output.WriteLine($"Model differences: {modelDifferences}");

        // Item-by-item comparison with position matching (ignore BodyLocation for stored items - D2R doesn't preserve it)
        _output.WriteLine($"");
        var itemDifferences = CompareItemsByPosition(expectedSave.Items, convertedSave.Items, ignoreStoredBodyLocation: true);

        var totalDifferences = modelDifferences + itemDifferences;
        _output.WriteLine($"");
        _output.WriteLine($"=== TOTAL DIFFERENCES: {totalDifferences} ===");

        Assert.Equal(0, totalDifferences);
    }

    #region Reflective Comparison

    private int CompareSaves(D2Save expected, D2Save converted)
    {
        return CompareObjects(expected, converted, "Save");
    }

    private int CompareObjects(object? expected, object? converted, string path)
    {
        // Skip ignored paths
        if (_ignoredPaths.Any(p => path.EndsWith(p)))
            return 0;

        // Handle nulls
        if (expected == null && converted == null)
            return 0;

        if (expected == null || converted == null)
        {
            LogDifference(path, expected, converted);
            return 1;
        }

        var type = expected.GetType();

        // Handle primitive types and strings
        if (type.IsPrimitive || type == typeof(string) || type == typeof(decimal))
        {
            if (!Equals(expected, converted))
            {
                LogDifference(path, expected, converted);
                return 1;
            }
            return 0;
        }

        // Handle enums
        if (type.IsEnum)
        {
            if (!Equals(expected, converted))
            {
                LogDifference(path, expected, converted);
                return 1;
            }
            return 0;
        }

        // Handle arrays
        if (type.IsArray)
        {
            return CompareArrays((Array)expected, (Array)converted, path);
        }

        // Handle collections (List, etc.)
        if (expected is IList expectedList && converted is IList convertedList)
        {
            return CompareLists(expectedList, convertedList, path);
        }

        // Handle ItemsSection specially (has Count and indexer)
        if (expected is ItemsSection expectedItems && converted is ItemsSection convertedItems)
        {
            return CompareItemsSections(expectedItems, convertedItems, path);
        }

        // Handle complex objects
        return CompareComplexObjects(expected, converted, path);
    }

    private int CompareArrays(Array expected, Array converted, string path)
    {
        int differences = 0;

        if (expected.Length != converted.Length)
        {
            LogDifference($"{path}.Length", expected.Length, converted.Length);
            differences++;
        }

        // For byte arrays, just report if different
        if (expected.GetType().GetElementType() == typeof(byte))
        {
            var expBytes = (byte[])expected;
            var convBytes = (byte[])converted;
            if (!expBytes.SequenceEqual(convBytes))
            {
                LogDifference($"{path}", $"byte[{expBytes.Length}]", $"byte[{convBytes.Length}] (different content)");
                return 1;
            }
            return 0;
        }

        int minLen = Math.Min(expected.Length, converted.Length);
        for (int i = 0; i < minLen; i++)
        {
            differences += CompareObjects(expected.GetValue(i), converted.GetValue(i), $"{path}[{i}]");
        }

        return differences;
    }

    private int CompareLists(IList expected, IList converted, string path)
    {
        int differences = 0;

        if (expected.Count != converted.Count)
        {
            LogDifference($"{path}.Count", expected.Count, converted.Count);
            differences++;
        }

        int minCount = Math.Min(expected.Count, converted.Count);
        for (int i = 0; i < minCount; i++)
        {
            differences += CompareObjects(expected[i], converted[i], $"{path}[{i}]");
        }

        return differences;
    }

    private int CompareItemsSections(ItemsSection expected, ItemsSection converted, string path)
    {
        // Skip index-based comparison entirely - use position-based matching instead
        // Count difference will be shown in the position-based summary
        return 0;
    }

    private int CompareComplexObjects(object expected, object converted, string path)
    {
        int differences = 0;
        var type = expected.GetType();

        // Get all public instance properties
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
            .ToList();

        foreach (var prop in properties)
        {
            // Skip computed properties
            if (prop.Name == "ItemCodeString" || prop.Name == "IsOnGround" || prop.Name == "IsExpansion")
                continue;

            try
            {
                var expectedValue = prop.GetValue(expected);
                var convertedValue = prop.GetValue(converted);
                differences += CompareObjects(expectedValue, convertedValue, $"{path}.{prop.Name}");
            }
            catch
            {
                // Skip properties that throw
            }
        }

        return differences;
    }

    private void LogDifference(string path, object? expected, object? converted)
    {
        string expStr = FormatValue(expected);
        string convStr = FormatValue(converted);
        _output.WriteLine($"  DIFF: {path}");
        _output.WriteLine($"    Expected:  {expStr}");
        _output.WriteLine($"    Converted: {convStr}");
    }

    private static string FormatValue(object? value)
    {
        if (value == null)
            return "<null>";

        if (value is byte[] bytes)
            return $"byte[{bytes.Length}]: {string.Join(" ", bytes.Take(16).Select(b => b.ToString("X2")))}{(bytes.Length > 16 ? "..." : "")}";

        if (value is Array arr)
            return $"{value.GetType().GetElementType()?.Name}[{arr.Length}]";

        if (value is IList list)
            return $"List[{list.Count}]";

        return value.ToString() ?? "<null>";
    }

    #endregion

    #region Item Position Matching

    private int CompareItemsByPosition(ItemsSection expected, ItemsSection converted, bool ignoreStoredBodyLocation = false)
    {
        _output.WriteLine($"=== ITEM COMPARISON BY POSITION ===");
        _output.WriteLine($"Expected: {expected.Count} items, Converted: {converted.Count} items");
        if (ignoreStoredBodyLocation)
            _output.WriteLine($"(Ignoring BodyLocation differences for stored items)");
        _output.WriteLine($"");

        // Build lookup by position key
        var expectedByPosition = new Dictionary<string, List<Item>>();
        var convertedByPosition = new Dictionary<string, List<Item>>();

        for (int i = 0; i < expected.Count; i++)
        {
            var item = expected[i];
            var key = GetPositionKey(item);
            if (!expectedByPosition.ContainsKey(key))
                expectedByPosition[key] = [];
            expectedByPosition[key].Add(item);
        }

        for (int i = 0; i < converted.Count; i++)
        {
            var item = converted[i];
            var key = GetPositionKey(item);
            if (!convertedByPosition.ContainsKey(key))
                convertedByPosition[key] = [];
            convertedByPosition[key].Add(item);
        }

        // Find all unique positions
        var allPositions = expectedByPosition.Keys.Union(convertedByPosition.Keys).OrderBy(k => k).ToList();

        int matched = 0;
        int different = 0;
        int onlyInExpected = 0;
        int onlyInConverted = 0;

        foreach (var position in allPositions)
        {
            var expItems = expectedByPosition.GetValueOrDefault(position, []);
            var convItems = convertedByPosition.GetValueOrDefault(position, []);

            // Try to match items by code within position
            var expByCode = expItems.GroupBy(i => i.ItemCodeString).ToDictionary(g => g.Key, g => g.ToList());
            var convByCode = convItems.GroupBy(i => i.ItemCodeString).ToDictionary(g => g.Key, g => g.ToList());

            var allCodes = expByCode.Keys.Union(convByCode.Keys).ToList();

            foreach (var code in allCodes)
            {
                var expWithCode = expByCode.GetValueOrDefault(code, []);
                var convWithCode = convByCode.GetValueOrDefault(code, []);

                int pairs = Math.Min(expWithCode.Count, convWithCode.Count);

                for (int i = 0; i < pairs; i++)
                {
                    var differences = CompareItemProperties(expWithCode[i], convWithCode[i], position, code, ignoreStoredBodyLocation);
                    if (differences == 0)
                        matched++;
                    else
                        different++;
                }

                for (int i = pairs; i < expWithCode.Count; i++)
                {
                    _output.WriteLine($"  ONLY IN EXPECTED: {position} - {code}");
                    LogItemSummary(expWithCode[i], "    ");
                    onlyInExpected++;
                }

                for (int i = pairs; i < convWithCode.Count; i++)
                {
                    _output.WriteLine($"  ONLY IN CONVERTED: {position} - {code}");
                    LogItemSummary(convWithCode[i], "    ");
                    onlyInConverted++;
                }
            }
        }

        _output.WriteLine($"");
        _output.WriteLine($"=== ITEM SUMMARY ===");
        _output.WriteLine($"  Matched: {matched}");
        _output.WriteLine($"  Different: {different}");
        _output.WriteLine($"  Only in Expected: {onlyInExpected}");
        _output.WriteLine($"  Only in Converted: {onlyInConverted}");

        return different + onlyInExpected + onlyInConverted;
    }

    private static string GetPositionKey(Item item)
    {
        var pos = item.Position;
        if (pos.Mode == ItemMode.OnGround || pos.Mode == ItemMode.Dropping)
            return $"Ground({pos.GroundX},{pos.GroundY})";

        // For equipped items, use BodyLocation
        if (pos.Mode == ItemMode.Equipped)
            return $"Equipped/{pos.BodyLocation}";

        // For stored/socketed items, ignore BodyLocation (not relevant, differs between versions)
        return $"{pos.Mode}/{pos.StorePage}({pos.InvX},{pos.InvY})";
    }

    private int CompareItemProperties(Item expected, Item converted, string position, string code, bool ignoreStoredBodyLocation = false)
    {
        var diffs = new List<string>();

        // Core item properties
        if (expected.Flags != converted.Flags)
            diffs.Add($"Flags: {expected.Flags} vs {converted.Flags}");
        if (expected.Version != converted.Version)
            diffs.Add($"Version: {expected.Version} vs {converted.Version}");
        if (expected.ItemCode != converted.ItemCode)
            diffs.Add($"ItemCode: {expected.ItemCode} ({expected.ItemCodeString}) vs {converted.ItemCode} ({converted.ItemCodeString})");
        if (expected.ItemSeed != converted.ItemSeed)
            diffs.Add($"ItemSeed: {expected.ItemSeed} vs {converted.ItemSeed}");
        if (expected.ItemLevel != converted.ItemLevel)
            diffs.Add($"ItemLevel: {expected.ItemLevel} vs {converted.ItemLevel}");
        if (expected.Quality != converted.Quality)
            diffs.Add($"Quality: {expected.Quality} vs {converted.Quality}");

        // Position (compare all fields)
        if (expected.Position.Mode != converted.Position.Mode)
            diffs.Add($"Position.Mode: {expected.Position.Mode} vs {converted.Position.Mode}");
        // Skip BodyLocation comparison for stored items if ignoring
        bool skipBodyLocation = ignoreStoredBodyLocation && expected.Position.Mode != ItemMode.Equipped;
        if (!skipBodyLocation && expected.Position.BodyLocation != converted.Position.BodyLocation)
            diffs.Add($"Position.BodyLocation: {expected.Position.BodyLocation} vs {converted.Position.BodyLocation}");
        if (expected.Position.IsOnGround || converted.Position.IsOnGround)
        {
            if (expected.Position.GroundX != converted.Position.GroundX)
                diffs.Add($"Position.GroundX: {expected.Position.GroundX} vs {converted.Position.GroundX}");
            if (expected.Position.GroundY != converted.Position.GroundY)
                diffs.Add($"Position.GroundY: {expected.Position.GroundY} vs {converted.Position.GroundY}");
        }
        if (expected.Position.Mode == ItemMode.Stored || converted.Position.Mode == ItemMode.Stored)
        {
            if (expected.Position.StorePage != converted.Position.StorePage)
                diffs.Add($"Position.StorePage: {expected.Position.StorePage} vs {converted.Position.StorePage}");
            if (expected.Position.InvX != converted.Position.InvX)
                diffs.Add($"Position.InvX: {expected.Position.InvX} vs {converted.Position.InvX}");
            if (expected.Position.InvY != converted.Position.InvY)
                diffs.Add($"Position.InvY: {expected.Position.InvY} vs {converted.Position.InvY}");
        }

        // Ear data
        if (expected.EarFileIndex != converted.EarFileIndex)
            diffs.Add($"EarFileIndex: {expected.EarFileIndex} vs {converted.EarFileIndex}");
        if (expected.EarLevel != converted.EarLevel)
            diffs.Add($"EarLevel: {expected.EarLevel} vs {converted.EarLevel}");
        if (expected.EarName != converted.EarName)
            diffs.Add($"EarName: '{expected.EarName}' vs '{converted.EarName}'");

        // Gold data
        if (expected.GoldAmount != converted.GoldAmount)
            diffs.Add($"GoldAmount: {expected.GoldAmount} vs {converted.GoldAmount}");
        if (expected.PlayerGold != converted.PlayerGold)
            diffs.Add($"PlayerGold: {expected.PlayerGold} vs {converted.PlayerGold}");

        // Quest data
        if (expected.QuestDifficulty != converted.QuestDifficulty)
            diffs.Add($"QuestDifficulty: {expected.QuestDifficulty} vs {converted.QuestDifficulty}");

        // Graphics and affixes
        if (expected.VariableGfxId != converted.VariableGfxId)
            diffs.Add($"VariableGfxId: {expected.VariableGfxId} vs {converted.VariableGfxId}");
        if (expected.AutoAffixId != converted.AutoAffixId)
            diffs.Add($"AutoAffixId: {expected.AutoAffixId} vs {converted.AutoAffixId}");

        // Quality data
        var qualityDiff = CompareQualityData(expected.QualityData, converted.QualityData);
        if (qualityDiff != null)
            diffs.Add(qualityDiff);

        // Runeword
        if (expected.RunewordId != converted.RunewordId)
            diffs.Add($"RunewordId: {expected.RunewordId} vs {converted.RunewordId}");

        // Personalization
        if (expected.PersonalizedName != converted.PersonalizedName)
            diffs.Add($"PersonalizedName: '{expected.PersonalizedName}' vs '{converted.PersonalizedName}'");

        // Realm data
        if (!CompareNullableArrays(expected.RealmData, converted.RealmData))
            diffs.Add($"RealmData: {FormatArray(expected.RealmData)} vs {FormatArray(converted.RealmData)}");

        // Armor/weapon properties
        if (expected.Defense != converted.Defense)
            diffs.Add($"Defense: {expected.Defense} vs {converted.Defense}");
        if (expected.MaxDurability != converted.MaxDurability)
            diffs.Add($"MaxDurability: {expected.MaxDurability} vs {converted.MaxDurability}");
        if (expected.Durability != converted.Durability)
            diffs.Add($"Durability: {expected.Durability} vs {converted.Durability}");
        if (expected.Quantity != converted.Quantity)
            diffs.Add($"Quantity: {expected.Quantity} vs {converted.Quantity}");

        // Set item
        if (expected.SetItemMask != converted.SetItemMask)
            diffs.Add($"SetItemMask: {expected.SetItemMask} vs {converted.SetItemMask}");

        // Stats
        var statsDiff = CompareStats(expected.Stats, converted.Stats);
        if (statsDiff != null)
            diffs.Add($"Stats: {statsDiff}");

        // Set bonus stats (compare each list)
        if (expected.SetBonusStats.Count != converted.SetBonusStats.Count)
        {
            diffs.Add($"SetBonusStats.Count: {expected.SetBonusStats.Count} vs {converted.SetBonusStats.Count}");
        }
        else
        {
            for (int i = 0; i < expected.SetBonusStats.Count; i++)
            {
                var setBonusDiff = CompareStats(expected.SetBonusStats[i], converted.SetBonusStats[i]);
                if (setBonusDiff != null)
                    diffs.Add($"SetBonusStats[{i}]: {setBonusDiff}");
            }
        }

        // Runeword stats
        if (expected.RunewordStats != null || converted.RunewordStats != null)
        {
            var rwStatsDiff = CompareStats(expected.RunewordStats ?? [], converted.RunewordStats ?? []);
            if (rwStatsDiff != null)
                diffs.Add($"RunewordStats: {rwStatsDiff}");
        }

        // Sockets - compare count and each socketed item recursively
        if (expected.Sockets.Count != converted.Sockets.Count)
        {
            diffs.Add($"Sockets.Count: {expected.Sockets.Count} vs {converted.Sockets.Count}");
        }
        else
        {
            for (int i = 0; i < expected.Sockets.Count; i++)
            {
                var expSocket = expected.Sockets[i];
                var convSocket = converted.Sockets[i];

                if (expSocket == null && convSocket == null)
                    continue;
                if (expSocket == null || convSocket == null)
                {
                    diffs.Add($"Sockets[{i}]: {(expSocket == null ? "<null>" : expSocket.ItemCodeString)} vs {(convSocket == null ? "<null>" : convSocket.ItemCodeString)}");
                    continue;
                }

                // Compare socketed items (simplified - just key properties)
                if (expSocket.ItemCode != convSocket.ItemCode)
                    diffs.Add($"Sockets[{i}].ItemCode: {expSocket.ItemCodeString} vs {convSocket.ItemCodeString}");
                if (expSocket.ItemLevel != convSocket.ItemLevel)
                    diffs.Add($"Sockets[{i}].ItemLevel: {expSocket.ItemLevel} vs {convSocket.ItemLevel}");
                var socketStatsDiff = CompareStats(expSocket.Stats, convSocket.Stats);
                if (socketStatsDiff != null)
                    diffs.Add($"Sockets[{i}].Stats: {socketStatsDiff}");
            }
        }

        if (diffs.Count > 0)
        {
            _output.WriteLine($"  DIFFERENT: {position} - {code}");
            foreach (var diff in diffs)
            {
                _output.WriteLine($"    {diff}");
            }
        }

        return diffs.Count;
    }

    private static bool CompareNullableArrays<T>(T[]? a, T[]? b)
    {
        if (a == null && b == null) return true;
        if (a == null || b == null) return false;
        return a.SequenceEqual(b);
    }

    private static string FormatArray<T>(T[]? arr)
    {
        if (arr == null) return "<null>";
        return $"[{string.Join(", ", arr)}]";
    }

    private static string? CompareQualityData(ItemQualityData? expected, ItemQualityData? converted)
    {
        if (expected == null && converted == null) return null;
        if (expected == null) return $"QualityData: <null> vs {converted?.GetType().Name}";
        if (converted == null) return $"QualityData: {expected.GetType().Name} vs <null>";

        if (expected.GetType() != converted.GetType())
            return $"QualityData type: {expected.GetType().Name} vs {converted.GetType().Name}";

        // Compare using reflection
        var type = expected.GetType();
        var diffs = new List<string>();

        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var expVal = prop.GetValue(expected);
            var convVal = prop.GetValue(converted);

            if (!Equals(expVal, convVal))
                diffs.Add($"{prop.Name}: {expVal} vs {convVal}");
        }

        if (diffs.Count == 0) return null;
        return $"QualityData: [{string.Join(", ", diffs)}]";
    }

    private static string? CompareStats(List<Stat> expected, List<Stat> converted)
    {
        if (expected.Count != converted.Count)
            return $"count {expected.Count} vs {converted.Count}";

        var diffs = new List<string>();
        var expLookup = expected.ToDictionary(s => (s.Id, s.Layer), s => s.Value);
        var convLookup = converted.ToDictionary(s => (s.Id, s.Layer), s => s.Value);

        foreach (var key in expLookup.Keys.Union(convLookup.Keys))
        {
            var expVal = expLookup.GetValueOrDefault(key, long.MinValue);
            var convVal = convLookup.GetValueOrDefault(key, long.MinValue);

            if (expVal != convVal)
            {
                if (expVal == long.MinValue)
                    diffs.Add($"+{key.Id}:{convVal}");
                else if (convVal == long.MinValue)
                    diffs.Add($"-{key.Id}:{expVal}");
                else
                    diffs.Add($"{key.Id}:{expVal}→{convVal}");
            }
        }

        if (diffs.Count == 0) return null;
        return string.Join(", ", diffs);
    }

    private void LogItemSummary(Item item, string indent)
    {
        _output.WriteLine($"{indent}Quality: {item.Quality}, Flags: {item.Flags}");
        _output.WriteLine($"{indent}Level: {item.ItemLevel}, Seed: {item.ItemSeed}");
        if (item.Stats.Count > 0)
            _output.WriteLine($"{indent}Stats: {string.Join(", ", item.Stats.Take(5).Select(s => $"{s.Id}={s.Value}"))}...");
    }

    #endregion
}
