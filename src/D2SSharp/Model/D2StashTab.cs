using D2SSharp.Data;
using D2SSharp.Enums;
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

    /// <summary>Stash format.</summary>
    public uint StashFormat { get; set; }

    /// <summary>Item format in the stash.</summary>
    public uint ItemFormat { get; set; }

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
    /// <returns>The parsed stash tab.</returns>
    public static D2StashTab Read(ref BitReader reader, IExternalData externalData)
    {
        var tab = new D2StashTab();
        int startPosition = reader.BytePosition;  // Record start

        uint magic = reader.ReadUInt32();
        if (magic != Magic)
            throw new InvalidDataException($"Invalid stash tab magic: 0x{magic:X8}, expected 0x{Magic:X8}");

        tab.StashFormat = reader.ReadUInt32();
        tab.ItemFormat = reader.ReadUInt32();
        tab.Gold = reader.ReadUInt32();
        ushort size = reader.ReadUInt16(); // Size field (not stored, used for validation)
        tab.Season = reader.ReadUInt16();
        reader.ReadBytes(tab.Reserved);
        tab.Items = ItemsSection.Read(ref reader, externalData, tab.ItemFormat);

        // Seek to the correct position for the next tab
        reader.SetBytePosition(startPosition + size);

        return tab;
    }

    /// <summary>
    /// Writes a stash tab to a BitWriter.
    /// </summary>
    /// <param name="writer">The bit writer.</param>
    /// <param name="externalData">External game data for writing items.</param>
    /// <param name="targetVersion">Optional target version for format conversion. If null, uses current Version.</param>
    public void Write(ref BitWriter writer, IExternalData externalData, uint? targetVersion = null)
    {
        uint writeVersion = targetVersion ?? ItemFormat;

        // Prepare for version conversion if needed (mutates data for new format)
        PrepareForVersion(ItemFormat, writeVersion);

        // Update Version permanently (data is now in the new format)
        ItemFormat = writeVersion;

        int startPosition = writer.BytesWritten;

        writer.WriteUInt32(Magic);
        writer.WriteUInt32(StashFormat);
        writer.WriteUInt32(ItemFormat);
        writer.WriteUInt32(Gold);

        // Write placeholder for size, will update at end
        int sizeFieldPosition = writer.BitPosition;
        writer.WriteUInt16(0);
        writer.WriteUInt16(Season);
        writer.WriteBytes(Reserved);

        Items.Write(ref writer, externalData, writeVersion);

        // Calculate this tab's size and write it back
        int tabSize = writer.BytesWritten - startPosition;
        int currentPosition = writer.BitPosition;
        writer.SetBitPosition(sizeFieldPosition);
        writer.WriteUInt16((ushort)tabSize);
        writer.SetBitPosition(currentPosition);
    }

    /// <summary>
    /// Prepares the save data for writing to a specific version format.
    /// Handles conversion between 1.14 (version 96) and D2R (version 97+) formats.
    /// </summary>
    private void PrepareForVersion(uint sourceVersion, uint targetVersion)
    {
        bool sourceIsD2R = sourceVersion > 96;
        bool targetIsD2R = targetVersion > 96;

        // Only convert if source and target formats differ
        if (!sourceIsD2R && targetIsD2R)
            Convert114ToD2R();
    }

    /// <summary>
    /// Converts save data from 1.14 format to D2R format.
    /// </summary>
    private void Convert114ToD2R()
    {
        // 3. Zero BodyLocation for stored items (D2R fails otherwise)
        foreach (var item in Items)
        {
            if (item.Position.Mode != ItemMode.Equipped)
                item.Position.BodyLocation = BodyLocation.None;
        }
    }
}
