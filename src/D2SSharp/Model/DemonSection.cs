using D2SSharp.Data;
using D2SSharp.Enums;
using D2SSharp.IO;

namespace D2SSharp.Model;

/// <summary>
/// Demon persistence section ("lf" magic, v>=103).
/// Contains a 92-byte demon descriptor and a stat list in "gf" format
/// with 32-bit raw values (no SaveAdd/ValShift encoding).
/// </summary>
public partial class DemonSection
{
    /// <summary>Section magic: "lf" (0x666C)</summary>
    public const ushort Magic = 0x666C;

    /// <summary>Section version (expected to be 1).</summary>
    public ushort SectionVersion { get; set; } = 1;

    /// <summary>Whether a demon exists.</summary>
    public bool HasDemon { get; set; }

    /// <summary>Padding byte after HasDemon.</summary>
    public byte Padding { get; set; }

    /// <summary>Demon data (null if no demon).</summary>
    public DemonData? DemonData { get; set; }

    /// <summary>
    /// Tries to read a demon section from a BitReader.
    /// Returns null if the section is not present (no matching magic bytes).
    /// </summary>
    public static DemonSection? TryRead(ref BitReader reader, IExternalData externalData, uint saveVersion)
    {
        if (saveVersion < 103)
            return null;

        // Need at least 6 bytes for the header
        if (reader.BitsRemaining < 48)
            return null;

        // Peek at the next 4 bytes to check for section version + magic
        int savedPosition = reader.BitPosition;
        ushort version = reader.ReadUInt16();
        ushort magic = reader.ReadUInt16();

        if (magic != Magic || version != 1)
        {
            // Not a demon section, restore position
            reader.SetBitPosition(savedPosition);
            return null;
        }

        var section = new DemonSection
        {
            SectionVersion = version,
            HasDemon = reader.ReadByte() != 0,
            Padding = reader.ReadByte()
        };

        if (section.HasDemon)
        {
            section.DemonData = DemonData.Read(ref reader, externalData, saveVersion);
        }

        return section;
    }

    /// <summary>
    /// Writes a demon section to a BitWriter.
    /// </summary>
    public void Write(ref BitWriter writer, IExternalData externalData, uint saveVersion)
    {
        writer.WriteUInt16(SectionVersion);
        writer.WriteUInt16(Magic);
        writer.WriteByte((byte)(HasDemon ? 1 : 0));
        writer.WriteByte(Padding);

        if (HasDemon && DemonData != null)
        {
            DemonData.Write(ref writer, externalData, saveVersion);
        }
    }
}

/// <summary>
/// Data for a demon: a 92-byte descriptor struct followed by a
/// "gf"-format stat list with 32-bit raw values.
/// </summary>
/// <remarks>
/// Stat blob format (version >= 103):
/// Same as PlayerStats except values are always 32 bits (not CsvBits).
/// <code>
/// uint16 magic "gf" (0x6667)
/// bitstream: [9-bit statId] [CsvParam param] [32-bit value] ...
/// 9-bit terminator 0x1FF
/// padded to byte boundary
/// </code>
/// </remarks>
public partial class DemonData
{
    /// <summary>Demon type (Standard or SuperUnique).</summary>
    public DemonType DemonType { get; set; }

    /// <summary>Monster class row index (0-based).
    /// For <see cref="Enums.DemonType.Standard"/>: MonStats.txt row index.
    /// For <see cref="Enums.DemonType.SuperUnique"/>: SuperUniques.txt row index;
    /// the actual MonStats ID is derived from the SuperUniques record at runtime.
    /// Stored on wire as ClassId + 1 (1-based).</summary>
    public ushort ClassId { get; set; }

    /// <summary>Monster name seed.</summary>
    public ushort NameSeed { get; set; }

    /// <summary>Monster modifier flags.</summary>
    public ushort MonFlags { get; set; }

    /// <summary>Number of stats (in the pre-97 legacy format, not used).</summary>
    public ushort NumStats { get; set; }

