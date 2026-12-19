using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static Role;

enum ExpeditionRoomKind { Normal, Elite, Boss }

sealed class ExpeditionRoom
{
    public int Depth { get; init; }
    public ExpeditionRoomKind Kind { get; init; }
    public Site Site { get; init; }
    public string Name { get; init; }
    public string Brief { get; init; }
    public Role[][] Groups { get; init; } = [];
    public int EnemyCount => Groups.Sum(group => group.Length);
    public ExpeditionLayout Layout => ExpeditionPaths.For(Site, Kind);
    public string KindName => ExpeditionCatalog.KindName(Kind);
    public string RewardHint => Kind switch
    {
        ExpeditionRoomKind.Normal => "战后可选调息或技能钟印",
        ExpeditionRoomKind.Elite => "战后可得新流派或精进现有流派",
        _ => "寂照寺的尽头 · 无面天王"
    };
}

// The expedition reuses the ten 0.2 arenas, but not their old multi-entrance
// scripts. Enemies arrive in thick forward squads; each new squad is chosen
// in front of the hero's current advance, never behind or on a rear post.
static class ExpeditionCatalog
{
    public const int Floors = 8;
    // Moderate per-room health growth for expedition enemies only. It is
    // deliberately shallower than the hero's rank/seal damage growth so
    // late rooms stop being one-shot while normal sweeps still clear packs.
    // Index is the one-based room depth.
    static readonly float[] HealthByDepth = [1f, 1.00f, 1.05f, 1.12f, 1.22f, 1.34f, 1.48f, 1.62f, 1.75f];
    public static float HealthScale(int depth) => HealthByDepth[Math.Clamp(depth, 1, Floors)];
    sealed record Template(Site Site, string Name, string Brief, bool Weaver = false);
    static readonly Template[] Normals =
    [
        new(Site.Crossroads, "鬼市街口", "摊灯未熄，街口已有刀鬼拦路。"),
        new(Site.LanternRow, "灯笼巷", "从东南花灯巷折向西北，破开灯下枪阵。"),
        new(Site.SealedCourt, "封门巷", "从西封院穿中庭，留心北门前的投符鬼。"),
        new(Site.Bridgehead, "桥头", "穿过两侧水埠的夹击，杀到北桥头。"),
        new(Site.Causeway, "守桥路", "沿栈道自东南向西北推进，逐层拆开拦路鬼阵。"),
        new(Site.AgainstFlow, "逆行路", "逆着灯河走完斜街，出口在前方高台之后。"),
        new(Site.SpiritMarket, "招魂灯市", "灯影深处，鬼兵聚在灯院之间。"),
        new(Site.Playhouse, "百鬼戏台", "从西观廊穿正厅到后台，幕后还有刀枪声。"),
        new(Site.Stairway, "万鬼长阶", "从西侧步道上阶，沿东悬廊杀出重围。"),
        new(Site.Sanctuary, "寂照寺前院", "沿东回廊入寺，穿过佛坪直抵北供台。")
    ];
    static readonly Template[] Elites =
    [
        new(Site.Crossroads, "鬼市街口 · 夜巡统领", "街市灯下，巡街统领带鬼卒守住去路。"),
        new(Site.LanternRow, "灯笼巷 · 折灯统领", "统领立在长街转角，先破刀势才能向前。"),
        new(Site.SealedCourt, "封门巷 · 镇门统领", "统领把守东院，穿过残墙向北门突围。"),
        new(Site.Bridgehead, "断桥头 · 巡桥统领", "桥面狭窄，统领与枪卫前后呼应。"),
        new(Site.Causeway, "守桥路 · 夹道统领", "冲过西回廊，沿栈道向东北上桥。"),
        new(Site.AgainstFlow, "逆行路 · 逆潮统领", "统领封住西侧院，从中庭杀上北悬廊。"),
        new(Site.SpiritMarket, "招魂灯市 · 守灯统领", "从西灯院破阵，沿北灯街杀到祠前。"),
        new(Site.Playhouse, "百鬼戏台 · 牵丝戏师", "幕后金线未断，戏师亲自登台。", true),
        new(Site.Stairway, "万鬼长阶 · 踏阶统领", "穿过东侧步道，沿西悬廊杀出重围。"),
        new(Site.Sanctuary, "寂照寺 · 护坛统领", "护坛统领守在寺前，钟声在北供台回荡。")
    ];

    public static string KindName(ExpeditionRoomKind kind) => kind switch
    {
        ExpeditionRoomKind.Normal => "普通房", ExpeditionRoomKind.Elite => "精英房", _ => "首领房"
    };
    public static int Tint(ExpeditionRoomKind kind) => kind switch
    {
        ExpeditionRoomKind.Normal => 0x67ddd0, ExpeditionRoomKind.Elite => 0xff995b, _ => 0xffd36d
    };
    public static ExpeditionRoom Opening() => new()
    {
        Depth = 1, Kind = ExpeditionRoomKind.Normal, Site = Site.Crossroads, Name = "鬼市街口",
        Brief = "摊灯未熄，街口已有刀鬼拦路。", Groups = Squads(Site.Crossroads, ExpeditionRoomKind.Normal, 1, false, 0)
    };

