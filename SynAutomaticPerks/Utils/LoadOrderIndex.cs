using System.Collections.Generic;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;

namespace SynAutomaticPerks.Utils
{
    /// <summary>
    /// Form key indexes of the load order records the npc pass resolves, built once per run.
    /// </summary>
    /// <remarks>
    /// state.LinkCache is not a cache for the patch: it resolves by walking every record the patch
    /// holds, so a per-npc resolve costs the size of the whole patch. These dictionaries keep the
    /// lookups O(1); the link cache is only asked for form keys the patch itself created.
    /// </remarks>
    internal static class LoadOrderIndex
    {
        private static readonly Dictionary<FormKey, INpcGetter> _npcs = new();
        private static readonly Dictionary<FormKey, IKeywordGetter> _keywords = new();
        private static bool _npcsFilled;
        private static bool _keywordsFilled;
        private static ModKey _patchModKey;

        /// <summary>
        /// Indexes the npcs the caller is about to walk anyway, so the index costs no extra pass.
        /// </summary>
        internal static void FillNpcs(
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state,
            IEnumerable<INpcGetter> npcs)
        {
            if (_npcsFilled) return;

            _npcsFilled = true;
            _patchModKey = state.PatchMod.ModKey;
            foreach (var npc in npcs)
            {
                _npcs[npc.FormKey] = npc;
            }
        }

        internal static bool TryGetNpc(
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state,
            FormKey formKey,
            out INpcGetter npc)
        {
            // deleted records are indexed too: the link cache resolves them, and skipping them
            // here would change which npc a broken template chain ends on
            if (!_npcsFilled)
            {
                FillNpcs(state, state.LoadOrder.PriorityOrder.Npc().WinningOverrides(includeDeletedRecords: true));
            }

            if (_npcs.TryGetValue(formKey, out npc!)) return true;

            return TryResolvePatchRecord(state, formKey, out npc);
        }

        internal static bool TryGetKeyword(
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state,
            FormKey formKey,
            out IKeywordGetter keyword)
        {
            if (!_keywordsFilled)
            {
                _keywordsFilled = true;
                _patchModKey = state.PatchMod.ModKey;
                foreach (var record in state.LoadOrder.PriorityOrder.Keyword().WinningOverrides(includeDeletedRecords: true))
                {
                    _keywords[record.FormKey] = record;
                }
            }

            if (_keywords.TryGetValue(formKey, out keyword!)) return true;

            return TryResolvePatchRecord(state, formKey, out keyword);
        }

        /// <summary>
        /// A form key of a mod that was not indexed cannot be resolved at all, so only keys of the
        /// patch are handed to the link cache - that is what keeps a miss from walking the patch.
        /// </summary>
        private static bool TryResolvePatchRecord<TGetter>(
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state,
            FormKey formKey,
            out TGetter record)
            where TGetter : class, IMajorRecordGetter
        {
            if (formKey.ModKey != _patchModKey)
            {
                record = null!;
                return false;
            }

            if (state.LinkCache.TryResolve<TGetter>(formKey, out var resolved))
            {
                record = resolved;
                return true;
            }

            record = null!;
            return false;
        }
    }
}
