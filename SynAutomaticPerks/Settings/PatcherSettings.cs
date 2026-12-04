using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis.Settings;
using System.Collections.Generic;

namespace SynAutomaticPerks.Settings
{
    public class PatcherSettings
    {
        [SynthesisOrder]
        [SynthesisTooltip("Native settings of the patcher containing more convenient way to add items to lists")]
        public NativeSettings NativeSettings = new();

        [SynthesisOrder]
        [SynthesisTooltip("ASIS like options, can be read from ASIS AutomaticSpell.ini if exist or entered manually here")]
        public ASISOptions ASIS = new();
    }

    public class NativeSettings
    {
        [SynthesisOrder]
        [SynthesisDiskName("ReadModExclusionsFromAsisIni")]
        [SynthesisTooltip("Read the global [ModExclusions] section of ASIS.ini and exclude those mods for npcs and perks")]
        public bool ReadModExclusionsFromAsisIni = true;
        [SynthesisOrder]
        [SynthesisDiskName("NpcModExclude")]
        [SynthesisTooltip("Determine excluded mods for npcs")]
        public HashSet<ModKey> NpcModExclude = new();
        [SynthesisOrder]
        [SynthesisDiskName("PerkModInclude")]
        [SynthesisTooltip("Determine included mods for perks")]
        public HashSet<ModKey> PerkModInclude = new();
        [SynthesisOrder]
        [SynthesisDiskName("FollowersFactions")]
        [SynthesisTooltip("Followers factions to detect followers")]
        public HashSet<FormLink<IFactionGetter>> FollowersFactions = new();
        [SynthesisOrder]
        [SynthesisDiskName("ForcedFollowersNpc")]
        [SynthesisTooltip("List of npcs which will be detected as followers")]
        public HashSet<FormLink<INpcGetter>> ForcedFollowersNpc = new();
    }

    public class ASISOptions
    {
        [SynthesisOrder]
        [SynthesisDiskName("NPCInclusions")]
        [SynthesisTooltip("Strings determine included npcs by editor id")]
        public HashSet<StringCompareSettingGroup> NPCInclusions = new();
        [SynthesisOrder]
        [SynthesisDiskName("NPCExclusions")]
        [SynthesisTooltip("Strings determine excluded npcs by editor id")]
        public HashSet<StringCompareSettingGroup> NPCExclusions = new();
        [SynthesisOrder]
        [SynthesisDiskName("NPCModExclusions")]
        [SynthesisTooltip("Strings determine excluded mods for npcs")]
        public HashSet<StringCompareSettingGroup> NPCModExclusions = new();
        [SynthesisOrder]
        [SynthesisDiskName("NPCKeywordExclusions")]
        [SynthesisTooltip("Strings determine excluded npcs by keyword editor id")]
        public HashSet<StringCompareSettingGroup> NPCKeywordExclusions = new();
        [SynthesisOrder]
        [SynthesisDiskName("PerkInclusions")]
        [SynthesisTooltip("Strings determine list of included perks to add only. All if empty")]
        public HashSet<StringCompareSettingGroup> PerkInclusions = new();
        [SynthesisOrder]
        [SynthesisDiskName("PerkExclusons")]
        [SynthesisTooltip("Strings determine excluded perks by editor id")]
        public HashSet<StringCompareSettingGroup> PerkExclusons = new();
        [SynthesisOrder]
        [SynthesisDiskName("PerkModInclusions")]
        [SynthesisTooltip("Strings determine included mods for perks")]
        public HashSet<StringCompareSettingGroup> PerkModInclusions = new();
        [SynthesisOrder]
        [SynthesisDiskName("ModExclusions")]
        [SynthesisTooltip("Global mod exclusions read from ASIS.ini, applied to both npcs and perks")]
        public HashSet<StringCompareSettingGroup> ModExclusions = new();
        [SynthesisOrder]
        [SynthesisDiskName("ForcedFollowers")]
        [SynthesisTooltip("Strings determine followers by edid")]
        public HashSet<StringCompareSettingGroup> ForcedFollowers = new();
        [SynthesisOrder]
        [SynthesisDiskName("FollowersFactions")]
        [SynthesisTooltip("Strings determine follower factions")]
        public HashSet<StringCompareSettingGroup> FollowersFactions = new();
    }
}
