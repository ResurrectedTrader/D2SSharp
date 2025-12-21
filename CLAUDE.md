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

The library requires game data tables to parse items correctly:

- **IExternalData** (`Data/IExternalData.cs`): Interface for providing stat and item type information.
- **TxtFileExternalData**: Loads from D2 .txt data files. Uses embedded data by default, or can load from a directory.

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

The library supports converting between 1.14 (version 96) and D2R (version 97+) formats via `D2Save.Write(buffer, externalData, targetVersion)`.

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
- **TxtFileExternalData**: Load mod-specific .txt files for custom items/stats.
- Files with missing sections (e.g., Expansion flag set but no MercItems/IronGolem) will fail to parse.

## Section Magic Values

Useful for debugging hex dumps:

| Section | Magic | Hex (LE) |
|---------|-------|----------|
| D2Save header | 0xAA55AA55 | `55 AA 55 AA` |
| QuestSection | "Woo!" | `57 6F 6F 21` |
| WaypointSection | "WS" | `57 53` |
| PlayerIntroSection | 0x7701 | `01 77` |
| PlayerStats | "gf" | `67 66` |
| SkillsSection | "if" | `69 66` |
| ItemsSection | "JM" | `4A 4D` |
| CorpseSection | "JM" | `4A 4D` |
| MercItemsSection | "jf" | `6A 66` |
| IronGolemSection | "kf" | `6B 66` |

## Testing

Tests use `MockExternalData` which provides hardcoded stat/item info for common test cases. For full integration testing, use `TxtFileExternalData` with real game data.

Round-trip tests verify that read -> write produces identical bytes.

### Test Resources

- `Resources/D2R/Normal/` - D2R format saves and stash files
- `Resources/D2R/1.14/` - D2 1.14 format saves with .txt files for conversion testing
- `Resources/D2R/1.15/` - D2R 1.15 format saves with .txt files
- `Resources/D2R/Modded/` - Modded saves with custom .txt files

### Running Specific Test Groups

```bash
# Conversion tests
dotnet test --filter "Conversion"

# All round-trip tests
dotnet test --filter "RoundTrip"
```
