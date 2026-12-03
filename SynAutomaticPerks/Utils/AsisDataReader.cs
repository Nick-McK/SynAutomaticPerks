using System;
using System.Collections.Generic;
using System.IO;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;
using SynAutomaticPerks.Extensions;
using SynAutomaticPerks.Settings;

namespace SynAutomaticPerks.Utils
{
    internal static class AsisDataReader
    {
        private const string IniRelativePath = "SkyProc Patchers/ASIS/AutomaticPerks.ini";

        /// <summary>
        /// Copies the sections of 'Data\SkyProc Patchers\ASIS\AutomaticPerks.ini' into the matching
        /// settings lists, so an existing ASIS configuration keeps working without manual re-entry.
        /// </summary>
        internal static void ApplyAutomaticPerksIni(IPatcherState<ISkyrimMod, ISkyrimModGetter> state, PatcherSettings settings)
        {
            var iniPath = Path.Combine(state.DataFolderPath, IniRelativePath);
            if (!File.Exists(iniPath)) return;

            Console.WriteLine("Found ASIS 'AutomaticPerks.ini'. Trying to read..");

            Dictionary<string, HashSet<string>> iniSections = new();
            iniSections.ReadIniSectionValuesFrom(iniPath);

            var sectionMappings = new (string SectionName, HashSet<StringCompareSettingGroup> Target, CompareType Compare)[]
            {
                ("NPCInclusions", settings.ASIS.NPCInclusions, CompareType.StartsWith),
                ("NPCExclusions", settings.ASIS.NPCExclusions, CompareType.Contains),
                ("NPCKeywordExclusions", settings.ASIS.NPCKeywordExclusions, CompareType.StartsWith),
                ("NPCModExclusions", settings.ASIS.NPCModExclusions, CompareType.Equals),
                ("PerkModInclusions", settings.ASIS.PerkModInclusions, CompareType.Equals),
                ("PerkInclusions", settings.ASIS.PerkInclusions, CompareType.Equals),
                ("PERKEXCLUSIONSCONTAINS", settings.ASIS.PerkExclusons, CompareType.Contains),
                ("PERKEXCLUSIONSSTARTSWITH", settings.ASIS.PerkExclusons, CompareType.StartsWith),
                ("ForcedFollowers", settings.ASIS.ForcedFollowers, CompareType.Equals),
                ("FollowersFactions", settings.ASIS.FollowersFactions, CompareType.Equals),
            };

            int iniSectionsCount = 0;
            int iniValuesCount = 0;
            foreach (var section in sectionMappings)
            {
                if (!iniSections.TryGetValue(section.SectionName, out var values)) continue;

                var group = new StringCompareSettingGroup { Comment = section.SectionName };
                foreach (var value in values)
                {
                    group.StringsList.Add(new StringCompareSetting
                    {
                        Name = value,
                        IgnoreCase = true,
                        Compare = section.Compare
                    });
                }

                section.Target.Add(group);
                iniValuesCount += values.Count;
                iniSectionsCount++;
            }

            Console.WriteLine($"Added {iniSectionsCount} sections and {iniValuesCount} values from 'AutomaticPerks.ini'");
        }
    }
}
