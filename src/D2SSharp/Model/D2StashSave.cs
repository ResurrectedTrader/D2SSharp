using D2SSharp.Data;
using D2SSharp.IO;

namespace D2SSharp.Model;

/// <summary>
/// Diablo 2 Resurrected shared stash save file - extends List&lt;D2StashTab&gt; for direct tab access.
/// </summary>
public partial class D2StashSave : List<D2StashTab>
{
    /// <summary>
    /// Reads all stash tabs from a BitReader.
    /// </summary>
    /// <param name="reader">The bit reader.</param>
    /// <param name="externalData">External game data for parsing items.</param>
    /// <param name="saveVersion">Save file version (97+ for D2R format).</param>
    /// <returns>The parsed stash save containing all tabs.</returns>
    public static D2StashSave Read(ref BitReader reader, IExternalData externalData, uint saveVersion)
    {
        var save = new D2StashSave();

        while (reader.BitsRemaining > D2StashTab.HeaderSize * 8)
        {
            save.Add(D2StashTab.Read(ref reader, externalData, saveVersion));
        }

        return save;
    }

    /// <summary>
    /// Reads all stash tabs from a byte span.
    /// </summary>
    /// <param name="data">The stash file data.</param>
    /// <param name="externalData">External game data for parsing items.</param>
    /// <param name="saveVersion">Save file version (97+ for D2R format).</param>
    /// <returns>The parsed stash save containing all tabs.</returns>
    public static D2StashSave Read(ReadOnlySpan<byte> data, IExternalData externalData, uint saveVersion)
    {
        var reader = new BitReader(data);
        return Read(ref reader, externalData, saveVersion);
    }

    /// <summary>
    /// Writes all stash tabs to a BitWriter.
    /// </summary>
    /// <param name="writer">The bit writer.</param>
    /// <param name="externalData">External game data for writing items.</param>
    /// <param name="saveVersion">Save file version (97+ for D2R format).</param>
    public void Write(ref BitWriter writer, IExternalData externalData, uint saveVersion)
    {
        foreach (var tab in this)
        {
            tab.Write(ref writer, externalData, saveVersion);
        }
    }
}
