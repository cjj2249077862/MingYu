using System;
using System.Collections.Generic;
using Godot;
using static Role;

static class Rooms
{
    public const int Finale = 5, Siege = 3, Recovery = 90;
    public static bool HasChoice(int station) => station is 2 or 4;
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
        Finale => [[King]],
        _ => throw new ArgumentOutOfRangeException(nameof(n))
    };
    public static Vector2 Spawn(int i, int count, int gate, Vector2 player)
    {
        float phase = (i + .36f) * Mathf.Tau / count + gate * .97f;
        var p = new Vector2(9.45f * Mathf.Cos(phase), 5.67f * Mathf.Sin(phase));
        if (p.DistanceSquaredTo(player) < 12.25f) p = -p;
        return p;
    }
}
