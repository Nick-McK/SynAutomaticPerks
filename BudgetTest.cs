using System;
using System.Linq;
using System.Collections.Generic;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using SynAutomaticPerks.Settings;
namespace SynAutomaticPerks.Patching;
internal static class BudgetTest
{
    internal static int Run()
    {
        FormKey Key(int i) => new(ModKey.FromNameAndExtension("Test.esp"), (uint)i);
        var npc = new Npc(Key(2048), SkyrimRelease.SkyrimSE);
        npc.Configuration.Level = new PcLevelMult { LevelMult = 1 };
        npc.Configuration.CalcMinLevel = 60;
        var settings = new NativeSettings();
        var skills = Enumerable.Repeat(90f, 32).ToArray();
        var infos = new Dictionary<IPerkGetter,PerkInfo>();
        for (int i=1; i<=120; i++)
        {
            var p = new Perk(Key(i), SkyrimRelease.SkyrimSE);
            var info = new PerkInfo();
            info.Conditions.Add(new PerkCondition(Skill.Destruction, 30));
            infos.Add(p, info);
        }
        var pool = infos.Keys.ToHashSet();
        HashSet<IPerkGetter> Roll() => Budget.Select(npc, npc, null, pool, infos, skills, settings);
        var a = Roll();
        pool = pool.Reverse().ToHashSet();
        if (a.Count != 48 || !a.SetEquals(Roll())) throw new Exception("budget or order");
        settings.Seed++;
        if (a.SetEquals(Roll())) throw new Exception("seed");
        pool = pool.Take(20).ToHashSet();
        if (Roll().Count != 10) throw new Exception("fraction");
        settings.EligiblePercent = 100;
        var child = (Perk)pool.First();
        var gate = new HasPerkConditionData();
        gate.Perk.Link.SetTo(Key(777));
        child.Conditions.Add(new ConditionFloat { Data = gate, ComparisonValue = 1, CompareOperator = CompareOperator.EqualTo });
        if (Roll().Count != 19) throw new Exception("locked");
        gate.Perk.Link.SetTo(pool.Last().FormKey);
        if (Roll().Count != 20) throw new Exception("unlock");
        Console.WriteLine("Budget tests passed");
        return 0;
    }
}
