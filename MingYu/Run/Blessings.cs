using System;
using System.Collections.Generic;
using System.Linq;

enum Gift { Lightning, Relay, Magnet, Solo, Quick, Echo, Wide, Hammer, Return, Choir, Counter, Iron, Shatter, Cure, Crush }
record Inscription(string Name,string Text,Gift? Requires=null);
static class Blessings
{
    public static readonly Inscription[] Book={
        new("引雷","普攻每命中三次，落雷造成 100 点伤害，再传向一名近敌。"),
        new("走电","每道落雷额外传向两个不同的目标。",Gift.Lightning),
        new("牵星","锁魂收拢时，落雷对范围内敌人造成 90 点伤害。"),
        new("独雷","落雷只打中一个目标时，追加 140 点雷伤。",Gift.Lightning),
        new("霹雳归钟","每触发一次引雷，震魂拳的冷却缩短 0.6 秒。",Gift.Lightning),
        new("一钟两响","震魂拳落下 0.45 秒后，原地追加 60 点余波伤害。"),
        new("洪声","震魂拳和万鬼归寂的震荡半径增加 25%。"),
        new("重锤","满蓄重击引爆已有金纹，追加 120 点伤害，再挂金纹。"),
        new("回音壁","一钟两响的余波会为击中的敌人补上金纹。",Gift.Echo),
        new("百鬼同哭","大招引爆至少四道金纹后，立即重置锁魂。"),
        new("借力","完美格挡后的震魂拳反击追加 160 点伤害。"),
        new("铁衣","普通格挡消耗的体力从 25 降为 15。"),
        new("破阵","完美格挡给敌人挂上金纹，并使普通敌人失衡。"),
        new("还魂","完美格挡后反击命中，恢复 30 点生命。每次反击一次。"),
        new("断岳","反击额外削减首领 15 点架势，对精英多造成 100 点伤害。")
    };
    public static string Name(Gift g)=>Book[(int)g].Name;
    public static int School(Gift g)=>(int)g/5;
    public static string SchoolName(Gift g)=>new[]{"雷霆","震荡","反击"}[School(g)];
    public static Gift[] Deal(List<Gift> owned,Random random,Gift[] avoid=null)
    {
        if(owned.Count==0)return new[]{Gift.Lightning,Gift.Echo,Gift.Counter};
        var pool=Enum.GetValues<Gift>().Where(g=>!owned.Contains(g)&&
            (Book[(int)g].Requires is not Gift req||owned.Contains(req))).OrderBy(_=>random.Next()).ToList();
        bool Same(Gift g)=>owned.Any(o=>School(o)==School(g));
        if(avoid!=null)pool=pool.OrderBy(g=>avoid.Contains(g)).ToList();
        int fav=pool.FindIndex(Same);
        if(fav>=3)(pool[0],pool[fav])=(pool[fav],pool[0]);
        return pool.Take(3).ToArray();
    }
}
