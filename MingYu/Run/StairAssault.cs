using System;
using System.Linq;
using Godot;
using static Role;

// Five visible waves. Arrival groups obey a single cap even when the drum
// is used with every wave. Sent includes the telegraphed, reserved spots.
sealed class StairAssault(Role[][] groups)
{
    public const int Limit = 20;
    public static readonly int Headcount = Armies().Sum(g => g.Length);
    public readonly int Total = groups.Sum(g => g.Length);
    public int Number = 1, Sent, InWave, Peak, Beats, Fallen;
    public float Interval;
    public bool CompleteWave => InWave == groups[Number - 1].Length;
    public string Grade => Beats switch { 4 => "响彻九霄", 3 => "声震山门", 2 => "雷动长阶", 1 => "一鼓作气", _ => "稳守长阶" };

    public static Role[][] Armies()
    {
        static Role[] Band(int count, params Role[] ranks) =>
            ranks.Concat(Enumerable.Repeat(Blade, count - ranks.Length)).ToArray();
        return [Band(16), Band(18, Pike, Pike, Pike, Pike),
            Band(20, Elite, Caster, Pike, Blade, Blade, Pike, Caster),
            Band(24, Pike, Blade, Blade, Caster, Blade, Blade, Pike, Blade, Blade, Blade, Caster, Pike),
            Band(18, Elite, Elite, Pike, Pike, Blade, Blade, Caster)];
    }

    public Vector2 Landing(Battlefield field, int index, Role role)
    {
        // Two close columns of vanguard, a line of spear tips, mixed rear
        // support, four rushing fronts, then the two captains and escort.
        if (Number <= 2)
        {
            int row = index / 8, lane = index % 8;
            float x = (lane / 2 + .5f) * (Number == 1 ? 1.24f : 1.64f) * (lane % 2 == 0 ? -1 : 1);
            return new(x + (row % 2) * .42f, -field.Z + 4.24f - row * 1.35f - (lane / 2) * .18f);
        }
        Vector2 dir = Number switch
        {
            3 => index % 3 == 0 ? Vector2.Up : index % 3 == 1 ? Vector2.Left : Vector2.Right,
            4 => Vector2.Up.Rotated(index % 4 * Mathf.Pi / 2),
            _ => index < 4 || index % 3 == 0 ? Vector2.Up : index % 3 == 1 ? Vector2.Left : Vector2.Right
        };
        int rank = index / (Number == 4 ? 4 : 3);
        float offset = Number == 5 && index < 4 ? (index % 2 == 0 ? -1 : 1) * (2 + index / 2 * 3)
            : (rank % 2 == 0 ? 1 : -1) * (.85f + (rank / 2) * 1.86f);
        float depth = role switch { Elite => 5.6f, Caster => 1.65f, Pike => 3.29f, _ => 3.8f + rank % 2 };
        return field.Limit(dir * new Vector2(field.X, field.Z) - dir * depth + dir.Orthogonal() * offset);
    }
}

sealed partial class Battle
{
    public bool DrumReady => Assault is { CompleteWave: true } && Assault.Number < Waves &&
        Foes.Count > 2 && Doors.Count == 0 && !Cleared;

    void March(bool first)
    {
        var army = Assault;
        var group = groups[army.Number - 1];
        int slots = Math.Min(StairAssault.Limit - Foes.Count, group.Length - army.InWave);
        if (slots <= 0) return;
        int count = Math.Min(army.Number is 1 or 2 ? 8 : 7, slots);
        for (int i = 0; i < count; i++)
        {
            int j = army.InWave++;
            var role = group[j];
            var at = Field.Expanded ? ExpandedGatePoint(j, army.Number + 2, group.Length, role) : army.Landing(Field, j, role);
            Doors.Add((at, role));
            army.Sent++;
        }
        ClearGates();
        SpawnIn = first ? .53f : .89f;
        army.Interval = army.Number == 1 ? .06f : army.Number == 4 ? .15f : .36f;
        if (army.InWave == count) SoundAt(first ? Sound.Procession : Sound.Drum);
    }

    void AdvanceStairs(float dt)
    {
        var army = Assault;
        bool beat = beatQueued;
        beatQueued = false;
        if (Doors.Count > 0) return;
        if (army.CompleteWave)
        {
            if (army.Number == Waves || Foes.Count > 2 && !beat) return;
            if (beat)
            {
                army.Beats++;
                Fx(Effect.DrumBeat, Player.Pos, 4.8f, .72f, 0xffac42);
                SoundAt(Sound.Procession);
            }
            army.Number++;
            army.InWave = 0;
            army.Interval = 0;
        }
        Dec(ref army.Interval, dt);
        if (Foes.Count <= 2 || army.Interval == 0) March(false);
    }
}
