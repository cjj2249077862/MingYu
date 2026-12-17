using Godot;
using System;
using System.Collections.Generic;

enum Move { Free, Swing, Heavy, Charge, Pull, Punch, Ultimate, Dash, Guard }
enum Intent { Track, Wind, Strike, Impact, Rest, Broken }
enum Strike { Slash, Thrust, Hex, Cleave, Quake, Follow }
enum Effect { Hit, Ring, Smash, Dash, Damage, Text, Bolt, Defend, Slash, Warning, Bell, Sparks, Rebound }
enum Sound { Air, Hit, Stab, Ding, Toll, Dash, Hurt, Crack, Select, Thunder, Alert, Victory, Lose, Guard, Parry, Rebound }

readonly record struct Notice(Effect Kind, Vector2 At, Vector2 To, float Radius, float Duration, int Tint, string Text = "");
readonly record struct Command(Vector2 MoveDir, Vector2 Cursor, bool Swing = false, bool Held = false, bool Release = false,
    bool Dodge = false, bool Guard = false, bool Q = false, bool E = false, bool R = false, bool GuardPressed = false);

sealed class Mob
{
    public readonly Role Kind;
    public readonly float Health, Radius;
    public readonly int Id;
    public float Life, Mark, Shock, Air, Stagger, Clock, Duration, Recover, Stance = 100, AttackDist, Angle, Walk, SpawnTime, Recoil;
    public int Sequence;
    public bool Next, Moving;
    public Vector2 Pos, Face = Vector2.Down, Kick, Aim, Place;
    public Intent Intent;
    public Strike Attack;
    public bool Boss => Kind == Role.King;
    public bool Tough => Boss || Kind == Role.Elite;
    public bool Light => Kind is Role.Blade or Role.Caster;
    public bool Alive => Life > 0;
    public bool Guardable => Attack is not (Strike.Quake or Strike.Hex);
    public float TimeToHit => Intent switch
    {
        Intent.Wind => Clock + (Guardable ? GuardState.Travel : 0),
        Intent.Strike => Clock,
        _ => float.PositiveInfinity
    };
    public bool Covers(Vector2 point)
    {
        var to = point - Place;
        if (Attack == Strike.Thrust)
            return to.Dot(Aim) >= 0 && to.Dot(Aim) <= AttackDist + .1f && MathF.Abs(to.Cross(Aim)) < .58f;
        return to.Length() <= AttackDist + .08f && (!Guardable || MathF.Abs(Aim.AngleTo(to)) < Angle + .04f);
    }
    public Mob(Role role, Vector2 p, int id)
    {
        Kind = role; Pos = p; Id = id;
        Health = Life = role switch { Role.Blade => 220, Role.Pike => 480, Role.Caster => 180, Role.Elite => 1250, _ => 8400 };
        Radius = Boss ? .89f : Tough ? .59f : .4f;
        Clock = .25f; SpawnTime = .38f; Walk = id * .65f;
    }
}

sealed class Fighter
{
    public const float PunchTime = .20f;
    public Vector2 Pos, Face = Vector2.Up, Locked, Target, DodgeDir;
    public int Life = 900, Energy, Chain, Combo, Hits, Best;
    public readonly GuardState Guard = new();
    public float Stamina = 100, Invincible, Flash, CoolQ, CoolE, Counter, ComboLeft,
        Charge, Age, Length, Stride, Next, EnergyRegen, DashCool, Stun;
    public bool Stepping, Connected, ReturnHit;
    public Move Action;
    public HashSet<int> Touched = new();
    public readonly List<Gift> Gifts = new();
    public bool Has(Gift effect) => Gifts.Contains(effect);
    public bool Full => Charge >= .695f;
    public float Progress => Length < .001f ? 0 : Math.Clamp(Age / Length, 0, 1);
    public int Hand => Chain % 2 == 1 ? -1 : 1;
    public float SweepAngle => Action == Move.Swing && Chain < 2 ?
        Mathf.Lerp(-1.76f, 1.74f, Mathf.SmoothStep(0, 1, Math.Clamp((Age - .07f) / .22f, 0, 1))) * Hand : 0;
    public Vector2 Impact => Pos + Locked * .87f;
    public void Enter(Vector2 start)
    {
        Pos = start; Face = Vector2.Up; Action = Move.Free; Target = Locked = Face;
        Guard.Reset();
        Flash = Invincible = CoolE = CoolQ = Counter = ComboLeft = Charge = Age = Length = Next = EnergyRegen = DashCool = Stun = 0;
        Stamina = 100; Combo = Chain = Hits = 0; Stepping = Connected = ReturnHit = false; Touched.Clear();
    }
    public void GiveEnergy() => Energy = Math.Min(4, Energy + 1);
}
