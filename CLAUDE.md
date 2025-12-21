# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

D2SSharp is a C# library for reading and writing Diablo 2 save files (.d2s character saves and .d2i shared stash files). It supports both the original D2 LOD format (version 96) and the Diablo 2 Resurrected format (version 97+).

## Build Commands

```bash
# Build the solution
dotnet build D2SSharp.sln

# Run all tests
dotnet test

# Run a specific test
dotnet test --filter "FullyQualifiedName~RoundTripTests.RoundTrip_CompactItem_Gold"

# Run tests with verbose output
dotnet test --logger "console;verbosity=detailed"
```

## Architecture

### Core Components

- **D2Save** (`Model/D2Save.cs`): Root model for character save files. Contains all sections: Character, Quests, Waypoints, Skills, Items, Corpses, MercItems, IronGolem.

- **D2StashSave** (`Model/D2StashSave.cs`): Model for shared stash files. Contains a list of D2StashTab entries.

- **Item** (`Model/Item.cs`): Complete item model with all properties. Handles both compact save format (quest items, gold, gems, runes) and complete format (equipment with stats).

- **BitReader/BitWriter** (`IO/`): Low-level bit manipulation for reading/writing the binary format. Bits are read LSB-first within each byte.

### External Data System

The library uses embedded game data tables to parse items. For standard saves, no explicit external data is needed:

```csharp
// Read/write using built-in embedded data (versions 96, 97, 99)
var save = D2Save.Read(bytes);
int written = save.Write(buffer);
```

For modded games with custom items/stats:

```csharp
// Load from directory with version subdirectories (e.g., MyData/96/, MyData/99/)
var modData = new TxtFileExternalData(@"C:\path\to\MyData");

// Or load from a single directory for a specific version
var modData = new TxtFileExternalData(@"C:\path\to\MyData\99", version: 99);

// Use for reading/writing modded saves
var save = D2Save.Read(bytes, modData);
int written = save.Write(buffer, modData);
```

- **TxtFileExternalData.Default**: Shared default instance with embedded data for versions 96, 97, 99
- **IExternalData** (`Data/IExternalData.cs`): Interface for providing stat and item type information

The external data provides:
- `StatInfo`: Bit widths, save offsets, and value shifts for each stat ID
- `ItemTypeInfo`: Item classification (armor/weapon/gold/stackable/etc.)
- Item code to index mapping

### Save Version Handling

The library uses `saveVersion` to distinguish formats:
- **Version 96**: Original D2 LOD format (32-bit item codes, 7-bit strings, 10-bit item format)
- **Version 97+**: D2R format (Huffman-encoded item codes, 8-bit strings, compact 3-bit item format, 4-field realm data)

### Item Serialization

Items branch based on the `CompactSave` flag:
- **Compact items**: Minimal data (gold, gems, runes, quest items)
- **Complete items**: Full equipment with seed, level, quality, affixes, stats

Key bit-level encoding details:
- Stats use `SaveBits`, `SaveAdd`, and `ValShift` from ItemStatCost.txt
- Paired stats (cold/poison damage) have trailing values without their own ID
- Realm data size differs by version (96 bytes vs 128 bytes)

### Stat Value Encoding

When reading: `semantic_value = (raw_value - SaveAdd) << ValShift`
When writing: `raw_value = (semantic_value >> ValShift) + SaveAdd`

## Version Conversion

The library supports converting between 1.14 (version 96) and D2R (version 97+) formats via `D2Save.Write(buffer, targetVersion)`.

Key conversion logic in `D2Save.PrepareForVersion()`:

**1.14 → D2R:**
- `Character.Name` → `Character.Preview.Name` (D2R uses UTF-8 preview name)
- Populate `Preview.LeftHand/RightHand/Torso/Head` from equipped items
- `Preview.Transform` looked up from `Character.AppearanceTints[(int)Composits.*]`
- `Preview.Flags` = `ItemFlags.Targeting` for primary weapon only
- Zero `BodyLocation` for non-equipped items (D2R fails otherwise)

**D2R → 1.14:**
- `Character.Preview.Name` → `Character.Name`
- Zero all Preview items

**Note:** BodyLocation swaps between internal representation and visual:
- `BodyLocation.RightArm` (primary weapon slot) → `Preview.LeftHand` (left on screen)
- `BodyLocation.LeftArm` (offhand slot) → `Preview.RightHand` (right on screen)

## Mod Compatibility

- **TrailingData**: `D2Save.TrailingData` captures any bytes after the IronGolem section. These are preserved during round-trip for mod compatibility.
- **TxtFileExternalData**: Load mod-specific .txt files for custom items/stats by providing a directory with version subdirectories.
- Files with missing sections (e.g., Expansion flag set but no MercItems/IronGolem) will fail to parse.

## Section Magic Values

Each section defines a `Magic` constant used for validation. Useful for debugging hex dumps:

| Section | Magic | Hex (LE) |
|---------|-------|----------|
| D2Save header | 0xAA55AA55 | `55 AA 55 AA` |
| QuestSection | "Woo!" (0x216F6F57) | `57 6F 6F 21` |
| WaypointSection | "WS" (0x5357) | `57 53` |
| PlayerIntroSection | 0x7701 | `01 77` |
| PlayerStats | "gf" (0x6667) | `67 66` |
| SkillsSection | "if" (0x6669) | `69 66` |
| ItemsSection | "JM" (0x4D4A) | `4A 4D` |
| CorpseSection | "JM" (0x4D4A) | `4A 4D` |
| MercItemsSection | "jf" (0x666A) | `6A 66` |
| IronGolemSection | "kf" (0x666B) | `6B 66` |
| Item (v96 only) | "JM" (0x4D4A) | `4A 4D` |

## Testing

All tests use `TxtFileExternalData.Default` which provides embedded stat/item info for versions 96, 97, and 99. For modded saves, use a custom `TxtFileExternalData` instance loaded from mod-specific .txt files.

Round-trip tests verify that read -> write produces identical bytes.

### Test Resources

Resources are organized by save version:
- `Resources/96/` - D2 1.14 format saves (version 96)
- `Resources/97/` - D2R format saves (version 97)
- `Resources/99/` - D2R 1.5+ format saves (version 99)
- `Resources/Modded/` - Modded saves with custom .txt files in `Txt/99/`

### Running Specific Test Groups

```bash
# Conversion tests
dotnet test --filter "Conversion"

# All round-trip tests
dotnet test --filter "RoundTrip"
```
