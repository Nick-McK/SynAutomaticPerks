// MythRim changes, 2026-12-23. GPL-3.0.
using System;
using System.Collections.Generic;
using System.Linq;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using SynAutomaticPerks.Settings;

namespace SynAutomaticPerks.Patching;

internal static class Budget
{
    internal static HashSet<IPerkGetter> Select(INpcGetter npc, INpcGetter stats,
        HashSet<FormKey>? original, HashSet<IPerkGetter> pool,
        Dictionary<IPerkGetter, PerkInfo> infos, float[] skills, NativeSettings options)
    {
        var cfg = stats.Configuration;
        int level = cfg.Level switch
        {
            INpcLevelGetter fixedLevel => fixedLevel.Level,
            IPcLevelMultGetter scale => (int)(scale.LevelMult * Math.Max(1, options.ReferencePlayerLevel)),
            _ => cfg.CalcMinLevel
        };
        if (cfg.Level is IPcLevelMultGetter)
        {
            if (cfg.CalcMaxLevel > 0) level = Math.Min(level, (int)cfg.CalcMaxLevel);
            level = Math.Max(level, (int)cfg.CalcMinLevel);
        }
        level = Math.Max(1, level);
        int limit = Math.Min(Math.Clamp(options.MaxAddedPerks, 0, 10000),
            Math.Min(level * Math.Clamp(options.PointsPerTenLevels, 0, 1000) / 10,
                pool.Count * Math.Clamp(options.EligiblePercent, 0, 100) / 100));
        int seed = options.Seed;
        foreach (char c in npc.FormKey.ToString().ToUpperInvariant())
            seed = unchecked(seed * 31 + c);
        var rng = new Random(seed);
        var owned = original ?? new HashSet<FormKey>();
        var added = new HashSet<IPerkGetter>();
        var candidates = pool.OrderBy(p => p.FormKey.ToString(), StringComparer.Ordinal).Select(p =>
            (perk: p, skill: (int)infos[p].Conditions.OrderByDescending(c => c.Value).First().ActorSkill,
             gates: p.Conditions.Where(c => c.Data is IHasPerkConditionDataGetter).ToArray())).ToList();

        while (added.Count < limit)
        {
            var groups = new SortedDictionary<int,List<(IPerkGetter perk, double weight)>>();
            foreach (var item in candidates)
            {
                bool valid = true, branch = false;
                foreach (var gate in item.gates)
                {
                    var data = (IHasPerkConditionDataGetter)gate.Data;
                    bool has = owned.Contains(data.Perk.Link.FormKey);
                    if (gate is not IConditionFloatGetter f || data.RunOnType != Condition.RunOnType.Subject)
                    { valid = false; break; }
                    float v = has ? 1 : 0;
                    valid = gate.CompareOperator switch
                    {
                        CompareOperator.EqualTo => v == f.ComparisonValue,
                        CompareOperator.NotEqualTo => v != f.ComparisonValue,
                        CompareOperator.GreaterThan => v > f.ComparisonValue,
                        CompareOperator.GreaterThanOrEqualTo => v >= f.ComparisonValue,
                        CompareOperator.LessThan => v < f.ComparisonValue,
                        CompareOperator.LessThanOrEqualTo => v <= f.ComparisonValue,
                        _ => false
                    };
                    if (!valid) break;
                    branch |= has;
                }
                if (!valid && options.RequirePerks) continue;
                if (!groups.TryGetValue(item.skill, out var list)) groups[item.skill] = list = new();
                list.Add((item.perk, branch ? Math.Clamp(options.BranchWeight, 1, 100) : 1));
            }
            if (groups.Count == 0) break;
            var skill = Pick(groups.Keys.ToArray(), k => Math.Pow(Math.Max(1, skills[k]-15), 2), rng);
            var chosen = Pick(groups[skill], t => t.weight, rng).perk;
            added.Add(chosen);
            owned.Add(chosen.FormKey);
            candidates.RemoveAll(t => t.perk == chosen);
        }
        if (!string.IsNullOrWhiteSpace(options.TraceEditorId) &&
            (npc.EditorID?.Contains(options.TraceEditorId, StringComparison.OrdinalIgnoreCase) == true ||
             npc.FormKey.ToString().Contains(options.TraceEditorId, StringComparison.OrdinalIgnoreCase)))
        {
            Console.WriteLine($"[Budget] {npc.EditorID} {npc.FormKey} level={level} candidates={pool.Count} limit={limit} added={added.Count}");
            foreach (var p in added) Console.WriteLine($"  + {p.EditorID} {p.FormKey}");
        }
        return added;
    }

    private static T Pick<T>(IList<T> items, Func<T,double> weight, Random rng)
    {
        double roll = rng.NextDouble() * items.Sum(weight);
        foreach (var item in items) if ((roll -= weight(item)) < 0) return item;
        return items[^1];
    }
}
