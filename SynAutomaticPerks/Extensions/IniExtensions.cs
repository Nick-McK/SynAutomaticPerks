using System.Collections.Generic;
using System.IO;

namespace SynAutomaticPerks.Extensions
{
    public static class IniExtensions
    {
        /// <summary>
        /// Reads "[section]" and "value" lines of an ASIS ini into section name -> values.
        /// </summary>
        public static void ReadIniSectionValuesFrom(this Dictionary<string, HashSet<string>> iniSections, string iniPath)
        {
            using StreamReader reader = new(iniPath);
            string sectionName = "";
            var sectionValues = new HashSet<string>();

            while (reader.ReadLine() is { } line)
            {
                var trimmed = line.Trim();
                if (trimmed.Length == 0) continue;
                if (trimmed.StartsWith(';')) continue;

                if (trimmed.StartsWith('[') && trimmed.EndsWith(']'))
                {
                    if (!string.IsNullOrWhiteSpace(sectionName))
                    {
                        iniSections.AddSectionValues(sectionName, sectionValues);

                        sectionValues = new HashSet<string>();
                    }
                    sectionName = trimmed.Trim('[', ']').Trim();

                    continue;
                }

                if (string.IsNullOrWhiteSpace(sectionName)) continue;
                sectionValues.Add(line.Split(';')[0].Trim()); // drop possible trailing comment
            }

            iniSections.AddSectionValues(sectionName, sectionValues);
        }

        private static void AddSectionValues(this Dictionary<string, HashSet<string>> iniSections, string sectionName, HashSet<string> sectionValues)
        {
            if (string.IsNullOrWhiteSpace(sectionName) || sectionValues.Count == 0) return;

            if (!iniSections.TryGetValue(sectionName, out var section)) //when for some reason section is duplicated
            {
                iniSections.Add(sectionName, sectionValues);
                return;
            }

            section.UnionWith(sectionValues);
        }
    }
}
