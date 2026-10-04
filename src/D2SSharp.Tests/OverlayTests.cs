using System.Text;
using D2SSharp.Model;
using Xunit;

namespace D2SSharp.Tests;

/// <summary>
/// Tests that verify the overlay struct fields match the parsed model values.
/// </summary>
public class OverlayTests
{
    [Theory]
    [InlineData("Resources/96/Soska.d2s")]
    [InlineData("Resources/97/Amazon.d2s")]
    [InlineData("Resources/97/Assassin.d2s")]
    [InlineData("Resources/97/Barbarian.d2s")]
    [InlineData("Resources/97/DannyIsGreat.d2s")]
    [InlineData("Resources/97/Druid.d2s")]
    [InlineData("Resources/97/Necromancer.d2s")]
    [InlineData("Resources/97/Paladin.d2s")]
    [InlineData("Resources/97/Sorceress.d2s")]
    [InlineData("Resources/99/Roka.d2s")]
    [InlineData("Resources/99/Soska.d2s")]
    public void Overlay_MatchesParsedModel(string resourcePath)
    {
        var data = File.ReadAllBytes(resourcePath);
        var parsed = D2Save.Read(data);
        ref var overlay = ref D2SaveLayout.From(data);

        // Header
        Assert.Equal(parsed.Version, overlay.Header.Version);
        Assert.Equal(parsed.FileSize, overlay.Header.FileSize);
        Assert.Equal(parsed.Checksum, overlay.Header.Checksum);

        // Character basics (Name is version-aware on D2SaveLayout)
        var expectedName = parsed.Version > 97 ? parsed.Character.Preview.Name : parsed.Character.Name;
        Assert.Equal(expectedName, overlay.Name);
        Assert.Equal(parsed.Character.Class, overlay.Character.Class);
        Assert.Equal(parsed.Character.Level, overlay.Character.Level);
        Assert.Equal(parsed.Character.Flags, overlay.Character.Flags);
        Assert.Equal(parsed.Character.NumStats, overlay.Character.NumStats);
        Assert.Equal(parsed.Character.NumSkills, overlay.Character.NumSkills);
        Assert.Equal(parsed.Character.WeaponSwitch, overlay.Character.WeaponSwitch);
        Assert.Equal(parsed.Character.CreateTime, overlay.Character.CreateTime);
        Assert.Equal(parsed.Character.LastSaveTime, overlay.Character.LastSaveTime);
        Assert.Equal(parsed.Character.PlayTime, overlay.Character.PlayTime);
        Assert.Equal(parsed.Character.MapSeed, overlay.Character.MapSeed);

        // Character flag helpers (verify accessors match the raw flags)
        Assert.Equal(parsed.Character.Flags.HasFlag(Enums.CharacterFlags.Hardcore), overlay.Character.IsHardcore);
        Assert.Equal(parsed.Character.Flags.HasFlag(Enums.CharacterFlags.Dead), overlay.Character.IsDead);
        Assert.Equal(parsed.Character.Flags.HasFlag(Enums.CharacterFlags.Expansion), overlay.Character.IsExpansion);
        Assert.Equal(parsed.Character.Flags.HasFlag(Enums.CharacterFlags.Ladder), overlay.Character.IsLadder);
        // Also verify raw flags match
        Assert.Equal((uint)parsed.Character.Flags, (uint)overlay.Character.Flags);

        // Appearance
        Assert.True(parsed.Character.AppearanceGraphics.AsSpan().SequenceEqual(overlay.Character.AppearanceGraphics));
        Assert.True(parsed.Character.AppearanceTints.AsSpan().SequenceEqual(overlay.Character.AppearanceTints));
        Assert.True(parsed.Character.TownDifficulty.AsSpan().SequenceEqual(overlay.Character.TownDifficulty));

        // Merc data
        Assert.Equal(parsed.Character.MercData.Flags, overlay.Character.MercData.Flags);
        Assert.Equal(parsed.Character.MercData.Seed, overlay.Character.MercData.Seed);
        Assert.Equal(parsed.Character.MercData.NameIndex, overlay.Character.MercData.NameIndex);
        Assert.Equal(parsed.Character.MercData.HirelingId, overlay.Character.MercData.HirelingId);
        Assert.Equal(parsed.Character.MercData.Experience, overlay.Character.MercData.Experience);
        Assert.Equal(parsed.Character.MercData.IsDead, overlay.Character.MercData.IsDead);
        Assert.Equal(parsed.Character.MercData.HasMerc, overlay.Character.MercData.HasMerc);

        // Preview data
        Assert.Equal(parsed.Character.Preview.ExpansionSaveTime, overlay.Character.Preview.ExpansionSaveTime);
        Assert.Equal(parsed.Character.Preview.ClassicSaveTime, overlay.Character.Preview.ClassicSaveTime);
        Assert.Equal(parsed.Character.Preview.GuildEmblemColor, overlay.Character.Preview.GuildEmblemColor);
        Assert.Equal(parsed.Character.Preview.GameVersion, overlay.Character.Preview.GameVersion);
        Assert.Equal(parsed.Character.Preview.ExpansionExperience, overlay.Character.Preview.ExpansionExperience);
        Assert.Equal(parsed.Character.Preview.ClassicExperience, overlay.Character.Preview.ClassicExperience);
        Assert.Equal(parsed.Character.Preview.Reserved, overlay.Character.Preview.Reserved);

        // Preview items
        AssertPreviewItemEquals(parsed.Character.Preview.LeftHand, overlay.Character.Preview.LeftHand);
        AssertPreviewItemEquals(parsed.Character.Preview.RightHand, overlay.Character.Preview.RightHand);
        AssertPreviewItemEquals(parsed.Character.Preview.Torso, overlay.Character.Preview.Torso);
        AssertPreviewItemEquals(parsed.Character.Preview.Head, overlay.Character.Preview.Head);

        // Skill hotkeys
        for (int i = 0; i < 16; i++)
        {
            Assert.Equal(parsed.Character.SkillHotkeys[i].SkillId, overlay.Character.SkillHotkeys[i].SkillId);
            Assert.Equal(parsed.Character.SkillHotkeys[i].Side, overlay.Character.SkillHotkeys[i].Side);
            Assert.Equal(parsed.Character.SkillHotkeys[i].ItemIndex, overlay.Character.SkillHotkeys[i].ItemIndex);
        }

        // Left/Right skills
        Assert.Equal(parsed.Character.LeftSkill.SkillId, overlay.Character.LeftSkill.SkillId);
        Assert.Equal(parsed.Character.RightSkill.SkillId, overlay.Character.RightSkill.SkillId);
        Assert.Equal(parsed.Character.SwitchLeftSkill.SkillId, overlay.Character.SwitchLeftSkill.SkillId);
        Assert.Equal(parsed.Character.SwitchRightSkill.SkillId, overlay.Character.SwitchRightSkill.SkillId);

        // Quest section
        Assert.Equal(parsed.Quests.Version, overlay.Quests.Version);
        Assert.Equal(parsed.Quests.SectionSize, overlay.Quests.SectionSize);

        // Waypoint section
        Assert.Equal(parsed.Waypoints.Version, overlay.Waypoints.Version);
        Assert.Equal(parsed.Waypoints.SectionSize, overlay.Waypoints.SectionSize);

        // Check some waypoints match
        for (int wp = 0; wp < 39; wp++)
        {
            Assert.Equal(parsed.Waypoints.Normal.IsWaypointActive(wp), overlay.Waypoints.Normal.IsWaypointActive(wp));
            Assert.Equal(parsed.Waypoints.Nightmare.IsWaypointActive(wp), overlay.Waypoints.Nightmare.IsWaypointActive(wp));
            Assert.Equal(parsed.Waypoints.Hell.IsWaypointActive(wp), overlay.Waypoints.Hell.IsWaypointActive(wp));
        }

        // Player intro section
        Assert.Equal(parsed.PlayerIntro.SectionSize, overlay.PlayerIntro.SectionSize);
    }

