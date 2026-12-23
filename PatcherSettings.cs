using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis.Settings;
using System.Collections.Generic;

namespace SynAutomaticPerks.Settings
{
    public class PatcherSettings
    {
        [SynthesisOrder]
        [SynthesisSettingName("Native Settings")]
        [SynthesisTooltip("Patcher specific options with dropdown lists to pick mods, factions and npcs directly")]
        public NativeSettings NativeSettings = new();

        [SynthesisOrder]
        [SynthesisSettingName("ASIS Options")]
        [SynthesisTooltip("ASIS style string filters, read from AutomaticPerks.ini when it exists or entered manually here")]
        public ASISOptions ASIS = new();
    }

    public class NativeSettings
    {
        public bool UseBudget = true;
        public int PointsPerTenLevels = 8;
        public int MaxAddedPerks = 80;
        public int EligiblePercent = 50;
        public int ReferencePlayerLevel = 30;
        public int Seed = 12345;
        public bool RequirePerks = true;
        public int BranchWeight = 2;
        public string TraceEditorId = "Krosis";

        [SynthesisOrder]
        [SynthesisSettingName("NPC Mod Exclusions")]
        [SynthesisTooltip("Mods whose npcs never get perks")]
        public HashSet<ModKey> NpcModExclude = new();

        [SynthesisOrder]
        [SynthesisSettingName("Perk Mod Inclusions")]
        [SynthesisTooltip("Only perks from these mods are added. Empty means all mods")]
        public HashSet<ModKey> PerkModInclude = new();

        [SynthesisOrder]
        [SynthesisSettingName("Forced Follower NPCs")]
        [SynthesisTooltip("NPCs always treated as followers, so npc exclusions and inclusions do not apply to them")]
        public HashSet<FormLink<INpcGetter>> ForcedFollowersNpc = new();

        [SynthesisOrder]
        [SynthesisSettingName("Follower Factions")]
        [SynthesisTooltip("NPCs in these factions are treated as followers, so npc exclusions and inclusions do not apply to them")]
        public HashSet<FormLink<IFactionGetter>> FollowersFactions = new();

        [SynthesisOrder]
        [SynthesisSettingName("Read Mod Exclusions From ASIS.ini")]
        [SynthesisTooltip("Read the global [ModExclusions] section of ASIS.ini and exclude those mods for npcs and perks")]
        public bool ReadModExclusionsFromAsisIni = true;
    }

    public class ASISOptions
    {
        [SynthesisOrder]
        [SynthesisSettingName("NPC Inclusions")]
        [SynthesisTooltip("NPCs whose EditorID matches any of these strings get perks. Empty means all npcs")]
        public HashSet<StringCompareSettingGroup> NPCInclusions = new();

        [SynthesisOrder]
        [SynthesisSettingName("NPC Exclusions")]
        [SynthesisTooltip("NPCs whose EditorID matches any of these strings are skipped")]
        public HashSet<StringCompareSettingGroup> NPCExclusions = new();

        [SynthesisOrder]
        [SynthesisSettingName("NPC Mod Exclusions")]
        [SynthesisTooltip("NPCs from a mod whose file name matches any of these strings are skipped")]
        public HashSet<StringCompareSettingGroup> NPCModExclusions = new();

        [SynthesisOrder]
        [SynthesisSettingName("NPC Keyword Exclusions")]
        [SynthesisTooltip("NPCs that have a keyword whose EditorID matches any of these strings are skipped")]
        public HashSet<StringCompareSettingGroup> NPCKeywordExclusions = new();

        [SynthesisOrder]
        [SynthesisSettingName("Perk Inclusions")]
        [SynthesisTooltip("Only perks whose EditorID matches any of these strings are added. Empty means all perks")]
        public HashSet<StringCompareSettingGroup> PerkInclusions = new();

        [SynthesisOrder]
        [SynthesisSettingName("Perk Exclusions")]
        [SynthesisDiskName("PerkExclusons")] // legacy misspelling, kept so existing settings.json files still load
        [SynthesisTooltip("Perks whose EditorID matches any of these strings are skipped")]
        public HashSet<StringCompareSettingGroup> PerkExclusions = new();

        [SynthesisOrder]
        [SynthesisSettingName("Perk Mod Inclusions")]
        [SynthesisTooltip("Only perks from a mod whose file name matches any of these strings are added. Empty means all mods")]
        public HashSet<StringCompareSettingGroup> PerkModInclusions = new();

        [SynthesisOrder]
        [SynthesisSettingName("Forced Follower NPCs")]
        [SynthesisTooltip("NPCs whose EditorID matches any of these strings are always treated as followers")]
        public HashSet<StringCompareSettingGroup> ForcedFollowers = new();

        [SynthesisOrder]
        [SynthesisSettingName("Follower Factions")]
        [SynthesisTooltip("Factions whose form id (XXXXXX=Plugin.esp) matches any of these strings mark their npcs as followers")]
        public HashSet<StringCompareSettingGroup> FollowersFactions = new();

        [SynthesisOrder]
        [SynthesisSettingName("Global Mod Exclusions")]
        [SynthesisTooltip("Read from the [ModExclusions] section of ASIS.ini and applied to both npcs and perks")]
        public HashSet<StringCompareSettingGroup> ModExclusions = new();
    }
}