    static ExpeditionRoom Boss(Site site, string name, string brief) => new()
    {
        Depth = Floors, Kind = ExpeditionRoomKind.Boss, Site = site, Name = name, Brief = brief, Groups = [[King]]
    };
    static Template Pick(Template[] source, Random rng, HashSet<Site> banned, int depth, bool elites)
    {
        var pool = source.Where(t => !banned.Contains(t.Site) && (!elites || !t.Weaver || depth >= 4)).ToArray();
        if (pool.Length == 0) pool = source.Where(t => !banned.Contains(t.Site)).ToArray();
        if (pool.Length == 0) pool = source;
        var pick = pool[rng.Next(pool.Length)];
        banned.Add(pick.Site);
        return pick;
    }
    static ExpeditionRoom Create(int depth, ExpeditionRoomKind kind, Template template, Random rng)
    {
        int pick = kind == ExpeditionRoomKind.Normal ? rng.Next(3) : 0;
        return new()
        {
            Depth = depth, Kind = kind, Site = template.Site, Name = template.Name,
            Brief = template.Brief, Groups = Squads(template.Site, kind, depth, template.Weaver, pick)
        };
    }

    // Keep the 0.4.2 role budgets. Deal reinforcements across this route's
    // actual stops, putting ranged guards behind blades on alternating bends.
    static Role[][] Squads(Site site, ExpeditionRoomKind kind, int depth, bool weaver, int pick)
    {
        bool elite = kind == ExpeditionRoomKind.Elite;
        (int total, int spears, int seals) = (elite, weaver, depth) switch
        {
            (false, _, 1) => (20, 0, 0),
            (false, _, 2) => (24, 6, 3),
            (false, _, <= 4) => (28, 7, 3),
            (false, _, _) => (32, 7, 3),
            (_, true, < 5) => (22, 3, 1),
            (_, true, _) => (28, 5, 2),
            (_, _, <= 2) => (22, 4, 2),
            (_, _, <= 4) => (26, 5, 2),
            _ => (30, 6, 2)
        };
        int count = ExpeditionPaths.For(site, kind).Stations.Length;
        var groups = new Role[count][];
        // A five-strong screen can overlap the next squad at the first
        // turn. Keep at least three slots for every later encounter.
        int opening = Math.Min(total - 3 * (count - 2), (total + 8) / 3);
        int tail = total - opening;
        for (int i = 0; i < count; i++)
        {
            int size = i == 0 ? 5 : i == 1 ? opening - 5 :
                tail / (count - 2) + ((i - 2 + pick) % (count - 2) < tail % (count - 2) ? 1 : 0);
            var squad = groups[i] = new Role[size];
            Array.Fill(squad, Blade);
            if (elite && i == 0) squad[0] = weaver ? Weaver : Elite;
            int end = size;
            if ((i + 1) * seals / count > i * seals / count) squad[--end] = Caster;
            int slot = (i + pick) % count;
            int pikes = (slot + 1) * spears / count - slot * spears / count;
            for (int n = 0; n < pikes; n++) squad[--end] = Pike;
        }
        return groups;
    }

    static void Shuffle<T>(T[] items, Random rng)
    {
        for (int i = items.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    // Every non-boss room offers two or three next-step doors. The elite door
    // is shuffled among the gates; the last two doors always lead to the boss.
    public static ExpeditionRoom[] MakeExits(ExpeditionRoom current, IReadOnlyList<ExpeditionRoom> visited, Random rng)
    {
        int next = current.Depth + 1;
        if (next > Floors) return [];
        if (next == Floors)
        {
            ExpeditionRoom[] candidates = [Boss(Site.Sanctuary, "寂照寺 · 无面天王", "莲台尽头，无面天王持剑相候。"),
                Boss(Site.Stairway, "万鬼长阶 · 无面天王", "九百阶之上，无面天王挡住了最后一夜。"),
                Boss(Site.Playhouse, "百鬼戏台 · 无面天王", "锣鼓已歇，无面天王在正厅尽头按剑而立。")];
            Shuffle(candidates, rng);
            return candidates.Where(room => room.Site != current.Site).Take(2).ToArray();
        }
        int count = next is 3 or 5 ? 3 : 2;
        ExpeditionRoomKind[] kinds = count == 3 ? [ExpeditionRoomKind.Normal, ExpeditionRoomKind.Elite, ExpeditionRoomKind.Normal]
            : [ExpeditionRoomKind.Normal, ExpeditionRoomKind.Elite];
        Shuffle(kinds, rng);
        var banned = new HashSet<Site> { current.Site };
        for (int i = Math.Max(0, visited.Count - 2); i < visited.Count; i++) banned.Add(visited[i].Site);
        var result = new ExpeditionRoom[count];
        for (int i = 0; i < count; i++)
        {
            bool elite = kinds[i] == ExpeditionRoomKind.Elite;
            var t = Pick(elite ? Elites : Normals, rng, banned, next, elite);
            result[i] = Create(next, kinds[i], t, rng);
        }
        return result;
    }
}
