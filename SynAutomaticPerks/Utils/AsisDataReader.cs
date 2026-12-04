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
        private const string GlobalIniRelativePath = "SkyProc Patchers/ASIS/ASIS.ini";

        /// <summary>
        /// Copies the sections of 'Data\SkyProc Patchers\ASIS\AutomaticPerks.ini' into the matching
        /// settings lists, so an existing ASIS configuration keeps working without manual re-entry.
        /// </summary>
        internal static void ApplyAutomaticPerksIni(IPatcherState<ISkyrimMod, ISkyrimModGetter> state, PatcherSettings settings)
        {
            ApplyGlobalModExclusions(state, settings);

            var iniPath = Path.Combine(state.DataFolderPath, IniRelativePath);
            if (!File.Exists(iniPath)) return;

            Console.WriteLine("Found ASIS 'AutomaticPerks.ini'. Trying to read..");

            Dictionary<string, HashSet<string>> iniSections = new();
            iniSections.ReadIniSectionValuesFrom(iniPath);

            var sectionMappings = new (string SectionName, HashSet<StringCompareSettingGroup> Target, CompareType Compare)[]
            {
                ("NPCInclusions", settings.ASIS.NPCInclusions, CompareType.StartsWith),
                ("NPCExclusions", settings.ASIS.NPCExclusions, CompareType.Contains),
                ("NPCKeywordExclusions", settings.ASIS.NPCKeywordExclusions, CompareType.Equals),
                ("NPCModExclusions", settings.ASIS.NPCModExclusions, CompareType.Equals),
                ("PerkModInclusions", settings.ASIS.PerkModInclusions, CompareType.Equals),
                ("PerkInclusions", settings.ASIS.PerkInclusions, CompareType.Contains),
                ("PERKEXCLUSIONSCONTAINS", settings.ASIS.PerkExclusions, CompareType.Contains),
                ("PERKEXCLUSIONSSTARTSWITH", settings.ASIS.PerkExclusions, CompareType.StartsWith),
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

        /// <summary>
        /// Reads the global '[ModExclusions]' section of 'ASIS.ini'. ASIS applies it to both the npcs
        /// and the perks, so the list lands in its own setting and is checked in both places.
        /// </summary>
        private static void ApplyGlobalModExclusions(IPatcherState<ISkyrimMod, ISkyrimModGetter> state, PatcherSettings settings)
        {
            if (!settings.NativeSettings.ReadModExclusionsFromAsisIni) return;

            var iniPath = Path.Combine(state.DataFolderPath, GlobalIniRelativePath);
            if (!File.Exists(iniPath)) return;

            Dictionary<string, HashSet<string>> iniSections = new();
            iniSections.ReadIniSectionValuesFrom(iniPath);

            if (!iniSections.TryGetValue("ModExclusions", out var values)) return;

            var group = new StringCompareSettingGroup { Comment = "ModExclusions" };
            foreach (var value in values)
            {
                group.StringsList.Add(new StringCompareSetting
                {
                    Name = value,
                    IgnoreCase = true,
                    Compare = CompareType.Equals
                });
            }

            settings.ASIS.ModExclusions.Add(group);
            Console.WriteLine($"Added {values.Count} global mod exclusions from 'ASIS.ini'");
        }
    }
}
