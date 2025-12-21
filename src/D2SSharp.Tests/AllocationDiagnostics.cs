using D2SSharp.Model;
using Xunit;
using Xunit.Abstractions;

namespace D2SSharp.Tests;

/// <summary>
/// Diagnostics to identify allocation sources.
/// </summary>
public class AllocationDiagnostics
{
    private readonly ITestOutputHelper _output;

    public AllocationDiagnostics(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void AnalyzeDeserializationAllocations()
    {
        // Load test file
        string path = Path.Combine("Resources", "99", "Roka.d2s");
        byte[] fileBytes = File.ReadAllBytes(path);

        // Warm up
        _ = D2Save.Read(fileBytes);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Measure total allocation
        long before = GC.GetAllocatedBytesForCurrentThread();
        var save = D2Save.Read(fileBytes);
        long after = GC.GetAllocatedBytesForCurrentThread();
        long totalBytes = after - before;

        _output.WriteLine($"=== ALLOCATION ANALYSIS ===");
        _output.WriteLine($"Total allocated: {totalBytes:N0} bytes ({totalBytes / 1024.0:N1} KB)");
        _output.WriteLine("");

        // Count objects
        int itemCount = CountItemsRecursive(save.Items);
        int corpseItemCount = save.Corpses.Sum(c => CountItemsRecursive(c.Items));
        int mercItemCount = CountItemsRecursive(save.MercItems?.Items);
        int golemItemCount = save.IronGolem?.GolemItem != null ? CountItemsRecursive([save.IronGolem.GolemItem]) : 0;
        int totalItems = itemCount + corpseItemCount + mercItemCount + golemItemCount;

        int totalStats = save.Items.Sum(CountStatsRecursive);
        int playerStats = save.Stats.Count;

        _output.WriteLine($"=== OBJECT COUNTS ===");
        _output.WriteLine($"Player items: {itemCount}");
        _output.WriteLine($"Corpse items: {corpseItemCount}");
        _output.WriteLine($"Merc items: {mercItemCount}");
        _output.WriteLine($"Golem items: {golemItemCount}");
        _output.WriteLine($"Total items: {totalItems}");
        _output.WriteLine($"Total item stats: {totalStats}");
        _output.WriteLine($"Player stats: {playerStats}");
        _output.WriteLine("");

        // Estimate per-object costs
        _output.WriteLine($"=== ESTIMATED COSTS ===");
        _output.WriteLine($"Bytes per item (avg): {(totalItems > 0 ? totalBytes / totalItems : 0):N0}");
        _output.WriteLine("");

        // Measure individual object allocations
        _output.WriteLine($"=== INDIVIDUAL OBJECT SIZES ===");

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        before = GC.GetAllocatedBytesForCurrentThread();
        var item1 = new Item();
        after = GC.GetAllocatedBytesForCurrentThread();
        _output.WriteLine($"Empty Item: {after - before} bytes");

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        before = GC.GetAllocatedBytesForCurrentThread();
        var item2 = new Item();
        _ = item2.Stats; // Force lazy init
        after = GC.GetAllocatedBytesForCurrentThread();
        _output.WriteLine($"Item + Stats list init: {after - before} bytes");

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        before = GC.GetAllocatedBytesForCurrentThread();
        var item3 = new Item();
        _ = item3.Stats;
        _ = item3.Sockets;
        _ = item3.SetBonusStats;
        after = GC.GetAllocatedBytesForCurrentThread();
        _output.WriteLine($"Item + all lists init: {after - before} bytes");

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        before = GC.GetAllocatedBytesForCurrentThread();
        var list1 = new List<Stat>();
        after = GC.GetAllocatedBytesForCurrentThread();
        _output.WriteLine($"Empty List<Stat>: {after - before} bytes");

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        before = GC.GetAllocatedBytesForCurrentThread();
        var list2 = new List<Stat>(10);
        after = GC.GetAllocatedBytesForCurrentThread();
        _output.WriteLine($"List<Stat> capacity 10: {after - before} bytes");

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        before = GC.GetAllocatedBytesForCurrentThread();
        var list3 = new List<Item?>();
        after = GC.GetAllocatedBytesForCurrentThread();
        _output.WriteLine($"Empty List<Item?>: {after - before} bytes");

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        before = GC.GetAllocatedBytesForCurrentThread();
        var qd = new RareCraftQualityData();
        after = GC.GetAllocatedBytesForCurrentThread();
        _output.WriteLine($"RareCraftQualityData: {after - before} bytes");

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        before = GC.GetAllocatedBytesForCurrentThread();
        var qd2 = new SetUniqueQualityData();
        after = GC.GetAllocatedBytesForCurrentThread();
        _output.WriteLine($"SetUniqueQualityData: {after - before} bytes");

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        before = GC.GetAllocatedBytesForCurrentThread();
        var str = new string('X', 20);
        after = GC.GetAllocatedBytesForCurrentThread();
        _output.WriteLine($"String (20 chars): {after - before} bytes (str.Length={str.Length})");

        _output.WriteLine("");
        _output.WriteLine($"=== ITEM BREAKDOWN ===");

        // Analyze what's in each item
        int itemsWithStats = save.Items.Count(i => i.Stats.Count > 0);
        int itemsWithSockets = save.Items.Count(i => i.Sockets.Count > 0);
        int itemsWithSetBonus = save.Items.Count(i => i.SetBonusStats.Count > 0);
        int itemsWithRunewordStats = save.Items.Count(i => i.RunewordStats != null);
        int itemsWithQualityData = save.Items.Count(i => i.QualityData != null);
        int itemsWithPersonalization = save.Items.Count(i => !string.IsNullOrEmpty(i.PersonalizedName));
        int itemsWithRealmData = save.Items.Count(i => i.RealmData != null);

        _output.WriteLine($"Items with stats: {itemsWithStats}/{save.Items.Count}");
        _output.WriteLine($"Items with sockets: {itemsWithSockets}/{save.Items.Count}");
        _output.WriteLine($"Items with set bonus: {itemsWithSetBonus}/{save.Items.Count}");
        _output.WriteLine($"Items with runeword stats: {itemsWithRunewordStats}/{save.Items.Count}");
        _output.WriteLine($"Items with quality data: {itemsWithQualityData}/{save.Items.Count}");
        _output.WriteLine($"Items with personalization: {itemsWithPersonalization}/{save.Items.Count}");
        _output.WriteLine($"Items with realm data: {itemsWithRealmData}/{save.Items.Count}");

        // Quality data breakdown
        _output.WriteLine("");
        _output.WriteLine($"=== QUALITY DATA TYPES ===");
        var qualityGroups = save.Items
            .Where(i => i.QualityData != null)
            .GroupBy(i => i.QualityData!.GetType().Name)
            .OrderByDescending(g => g.Count());
        foreach (var group in qualityGroups)
        {
            _output.WriteLine($"{group.Key}: {group.Count()}");
        }
    }

    private static int CountItemsRecursive(IEnumerable<Item?>? items)
    {
        if (items == null) return 0;
        int count = 0;
        foreach (var item in items)
        {
            if (item == null) continue;
            count++;
            count += CountItemsRecursive(item.Sockets);
        }
        return count;
    }

    private static int CountStatsRecursive(Item item)
    {
        int count = item.Stats.Count;
        count += item.SetBonusStats.Sum(l => l.Count);
        count += item.RunewordStats?.Count ?? 0;
        foreach (var socket in item.Sockets)
        {
            if (socket != null)
                count += CountStatsRecursive(socket);
        }
        return count;
    }
}
