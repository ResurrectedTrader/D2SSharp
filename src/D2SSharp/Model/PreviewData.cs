using D2SSharp.IO;

namespace D2SSharp.Model;

/// <summary>
/// Represents the preview data section of a D2S save file.
/// This data is used by the game to display character information in the character selection screen
/// without needing to fully parse the save file.
/// </summary>
public partial class PreviewData
{
    /// <summary>Save timestamp for expansion (Lord of Destruction) mode, stored as Windows FILETIME.</summary>
    public ulong ExpansionSaveTime { get; set; }

    /// <summary>Save timestamp for classic mode, stored as Windows FILETIME.</summary>
    public ulong ClassicSaveTime { get; set; }

    /// <summary>Guild emblem background color index. One byte but padded to 4 bytes.</summary>
    public uint GuildEmblemColor { get; set; }

    /// <summary>Total experience points in expansion mode.</summary>
    public uint ExpansionExperience { get; set; }

    /// <summary>Total experience points in classic mode.</summary>
    public uint ClassicExperience { get; set; }

    /// <summary>Preview data for the item equipped in the left hand slot.</summary>
    public PreviewItem LeftHand { get; set; } = new();

    /// <summary>Preview data for the item equipped in the right hand slot.</summary>
    public PreviewItem RightHand { get; set; } = new();

    /// <summary>Preview data for the item equipped in the torso slot.</summary>
    public PreviewItem Torso { get; set; } = new();

    /// <summary>Preview data for the item equipped in the head slot.</summary>
    public PreviewItem Head { get; set; } = new();

    /// <summary>Character name, fixed at 64 bytes with null padding.</summary>
    public string Name { get; set; } = "";

    /// <summary>Unknown field, purpose not yet determined.</summary>
    public uint Unk1 { get; set; }

    /// <summary>
    /// Reads a player Preview data section from a BitReader.
    /// </summary>
    public static PreviewData Read(ref BitReader reader)
    {
        return new PreviewData
        {
            ExpansionSaveTime = reader.ReadUInt64(),
            ClassicSaveTime = reader.ReadUInt64(),
            GuildEmblemColor = reader.ReadUInt32(),
            ExpansionExperience = reader.ReadUInt32(),
            ClassicExperience = reader.ReadUInt32(),
            LeftHand = PreviewItem.Read(ref reader),
            RightHand = PreviewItem.Read(ref reader),
            Torso = PreviewItem.Read(ref reader),
            Head = PreviewItem.Read(ref reader),
            Name = reader.ReadFixedString(64),
            Unk1 = reader.ReadUInt32(),
        };
    }

    public void Write(ref BitWriter writer)
    {
        writer.WriteUInt64(ExpansionSaveTime);
        writer.WriteUInt64(ClassicSaveTime);
        writer.WriteUInt32(GuildEmblemColor);
        writer.WriteUInt32(ExpansionExperience);
        writer.WriteUInt32(ClassicExperience);
        LeftHand.Write(ref writer);
        RightHand.Write(ref writer);
        Torso.Write(ref writer);
        Head.Write(ref writer);
        writer.WriteFixedString(Name, 64);
        writer.WriteUInt32(Unk1);
    }
}
