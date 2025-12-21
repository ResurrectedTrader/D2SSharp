using D2SSharp.Data;
using D2SSharp.IO;

namespace D2SSharp.Model;

/// <summary>
/// A single Diablo 2 Resurrected shared stash tab.
/// </summary>
public partial class D2StashTab
{
    /// <summary>Size of the stash tab header</summary>
    public const uint HeaderSize = 64;

    /// <summary>Tab magic value: 0xAA55AA55</summary>
    public const uint Magic = 0xAA55AA55;

    /// <summary>Expected header value for D2R stash tabs.</summary>
    public const ulong Header = 0x6300000001L;

    /// <summary>Gold amount stored in the stash tab.</summary>
    public uint Gold { get; set; }

    /// <summary>Season number the stash belongs to (0 for non-seasonal).</summary>
    public ushort Season { get; set; }

    /// <summary>Reserved data/padding (44 bytes).</summary>
    public byte[] Reserved { get; set; } = new byte[44];

    /// <summary>Items stored in the stash tab.</summary>
    public ItemsSection Items { get; set; } = new();

    /// <summary>
    /// Reads a single stash tab from a BitReader.
    /// </summary>
    /// <param name="reader">The bit reader.</param>
    /// <param name="externalData">External game data for parsing items.</param>
    /// <param name="saveVersion">Save file version (97+ for D2R format).</param>
    /// <returns>The parsed stash tab.</returns>
    public static D2StashTab Read(ref BitReader reader, IExternalData externalData, uint saveVersion)
    {
        var tab = new D2StashTab();
        int startPosition = reader.BytePosition;  // Record start

        uint magic = reader.ReadUInt32();
        if (magic != Magic)
            throw new InvalidDataException($"Invalid stash tab magic: 0x{magic:X8}, expected 0x{Magic:X8}");

        ulong header = reader.ReadUInt64();
        if (header != Header)
            throw new InvalidDataException($"Invalid stash tab header: 0x{header:X16}, expected 0x{Header:X16}");

        tab.Gold = reader.ReadUInt32();
        ushort size = reader.ReadUInt16(); // Size field (not stored, used for validation)
        tab.Season = reader.ReadUInt16();
        reader.ReadBytes(tab.Reserved);
        tab.Items = ItemsSection.Read(ref reader, externalData, saveVersion);

        // Seek to the correct position for the next tab
        reader.SetBytePosition(startPosition + size);

        return tab;
    }

    /// <summary>
    /// Writes a stash tab to a BitWriter.
    /// </summary>
    /// <param name="writer">The bit writer.</param>
    /// <param name="externalData">External game data for writing items.</param>
    /// <param name="saveVersion">Save file version (97+ for D2R format).</param>
    public void Write(ref BitWriter writer, IExternalData externalData, uint saveVersion)
    {
        int startPosition = writer.BytesWritten;

        writer.WriteUInt32(Magic);
        writer.WriteUInt64(Header);
        writer.WriteUInt32(Gold);

        // Write placeholder for size, will update at end
        int sizeFieldPosition = writer.BitPosition;
        writer.WriteUInt16(0);
        writer.WriteUInt16(Season);
        writer.WriteBytes(Reserved);

        Items.Write(ref writer, externalData, saveVersion);

        // Calculate this tab's size and write it back
        int tabSize = writer.BytesWritten - startPosition;
        int currentPosition = writer.BitPosition;
        writer.SetBitPosition(sizeFieldPosition);
        writer.WriteUInt16((ushort)tabSize);
        writer.SetBitPosition(currentPosition);
    }
}
