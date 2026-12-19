using Godot;
using System.Collections.Generic;
using static System.MathF;

sealed class OrbitState
{
    public const float Radius = 1.9f;
    public float Phase, Rush;
    public int Count, Contacts;
    public readonly Vector2[] Points = new Vector2[4];
    public readonly float[] Flash = new float[4];
    readonly Dictionary<(int bell, int target), double> ready = new();
    readonly Dictionary<(int bell, int prop), double> propReady = new();
    public void Reset()
    {
        Count = Contacts = 0; Rush = Phase = 0;
        ready.Clear(); propReady.Clear(); System.Array.Clear(Flash);
    }
    public void Place(Vector2 center, int rank, float dt)
    {
        Count = (rank >= 5 ? 3 : rank >= 2 ? 2 : 1) + (Rush > 0 ? 1 : 0);
        Phase = (Phase + dt * (Rush > 0 ? 7.4f : 4.84f)) % Tau;
        for (int i = 0; i < Count; i++)
        {
            Points[i] = center + Vector2.FromAngle(Phase + i * Tau / Count) * Radius;
            Flash[i] = Max(0, Flash[i] - dt);
        }
    }
    public bool Touch(int slot, Mob e, double clock)
    {
        if (Points[slot].DistanceTo(e.Pos) > e.Radius + .81f) return false;
        var key = (slot, e.Id);
        if (ready.TryGetValue(key, out double next) && clock < next) return false;
        ready[key] = clock + .55;
        Contacts++; Flash[slot] = .135f;
        return true;
    }
    public bool TouchProp(int slot, BreakableState prop, Vector2 point, double clock)
    {
        if (point.DistanceTo(prop.Pos) > prop.Radius + .81f) return false;
        var key = (slot, prop.Index);
        if (propReady.TryGetValue(key, out double next) && clock < next) return false;
        propReady[key] = clock + .55;
        Flash[slot] = .135f;
        return true;
    }
}

sealed partial class Battle
{
    public readonly OrbitState Orbit = new();

    void Revolve(float dt)
    {
        int rank = Player.Arts[Art.Orbit];
        Dec(ref Orbit.Rush, dt);
        Orbit.Place(Player.Pos, rank, dt);
            for (int i = 0; i < Orbit.Count; i++)
        {
            var point = Orbit.Points[i];
            int batch = 0;
            foreach (var e in Foes)
            {
                if (!e.Alive || e.SpawnTime > 0 || !Orbit.Touch(i, e, WorldClock)) continue;
                if (batch == 0) batch = --secondary;
                var d = Dir(point - Player.Pos, Player.Face).Rotated(PI / 2);
                Fx(Effect.OrbitCut, e.Pos, 1, .221f, 0x70ffdf, end: d);
                SecondaryHit(e, 112, e.Pos - d, batch, .61f);
                if (rank >= 3 && Orbit.Contacts % 3 == 0)
                {
                    BurstAt(e.Pos, rank >= 5 ? 3.22f : 2.3f, 117, Effect.Tide, 0x64ffde, mark: true);
                    Accent(Sound.Tide, .15f);
                }
                else Accent(Sound.OrbitTap);
            }
            foreach (var prop in Breakables)
            {
                if (!prop.Alive || !Orbit.TouchProp(i, prop, point, WorldClock)) continue;
                var d = Dir(point - Player.Pos, Player.Face).Rotated(PI / 2);
                Fx(Effect.OrbitCut, prop.Pos, .62f, .221f, 0x70ffdf, end: d);
                HitBreakable(prop, 112, d);
                Accent(Sound.OrbitTap);
            }
        }
    }
}
