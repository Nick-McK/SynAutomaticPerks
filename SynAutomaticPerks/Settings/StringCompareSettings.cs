using Mutagen.Bethesda.Synthesis.Settings;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace SynAutomaticPerks.Settings
{
    public class StringCompareSetting
    {
        [SynthesisTooltip("String keyword name which search for")]
        public string? Name;
        [SynthesisSettingName("Compare type")]
        [SynthesisTooltip("Compare type, how to compare")]
        public CompareType Compare = CompareType.Contains;
        [SynthesisTooltip("Case insensitive compare, comparing ignore case")]
        public bool IgnoreCase = true;
        [SynthesisTooltip("Commentary for the strings. Just to understand")]
        public string? Comment;
    }

    [SynthesisObjectNameMember(nameof(Comment))]
    public class StringCompareSettingGroup
    {
        [SynthesisSettingName("StringsList")]
        [SynthesisTooltip("Click to open string parameters")]
        public List<StringCompareSetting> StringsList = new();
        [SynthesisSettingName("Comment")]
        [SynthesisTooltip("Some comment info about the group")]
        public string Comment = "";
    }

    public enum CompareType
    {
        Equals,
        StartsWith,
        Contains,
        EndsWith,
        Regex,
    }

    public static class StringCompareHelpers
    {
        public static bool HasAnyFromList(this string? inputString, IEnumerable<StringCompareSettingGroup> list)
        {
            if (string.IsNullOrWhiteSpace(inputString)) return false;

            foreach (var group in list)
            {
                if (group == null) continue;

                foreach (var setting in group.StringsList)
                {
                    if (setting == null) continue;

                    if (IsFound(inputString, setting)) return true;
                }
            }

            return false;
        }

        private static bool IsFound(string inputString, StringCompareSetting stringData)
        {
            if (string.IsNullOrWhiteSpace(stringData.Name)) return false;

            var comparison = stringData.IgnoreCase ? StringComparison.InvariantCultureIgnoreCase : StringComparison.InvariantCulture;
            return stringData.Compare switch
            {
                CompareType.Equals => string.Equals(inputString, stringData.Name, comparison),
                CompareType.StartsWith => inputString.StartsWith(stringData.Name, comparison),
                CompareType.EndsWith => inputString.EndsWith(stringData.Name, comparison),
                CompareType.Contains => inputString.Contains(stringData.Name, comparison),
                CompareType.Regex => IsRegexMatch(inputString, stringData),
                _ => false,
            };
        }

        private static bool IsRegexMatch(string inputString, StringCompareSetting stringData)
        {
            try
            {
                var options = stringData.IgnoreCase ? RegexOptions.IgnoreCase : RegexOptions.None;
                return Regex.IsMatch(inputString, stringData.Name!, options);
            }
            catch (ArgumentException) { } // invalid regex entered in settings

            return false;
        }
    }
}
