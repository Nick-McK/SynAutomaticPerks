using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;
using SynAutomaticPerks.Utils;

namespace SynAutomaticPerks.Extensions
{
    public static class NpcExtensions
    {
        /// <summary>
        /// Resolves the npc a template flag points to, all the way to an npc that does not inherit the flag.
        /// </summary>
        /// <returns>False when the template chain is broken or does not end on an npc.</returns>
        public static bool TryUnTemplate(
            this INpcGetter npcGetter,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state,
            NpcConfiguration.TemplateFlag templateFlag,
            out INpcGetter npc)
        {
            INpcGetter? untemplatedNpc = UnTemplate(npcGetter, state, templateFlag);
            if (untemplatedNpc == null)
            {
                npc = default!;
                return false;
            }

            npc = untemplatedNpc;
            return true;
        }

        /// <summary>
        /// Returns the input npc when it does not inherit the given flag or has no template at all.
        /// </summary>
        private static INpcGetter? UnTemplate(
            INpcGetter npcGetter,
            IPatcherState<ISkyrimMod, ISkyrimModGetter> state,
            NpcConfiguration.TemplateFlag templateFlag)
        {
            if (npcGetter.Template == null || !npcGetter.Configuration.TemplateFlags.HasFlag(templateFlag)) return npcGetter;

            // a template may point at a leveled npc, which is not an npc and ends the chain
            if (npcGetter.Template.IsNull
                || !LoadOrderIndex.TryGetNpc(state, npcGetter.Template.FormKey, out var templateNpcGetter)
                )
            {
                return null;
            }

            return UnTemplate(templateNpcGetter, state, templateFlag);
        }
    }
}