    [Theory]
    [InlineData("Resources/96/Soska.d2s")]
    [InlineData("Resources/99/Soska.d2s")]
    public void Overlay_ModifyAndVerify(string resourcePath)
    {
        var data = File.ReadAllBytes(resourcePath);

        // Modify via overlay
        ref var overlay = ref D2SaveLayout.From(data);
        overlay.Character.MercData.Experience = 12345678;
        overlay.Character.MercData.HirelingId = 999;
        D2SaveLayout.UpdateChecksum(data);

        // Parse again and verify changes
        var modifiedParsed = D2Save.Read(data);
        Assert.Equal(12345678u, modifiedParsed.Character.MercData.Experience);
        Assert.Equal(999, modifiedParsed.Character.MercData.HirelingId);

        // Verify checksum is valid
        Assert.True(D2Save.VerifyChecksum(data));
    }

    [Theory]
    [InlineData("Resources/96/Soska.d2s")]
    [InlineData("Resources/97/Amazon.d2s")]
    [InlineData("Resources/99/Soska.d2s")]
    public void Overlay_NameProperty(string resourcePath)
    {
        var data = File.ReadAllBytes(resourcePath);

        ref var overlay = ref D2SaveLayout.From(data);
        var originalName = overlay.Name;
        Assert.False(string.IsNullOrEmpty(originalName));

        overlay.Name = "TestName";
        D2SaveLayout.UpdateChecksum(data);

        // Verify via Name property
        Assert.Equal("TestName", overlay.Name);

        // Verify parsed model agrees
        var parsed = D2Save.Read(data);
        if (overlay.Header.Version > 97)
            Assert.Equal("TestName", parsed.Character.Preview.Name);
        else
            Assert.Equal("TestName", parsed.Character.Name);
        Assert.True(D2Save.VerifyChecksum(data));
    }

