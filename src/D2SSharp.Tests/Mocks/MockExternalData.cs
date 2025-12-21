using D2SSharp.Data;
using D2SSharp.Enums;

namespace D2SSharp.Tests.Mocks;

/// <summary>
/// Mock implementation of IExternalData for testing.
/// Uses typical version 96 values.
/// </summary>
public class MockExternalData : IExternalData
{
    private readonly Dictionary<StatId, StatInfo> _stats = new();
    private readonly Dictionary<uint, int> _codeToIndex = new();  // code -> file index
    private readonly Dictionary<int, ItemTypeInfo> _items = new();  // file index -> info

    public MockExternalData()
    {
        InitializeStats();
        InitializeItems();
    }

    public StatInfo GetStatInfo(StatId statId, uint saveVersion)
    {
        return _stats[statId];
    }

    public int GetItemIndex(uint itemCode, uint saveVersion)
    {
        return _codeToIndex[itemCode];
    }

    public ItemTypeInfo GetItemInfo(int itemIndex, uint saveVersion)
    {
        return _items[itemIndex];
    }

    private void InitializeStats()
    {
        // Common stats with their save bits and save add values
        // Based on ItemStatCost.txt
        AddStat(StatId.Strength, 10, 0, 32);
        AddStat(StatId.Energy, 10, 0, 32);
        AddStat(StatId.Dexterity, 10, 0, 32);
        AddStat(StatId.Vitality, 10, 0, 32);
        AddStat(StatId.StatPoints, 10, 0, 0);
        AddStat(StatId.SkillPoints, 8, 0, 0);
        AddStat(StatId.Life, 21, 0, 0);
        AddStat(StatId.MaxLife, 21, 0, 0);
        AddStat(StatId.Mana, 21, 0, 0);
        AddStat(StatId.MaxMana, 21, 0, 0);
        AddStat(StatId.Stamina, 21, 0, 0);
        AddStat(StatId.MaxStamina, 21, 0, 0);
        AddStat(StatId.Level, 7, 0, 0);
        AddStat(StatId.Experience, 32, 0, 0);
        AddStat(StatId.Gold, 25, 0, 0);
        AddStat(StatId.StashGold, 25, 0, 0);

        // Enhanced damage percent - paired stat
        AddStat(StatId.MaxDamagePercent, 9, 0, 0);
        AddStat(StatId.MinDamagePercent, 9, 0, 0);

        // Elemental damage - paired stats
        AddStat(StatId.FireMinDamage, 8, 0, 0);
        AddStat(StatId.FireMaxDamage, 8, 0, 0);
        AddStat(StatId.LightningMinDamage, 8, 0, 0);
        AddStat(StatId.LightningMaxDamage, 8, 0, 0);
        AddStat(StatId.MagicMinDamage, 8, 0, 0);
        AddStat(StatId.MagicMaxDamage, 8, 0, 0);
        AddStat(StatId.ColdMinDamage, 8, 0, 0);
        AddStat(StatId.ColdMaxDamage, 8, 0, 0);
        AddStat(StatId.ColdLength, 8, 0, 0);
        AddStat(StatId.PoisonMinDamage, 10, 0, 0);
        AddStat(StatId.PoisonMaxDamage, 10, 0, 0);
        AddStat(StatId.PoisonLength, 10, 0, 0);

        // Common item stats
        AddStat(StatId.ArmorPercent, 9, 0, 0);
        AddStat(StatId.AttackRating, 10, 0, 0);
        AddStat(StatId.ChanceToBlock, 6, 0, 0);
        AddStat(StatId.MinDamage, 7, 0, 0);
        AddStat(StatId.MaxDamage, 6, 0, 0);
        AddStat(StatId.SecondMinDamage, 7, 0, 0);
        AddStat(StatId.ArmorClass, 11, 0, 10);  // defense - 11 bits, +10 offset
        AddStat(StatId.Durability, 9, 0, 0);    // 9 bits for version 96
        AddStat(StatId.MaxDurability, 8, 0, 0);
        AddStat(StatId.HitPointRegeneration, 10, 0, 0);
        AddStat(StatId.MaxDurabilityPercent, 6, 0, 0);

        // Resists
        AddStat(StatId.FireResist, 8, 0, 50);
        AddStat(StatId.LightningResist, 8, 0, 50);
        AddStat(StatId.ColdResist, 8, 0, 50);
        AddStat(StatId.PoisonResist, 8, 0, 50);

        // Attack/IAS
        AddStat(StatId.IncreasedAttackSpeed, 7, 0, 0);

        // Sockets
        AddStat(StatId.NumSockets, 4, 0, 0);

        // Requirements
        AddStat(StatId.RequirementPercent, 8, 0, 0);

        // Quest items
        AddStat(StatId.QuestItemDifficulty, 2, 0, 0);

        // Add many more generic stats for testing
        for (int i = 100; i < 360; i++)
        {
            StatId statId = (StatId)i;
            if (!_stats.ContainsKey(statId))
            {
                AddStat(statId, 8, 0, 0);
            }
        }
    }

