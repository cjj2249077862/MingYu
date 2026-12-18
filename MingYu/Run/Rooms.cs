using System;
using static Role;

static class Rooms
{
    public const int Siege = 3, Fork = 5, Stairs = 6, Finale = 7, Recovery = 90;
    public static bool HasChoice(int station) => station is 2 or 4 or Fork;
    public static bool GivesRank(int station) => station < Fork;
    public static bool GivesGift(int station) => station <= Fork;
    public static void ApplyRecovery(Battle battle)
    {
        if (HasChoice(battle.Stage) && !battle.Hard)
            battle.Player.Life = Math.Min(900, battle.Player.Life + Recovery);
    }
    public static string Label(int n, bool hard) => n switch
    {
        1 => "鬼市街口",
        2 => hard ? "封门巷" : "灯笼巷",
        3 => "桥头围攻",
        4 => hard ? "逆行路" : "守桥路",
        Fork => hard ? "百鬼戏台" : "招魂灯市",
        Stairs => "万鬼长阶",
        Finale => "寂照寺",
        _ => throw new ArgumentOutOfRangeException(nameof(n))
    };
    public static Role[][] Groups(int n, bool hard) => n switch
    {
        1 => [[Blade, Blade, Blade], [Blade, Blade, Blade, Blade, Blade, Pike]],
        2 when hard => [[Blade, Blade, Blade, Blade, Pike], [Elite, Blade, Blade, Blade, Blade, Blade]],
        2 => [[Blade, Blade, Blade, Blade, Pike], [Pike, Blade, Blade, Pike, Blade], [Blade, Pike, Blade, Blade, Blade, Blade]],
        3 => [[Blade,Blade,Blade,Blade,Pike,Blade],
            [Pike,Blade,Blade,Blade,Blade,Pike,Blade,Blade],
            [Blade,Blade,Pike,Blade,Caster,Blade,Pike,Blade,Blade,Blade],
            [Blade,Pike,Blade,Caster,Blade,Blade,Blade,Blade,Pike,Caster,Blade,Blade]],
        4 when hard => [[Blade, Pike, Caster, Blade, Pike, Blade], [Elite, Caster, Blade, Blade, Blade], [Elite, Caster, Caster, Blade, Blade, Blade, Blade, Blade]],
        4 => [[Pike, Blade, Blade, Blade, Blade, Blade, Pike, Blade], [Caster, Blade, Pike, Blade, Blade], [Blade, Blade, Pike, Blade, Pike, Blade, Blade, Blade]],
        Fork when hard => [[Weaver, Pike, Pike, Blade, Blade, Blade, Blade],
            [Pike, Blade, Blade, Blade, Blade]],
        Fork => [[Lantern, Lantern, Lantern, Blade, Blade, Blade, Blade, Pike, Pike]],
        Stairs => StairAssault.Armies(),
        Finale => [[King]],
        _ => throw new ArgumentOutOfRangeException(nameof(n))
    };
}
