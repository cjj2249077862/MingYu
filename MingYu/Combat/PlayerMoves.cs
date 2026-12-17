using System;
using Godot;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;

sealed partial class Battle
{
    Move buffer;
    float bufferTime, swingBuffer;
    void Capture(Command c)
    {
        Player.Guard.Capture(c);
        if (c.Swing) swingBuffer = .12f;
        var m = c.Dodge ? Move.Dash : c.R ? Move.Ultimate : c.E ? Move.Punch : c.Q ? Move.Pull :
            c.Release ? Move.Heavy : Move.Free;
        if (m == Move.Free) return;
        buffer = m; bufferTime = .16f;
    }
    void Control(float dt, Command c)
    {
        var h = Player; h.Age += dt;
        Dec(ref h.Counter, dt); Dec(ref h.Flash, dt); Dec(ref h.Invincible, dt); Dec(ref h.Stun, dt);
        Dec(ref h.CoolQ, dt); Dec(ref h.CoolE, dt); Dec(ref h.ComboLeft, dt);
        h.Guard.Tick(dt, h);
        Dec(ref h.DashCool, dt); Dec(ref h.EnergyRegen, dt); Dec(ref h.Next, dt);
        if (h.EnergyRegen == 0) h.Stamina = Min(100, h.Stamina + 25 * dt);
        if (h.ComboLeft == 0) h.Combo = 0;
        Dec(ref bufferTime, dt); Dec(ref swingBuffer, dt); if (bufferTime <= 0) buffer = Move.Free;
        if (h.Stun > 0) return;
        var aim = Dir(c.Cursor - h.Pos, h.Face);
        void Enter(Move m, float length)
        {
            if (m != Move.Guard) h.Guard.Close();
            h.Action = m; h.Age = 0; h.Length = length; h.Connected = false; h.Touched.Clear();
            h.Locked = aim; h.Face = aim; buffer = Move.Free; h.ReturnHit = false;
        }
        if (h.Length > 0 && h.Age >= h.Length)
        {
            h.Action = Move.Free; h.Length = 0; h.Age = 0;
        }
        if (h.Action == Move.Guard && !c.Guard && !h.Guard.Perfect) h.Action = Move.Free;
        bool interrupt = h.Action is Move.Free or Move.Charge or Move.Guard ||
            h.Action == Move.Swing && h.Age > .21f || h.Action == Move.Heavy && h.Age > .28f;
        if (buffer == Move.Dash && interrupt && h.Stamina >= 35 && h.DashCool == 0)
        {
            Enter(Move.Dash, .178f); h.Stamina -= 35; h.EnergyRegen = .6f; h.DashCool = .31f; h.Invincible = .19f;
            h.DodgeDir = Dir(c.MoveDir, aim);
            Fx(Effect.Dash, h.Pos, 1, .25f, 0x9ddad8, "", h.Pos + h.DodgeDir * 3); SoundAt(Sound.Dash);
        }
        if (h.Action == Move.Dash) { h.Pos = Bounds(h.Pos + h.DodgeDir * (17f * dt)); return; }
        if (h.Guard.Perfect && GuardState.CanRaise(h)) Enter(Move.Guard, 0);
        if (h.Action == Move.Charge)
        {
            h.Charge = Min(.7f, h.Charge + dt); h.Face = aim;
            if (!c.Held || buffer == Move.Heavy) { Enter(Move.Heavy, .54f); SoundAt(Sound.Air); }
        }
        // Holding the attack button through a parry should not eat a quick E.
        bool counterCancel = h.Counter > 0 && h.Action == Move.Swing;
        if ((interrupt || counterCancel) && buffer == Move.Punch && (h.CoolE <= 0 || h.Counter > 0))
        {
            Enter(Move.Punch, .42f); h.CoolE = 5; h.ReturnHit = h.Counter > 0; h.Counter = 0;
        }
        else if (interrupt && buffer == Move.Ultimate && h.Energy == 4)
        {
            Enter(Move.Ultimate, .62f); h.Energy = 0; h.Invincible = .78f;
        }
        else if (interrupt && buffer == Move.Pull && h.CoolQ <= 0)
        {
            Enter(Move.Pull, .31f); h.CoolQ = 6; h.Target = Bounds(h.Pos + (c.Cursor - h.Pos).LimitLength(7));
        }
        else if (c.Guard && GuardState.CanRaise(h)) Enter(Move.Guard, 0);
        if (h.Action == Move.Free)
        {
            h.Face = aim;
            if (c.Held) { Enter(Move.Charge, 0); h.Charge = 0; }
            else if (swingBuffer > 0)
            {
                swingBuffer = 0;
                h.Chain = h.Next > 0 ? (h.Chain + 1) % 3 : 0; h.Next = .96f;
                Enter(Move.Swing, h.Chain == 2 ? .52f : .36f);
                SoundAt(Sound.Air);
            }
        }
        if (h.Action == Move.Guard) h.Face = aim;
        float speed = h.Action switch { Move.Free => 5.88f, Move.Charge or Move.Guard => 2.36f, Move.Swing => 3.88f, _ => .87f };
        h.Stepping = c.MoveDir.LengthSquared() > .04f;
        h.Stride += dt * speed * .23f;
        h.Pos = Bounds(h.Pos + c.MoveDir.LimitLength() * speed * dt);
        switch (h.Action)
        {
            case Move.Swing:
                if (h.Chain < 2 && h.Age >= .08f && h.Age <= .32f) Sweep();
                if (h.Chain == 2 && !h.Connected && h.Age >= .26f) Slam(false); break;
            case Move.Heavy: if (!h.Connected && h.Age >= .22f) Slam(true); break;
            case Move.Pull: if (!h.Connected && h.Age >= .15f) Gather(); break;
            case Move.Punch: if (!h.Connected && h.Age >= Fighter.PunchTime) Punch(false); break;
            case Move.Ultimate: if (!h.Connected && h.Age >= .35f) Punch(true); break;
        }
    }
    void Register(Mob e)
    {
        var h = Player;
        if (h.Connected) return;
        h.Connected = true;
        if (h.Chain == 2) h.GiveEnergy();
        if (h.Has(Gift.Lightning) && ++h.Hits % 3 == 0)
        {
            if (h.Has(Gift.Quick)) h.CoolE = Max(0, h.CoolE - .6f);
            Lightning(e);
        }
    }
    void Sweep()
    {
        var h = Player;
        foreach (var e in Foes)
        {
            if (!e.Alive || h.Touched.Contains(e.Id)) continue;
            var d = e.Pos - h.Pos;
            float dist = d.Length();
            if (dist > 3.04f + e.Radius || Abs(h.Locked.AngleTo(d)) > 1.8f) continue;
            if (dist > 1.32f && Abs(h.Locked.AngleTo(d) - h.SweepAngle) > .57f) continue;
            if (!h.Connected) { Freeze(.031f, .062f); SoundAt(Sound.Hit); }
            h.Touched.Add(e.Id); e.Mark = 4;
            Deal(e, h.Chain == 0 ? 86 : 100, Dir(d, h.Locked) * 3.25f);
            Register(e);
        }
    }
    void Slam(bool charged)
    {
        var h = Player; var at = h.Pos + h.Locked * 1.64f;
        float power = charged ? h.Charge / .7f : 1;
        Fx(Effect.Ring, at, 2.27f, .27f, 0xffb653);
        SoundAt(Sound.Crack);
        foreach (var e in Foes)
        {
            if (!e.Alive || at.DistanceTo(e.Pos) > 2.02f + e.Radius) continue;
            bool full = charged && h.Full;
            bool detonate = full && h.Has(Gift.Hammer) && e.Mark > 0;
            int amount = charged ? (int)Round(120 + 120 * power) : 144;
            Deal(e, amount + (detonate ? 120 : 0), Dir(e.Pos - h.Pos, h.Locked) * (12 + power * 8), true, full);
            e.Mark = 4;
            if (full)
            {
                if (e.Kind == Role.Pike) { e.Intent = Intent.Track; e.Stagger = .52f; }
                Break(e, 12); if (!h.Connected) h.GiveEnergy();
            }
            if (charged) h.Connected = true; else Register(e);
        }
        if (h.Connected) Freeze(.065f, .17f);
        h.Connected = true;
    }
    void Gather()
    {
        var h = Player; h.Connected = true;
        Fx(Effect.Bolt, h.Pos, 1, .18f, 0xfbd88c, "", h.Target);
        Fx(Effect.Ring, h.Target, -3, .32f, 0x56e3f1);
        SoundAt(Sound.Dash); int count = 0;
        foreach (var e in Foes.OrderBy(e => e.Pos.DistanceSquaredTo(h.Target)))
        {
            if (!e.Alive || e.Pos.DistanceTo(h.Target) > 3.3f) continue;
            if (e.Light && count++ < 6) { e.Kick = (h.Target - e.Pos) * 6.1f; e.Stagger = .48f; e.Intent = Intent.Track; }
            Deal(e, 30, Vector2.Zero);
        }
        if (h.Has(Gift.Magnet)) pulses.Add(new(h.Target, 3.3f, .31f, 0, 90, WaveKind.Magnet));
    }
    void Lightning(Mob first)
    {
        var h = Player; var seen = new HashSet<Mob>(); var next = first;
        int hops = h.Has(Gift.Relay) ? 4 : 2;
        Vector2 pos = first.Pos + new Vector2(.43f, -4);
        SoundAt(Sound.Thunder);
        while (next != null && seen.Count < hops)
        {
            seen.Add(next); Fx(Effect.Bolt, pos, 1, .31f, 0x80eeff, "", next.Pos);
            pos = next.Pos; Deal(next, 100, Vector2.Zero, false);
            next = Foes.Where(e => e.Alive && !seen.Contains(e) && e.Pos.DistanceSquaredTo(pos) < 25).MinBy(e => e.Pos.DistanceSquaredTo(pos));
        }
        if (seen.Count == 1 && h.Has(Gift.Solo)) Deal(first, 140, Vector2.Zero, false, true);
    }
}
