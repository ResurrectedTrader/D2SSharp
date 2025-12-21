using D2SSharp.Data;
using D2SSharp.IO;

namespace D2SSharp.Model;

/// <summary>
/// Items section container - extends List&lt;Item&gt; for direct item access.
/// </summary>
public partial class ItemsSection : List<Item>
{
    /// <summary>Section magic: "JM" (0x4D4A)</summary>
    public const ushort Magic = 0x4D4A;

    /// <summary>
    /// Reads an items section from a BitReader.
    /// </summary>
    /// <param name="reader">The bit reader.</param>
    /// <param name="externalData">External game data.</param>
    /// <param name="saveVersion">Save file version (determines format: &gt;96 uses D2R format).</param>
    public static ItemsSection Read(ref BitReader reader, IExternalData externalData, uint saveVersion)
    {
        var section = new ItemsSection();

        // Verify magic "JM"
        byte j = reader.ReadByte();
        byte m = reader.ReadByte();

        if (j != 'J' || m != 'M')
            throw new InvalidDataException($"Invalid items section magic: {(char)j}{(char)m}");

        ushort itemCount = reader.ReadUInt16();

        for (int i = 0; i < itemCount; i++)
        {
            // Item.Read handles socketed items internally
            var item = Item.Read(ref reader, externalData, saveVersion);
            section.Add(item);
        }

        return section;
    }

    /// <summary>
    /// Writes an items section to a BitWriter.
    /// </summary>
    /// <param name="writer">The bit writer.</param>
    /// <param name="externalData">External game data.</param>
    /// <param name="saveVersion">Save file version (determines format: &gt;96 uses D2R format).</param>
    public void Write(ref BitWriter writer, IExternalData externalData, uint saveVersion)
    {
        // Write magic "JM"
        writer.WriteByte((byte)'J');
        writer.WriteByte((byte)'M');

        writer.WriteUInt16((ushort)Count);

        foreach (var item in this)
        {
            // Item.Write handles socketed items internally
            item.Write(ref writer, externalData, saveVersion);
        }
    }
}
