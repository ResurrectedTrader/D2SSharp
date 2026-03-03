namespace D2SSharp.Model;

/// <summary>
/// Identifies a game account and character pair.
/// Stored as two little-endian uint32 values on wire.
/// Note: the field order (which uint32 is account vs character) may be swapped.
/// </summary>
/// <param name="GameAccountId">32-bit game account ID.</param>
/// <param name="CharacterId">32-bit character ID.</param>
public readonly record struct CharacterIdentity(uint GameAccountId, uint CharacterId);
