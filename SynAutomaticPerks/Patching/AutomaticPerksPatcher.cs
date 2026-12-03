using System;
using System.Collections.Generic;
using System.Linq;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;
using Noggog;
using SynAutomaticPerks.Extensions;
using SynAutomaticPerks.Settings;

namespace SynAutomaticPerks.Patching
{
    /// <summary>
    /// Gives every npc the perks whose skill requirements it already meets, filtered by the
    /// include/exclude lists from settings.
    /// </summary>
    internal static class AutomaticPerksPatcher
    {
        private static readonly HashSet<ActorValue> ValidActorValues = new()
        {
            ActorValue.OneHanded,
            ActorValue.TwoHanded,
            ActorValue.Archery,
            ActorValue.Block,
            ActorValue.Smithing,
            ActorValue.HeavyArmor,
            ActorValue.LightArmor,
            ActorValue.Pickpocket,
            ActorValue.Lockpicking,
            ActorValue.Sneak,
            ActorValue.Alchemy,
            ActorValue.Speech,
            ActorValue.Alteration,
            ActorValue.Conjuration,
            ActorValue.Destruction,
            ActorValue.Illusion,
            ActorValue.Restoration,
            ActorValue.Enchanting,
        };

        internal static void Run(IPatcherState<ISkyrimMod, ISkyrimModGetter> state, PatcherSettings settings)
        {
            var perkInfos = GetPerkInfos(state, settings);

            if (perkInfos.Count == 0)
            {
                Console.WriteLine("No perks to add...Exit.");
                return;
            }

            AddPerksToNpcs(state, settings, perkInfos);
        }

        private static void AddPerksToNpcs(
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state,
            PatcherSettings settings,
            Dictionary<IPerkGetter, PerkInfo> perkInfos)
        {
            var asis = settings.ASIS;
            var native = settings.NativeSettings;

            bool useNpcModExclude = native.NpcModExclude.HasAnyValidValue();
            bool useNpcModExcludeByName = asis.NPCModExclusions.HasAnyValidValue();
            bool useNpcExclude = asis.NPCExclusions.HasAnyValidValue();
            bool useNpcInclude = asis.NPCInclusions.HasAnyValidValue();
            bool useNpcKeywordExclude = asis.NPCKeywordExclusions.HasAnyValidValue();
            bool useFollowersFactions = native.FollowersFactions.HasAnyValidValue() || asis.FollowersFactions.HasAnyValidValue();
            bool useForcedFollowers = native.ForcedFollowersNpc.HasAnyValidValue() || asis.ForcedFollowers.HasAnyValidValue();

            int patchedNpcCount = 0;
            int progressCounter = 1000;
            Console.WriteLine("Patching npcs...");

            foreach (var npcGetter in state.LoadOrder.PriorityOrder.Npc().WinningOverrides())
            {
                // skip invalid
                if (npcGetter == null || npcGetter.IsDeleted) continue;
                if (string.IsNullOrWhiteSpace(npcGetter.EditorID)) continue;
                // npc takes spells and perks from its template
                if (npcGetter.Template != null && !npcGetter.Template.IsNull && npcGetter.Configuration.TemplateFlags.HasFlag(NpcConfiguration.TemplateFlag.SpellList)) continue;

                var sourceModKey = npcGetter.FormKey.ModKey;
                if (useNpcModExclude && native.NpcModExclude.Contains(sourceModKey)) continue;
                if (useNpcModExcludeByName && sourceModKey.FileName.String.HasAnyFromList(asis.NPCModExclusions)) continue;

                // followers specific checks
                bool isFollower = useForcedFollowers
                    && (native.ForcedFollowersNpc.Contains(npcGetter) || npcGetter.EditorID.HasAnyFromList(asis.ForcedFollowers));
                if (!isFollower)
                {
                    isFollower = useFollowersFactions
                        && npcGetter.Factions.Any(f => native.FollowersFactions.Contains(f.Faction)
                            || f.Faction.FormKey.ToString().Replace(':', '=').HasAnyFromList(asis.FollowersFactions));
                }

                // npc specific checks, followers are not affected by them
                if (!isFollower)
                {
                    if (useNpcExclude && npcGetter.EditorID.HasAnyFromList(asis.NPCExclusions)) continue;
                    if (useNpcInclude && !npcGetter.EditorID.HasAnyFromList(asis.NPCInclusions)) continue;
                    if (useNpcKeywordExclude && HasExcludedKeyword(npcGetter, state.LinkCache, asis.NPCKeywordExclusions)) continue;
                }

                if (!npcGetter.TryUnTemplate(state.LinkCache, NpcConfiguration.TemplateFlag.Stats, out var untemplatedNpc)) continue;

                bool hasPerks = npcGetter.Perks != null && npcGetter.Perks.Count > 0;
                var npcPerkKeys = hasPerks ? new HashSet<FormKey>(npcGetter.Perks!.Select(p => p.Perk.FormKey)) : new HashSet<FormKey>();

                var perksToAdd = new HashSet<IPerkGetter>();
                foreach (var perkInfo in perkInfos)
                {
                    if (hasPerks && npcPerkKeys.Contains(perkInfo.Key.FormKey)) continue;
                    if (!HasRequiredSkills(untemplatedNpc, perkInfo.Value)) continue;

                    perksToAdd.Add(perkInfo.Key);
                }

                if (perksToAdd.Count == 0) continue;

                patchedNpcCount++;
                var npc = state.PatchMod.Npcs.GetOrAddAsOverride(npcGetter);
                if (npc.Perks == null) npc.Perks = new ExtendedList<PerkPlacement>();
                foreach (var perkToAdd in perksToAdd)
                {
                    npc.Perks.Add(new PerkPlacement
                    {
                        Perk = perkToAdd.ToLink(),
                        Rank = 1
                    });
                }

                if (--progressCounter <= 0)
                {
                    progressCounter = 1000;
                    Console.WriteLine($"Still patching npcs.. Patched {patchedNpcCount} npcs..");
                }
            }

            Console.WriteLine($"\n\nOverall patched {patchedNpcCount} npcs");
        }