    [Fact]
    public void Overlay_NameSetter_ImmediateReadback_UTF8()
    {
        var data = File.ReadAllBytes("Resources/99/Soska.d2s");
        ref var layout = ref D2SaveLayout.From(data);

        var newName = "Ahą闱";

        // Set the name
        layout.Name = newName;

        // Immediately read back - should show new value
        Assert.Equal(newName, layout.Name);

        // Also verify the underlying bytes changed
        var nameBytes = Encoding.UTF8.GetBytes(layout.Name);
        var expectedBytes = Encoding.UTF8.GetBytes(newName);
        Assert.Equal(expectedBytes, nameBytes);

        var save = D2Save.Read(data);
        var saveNameBytes = Encoding.UTF8.GetBytes(save.Character.Preview.Name);
        Assert.Equal(newName, save.Character.Preview.Name);
        Assert.Equal(expectedBytes, saveNameBytes);
    }

    [Fact]
    public void Overlay_NameSetter_ImmediateReadback_ASCII()
    {
        var data = File.ReadAllBytes("Resources/96/Soska.d2s");
        ref var layout = ref D2SaveLayout.From(data);

        var newName = "Ahą闱";

        // Set the name
        layout.Name = newName;

        // Immediately read back - should show new value
        Assert.NotEqual(newName, layout.Name);

        var expectedBytes = Encoding.UTF8.GetBytes(newName);

        var save = D2Save.Read(data);
        var saveNameBytes = Encoding.UTF8.GetBytes(save.Character.Name);
        Assert.NotEqual(newName, save.Character.Preview.Name);
        Assert.NotEqual(expectedBytes, saveNameBytes);
    }

    [Theory]
    [InlineData("Resources/97/Amazon.d2s")]
    public void Overlay_UnlockAllWaypointsAndVerify(string resourcePath)
    {
        var data = File.ReadAllBytes(resourcePath);

        ref var overlay = ref D2SaveLayout.From(data);
        overlay.Waypoints.UnlockAllWaypoints();
        D2SaveLayout.UpdateChecksum(data);

        var parsed = D2Save.Read(data);
        for (int wp = 0; wp < 39; wp++)
        {
            Assert.True(parsed.Waypoints.Normal.IsWaypointActive(wp), $"Normal waypoint {wp} should be active");
            Assert.True(parsed.Waypoints.Nightmare.IsWaypointActive(wp), $"Nightmare waypoint {wp} should be active");
            Assert.True(parsed.Waypoints.Hell.IsWaypointActive(wp), $"Hell waypoint {wp} should be active");
        }

        Assert.True(D2Save.VerifyChecksum(data));
    }

