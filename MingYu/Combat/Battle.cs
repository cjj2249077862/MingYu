using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

sealed partial class Battle
{
    public readonly Fighter Player = new();
    public readonly CounterTime SlowMotion = new();
    public readonly List<Mob> Foes = new();
    public readonly List<(Vector2 point, Role role)> Doors = new();
    public Action<Notice> Effects;
    public Action<Sound> Audio;
    public Action<float> Shake;
    public bool Cleared, Training;
    public int Stage, Wave, Kills;
    public bool Hard;
    public float Time, SpawnIn, Stop;
    public string Cause = "";
    public int Waves => groups.Length;
    public Mob Boss => Foes.Find(e => e.Boss);
    public bool ParryCue(Mob e) => e.Guardable &&
        e.TimeToHit <= SlowMotion.WorldAhead(GuardState.Window) + .00001f;
    Role[][] groups;
    int serial;
    readonly Random rand;
    public Battle(int? seed = null) => rand = seed.HasValue ? new Random(seed.Value) : new Random();
    public static Vector2 Bounds(Vector2 p) => new(Mathf.Clamp(p.X, -10.67f, 10.67f), Mathf.Clamp(p.Y, -6.27f, 6.27f));
    public static Vector2 Dir(Vector2 v, Vector2 fallback) => v.LengthSquared() > .001f ? v.Normalized() : fallback;
    static void Dec(ref float t, float dt) => t = Max(0, t - dt);
    void Fx(Effect k, Vector2 p, float radius, float duration, int color, string text = "", Vector2 end = default) =>
        Effects?.Invoke(new(k, p, end, radius, duration, color, text));
    void SoundAt(Sound sound) => Audio?.Invoke(sound);
    void Freeze(float amount, float shake)
    {
        Stop = Max(Stop, amount); Shake?.Invoke(shake);
    }
    public void Begin(int stage, bool hard = false, bool training = false)
    {
        Stage = stage; Wave = 0; Hard = hard; Cleared = false; Training = training;
        SlowMotion.Reset();
        Player.Enter(stage == Rooms.Finale ? new(-2.35f, 3.18f) : new(0, 1.1f));
        if (training) { Player.Life = 900; Player.Energy = 4; }
        if (stage == Rooms.Finale) Player.Face = new Vector2(.64f, -.77f);
        groups = Rooms.Groups(stage, hard);
        serial = 0; spawnTimer = Stop = 0;
        Foes.Clear(); Doors.Clear(); pulses.Clear(); DiscardInput();
        PlanWave(true);
    }
    public void DiscardInput()
    {
        buffer = Move.Free; bufferTime = swingBuffer = 0;
        Player.Guard.DiscardPress();
    }
    float spawnTimer;
    void PlanWave(bool first)
    {
        int angle = rand.Next(6);
        var group = groups[Wave];
        for (int i = 0; i < group.Length; i++)
        {
            Vector2 p = Stage == Rooms.Finale ? new(1.53f, -1.54f) : Rooms.Spawn(i, group.Length, angle, Player.Pos);
            if (Stage == 1 && Wave == 0) p = new((i - 1) * 2.1f, -2.5f - Abs(i - 1));
            Doors.Add((p, group[i]));
        }
        SpawnIn = first ? .43f : 1.2f;
    }
    void Spawn()
    {
        foreach (var spawn in Doors)
        {
            var p = spawn.point;
            if (p.DistanceTo(Player.Pos) < 2.25f && Stage != Rooms.Finale) p = -p;
            var e = new Mob(spawn.role, p, ++serial);
            e.Face = Dir(Player.Pos - p, Vector2.Down); Foes.Add(e);
            Fx(Effect.Ring, p, .86f, .32f, 0xf6a342);
        }
        Wave++; Doors.Clear();
    }
    public void Step(float dt, Command cmd)
    {
        if (Player.Life <= 0 || Cleared) return;
        Capture(cmd);
        if (Stop > 0) { Dec(ref Stop, dt); return; }
        Time += dt;
        if (Doors.Count > 0) { Dec(ref SpawnIn, dt * SlowMotion.Rate); if (SpawnIn <= 0) Spawn(); }
        Control(dt, cmd);
        SlowMotion.Advance(dt, Player);
        // Control may have struck the bell this tick. Sample the rate after
        // that event and keep it consistent across all enemies in this step.
        float worldDt = dt * SlowMotion.Rate;
        TickPulses(worldDt);
        foreach (var e in Foes) if (e.Alive) Think(e, worldDt);
        Separate();
        Foes.RemoveAll(e => !e.Alive);
        if (Doors.Count == 0 && Wave < groups.Length && Foes.Count <= 2) PlanWave(false);
        if (Doors.Count == 0 && Wave == groups.Length && Foes.Count == 0)
        {
            SlowMotion.Reset();
            spawnTimer += dt;
            if (spawnTimer > .58f) Cleared = true;
        }
    }
    void Separate()
    {
        for (int i = 0; i < Foes.Count; i++)
        {
            var e = Foes[i]; if (!e.Alive) continue;
            for (int j = 0; j < i; j++)
            {
                var other = Foes[j]; Vector2 n = e.Pos - other.Pos;
                float dist = e.Radius + other.Radius;
                if (n.LengthSquared() < dist * dist)
                {
                    var part = Dir(n, Vector2.Right) * (dist - n.Length()) * .42f;
                    e.Pos += part; other.Pos = Bounds(other.Pos - part);
                }
            }
            Vector2 gap = e.Pos - Player.Pos;
            if (Player.Action != Move.Dash && gap.Length() < e.Radius + .45f)
            {
                var repel = Dir(gap, Vector2.Up) * (e.Radius + .45f - gap.Length());
                if (e.Tough) Player.Pos = Bounds(Player.Pos - repel); else e.Pos += repel;
            }
            e.Pos = Bounds(e.Pos);
        }
    }
}