        private static bool HasRequiredSkills(INpcGetter npc, PerkInfo perkInfo)
        {
            foreach (var condition in perkInfo.Conditions)
            {
                var skillValue = npc.PlayerSkills!.SkillValues[condition.ActorSkill] + npc.PlayerSkills.SkillOffsets[condition.ActorSkill];
                if (skillValue < condition.Value) return false;
            }

            return true;
        }

        private static bool HasExcludedKeyword(INpcGetter npc, ILinkCache<ISkyrimMod, ISkyrimModGetter> linkCache, HashSet<StringCompareSettingGroup> exclusions)
        {
            if (npc.Keywords == null) return false;

            foreach (var keywordLink in npc.Keywords)
            {
                if (!keywordLink.TryResolve(linkCache, out var keywordGetter)) continue;
                if (string.IsNullOrWhiteSpace(keywordGetter.EditorID)) continue;

                if (keywordGetter.EditorID.HasAnyFromList(exclusions)) return true;
            }

            return false;
        }

        private static Dictionary<IPerkGetter, PerkInfo> GetPerkInfos(IPatcherState<ISkyrimMod, ISkyrimModGetter> state, PatcherSettings settings)
        {
            var asis = settings.ASIS;

            bool useModInclude = settings.NativeSettings.PerkModInclude.HasAnyValidValue() || asis.PerkModInclusions.HasAnyValidValue();
            bool usePerkInclude = asis.PerkInclusions.HasAnyValidValue();
            bool usePerkExclude = asis.PerkExclusons.HasAnyValidValue();

            Dictionary<IPerkGetter, PerkInfo> perkInfos = new();
            Console.WriteLine("Get valid perks infos..");

            foreach (var perkGetterContext in state.LoadOrder.PriorityOrder.Perk().WinningContextOverrides())
            {
                if (perkGetterContext == null) continue;

                var perkGetter = perkGetterContext.Record;
                if (perkGetter == null || perkGetter.IsDeleted) continue;

                var sourceModKey = perkGetterContext.ModKey;
                if (useModInclude && !settings.NativeSettings.PerkModInclude.Contains(sourceModKey)
                    && !sourceModKey.FileName.String.HasAnyFromList(asis.PerkModInclusions)) continue;

                var edid = perkGetter.EditorID ?? "";
                bool edidEmpty = edid.Length == 0;
                if (usePerkInclude && !edidEmpty && !edid.HasAnyFromList(asis.PerkInclusions)) continue;
                if (usePerkExclude && !edidEmpty && edid.HasAnyFromList(asis.PerkExclusons)) continue;

                var perkInfo = new PerkInfo();
                bool failed = false;
                foreach (var perkCondition in perkGetter.Conditions)
                {
                    if (perkCondition == null) continue;
                    if (perkCondition.Data.RunOnType != Condition.RunOnType.Subject) continue;
                    if (perkCondition.CompareOperator != CompareOperator.GreaterThanOrEqualTo) continue;
                    if (perkCondition is not IConditionFloatGetter floatCondition) continue;
                    if (floatCondition.Data is not IGetBaseActorValueConditionDataGetter baseActorValue) continue;

                    var actorValue = baseActorValue.ActorValue;
                    if (!ValidActorValues.Contains(actorValue)) continue;

                    if (!Enum.TryParse<Skill>(actorValue.ToString(), out var skill))
                    {
                        failed = true;
                        continue;
                    }

                    perkInfo.Conditions.Add(new PerkCondition(skill, floatCondition.ComparisonValue));
                }

                if (!failed && perkInfo.Conditions.Count > 0) perkInfos.Add(perkGetter, perkInfo);
            }

            Console.WriteLine($"Added {perkInfos.Count} perk infos!");
            return perkInfos;
        }
    }
}
