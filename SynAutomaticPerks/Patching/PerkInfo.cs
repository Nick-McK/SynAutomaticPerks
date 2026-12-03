using Mutagen.Bethesda.Skyrim;
using System.Collections.Generic;

namespace SynAutomaticPerks.Patching
{
    /// <summary>
    /// Skill threshold an npc has to reach for a perk to be worth adding.
    /// </summary>
    internal readonly record struct PerkCondition(Skill ActorSkill, float Value);

    /// <summary>
    /// Perk requirements collected from the perk's own conditions.
    /// </summary>
    internal sealed class PerkInfo
    {
        public List<PerkCondition> Conditions { get; } = new();
    }
}
