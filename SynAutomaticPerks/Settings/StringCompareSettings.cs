using Mutagen.Bethesda.Synthesis.Settings;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace SynAutomaticPerks.Settings
{
    [SynthesisObjectNameMember(nameof(Name))]
    public class StringCompareSetting
    {
        [SynthesisOrder]
        [SynthesisSettingName("String")]
        [SynthesisTooltip("Text to look for in the name being checked")]
        public string? Name;
        [SynthesisOrder]
        [SynthesisSettingName("Compare Mode")]
        [SynthesisTooltip("How the text is compared")]
        public CompareType Compare = CompareType.Contains;
        [SynthesisOrder]
        [SynthesisSettingName("Ignore Case")]
        [SynthesisTooltip("Match regardless of upper/lower case")]
        public bool IgnoreCase = true;
        [SynthesisOrder]
        [SynthesisSettingName("Comment")]
        [SynthesisTooltip("Optional note about this string")]
        public string? Comment;
    }

    [SynthesisObjectNameMember(nameof(Comment))]
    public class StringCompareSettingGroup
    {
        [SynthesisOrder]
        [SynthesisSettingName("Strings")]
        [SynthesisTooltip("Strings to match, each with its own compare mode")]
        public List<StringCompareSetting> StringsList = new();
        [SynthesisOrder]
        [SynthesisSettingName("Comment")]
        [SynthesisTooltip("Optional note describing this group")]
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