    [Theory]
    [InlineData("Resources/105/Soska.d2s")]
    [InlineData("Resources/105/Roka.d2s")]
    [InlineData("Resources/105/ChaosSC.d2s")]
    public void Overlay_V104_MatchesParsedModel(string resourcePath)
    {
        var data = File.ReadAllBytes(resourcePath);
        var parsed = D2Save.Read(data);
        ref var overlay = ref D2SaveLayoutV104.From(data);

        // Header
        Assert.Equal(parsed.Version, overlay.Header.Version);
        Assert.Equal(parsed.FileSize, overlay.Header.FileSize);
        Assert.Equal(parsed.Checksum, overlay.Header.Checksum);

        // Character basics
        Assert.Equal(parsed.Character.Preview.Name, overlay.Name);
        Assert.Equal(parsed.Character.Class, overlay.Character.Class);
        Assert.Equal(parsed.Character.Level, overlay.Character.Level);
        Assert.Equal(parsed.Character.Flags, overlay.Character.Flags);
        Assert.Equal(parsed.Character.NumStats, overlay.Character.NumStats);
        Assert.Equal(parsed.Character.NumSkills, overlay.Character.NumSkills);
        Assert.Equal(parsed.Character.WeaponSwitch, overlay.Character.WeaponSwitch);
        Assert.Equal(parsed.Character.CreateTime, overlay.Character.CreateTime);
        Assert.Equal(parsed.Character.LastSaveTime, overlay.Character.LastSaveTime);
        Assert.Equal(parsed.Character.PlayTime, overlay.Character.PlayTime);
        Assert.Equal(parsed.Character.MapSeed, overlay.Character.MapSeed);

        // Character flag helpers
        Assert.Equal(parsed.Character.Flags.HasFlag(Enums.CharacterFlags.Hardcore), overlay.Character.IsHardcore);
        Assert.Equal(parsed.Character.Flags.HasFlag(Enums.CharacterFlags.Dead), overlay.Character.IsDead);
        Assert.Equal(parsed.Character.Flags.HasFlag(Enums.CharacterFlags.Expansion), overlay.Character.IsExpansion);
        Assert.Equal(parsed.Character.Flags.HasFlag(Enums.CharacterFlags.Ladder), overlay.Character.IsLadder);
        Assert.Equal((uint)parsed.Character.Flags, (uint)overlay.Character.Flags);

        // Appearance
        Assert.True(parsed.Character.AppearanceGraphics.AsSpan().SequenceEqual(overlay.Character.AppearanceGraphics));
        Assert.True(parsed.Character.AppearanceTints.AsSpan().SequenceEqual(overlay.Character.AppearanceTints));
        Assert.True(parsed.Character.TownDifficulty.AsSpan().SequenceEqual(overlay.Character.TownDifficulty));

        // Merc data
        Assert.Equal(parsed.Character.MercData.Flags, overlay.Character.MercData.Flags);
        Assert.Equal(parsed.Character.MercData.Seed, overlay.Character.MercData.Seed);
        Assert.Equal(parsed.Character.MercData.NameIndex, overlay.Character.MercData.NameIndex);
        Assert.Equal(parsed.Character.MercData.HirelingId, overlay.Character.MercData.HirelingId);
        Assert.Equal(parsed.Character.MercData.Experience, overlay.Character.MercData.Experience);
        Assert.Equal(parsed.Character.MercData.IsDead, overlay.Character.MercData.IsDead);
        Assert.Equal(parsed.Character.MercData.HasMerc, overlay.Character.MercData.HasMerc);

        // Preview data - v104+ specific fields
        Assert.Equal(parsed.Character.Preview.Reserved, overlay.Character.Preview.Reserved);
        Assert.Equal((byte)parsed.Character.Preview.GuildEmblemColor, overlay.Character.Preview.GuildEmblemColor);
        Assert.Equal(parsed.Character.Preview.GameVersion, overlay.Character.Preview.GameVersion);
        Assert.Equal(parsed.Character.Preview.PreviewPadding, overlay.Character.Preview.PreviewPadding);

        // Save times (6 slots)
        for (int i = 0; i < 6; i++)
            Assert.Equal(parsed.Character.Preview.SaveTimes[i], overlay.Character.Preview.SaveTimes[i]);

        // Experiences (6 slots)
        for (int i = 0; i < 6; i++)
            Assert.Equal(parsed.Character.Preview.Experiences[i], overlay.Character.Preview.Experiences[i]);

        // Preview items
        AssertPreviewItemEquals(parsed.Character.Preview.LeftHand, overlay.Character.Preview.LeftHand);
        AssertPreviewItemEquals(parsed.Character.Preview.RightHand, overlay.Character.Preview.RightHand);
        AssertPreviewItemEquals(parsed.Character.Preview.Torso, overlay.Character.Preview.Torso);
        AssertPreviewItemEquals(parsed.Character.Preview.Head, overlay.Character.Preview.Head);

        // Skill hotkeys
        for (int i = 0; i < 16; i++)
        {
            Assert.Equal(parsed.Character.SkillHotkeys[i].SkillId, overlay.Character.SkillHotkeys[i].SkillId);
            Assert.Equal(parsed.Character.SkillHotkeys[i].Side, overlay.Character.SkillHotkeys[i].Side);
            Assert.Equal(parsed.Character.SkillHotkeys[i].ItemIndex, overlay.Character.SkillHotkeys[i].ItemIndex);
        }

        // Left/Right skills
        Assert.Equal(parsed.Character.LeftSkill.SkillId, overlay.Character.LeftSkill.SkillId);
        Assert.Equal(parsed.Character.RightSkill.SkillId, overlay.Character.RightSkill.SkillId);
        Assert.Equal(parsed.Character.SwitchLeftSkill.SkillId, overlay.Character.SwitchLeftSkill.SkillId);
        Assert.Equal(parsed.Character.SwitchRightSkill.SkillId, overlay.Character.SwitchRightSkill.SkillId);

        // Quest section
        Assert.Equal(parsed.Quests.Version, overlay.Quests.Version);
        Assert.Equal(parsed.Quests.SectionSize, overlay.Quests.SectionSize);

        // Waypoint section
        Assert.Equal(parsed.Waypoints.Version, overlay.Waypoints.Version);
        Assert.Equal(parsed.Waypoints.SectionSize, overlay.Waypoints.SectionSize);

        // Check waypoints match
        for (int wp = 0; wp < 39; wp++)
        {
            Assert.Equal(parsed.Waypoints.Normal.IsWaypointActive(wp), overlay.Waypoints.Normal.IsWaypointActive(wp));
            Assert.Equal(parsed.Waypoints.Nightmare.IsWaypointActive(wp), overlay.Waypoints.Nightmare.IsWaypointActive(wp));
            Assert.Equal(parsed.Waypoints.Hell.IsWaypointActive(wp), overlay.Waypoints.Hell.IsWaypointActive(wp));
        }

        // Player intro section
        Assert.Equal(parsed.PlayerIntro.SectionSize, overlay.PlayerIntro.SectionSize);
    }

