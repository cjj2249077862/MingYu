using Godot;
using System;
using System.Linq;
using static System.MathF;

sealed partial class Battle
{
    void Think(Mob e, float dt)
    {
        var h = Player;
        Dec(ref e.Shock, dt); Dec(ref e.Air, dt); Dec(ref e.Mark, dt); Dec(ref e.Stagger, dt); Dec(ref e.SpawnTime, dt);
        Dec(ref e.Recoil, dt);
        e.Moving = false;
        if (e.Lamp || Play != null && Play.Holds(e)) return;
        e.Pos = Bounds(e.Pos + e.Kick * dt); e.Kick *= Exp(-7f * dt);
        if (e.Stagger > 0 || e.SpawnTime > 0) return;
        float lastClock = e.Clock;
        Dec(ref e.Clock, dt);
        var to = h.Pos - e.Pos; var d = Dir(to, e.Face); float distance = to.Length();
        switch (e.Intent)
        {
            case Intent.Track:
                e.Face = d;
                float reach = e.Kind switch { Role.King => 4.45f, Role.Caster => 9.3f, Role.Blade => 1.44f, Role.Elite => 3.47f, Role.Weaver => 2.73f, _ => 3.08f };
                if (Approach(e, d, distance, reach, dt)) break;
                if (e.Clock <= 0)
                {
                    bool hex = e.Kind == Role.Caster;
                    int count = Foes.Count(o => o.Intent is Intent.Wind or Intent.Strike && (o.Kind == Role.Caster) == hex);
                    if (count < (hex ? 1 : Stage == 1 ? 2 : 3) && (hex || !Tactics || WorldClock >= nextMelee))
                    {
                        Prepare(e, d, false);
                        if (Tactics && !hex) nextMelee = WorldClock + (Stage == 1 ? .27 : e.Tough ? .32 : .18);
                    }
                    else e.Clock = .14f;
                }
                break;
            case Intent.Wind:
                if (e.Attack != Strike.Hex && e.Clock > Min(.35f, e.Duration * .48f)) e.Face = e.Aim = d;
                if (e.Clock > .00001f) break;
                if (!e.Guardable) Impact(e);
                else
                {
                    e.Intent = Intent.Strike;
                    e.Clock = GuardState.Travel;
                }
                break;
            case Intent.Strike:
                if (e.Clock <= .00001f) Impact(e);
                break;
            case Intent.Impact:
                if (e.Clock == 0)
                {
                    if (e.Next) { Prepare(e, d, true); return; }
                    e.Intent = Intent.Rest; e.Clock = e.Recover;
                }
                break;
            case Intent.Rest:
                if (e.Clock == 0) e.Intent = Intent.Track;
                break;
            case Intent.Broken:
                if (e.CounterBroken && lastClock > CounterImpact.SwordTime && e.Clock <= CounterImpact.SwordTime)
                {
                    SoundAt(Sound.SwordFall);
                    Fx(Effect.SwordFall, e.Pos, 1, .56f, 0xffb455, end: e.Face);
                }
                if (e.Clock == 0) { e.Stance = 100; e.Intent = Intent.Track; e.CounterBroken = false; }
                break;
        }
    }
    void Prepare(Mob e, Vector2 d, bool follow)
    {
        e.Next = false;
        e.Attack = e.Kind switch
        {
            Role.Blade or Role.Weaver => Strike.Slash,
            Role.Caster => Strike.Hex,
            Role.Elite when follow => Strike.Follow,
            Role.King when follow => Strike.Follow,
            Role.King when e.Sequence % 3 == 1 => Strike.Quake,
            Role.King => Strike.Cleave,
            _ => Strike.Thrust
        };
        if (!follow)
        {
            e.Sequence++;
            e.Next = e.Kind == Role.Elite || (e.Boss && e.Life <= e.Health * .5f && e.Attack == Strike.Cleave && e.Sequence % 3 == 0);
        }
        var (range, span, time, recovery) = e.Attack switch
        {
            Strike.Slash when e.Kind == Role.Weaver => (3.32f, 1.24f, .88f, 1.03f),
            Strike.Slash => (1.98f, 1.41f, .67f, 1.1f),
            Strike.Hex => (1.53f, PI, 1.12f, 1.86f),
            Strike.Thrust => (e.Tough ? 4.3f : 3.93f, 0f, .93f, 1.05f),
            Strike.Quake => (5.96f, PI, 1.4f, 1.6f),
            Strike.Follow => (e.Boss ? 5.38f : 3.7f, 1.52f, .49f, e.Boss ? 1.8f : 1.3f),
            _ => (5.53f, 1.07f, 1f, 1.2f)
        };
        e.AttackDist = range; e.Angle = span; e.Duration = e.Clock = time; e.Recover = recovery;
        e.Place = e.Attack == Strike.Hex ? Player.Pos : e.Pos;
        e.Aim = e.Face = d; e.Intent = Intent.Wind;
        if (!e.Light || e.Kind == Role.Caster) SoundAt(Sound.Alert);
    }
    void Impact(Mob e)
    {
        bool floor = !e.Guardable;
        // Move the damage point into the original strike animation without
        // extending the interval to the next attack.
        e.Intent = Intent.Impact;
        e.Clock = floor ? .16f : .16f - GuardState.Travel;
        if (floor) Fx(Effect.Ring, e.Place, e.AttackDist, .37f, 0xff5965);
        else Fx(Effect.Slash, e.Place, e.AttackDist, .23f, 0xff7754, "", e.Aim);
        if (e.Tough) { SoundAt(Sound.Stab); Shake?.Invoke(.085f); }
        if (!e.Covers(Player.Pos)) return;
        int amount = e.Attack switch
        {
            Strike.Slash => e.Kind == Role.Weaver ? 96 : 60,
            Strike.Hex => 75,
            Strike.Thrust => 110,
            Strike.Quake => 180,
            Strike.Follow => e.Boss ? 120 : 140,
            _ => 150
        };
        Hurt(e, e.Bound ? amount * 5 / 4 : amount, !floor);
    }
}