    /// <summary>Unknown byte at offset 0x0C.</summary>
    public byte Unknown0C { get; set; }

    /// <summary>Unknown byte at offset 0x0D.</summary>
    public byte Unknown0D { get; set; }

    /// <summary>Unknown uint16 at offset 0x0E.</summary>
    public ushort Unknown0E { get; set; }

    /// <summary>Unknown 28 bytes at offset 0x10.</summary>
    public byte[] Unknown10 { get; set; } = new byte[28];

    /// <summary>Unknown uint32 at offset 0x2C.</summary>
    public uint Unknown2C { get; set; }

    /// <summary>Unknown uint32 at offset 0x30.</summary>
    public uint Unknown30 { get; set; }

    /// <summary>Unknown uint32 at offset 0x34.</summary>
    public uint Unknown34 { get; set; }

    /// <summary>Unknown uint32 at offset 0x38.</summary>
    public uint Unknown38 { get; set; }

    /// <summary>Unknown uint32 at offset 0x3C.</summary>
    public uint Unknown3C { get; set; }

    /// <summary>Components (16 bytes).</summary>
    public byte[] Components { get; set; } = new byte[16];

    /// <summary>Monster unique modifiers (10 bytes).</summary>
    public byte[] MonUMod { get; set; } = new byte[10];

    /// <summary>Unknown 2 bytes at offset 0x5A.</summary>
    public byte[] Unknown5A { get; set; } = new byte[2];

    /// <summary>Demon stats (32-bit raw values, no SaveAdd/ValShift transform).</summary>
    public List<Stat> Stats { get; set; } = [];

    /// <summary>
    /// Reads a demon from the bit stream: 92-byte struct + stat blob.
    /// </summary>
    public static DemonData Read(ref BitReader reader, IExternalData externalData, uint saveVersion)
    {
        var demon = new DemonData();

        // Read 92-byte struct field by field
        ushort statDataSize = reader.ReadUInt16();                    // 0x00
        demon.DemonType = (DemonType)reader.ReadUInt16();             // 0x02
        demon.ClassId = (ushort)(reader.ReadUInt16() - 1);            // 0x04 (wire is 1-based)
        demon.NameSeed = reader.ReadUInt16();                         // 0x06
        demon.MonFlags = reader.ReadUInt16();                         // 0x08 0x00 or 0x16 - minion
        demon.NumStats = reader.ReadUInt16();                         // 0x0A
        demon.Unknown0C = reader.ReadByte();                          // 0x0C
        demon.Unknown0D = reader.ReadByte();                          // 0x0D
        demon.Unknown0E = reader.ReadUInt16();                        // 0x0E Padding most likely
        reader.ReadBytes(demon.Unknown10);                            // 0x10 (28 bytes) Perhaps states, but usually 24 bytes.
        demon.Unknown2C = reader.ReadUInt32();                        // 0x2C
        demon.Unknown30 = reader.ReadUInt32();                        // 0x30
        demon.Unknown34 = reader.ReadUInt32();                        // 0x34
        demon.Unknown38 = reader.ReadUInt32();                        // 0x38
        demon.Unknown3C = reader.ReadUInt32();                        // 0x3C
        reader.ReadBytes(demon.Components);                           // 0x40 (16 bytes)
        reader.ReadBytes(demon.MonUMod);                              // 0x50 (10 bytes)
        reader.ReadBytes(demon.Unknown5A);                            // 0x5A (2 bytes)

        // Read stat blob
        if (statDataSize > 0)
        {
            Span<byte> statBlob = stackalloc byte[statDataSize];
            reader.ReadBytes(statBlob);
            demon.Stats = ReadDemonStats(statBlob, externalData, saveVersion);
        }

        return demon;
    }