    [Theory]
    [InlineData("Resources/105/Soska.d2s")]
    [InlineData("Resources/105/Roka.d2s")]
    public void Overlay_V104_ModifyAndVerify(string resourcePath)
    {
        var data = File.ReadAllBytes(resourcePath);

        // Modify via overlay
        ref var overlay = ref D2SaveLayoutV104.From(data);
        overlay.Character.MercData.Experience = 12345678;
        overlay.Character.MercData.HirelingId = 999;
        D2SaveLayoutV104.UpdateChecksum(data);

        // Parse again and verify changes
        var modifiedParsed = D2Save.Read(data);
        Assert.Equal(12345678u, modifiedParsed.Character.MercData.Experience);
        Assert.Equal(999, modifiedParsed.Character.MercData.HirelingId);

        // Verify checksum is valid
        Assert.True(D2Save.VerifyChecksum(data));
    }

    [Theory]
    [InlineData("Resources/105/Soska.d2s")]
    [InlineData("Resources/105/Roka.d2s")]
    public void Overlay_V104_NameProperty(string resourcePath)
    {
        var data = File.ReadAllBytes(resourcePath);

        ref var overlay = ref D2SaveLayoutV104.From(data);
        var originalName = overlay.Name;
        Assert.False(string.IsNullOrEmpty(originalName));

        overlay.Name = "TestName";
        D2SaveLayoutV104.UpdateChecksum(data);

        // Verify via Name property
        Assert.Equal("TestName", overlay.Name);

        // Verify parsed model agrees
        var parsed = D2Save.Read(data);
        Assert.Equal("TestName", parsed.Character.Preview.Name);
        Assert.True(D2Save.VerifyChecksum(data));
    }

