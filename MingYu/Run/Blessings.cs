using System;
using System.Collections.Generic;
using System.Linq;

enum Gift { Lightning, Relay, Magnet, Solo, Quick, Echo, Wide, Hammer, Return, Choir, Counter, Iron, Shatter, Cure, Crush }
enum School { Thunder, Resonance, Parry }
record Inscription(School School, string Name, string Text, Gift? Requires = null);

static class Blessings
{
    public static readonly IReadOnlyDictionary<Gift, Inscription> Book = new Dictionary<Gift, Inscription>
    {
        [Gift.Lightning] = new(School.Thunder, "引雷", "普攻每命中三次，落雷造成 100 点伤害，再传向一名近敌。"),
        [Gift.Relay] = new(School.Thunder, "走电", "每道落雷额外传向两个不同的目标。", Gift.Lightning),
        [Gift.Magnet] = new(School.Thunder, "牵星", "万鬼归寂收拢时，落雷打击震荡范围内的敌人，造成 90 点伤害。"),
        [Gift.Solo] = new(School.Thunder, "独雷", "落雷只打中一个目标时，追加 140 点雷伤。", Gift.Lightning),
        [Gift.Quick] = new(School.Thunder, "霹雳归钟", "每触发一次引雷，震魂拳的冷却缩短 0.6 秒。", Gift.Lightning),
        [Gift.Echo] = new(School.Resonance, "一钟两响", "震魂拳落下 0.45 秒后，原地追加 60 点余波伤害。"),
        [Gift.Wide] = new(School.Resonance, "洪声", "震魂拳和万鬼归寂的震荡半径增加 25%。"),
        [Gift.Hammer] = new(School.Resonance, "重锤", "满蓄重击引爆已有金纹，追加 120 点伤害，再挂金纹。"),
        [Gift.Return] = new(School.Resonance, "回音壁", "一钟两响的余波会为击中的敌人补上金纹。", Gift.Echo),
        [Gift.Choir] = new(School.Resonance, "百鬼同哭", "万鬼归寂引爆至少四道金纹后，立即重置震魂拳的冷却。"),
        [Gift.Counter] = new(School.Parry, "借力", "完美格挡后的震魂拳反击追加 160 点伤害。"),
        [Gift.Iron] = new(School.Parry, "铁衣", "普通格挡消耗的体力从 25 降为 15。"),
        [Gift.Shatter] = new(School.Parry, "破阵", "完美格挡给敌人挂上金纹，并使普通敌人失衡。"),
        [Gift.Cure] = new(School.Parry, "还魂", "完美格挡后反击命中，恢复 30 点生命。每次反击一次。"),
        [Gift.Crush] = new(School.Parry, "断岳", "反击额外削减首领 15 点架势，对精英多造成 100 点伤害。"),
    };
    public static string Name(Gift g) => Book[g].Name;
    public static Gift[] Deal(List<Gift> owned, Random random, Gift[] avoid = null)
    {
        if (owned.Count == 0) return [Gift.Lightning, Gift.Echo, Gift.Counter];
        var pool = Book.Keys.Where(g => !owned.Contains(g) &&
            (Book[g].Requires is not Gift req || owned.Contains(req))).OrderBy(_ => random.Next()).ToList();
        // Prioritize unseen cards on a reroll, even over a matching school.
        if (avoid != null)
        {
            var fresh = pool.Where(g => !avoid.Contains(g)).ToList();
            pool = fresh.Count >= 3 ? fresh : fresh.Concat(pool.Where(avoid.Contains)).ToList();
        }
        int fav = pool.FindIndex(g => owned.Any(o => Book[o].School == Book[g].School));
        if (fav >= 3 && (avoid == null || !avoid.Contains(pool[fav]))) (pool[0], pool[fav]) = (pool[fav], pool[0]);
        return pool.Take(3).ToArray();
    }
}
