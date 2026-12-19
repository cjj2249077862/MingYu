using Godot;
using System;
using System.Collections.Generic;

enum Move { Free, Swing, Heavy, Charge, Punch, Ultimate, Dash, Guard }
enum Intent { Track, Wind, Strike, Impact, Rest, Broken }
enum Strike { Slash, Thrust, Hex, Cleave, Quake, Follow, Rush, Verdict, Rain }
enum Effect { Hit, Ring, Smash, Dash, Damage, Text, Bolt, Defend, Warning, Bell, Sparks, Rebound, CounterHit, SwordFall,
    SweepHit, Fracture, Resonance, Toll, Detonate, Burst, Embers,
    SoulPath, SoulRing, SoulFall, Choir, OrbitCut, Tide, Quake, Vortex, Descent,
    LampBreak, ThreadStep, CutStrings, DrumBeat }
enum Sound { Air, Hit, Stab, Ding, Toll, Dash, Hurt, Crack, Select, Thunder, Alert, Victory, Lose, Guard, Parry, Rebound,
    ChainPull, BodyBlow, GoldShatter, CrownBreak, SwordFall,
    SwingOut, SwingBack, Cut, Backhand, Drop, Slam, Charging, ChargeReady, Throw, Hammer, HammerFull,
    PulseHit, MarkBurst, Inhale, GreatBell, Avalanche,
    SoulLow, SoulMid, SoulHigh, Chorus, OrbitTap, Tide, Rumble, Descent,
    Glass, Spool, Pluck, Drum, Procession, ChainWarning }

readonly record struct Notice(Effect Kind, Vector2 At, Vector2 To, float Radius, float Duration, int Tint, string Text = "",
    CounterTier Tier = CounterTier.None, bool Marked = false, int TargetId = 0, int StrikeId = 0);
readonly record struct Command(Vector2 MoveDir, Vector2 Cursor, bool Swing = false, bool Held = false, bool Release = false,
    bool Dodge = false, bool Guard = false, bool E = false, bool R = false, bool GuardPressed = false,
    bool Drum = false);

sealed class Mob
{
    public readonly Role Kind;
    public readonly float Health, Radius;
    public readonly int Id;
    public float Life, Mark, Shock, Air, Stagger, Clock, Duration, Recover, Stance = 100, AttackDist, Angle, Walk, SpawnTime, Recoil;
    public float Launch;
    // World presentation clock at this target's last 万鬼归寂 hit. Presentation
    // only: a defeated body uses it to sample its slowed launch.
    public double ImpactStamp = -1;
    public float Sidestep, FootworkCooldown;
    public Vector2 Footwork;
    public int Sequence;
    public bool Next, Moving, CounterBroken;
    public CounterTier RecoilTier;
    public Vector2 RecoilDir;
    public Vector2 Pos, Face = Vector2.Down, Kick, Aim, Place;
    public Intent Intent;
    public Strike Attack;
    public BossMind Mind;
    public bool Boss => Kind == Role.King;
    public bool Elite => Kind is Role.Elite or Role.Weaver;
    public bool Tough => Boss || Elite;
    public bool Lamp => Kind == Role.Lantern;
    public bool Bound;
    public bool Light => Kind is Role.Blade or Role.Caster;
    public bool Alive => Life > 0;
    public bool Guardable => Attack is not (Strike.Quake or Strike.Hex or Strike.Rain);
    public float ImpactDuration => .16f - (Guardable ? GuardState.Travel : 0);
    public float TimeToHit => Intent switch
    {
        Intent.Wind => Clock + (Guardable ? GuardState.Travel : 0),
        Intent.Strike => Clock,
        _ => float.PositiveInfinity
    };
    // Both the decal and the hit test include the original contact allowances.
    public bool Linear => Attack is Strike.Thrust or Strike.Rush;
    public float Reach => AttackDist + (Linear ? .1f : .08f);
    public float HalfWidth => Attack == Strike.Rush ? .72f : .58f;
    public float HalfAngle => Angle + .04f;
    public bool Covers(Vector2 point)
    {
        var to = point - Place;
        if (Linear)
            return to.Dot(Aim) >= 0 && to.Dot(Aim) <= Reach && MathF.Abs(to.Cross(Aim)) < HalfWidth;
        return to.Length() <= Reach && (!Guardable || MathF.Abs(Aim.AngleTo(to)) < HalfAngle);
    }
    public Mob(Role role, Vector2 p, int id, bool vanguard = false, float healthScale = 1f)
    {
        Kind = role; Pos = p; Id = id;
        Health = Life = role switch { Role.Blade => vanguard ? 150 : 220, Role.Pike => 480, Role.Caster => 180,
            Role.Elite => 1250, Role.Lantern => 780, Role.Weaver => 3400, _ => 8400 };
        // Expedition rooms pass a per-depth multiplier so late packs do not
        // collapse to every rank-five shockwave or charged slam. Legacy rooms,
        // practices and tests leave it at one and keep their exact values.
        if (healthScale != 1f) Health = Life = MathF.Max(1f, MathF.Round(Health * healthScale));
        Radius = Boss ? .89f : Lamp ? .74f : Tough ? .59f : .4f;
        Clock = .25f; SpawnTime = .38f; Walk = id * .65f;
    }
}

sealed class Fighter
{
    public const float PunchTime = .20f, UltimateTime = .35f;
    public const float HeavyTime = .22f, FinisherTime = .26f, ChargeTime = .70f;
    public const float PunchCooldown = 5, CounterWindow = 1.2f;
    public Vector2 Pos, Face = Vector2.Up, Locked, DodgeDir;
    public int Life = 900, Energy, Chain, Combo, Hits, Best, StrikeId;
    public readonly GuardState Guard = new();
    public float Stamina = 100, Invincible, Flash, CoolE, Counter, ComboLeft,
        Charge, Age, Length, Stride, Next, EnergyRegen, DashCool, Stun;
    public bool Stepping, Connected, ReturnHit;
    public Move Action;
    public HashSet<int> Touched = new();
    public readonly List<Gift> Gifts = new();
    public readonly Disciplines Arts = new();
    public bool Has(Gift effect) => Gifts.Contains(effect);
    public bool Full => Charge >= ChargeTime - .005f;
    public float Progress => Length < .001f ? 0 : Math.Clamp(Age / Length, 0, 1);
    public int Hand => Chain % 2 == 1 ? -1 : 1;
    public float SweepPhase(float age) => Mathf.SmoothStep(.07f, Chain == 1 ? .244f : .29f, age);
    public float SweepAt(float age) => Mathf.Lerp(-1.76f, 1.74f, SweepPhase(age)) * Hand;
    public float SweepAngle => SweepAt(Age);
    public float ChargePower => Charge / ChargeTime;
    public Vector2 Impact => Pos + Locked * .87f;
    public void Enter(Vector2 start)
    {
        Pos = start; Face = Vector2.Up; Action = Move.Free; Locked = Face;
        Guard.Reset();
        Flash = Invincible = CoolE = Counter = ComboLeft = Charge = Age = Length = Next = EnergyRegen = DashCool = Stun = 0;
        Stamina = 100; Combo = Chain = Hits = StrikeId = 0; Stepping = Connected = ReturnHit = false; Touched.Clear();
    }
    public void GiveEnergy() => Energy = Math.Min(4, Energy + 1);
}
