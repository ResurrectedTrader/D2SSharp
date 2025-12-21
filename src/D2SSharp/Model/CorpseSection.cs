using D2SSharp.Data;
using D2SSharp.IO;

namespace D2SSharp.Model;

/// <summary>
/// Corpse section (contains items on dead player's corpses).
/// C++ supports multiple corpses (D2_NUM_CORPSES), though typically only 0 or 1 exist.
/// </summary>
public partial class CorpseSection
{
    /// <summary>Section magic: "JM" (0x4D4A)</summary>
    public const ushort Magic = 0x4D4A;

    /// <summary>List of corpses (C++ supports multiple via D2_NUM_CORPSES).</summary>
    public List<Corpse> Corpses { get; set; } = [];

    /// <summary>
    /// Reads a corpse section from a BitReader.
    /// </summary>
    /// <param name="reader">The bit reader.</param>
    /// <param name="externalData">External game data.</param>
    /// <param name="saveVersion">Save file version (determines format: &gt;96 uses D2R format).</param>
    public static CorpseSection Read(ref BitReader reader, IExternalData externalData, uint saveVersion)
    {
        var section = new CorpseSection();

        // Verify magic "JM"
        byte j = reader.ReadByte();
        byte m = reader.ReadByte();

        if (j != 'J' || m != 'M')
            throw new InvalidDataException($"Invalid corpse section magic: {(char)j}{(char)m}");

        ushort corpseCount = reader.ReadUInt16();

        for (int i = 0; i < corpseCount; i++)
        {
            section.Corpses.Add(Corpse.Read(ref reader, externalData, saveVersion));
        }

        return section;
    }

    /// <summary>
    /// Writes a corpse section to a BitWriter.
    /// </summary>
    /// <param name="writer">The bit writer.</param>
    /// <param name="externalData">External game data.</param>
    /// <param name="saveVersion">Save file version (determines format: &gt;96 uses D2R format).</param>
    public void Write(ref BitWriter writer, IExternalData externalData, uint saveVersion)
    {
        // Write magic "JM"
        writer.WriteByte((byte)'J');
        writer.WriteByte((byte)'M');

        writer.WriteUInt16((ushort)Corpses.Count);

        foreach (var corpse in Corpses)
        {
            corpse.Write(ref writer, externalData, saveVersion);
        }
    }
}

/// <summary>
/// A player corpse with position and items.
/// </summary>
public partial class Corpse
{
    /// <summary>Unknown/corpse ID.</summary>
    public uint Unknown { get; set; }

    /// <summary>Corpse X position.</summary>
    public uint X { get; set; }

    /// <summary>Corpse Y position.</summary>
    public uint Y { get; set; }

    /// <summary>Items on the corpse.</summary>
    public ItemsSection Items { get; set; } = new();

    /// <summary>
    /// Reads a corpse from a BitReader.
    /// </summary>
    /// <param name="reader">The bit reader.</param>
    /// <param name="externalData">External game data.</param>
    /// <param name="saveVersion">Save file version (determines format: &gt;96 uses D2R format).</param>
    public static Corpse Read(ref BitReader reader, IExternalData externalData, uint saveVersion)
    {
        var corpse = new Corpse
        {
            Unknown = reader.ReadUInt32(),
            X = reader.ReadUInt32(),
            Y = reader.ReadUInt32(),
            Items = ItemsSection.Read(ref reader, externalData, saveVersion)
        };

        return corpse;
    }

    /// <summary>
    /// Writes a corpse to a BitWriter.
    /// </summary>
    /// <param name="writer">The bit writer.</param>
    /// <param name="externalData">External game data.</param>
    /// <param name="saveVersion">Save file version (determines format: &gt;96 uses D2R format).</param>
    public void Write(ref BitWriter writer, IExternalData externalData, uint saveVersion)
    {
        writer.WriteUInt32(Unknown);
        writer.WriteUInt32(X);
        writer.WriteUInt32(Y);
        Items.Write(ref writer, externalData, saveVersion);
    }
}