    [Theory]
    [InlineData("Resources/105/Soska.d2s")]
    [InlineData("Resources/105/Roka.d2s")]
    public void Overlay_V104_NewFields(string resourcePath)
    {
        var data = File.ReadAllBytes(resourcePath);
        var parsed = D2Save.Read(data);
        ref var overlay = ref D2SaveLayoutV104.From(data);

        // GameVersion
        Assert.Equal(parsed.Character.Preview.GameVersion, overlay.Character.Preview.GameVersion);

        // SaveTimes[6]
        for (int i = 0; i < 6; i++)
            Assert.Equal(parsed.Character.Preview.SaveTimes[i], overlay.Character.Preview.SaveTimes[i]);

        // Experiences[6]
        for (int i = 0; i < 6; i++)
            Assert.Equal(parsed.Character.Preview.Experiences[i], overlay.Character.Preview.Experiences[i]);

        // Direct fixed buffer access matches legacy accessors
        Assert.Equal(parsed.Character.Preview.ExpansionSaveTime, overlay.Character.Preview.SaveTimes[0]);
        Assert.Equal(parsed.Character.Preview.ClassicSaveTime, overlay.Character.Preview.SaveTimes[1]);
        Assert.Equal(parsed.Character.Preview.ExpansionExperience, overlay.Character.Preview.Experiences[0]);
        Assert.Equal(parsed.Character.Preview.ClassicExperience, overlay.Character.Preview.Experiences[1]);
    }

    [Theory]
    [InlineData("Resources/105/Soska.d2s")]
    [InlineData("Resources/105/Roka.d2s")]
    [InlineData("Resources/105/ChaosSC.d2s")]
    public void Overlay_RejectsV104(string resourcePath)
    {
        var data = File.ReadAllBytes(resourcePath);
        Assert.Throws<InvalidDataException>(() => D2SaveLayout.From(data));
    }

    [Theory]
    [InlineData("Resources/105/Soska.d2s")]
    [InlineData("Resources/105/Roka.d2s")]
    public void Overlay_V104_UnlockAllWaypointsAndVerify(string resourcePath)
    {
        var data = File.ReadAllBytes(resourcePath);

        ref var overlay = ref D2SaveLayoutV104.From(data);
        overlay.Waypoints.UnlockAllWaypoints();
        D2SaveLayoutV104.UpdateChecksum(data);

        var parsed = D2Save.Read(data);
        for (int wp = 0; wp < 39; wp++)
        {
            Assert.True(parsed.Waypoints.Normal.IsWaypointActive(wp), $"Normal waypoint {wp} should be active");
            Assert.True(parsed.Waypoints.Nightmare.IsWaypointActive(wp), $"Nightmare waypoint {wp} should be active");
            Assert.True(parsed.Waypoints.Hell.IsWaypointActive(wp), $"Hell waypoint {wp} should be active");
        }

        Assert.True(D2Save.VerifyChecksum(data));
    }

    private static void AssertPreviewItemEquals(PreviewItem expected, PreviewItemLayout actual)
    {
        Assert.Equal(expected.Code, actual.Code);
        Assert.Equal(expected.Transform, actual.Transform);
        Assert.Equal(expected.Quality, actual.Quality);
        Assert.Equal(expected.FileIndex, actual.FileIndex);
        Assert.Equal(expected.Flags, actual.Flags);
    }
}
