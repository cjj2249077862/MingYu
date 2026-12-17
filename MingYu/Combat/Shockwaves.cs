using System;
using Godot;
using System.Collections.Generic;

sealed partial class Battle
{
    enum WaveKind { Punch, Counter, Ultimate, Echo, Magnet }
    sealed class Pulse(Vector2 pos, float radius, float delay, float travel, int power, WaveKind type, bool rebound = false)
    {
        public readonly Vector2 Center = pos;
        public readonly float Radius = radius, Travel = travel;
        public readonly int Power = power;
        public readonly WaveKind Type = type;
        public readonly bool Rebound = rebound;
        public float Age = -delay;
        public int Count;
        public bool Started;
        public HashSet<int> Hit = new();
    }
    readonly List<Pulse> pulses = new();
    void Punch(bool big)
    {
        var h = Player; h.Connected = true;
        bool rebound = !big && h.ReturnHit && SlowMotion.Active;
        if (rebound)
        {
            // The fist meets the bell now, even when the wave will miss.
            SlowMotion.Reset();
            Fx(Effect.Rebound, h.Impact, 1, .29f, 0xffda83);
        }
        float radius = (big ? 7f : 3.5f) * (h.Has(Gift.Wide) ? 1.25f : 1);
        var kind = big ? WaveKind.Ultimate : h.ReturnHit ? WaveKind.Counter : WaveKind.Punch;
        pulses.Add(new(h.Impact, radius, 0, big ? .45f : .14f, big ? 312 : 120, kind, rebound));
        if (!big && h.Has(Gift.Echo)) pulses.Add(new(h.Impact, radius, .45f, .14f, 60, WaveKind.Echo));
        Fx(Effect.Bell, h.Impact, big ? 2 : 1, .5f, 0xffdc68);
        SoundAt(big ? Sound.Toll : rebound ? Sound.Rebound : Sound.Ding);
        if (big) Fx(Effect.Text, h.Pos, 1, 1, 0xffdc68, "万鬼归寂");
        Shake?.Invoke(big ? .25f : rebound ? .2f : .12f);
    }
    void TickPulses(float dt)
    {
        var h = Player;
        for (int i = pulses.Count - 1; i >= 0; i--)
        {
            var w = pulses[i]; w.Age += dt;
            if (w.Age < 0) continue;
            bool big = w.Type == WaveKind.Ultimate, counter = w.Type == WaveKind.Counter;
            bool direct = big || counter || w.Type == WaveKind.Punch;
            if (!w.Started)
            {
                w.Started = true;
                int color = w.Type == WaveKind.Magnet ? 0x64ecff : w.Type == WaveKind.Echo ? 0xff9551 : 0xffd05e;
                Fx(Effect.Ring, w.Center, w.Radius, w.Travel + .27f, color);
            }
            float reach = w.Travel <= 0 ? w.Radius : w.Radius * Math.Min(1, w.Age / w.Travel);
            foreach (var e in Foes)
            {
                if (!e.Alive || w.Hit.Contains(e.Id) || e.Pos.DistanceTo(w.Center) > reach + e.Radius * .32f) continue;
                if (direct && w.Hit.Count == 0)
                {
                    if (!big && !counter) h.GiveEnergy();
                    if (counter && h.Has(Gift.Cure)) h.Life = Math.Min(900, h.Life + 30);
                    if (!w.Rebound) Freeze(big ? .087f : .052f, big ? .28f : .14f);
                }
                w.Hit.Add(e.Id);
                bool gold = direct && e.Mark > 0;
                if (gold) { e.Mark = 0; w.Count++; }
                int damage = w.Power * (gold ? 2 : 1);
                if (counter)
                {
                    if (w.Rebound && e.Tough) e.Recoil = .3f;
                    if (h.Has(Gift.Counter)) damage += 160;
                    if (h.Has(Gift.Crush) && e.Kind == Role.Elite) damage += 100;
                    Break(e, h.Has(Gift.Crush) ? 35 : 20);
                }
                Deal(e, damage, Dir(e.Pos - w.Center, h.Face) * (big ? 26 : direct ? 13 : 1), direct, gold || counter);
                if (w.Type == WaveKind.Echo && h.Has(Gift.Return)) e.Mark = 4;
            }
            if (w.Age >= w.Travel)
            {
                if (big && w.Count >= 4 && h.Has(Gift.Choir)) h.CoolQ = 0;
                pulses.RemoveAt(i);
            }
        }
    }
}