    private void AddStat(StatId id, byte saveBits, int saveParamBits, int saveAdd)
    {
        _stats[id] = new StatInfo(
            CsvBits: saveBits,
            CsvParam: 0,
            CsvSigned: false,
            SaveBits: saveBits,
            SaveParamBits: saveParamBits,
            SaveAdd: saveAdd,
            ValShift: 0
        );
    }

    private void InitializeItems()
    {
        // Common armor
        AddItem("cap ", isArmor: true);
        AddItem("skp ", isArmor: true);
        AddItem("hlm ", isArmor: true);
        AddItem("fhl ", isArmor: true);
        AddItem("ghm ", isArmor: true);
        AddItem("crn ", isArmor: true);
        AddItem("msk ", isArmor: true);
        AddItem("qui ", isArmor: true);
        AddItem("lea ", isArmor: true);
        AddItem("hla ", isArmor: true);
        AddItem("stu ", isArmor: true);
        AddItem("rng ", isArmor: true);
        AddItem("scl ", isArmor: true);
        AddItem("chn ", isArmor: true);
        AddItem("brs ", isArmor: true);
        AddItem("spl ", isArmor: true);
        AddItem("plt ", isArmor: true);
        AddItem("fld ", isArmor: true);
        AddItem("gth ", isArmor: true);
        AddItem("ful ", isArmor: true);
        AddItem("aar ", isArmor: true);

        // Shields
        AddItem("buc ", isArmor: true);
        AddItem("sml ", isArmor: true);
        AddItem("lrg ", isArmor: true);
        AddItem("kit ", isArmor: true);
        AddItem("tow ", isArmor: true);
        AddItem("gts ", isArmor: true);

        // Gloves/boots/belts
        AddItem("lgl ", isArmor: true);
        AddItem("vgl ", isArmor: true);
        AddItem("mgl ", isArmor: true);
        AddItem("tgl ", isArmor: true);
        AddItem("hgl ", isArmor: true);
        AddItem("lbt ", isArmor: true);
        AddItem("vbt ", isArmor: true);
        AddItem("mbt ", isArmor: true);
        AddItem("tbt ", isArmor: true);
        AddItem("hbt ", isArmor: true);
        AddItem("lbl ", isArmor: true);
        AddItem("vbl ", isArmor: true);
        AddItem("mbl ", isArmor: true);
        AddItem("tbl ", isArmor: true);
        AddItem("hbl ", isArmor: true);

        // Common weapons
        AddItem("hax ", isWeapon: true);
        AddItem("axe ", isWeapon: true);
        AddItem("2ax ", isWeapon: true);
        AddItem("mpi ", isWeapon: true);
        AddItem("wax ", isWeapon: true);
        AddItem("lax ", isWeapon: true);
        AddItem("bax ", isWeapon: true);
        AddItem("btx ", isWeapon: true);
        AddItem("gax ", isWeapon: true);
        AddItem("gix ", isWeapon: true);
        AddItem("wnd ", isWeapon: true);
        AddItem("ywn ", isWeapon: true);
        AddItem("bwn ", isWeapon: true);
        AddItem("gwn ", isWeapon: true);
        AddItem("clb ", isWeapon: true);
        AddItem("scp ", isWeapon: true);
        AddItem("gsc ", isWeapon: true);
        AddItem("wsp ", isWeapon: true);
        AddItem("spc ", isWeapon: true);
        AddItem("mac ", isWeapon: true);
        AddItem("mst ", isWeapon: true);
        AddItem("fla ", isWeapon: true);
        AddItem("whm ", isWeapon: true);
        AddItem("mau ", isWeapon: true);
        AddItem("gma ", isWeapon: true);
        AddItem("ssd ", isWeapon: true);
        AddItem("scm ", isWeapon: true);
        AddItem("sbr ", isWeapon: true);
        AddItem("flc ", isWeapon: true);
        AddItem("crs ", isWeapon: true);
        AddItem("bsd ", isWeapon: true);
        AddItem("lsd ", isWeapon: true);
        AddItem("wsd ", isWeapon: true);
        AddItem("2hs ", isWeapon: true);
        AddItem("clm ", isWeapon: true);
        AddItem("gis ", isWeapon: true);
        AddItem("bsw ", isWeapon: true);
        AddItem("flb ", isWeapon: true);
        AddItem("dgr ", isWeapon: true);
        AddItem("dir ", isWeapon: true);
        AddItem("kri ", isWeapon: true);
        AddItem("bld ", isWeapon: true);
        AddItem("tkf ", isWeapon: true, isStackable: true);
        AddItem("tax ", isWeapon: true, isStackable: true);
        AddItem("bkf ", isWeapon: true, isStackable: true);

        // Bows
        AddItem("sbw ", isWeapon: true);
        AddItem("hbw ", isWeapon: true);
        AddItem("lbw ", isWeapon: true);
        AddItem("cbw ", isWeapon: true);
        AddItem("sbb ", isWeapon: true);
        AddItem("lbb ", isWeapon: true);
        AddItem("swb ", isWeapon: true);
        AddItem("lwb ", isWeapon: true);

        // Crossbows
        AddItem("lxb ", isWeapon: true);
        AddItem("mxb ", isWeapon: true);
        AddItem("hxb ", isWeapon: true);
        AddItem("rxb ", isWeapon: true);

        // Staves
        AddItem("sst ", isWeapon: true);
        AddItem("lst ", isWeapon: true);
        AddItem("cst ", isWeapon: true);
        AddItem("bst ", isWeapon: true);
        AddItem("wst ", isWeapon: true);

        // Polearms
        AddItem("vou ", isWeapon: true);
        AddItem("scy ", isWeapon: true);
        AddItem("pax ", isWeapon: true);
        AddItem("hal ", isWeapon: true);
        AddItem("wsc ", isWeapon: true);

        // Spears
        AddItem("spr ", isWeapon: true);
        AddItem("tri ", isWeapon: true);
        AddItem("brn ", isWeapon: true);
        AddItem("spt ", isWeapon: true);
        AddItem("pik ", isWeapon: true);

        // Javelins (stackable weapons)
        AddItem("jav ", isWeapon: true, isStackable: true);
        AddItem("pil ", isWeapon: true, isStackable: true);
        AddItem("ssp ", isWeapon: true, isStackable: true);
        AddItem("glv ", isWeapon: true, isStackable: true);
        AddItem("tsp ", isWeapon: true, isStackable: true);

        // Gold
        AddItem("gld ", isGold: true, compactSave: true);

        // Potions (compact)
        AddItem("hp1 ", compactSave: true);
        AddItem("hp2 ", compactSave: true);
        AddItem("hp3 ", compactSave: true);
        AddItem("hp4 ", compactSave: true);
        AddItem("hp5 ", compactSave: true);
        AddItem("mp1 ", compactSave: true);
        AddItem("mp2 ", compactSave: true);
        AddItem("mp3 ", compactSave: true);
        AddItem("mp4 ", compactSave: true);
        AddItem("mp5 ", compactSave: true);
        AddItem("rvs ", compactSave: true);
        AddItem("rvl ", compactSave: true);

        // Scrolls (compact, with scroll type)
        AddItem("tsc ", compactSave: true, isScrollOrBook: true);
        AddItem("isc ", compactSave: true, isScrollOrBook: true);

        // Tomes (compact, with scroll type)
        AddItem("tbk ", compactSave: true, isScrollOrBook: true);
        AddItem("ibk ", compactSave: true, isScrollOrBook: true);

        // Charms
        AddItem("cm1 ", isCharm: true);  // small charm
        AddItem("cm2 ", isCharm: true);  // large charm
        AddItem("cm3 ", isCharm: true);  // grand charm

        // Jewels
        AddItem("jew ");

        // Rings and amulets
        AddItem("rin ");
        AddItem("amu ");

        // Runes (compact, stackable)
        for (int i = 1; i <= 33; i++)
        {
            string code = $"r{i:D2} ";
            AddItem(code, compactSave: true, isStackable: true);
        }

        // Gems (compact)
        string[] gemTypes = ["gcv", "gcy", "gcb", "gcg", "gcr", "gcw", "skc"];
        foreach (var gem in gemTypes)
        {
            AddItem(gem + " ", compactSave: true);
        }

        // Keys (compact)
        AddItem("key ", compactSave: true, isStackable: true);

        // Ears
        AddItem("ear ", compactSave: true);
    }

    private int _nextItemIndex = 0;

    private void AddItem(string code, bool isArmor = false, bool isWeapon = false, bool isGold = false,
        bool isStackable = false, bool compactSave = false,
        bool isCharm = false, bool isScrollOrBook = false, bool isQuest = false, bool questDiffCheck = false)
    {
        uint itemCode = (uint)(code[0] | (code[1] << 8) | (code[2] << 16) | (code[3] << 24));
        int itemIndex = _nextItemIndex++;

        _codeToIndex[itemCode] = itemIndex;
        _items[itemIndex] = new ItemTypeInfo(
            CompactSave: compactSave,
            HasVariableGfx: false,
            IsArmor: isArmor,
            IsWeapon: isWeapon,
            IsGold: isGold,
            IsStackable: isStackable,
            IsCharm: isCharm,
            IsBodyPart: false,
            IsPlayerBodyPart: false,
            IsScrollOrBook: isScrollOrBook,
            IsQuest: isQuest,
            QuestDiffCheck: questDiffCheck
        );
    }
}
