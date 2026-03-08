namespace D2SSharp.Model;

/// <summary>
/// Identifies a game account and character pair.
/// Stored as two little-endian uint32 values on wire.
/// Note: the field order (which uint32 is account vs character) may be swapped.
/// </summary>
public record struct CharacterIdentity
{
    /// <summary>32-bit game account ID.</summary>
    public uint GameAccountId { get; set; }

    /// <summary>32-bit character ID.</summary>
    public uint CharacterId { get; set; }
}
