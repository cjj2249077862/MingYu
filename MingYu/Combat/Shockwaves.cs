using System;
using Godot;
using System.Collections.Generic;

sealed partial class Battle
{
    enum WaveKind { Punch, Counter, Ultimate, Echo, Magnet }
    sealed class Pulse(Vector2 pos, float radius, float delay, float travel, int power, WaveKind type)
    {
        public readonly Vector2 Center = pos;
        public readonly float Radius = radius, Travel = travel;
        public readonly int Power = power;
        public readonly WaveKind Type = type;
        public CounterImpact Strongest;
        public Song Souls;
        public float Age = -delay;
        public int Count, StrikeId;
        public bool Started, Resolved;
        public HashSet<int> Hit = new();
        public HashSet<int> PropsHit = new();
        public bool Reaches(Mob e, float reach) => e.Pos.DistanceTo(Center) <= reach + e.Radius * .32f;
    }
    readonly List<Pulse> pulses = new();
    void Punch(bool big)
    {
        var h = Player; h.Connected = true;
        bool rebound = !big && h.ReturnHit;
        float radius = big ? UltimateRadius(h) : 3.5f;
        if (rebound)
        {
            // The fist meets the bell now, even when the wave will miss.
            SlowMotion.Reset();
            Fx(Effect.Rebound, h.Impact, radius, .29f, 0xffda83, end: h.Locked);
        }
        var kind = big ? WaveKind.Ultimate : rebound ? WaveKind.Counter : WaveKind.Punch;
        float travel = big ? TollTravel : rebound ? CounterImpact.Travel : PunchTravel;
        pulses.Add(new(h.Impact, radius, 0, travel, big ? 312 : 120, kind) { StrikeId = rebound ? 0 : h.StrikeId });
        if (!big && h.Has(Gift.Echo)) pulses.Add(new(h.Impact, radius, .45f, PunchTravel, 60, WaveKind.Echo));
        SoundAt(big ? Sound.GreatBell : rebound ? Sound.Rebound : Sound.Ding);
        if (!rebound)
        {
            Fx(big ? Effect.Toll : Effect.Resonance, h.Impact, radius, travel + (big ? .43f : .25f), 0xffca57, end: h.Locked);
            Impulse?.Invoke(h.Locked * (big ? .225f : .102f));
        }
    }
    public const float PunchTravel = .14f, TollTravel = .45f;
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
                if (!direct) Fx(Effect.Ring, w.Center, w.Radius, w.Travel + .27f, color);
            }
            float reach = w.Travel <= 0 ? w.Radius : w.Radius * Math.Min(1, w.Age / w.Travel);
            foreach (var e in Foes)
            {
                if (!e.Alive || w.Hit.Contains(e.Id) || !w.Reaches(e, reach)) continue;
                if (direct && w.Hit.Count == 0)
                {
                    if (!big && !counter) h.GiveEnergy();
                    if (counter && h.Has(Gift.Cure)) h.Life = Math.Min(900, h.Life + 30);
                    if (!counter)
                    {
                        if (big)
                        {
                            UltimateImpact.Start();
                            // A short reverse camera snap at contact, after the
                            // forward push of the release has mostly settled.
                            Impulse?.Invoke(-h.Locked * .082f);
                        }
                        Freeze(big ? .087f : .052f, big ? .194f : .098f);
                        if (big) SoundAt(Sound.Avalanche);
                        else if (e.Mark <= 0) SoundAt(Sound.PulseHit);
                    }
                }
                w.Hit.Add(e.Id);
                if (big) e.ImpactStamp = ImpactClock;
                bool gold = direct && e.Mark > 0;
                if (gold) { e.Mark = 0; w.Count++; }
                if (gold && !counter && h.Arts[Art.Soul] > 0)
                    (w.Souls ??= new(h.Arts[Art.Soul])).Enqueue(e);
                int damage = w.Power * (gold ? 2 : 1);
                var direction = Dir(e.Pos - w.Center, h.Face);
                if (counter)
                {
                    if (h.Has(Gift.Counter)) damage += 160;
                    if (h.Has(Gift.Crush) && e.Elite) damage += 100;
                    bool broken = Break(e, h.Has(Gift.Crush) ? 35 : 20, counter: true);
                    ReactToCounter(w, e, direction, gold, broken);
                }
                float launch = 0;
                if (direct && !counter)
                {
                    launch = big ? 1.72f : gold ? 1.17f : .89f;
                    if (gold && w.Count == 1) SoundAt(Sound.MarkBurst);
                    // Twelve bodies now converge around the bell, so full-size
                    // per-body stars would stack into an unreadable white blob.
                    // Keep each victim's flash crisp and let their separate
                    // silhouettes, launched fragments and the one toll ring
                    // carry the mass of the impact.
                    Fx(gold ? Effect.Detonate : Effect.Burst, e.Pos, big ? (gold ? .92f : .74f) : launch,
                        gold ? .38f : .27f, 0xffae31, end: direction);
                }
                Deal(e, damage, direction * (big ? 26 : direct ? 13 : 1), direct, gold || counter, counter, launch, w.StrikeId);
                if (w.Type == WaveKind.Echo && h.Has(Gift.Return)) e.Mark = 4;
            }
            foreach (var prop in Breakables)
            {
                if (!prop.Alive || w.PropsHit.Contains(prop.Index) || w.Center.DistanceTo(prop.Pos) > reach + prop.Radius * .78f) continue;
                w.PropsHit.Add(prop.Index);
                HitBreakable(prop, w.Power, prop.Pos - w.Center);
            }
            if (counter) ResolveCounter(w);
            if (w.Age >= w.Travel)
            {
                if (big && w.Count >= 4 && h.Has(Gift.Choir)) h.CoolE = 0;
                if (w.Souls != null) StartSong(w.Souls);
                pulses.RemoveAt(i);
            }
        }
    }
}
