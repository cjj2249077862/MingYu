using Godot;
using System.Linq;
using static System.MathF;

sealed partial class Battle
{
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

            // Sweep with the chain. Keep the radial component small so that
            // light enemies stay inside the return arc and the final slam.
            var axis = Dir(d, h.Locked).Rotated(h.Hand * 1.05f);
            if (!h.Connected)
            {
                bool back = h.Chain == 1;
                Freeze(back ? .038f : .031f, back ? .056f : .042f);
                Impulse?.Invoke(axis * (back ? .126f : .094f));
                SoundAt(back ? Sound.Backhand : Sound.Cut);
            }
            h.Touched.Add(e.Id); e.Mark = 4;
            Fx(Effect.SweepHit, e.Pos, h.Chain == 0 ? .92f : 1.1f, .235f, 0xffb137, end: axis);
            Deal(e, h.Chain == 0 ? 86 : 100, axis * 3.25f, launch: .52f, strikeId: h.StrikeId);
            Register(e);
        }
    }

    void Slam(bool charged)
    {
        var h = Player; var at = h.Pos + h.Locked * 1.64f;
        float power = charged ? h.ChargePower : 1;
        bool full = charged && h.Full;
        int rank = full ? h.Arts[Art.Mountain] : 0;
        float radius = MountainState.Radius(rank);
        if (rank >= 2)
        {
            Mountain.Rank = rank; Mountain.Site = at; Mountain.Age = 0;
        }
        float force = full ? 1.32f : charged ? .73f + power * .38f : 1;
        Effects?.Invoke(new(Effect.Fracture, at, h.Locked, rank > 0 ? radius / 2.15f : force, full ? .79f : .54f, 0xffb23c, Marked: full));
        SoundAt(full ? Sound.HammerFull : charged ? Sound.Hammer : Sound.Slam);
        foreach (var e in Foes)
        {
            if (!e.Alive || at.DistanceTo(e.Pos) > radius + e.Radius) continue;
            bool detonate = full && h.Has(Gift.Hammer) && e.Mark > 0;
            int amount = charged ? (int)Round(120 + 120 * power) : 144;
            if (rank > 0) amount += 80;
            var axis = Dir(e.Pos - h.Pos, h.Locked);
            Fx(detonate ? Effect.Detonate : Effect.Burst, e.Pos, force, .31f, 0xffb237, end: axis);
            Deal(e, amount + (detonate ? 120 : 0), axis * (12 + power * 8), true, full, launch: force, strikeId: h.StrikeId);
            e.Mark = 4;
            if (full)
            {
                if (e.Kind == Role.Pike) { e.Intent = Intent.Track; e.Stagger = .52f; }
                Break(e, 12); if (!h.Connected) h.GiveEnergy();
            }
            if (charged) h.Connected = true; else Register(e);
        }
        if (h.Connected)
        {
            Freeze(full ? .078f : charged ? .043f + .022f * power : .065f, .105f * force);
            Impulse?.Invoke(h.Locked * (.154f * force) + Vector2.Down * (.105f * force));
        }
        h.Connected = true;
    }

    void Gather()
    {
        var h = Player; h.Connected = true;
        int count = 0;
        foreach (var e in Foes.OrderBy(e => e.Pos.DistanceSquaredTo(h.Target)))
        {
            if (!e.Alive || e.Pos.DistanceTo(h.Target) > 3.3f) continue;
            if (e.Light && count < 6)
            {
                count++;
                Effects?.Invoke(new(Effect.Tether, h.Target, e.Pos, 1, .355f, 0x7bf9ec, TargetId: e.Id));
                e.Kick = (h.Target - e.Pos) * 6.1f; e.Stagger = .48f; e.Intent = Intent.Track;
            }
            Deal(e, 30, Vector2.Zero, strikeId: h.StrikeId);
        }
        Fx(Effect.Gather, h.Target, 3.3f, .42f, 0x61e3ed, end: h.Locked);
        if (count > 0)
        {
            SoundAt(Sound.Clasp);
            Impulse?.Invoke(-h.Locked * (.067f + count * .012f));
        }
        if (h.Has(Gift.Magnet)) pulses.Add(new(h.Target, 3.3f, .31f, 0, 90, WaveKind.Magnet));
    }
}