    /// <summary>
    /// Writes a demon to the bit stream: 92-byte struct + stat blob.
    /// </summary>
    public void Write(ref BitWriter writer, IExternalData externalData, uint saveVersion)
    {
        // Serialize stats to temp buffer first to determine statDataSize
        Span<byte> statBuffer = stackalloc byte[16384];
        var statDataSize = WriteDemonStats(statBuffer, externalData, saveVersion);

        // Write 92-byte struct
        writer.WriteUInt16((ushort)statDataSize);                     // 0x00
        writer.WriteUInt16((ushort)DemonType);                        // 0x02
        writer.WriteUInt16((ushort)(ClassId + 1));                    // 0x04 (wire is 1-based)
        writer.WriteUInt16(NameSeed);                                 // 0x06
        writer.WriteUInt16(MonFlags);                                 // 0x08
        writer.WriteUInt16(NumStats);                                 // 0x0A
        writer.WriteByte(Unknown0C);                                  // 0x0C
        writer.WriteByte(Unknown0D);                                  // 0x0D
        writer.WriteUInt16(Unknown0E);                                // 0x0E
        writer.WriteBytes(Unknown10);                                 // 0x10 (28 bytes)
        writer.WriteUInt32(Unknown2C);                                // 0x2C
        writer.WriteUInt32(Unknown30);                                // 0x30
        writer.WriteUInt32(Unknown34);                                // 0x34
        writer.WriteUInt32(Unknown38);                                // 0x38
        writer.WriteUInt32(Unknown3C);                                // 0x3C
        writer.WriteBytes(Components);                                // 0x40 (16 bytes)
        writer.WriteBytes(MonUMod);                                   // 0x50 (10 bytes)
        writer.WriteBytes(Unknown5A);                                 // 0x5A (2 bytes)

        // Write stat blob
        if (statDataSize > 0)
        {
            writer.WriteBytes(statBuffer[..statDataSize]);
        }
    }

    /// <summary>
    /// Parses demon stats from a "gf"-format blob with 32-bit raw values.
    /// </summary>
    private static List<Stat> ReadDemonStats(ReadOnlySpan<byte> statBlob, IExternalData externalData, uint saveVersion)
    {
        var stats = new List<Stat>();
        var statReader = new BitReader(statBlob);

        // Verify "gf" magic
        ushort magic = statReader.ReadUInt16();
        if (magic != PlayerStats.Magic)
            throw new InvalidDataException($"Invalid demon stat magic: 0x{magic:X4}, expected 0x{PlayerStats.Magic:X4}");

        // Read stats until terminator
        while (true)
        {
            StatId statId = (StatId)statReader.ReadBits(9);

            if (statId == StatId.Terminator)
                break;

            var statInfo = externalData.GetStatInfo(statId, saveVersion);

            // Demon stats use the "gf" (player stat) format, so CsvParam is the
            // correct param bit width here (not SaveParamBits which is for item stats).
            int layer = 0;
            if (statInfo.CsvParam > 0)
            {
                layer = statReader.ReadSignedBits(statInfo.CsvParam);
            }

            // Demon stats always use 32-bit raw values
            long value = statReader.ReadBits(32);

            stats.Add(new Stat { Id = statId, Layer = layer, Value = value });
        }

        return stats;
    }

    /// <summary>
    /// Serializes demon stats into a "gf"-format blob with 32-bit raw values.
    /// Returns the number of bytes written.
    /// </summary>
    private int WriteDemonStats(Span<byte> buffer, IExternalData externalData, uint saveVersion)
    {
        var statWriter = new BitWriter(buffer);

        // Write "gf" magic
        statWriter.WriteUInt16(PlayerStats.Magic);

        // Write each stat
        foreach (var stat in Stats)
        {
            var statInfo = externalData.GetStatInfo(stat.Id, saveVersion);

            statWriter.WriteBits((uint)stat.Id, 9);

            if (statInfo.CsvParam > 0)
            {
                statWriter.WriteBits((uint)stat.Layer, statInfo.CsvParam);
            }

            // Demon stats always use 32-bit raw values
            statWriter.WriteBits(checked((uint)stat.Value), 32);
        }

        // Write terminator
        statWriter.WriteBits((uint)StatId.Terminator, 9);

        // Align to byte boundary
        statWriter.AlignToByte();

        return statWriter.BytesWritten;
    }
}
