using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Skyrim;

namespace SynAutomaticPerks.Extensions
{
    public static class NpcExtensions
    {
        /// <summary>
        /// Resolves the npc a template flag points to, all the way to an npc that does not inherit the flag.
        /// </summary>
        /// <returns>False when the template chain is broken or does not end on an npc.</returns>
        public static bool TryUnTemplate(this INpcGetter npcGetter, ILinkCache<ISkyrimMod, ISkyrimModGetter> linkCache, NpcConfiguration.TemplateFlag templateFlag, out INpcGetter npc)
        {
            INpcGetter? untemplatedNpc = UnTemplate(npcGetter, linkCache, templateFlag);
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
        private static INpcGetter? UnTemplate(INpcGetter npcGetter, ILinkCache<ISkyrimMod, ISkyrimModGetter> linkCache, NpcConfiguration.TemplateFlag templateFlag)
        {
            if (npcGetter.Template == null || !npcGetter.Configuration.TemplateFlags.HasFlag(templateFlag)) return npcGetter;

            if (npcGetter.Template.IsNull
                || !npcGetter.Template.TryResolve(linkCache, out var templateNpcSpawnGetter)
                || templateNpcSpawnGetter is not INpcGetter templateNpcGetter
                )
            {
                return null;
            }

            return UnTemplate(templateNpcGetter, linkCache, templateFlag);
        }
    }
}
