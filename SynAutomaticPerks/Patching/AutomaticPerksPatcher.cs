using System;
using System.Collections.Generic;
using System.Linq;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;
using Noggog;
using SynAutomaticPerks.Extensions;
using SynAutomaticPerks.Settings;
using SynAutomaticPerks.Utils;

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

        // Skill and ActorValue share their numbering, so one buffer big enough for the highest
        // skill covers every lookup
        private const int SkillSlots = (int)Skill.Enchanting + 1;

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
            bool useModExclude = asis.ModExclusions.HasAnyValidValue();
            bool useNpcExclude = asis.NPCExclusions.HasAnyValidValue();
            bool useNpcInclude = asis.NPCInclusions.HasAnyValidValue();
            bool useNpcKeywordExclude = asis.NPCKeywordExclusions.HasAnyValidValue();
            bool useFollowersFactions = native.FollowersFactions.HasAnyValidValue() || asis.FollowersFactions.HasAnyValidValue();
            bool useForcedFollowers = native.ForcedFollowersNpc.HasAnyValidValue() || asis.ForcedFollowers.HasAnyValidValue();

            int patchedNpcCount = 0;
            int progressCounter = 1000;
            Console.WriteLine("Patching npcs...");

            // materialized once: the template index needs every npc and the loop below walks the
            // same list. Deleted records stay in so a broken template chain resolves the way it
            // did through the link cache; the loop skips them itself.
            var npcs = state.LoadOrder.PriorityOrder.Npc().WinningOverrides(includeDeletedRecords: true).ToList();
            LoadOrderIndex.FillNpcs(state, npcs);

            // reused for every npc: the skill check runs once per perk per npc
            var skillTotals = new float[SkillSlots];

            foreach (var npcGetter in npcs)
            {
                // skip invalid
                if (npcGetter == null || npcGetter.IsDeleted) continue;
                if (string.IsNullOrWhiteSpace(npcGetter.EditorID)) continue;
                // npc takes spells and perks from its template
                if (npcGetter.Template != null && !npcGetter.Template.IsNull && npcGetter.Configuration.TemplateFlags.HasFlag(NpcConfiguration.TemplateFlag.SpellList)) continue;

                var sourceModKey = npcGetter.FormKey.ModKey;
                if (useNpcModExclude && native.NpcModExclude.Contains(sourceModKey)) continue;
                if (useNpcModExcludeByName && sourceModKey.FileName.String.HasAnyFromList(asis.NPCModExclusions)) continue;
                if (useModExclude && sourceModKey.FileName.String.HasAnyFromList(asis.ModExclusions)) continue;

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
                    if (useNpcKeywordExclude && HasExcludedKeyword(npcGetter, state, asis.NPCKeywordExclusions)) continue;
                }

                if (!npcGetter.TryUnTemplate(state, NpcConfiguration.TemplateFlag.Stats, out var untemplatedNpc)) continue;

                // a record without skill data cannot meet a skill requirement
                if (!TryReadSkillTotals(untemplatedNpc, skillTotals)) continue;

                var npcPerkKeys = npcGetter.Perks != null && npcGetter.Perks.Count > 0
                    ? new HashSet<FormKey>(npcGetter.Perks.Select(p => p.Perk.FormKey))
                    : null;

                var perksToAdd = new HashSet<IPerkGetter>();
                foreach (var perkInfo in perkInfos)
                {
                    if (npcPerkKeys != null && npcPerkKeys.Contains(perkInfo.Key.FormKey)) continue;
                    if (!HasRequiredSkills(skillTotals, perkInfo.Value)) continue;

                    perksToAdd.Add(perkInfo.Key);
                }

                if (native.UseBudget)
                {
                    if (npcGetter.FormKey == new FormKey(ModKey.FromNameAndExtension("Skyrim.esm"), 0x14)
                        || npcGetter.FormKey == new FormKey(ModKey.FromNameAndExtension("Skyrim.esm"), 0x7)) continue;
                    perksToAdd = Budget.Select(npcGetter, untemplatedNpc, npcPerkKeys, perksToAdd,
                        perkInfos, skillTotals, native);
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

        /// <summary>
        /// Fills <paramref name="totals"/> with the npc's skill values plus its skill offsets.
        /// </summary>
        /// <returns>False when the npc has no skill data at all.</returns>
        /// <remarks>
        /// PlayerSkills of a record that no mod modified is a binary overlay that rebuilds both of
        /// its dictionaries on every property read, so the values are read once per npc here
        /// instead of twice per perk condition.
        /// </remarks>
        private static bool TryReadSkillTotals(INpcGetter npc, float[] totals)
        {
            var playerSkills = npc.PlayerSkills;
            if (playerSkills == null) return false;

            Array.Clear(totals);
            foreach (var skillValue in playerSkills.SkillValues)
            {
                var slot = (int)skillValue.Key;
                if ((uint)slot < (uint)totals.Length) totals[slot] = skillValue.Value;
            }

            foreach (var skillOffset in playerSkills.SkillOffsets)
            {
                var slot = (int)skillOffset.Key;
                if ((uint)slot < (uint)totals.Length) totals[slot] += skillOffset.Value;
            }

            return true;
        }

        private static bool HasRequiredSkills(float[] skillTotals, PerkInfo perkInfo)
        {
            foreach (var condition in perkInfo.Conditions)
            {
                if (skillTotals[(int)condition.ActorSkill] < condition.Value) return false;
            }

            return true;
        }

        private static bool HasExcludedKeyword(
            INpcGetter npc,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state,
            HashSet<StringCompareSettingGroup> exclusions)
        {
            if (npc.Keywords == null) return false;

            foreach (var keywordLink in npc.Keywords)
            {
                if (!LoadOrderIndex.TryGetKeyword(state, keywordLink.FormKey, out var keywordGetter)) continue;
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
            bool usePerkExclude = asis.PerkExclusions.HasAnyValidValue();
            bool useModExclude = asis.ModExclusions.HasAnyValidValue();

            Dictionary<IPerkGetter, PerkInfo> perkInfos = new();
            Console.WriteLine("Get valid perks infos..");

            foreach (var perkGetterContext in state.LoadOrder.PriorityOrder.Perk().WinningContextOverrides())
            {
                if (perkGetterContext == null) continue;

                var perkGetter = perkGetterContext.Record;
                if (perkGetter == null || perkGetter.IsDeleted) continue;

                var sourceModKey = perkGetterContext.ModKey;
                if (useModExclude && sourceModKey.FileName.String.HasAnyFromList(asis.ModExclusions)) continue;
                if (useModInclude && !settings.NativeSettings.PerkModInclude.Contains(sourceModKey)
                    && !sourceModKey.FileName.String.HasAnyFromList(asis.PerkModInclusions)) continue;

                var edid = perkGetter.EditorID ?? "";
                bool edidEmpty = edid.Length == 0;
                if (usePerkInclude && !edidEmpty && !edid.HasAnyFromList(asis.PerkInclusions)) continue;
                if (usePerkExclude && !edidEmpty && edid.HasAnyFromList(asis.PerkExclusions)) continue;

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
                    if (!ValidActorValues.Contains(actorValue))
                    {
                        // a GetBaseActorValue requirement on a non-skill value cannot be judged from the
                        // npc's skills, so the whole perk is skipped the same way ASIS does
                        failed = true;
                        continue;
                    }

                    perkInfo.Conditions.Add(new PerkCondition((Skill)actorValue, floatCondition.ComparisonValue));
                }

                if (!failed && perkInfo.Conditions.Count > 0) perkInfos.Add(perkGetter, perkInfo);
            }

            Console.WriteLine($"Added {perkInfos.Count} perk infos!");
            return perkInfos;
        }
    }
}
