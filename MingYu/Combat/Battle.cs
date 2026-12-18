using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

enum DuelDrill { Standard, Marked, Break }

sealed partial class Battle
{
    public readonly Fighter Player = new();
    public readonly CounterTime SlowMotion = new();
    public readonly FollowCamera Camera = new();
    public Battlefield Field { get; private set; } = Battlefield.Small;
    public readonly List<Mob> Foes = new();
    public readonly List<(Vector2 point, Role role)> Doors = new();
    public Action<Notice> Effects;
    public Action<Sound> Audio;
    public Action<float> Shake;
    public Action<Vector2> Impulse;
    public bool Cleared, Training;
    public bool Duel => Training && Stage == Rooms.Finale;
    public DuelDrill Drill { get; private set; }
    public int Stage, Wave, Kills;
    public bool Hard;
    public float Time, SpawnIn, Stop;
    public double WorldClock { get; private set; }
    public string Cause = "";
    public int Waves => groups.Length;
    public Mob Boss => Foes.Find(e => e.Boss);
    public bool ParryCue(Mob e) => e.Guardable &&
        e.TimeToHit <= SlowMotion.WorldAhead(GuardState.Window) + .00001f;
    Role[][] groups;
    int serial;
    readonly Random rand;
    public Battle(int? seed = null) => rand = seed.HasValue ? new Random(seed.Value) : new Random();
    public Vector2 Bounds(Vector2 p) => Field.Limit(p);
    public static Vector2 Dir(Vector2 v, Vector2 fallback) => v.LengthSquared() > .001f ? v.Normalized() : fallback;
    static void Dec(ref float t, float dt) => t = Max(0, t - dt);
    void Fx(Effect k, Vector2 p, float radius, float duration, int color, string text = "", Vector2 end = default) =>
        Effects?.Invoke(new(k, p, end, radius, duration, color, text));
    void SoundAt(Sound sound) => Audio?.Invoke(sound);
    void Freeze(float amount, float shake)
    {
        Stop = Max(Stop, amount); Shake?.Invoke(shake);
    }
    public void Begin(int stage, bool hard = false, bool training = false, DuelDrill drill = DuelDrill.Standard)
    {
        Stage = stage; Wave = 0; Hard = hard; Cleared = false; Training = training;
        Formation = CrowdDrill.Waves;
        Field = Duel ? Battlefield.Dojo : Battlefield.For(stage, hard);
        Camera.Reset(Field);
        nextMelee = 0;
        Trial = Art.None;
        ResetArts();
        SlowMotion.Reset();
        Player.Enter(stage switch { Rooms.Finale => new(-2.35f, 3.18f), Rooms.Fork when hard => new(0, .66f),
            Rooms.Fork => new(0, 2.37f),
            Rooms.Stairs => new(0, 1.8f), _ => new(0, 1.1f) });
        if (training) { Player.Life = 900; Player.Energy = 4; }
        Drill = Duel ? drill : DuelDrill.Standard;
        if (Drill == DuelDrill.Marked) Player.Gifts.Add(Gift.Shatter);
        if (stage == Rooms.Finale) Player.Face = new Vector2(.64f, -.77f);
        groups = Rooms.Groups(stage, hard);
        serial = 0; spawnTimer = Stop = 0; WorldClock = 0;
        Foes.Clear(); Doors.Clear(); pulses.Clear(); DiscardInput();
        StartRoom();
    }
    public void DiscardInput()
    {
        buffer = Move.Free; bufferTime = swingBuffer = 0;
        beatQueued = false;
        Player.Guard.DiscardPress();
    }
    float spawnTimer;
    public void Step(float dt, Command cmd)
    {
        if (Player.Life <= 0 || Cleared) return;
        Capture(cmd);
        if (cmd.Drum && DrumReady) beatQueued = true;
        if (Stop > 0) { Dec(ref Stop, dt); return; }
        Time += dt;
        if (Doors.Count > 0)
        {
            ClearGates();
            Dec(ref SpawnIn, dt * SlowMotion.Rate);
            if (SpawnIn <= 0) Spawn();
        }
        Control(dt, cmd);
        SlowMotion.Advance(dt, Player);
        // Control may have struck the bell this tick. Sample the rate after
        // that event and keep it consistent across all enemies in this step.
        float worldDt = dt * SlowMotion.Rate;
        TickPulses(worldDt);
        if (Player.Arts.Active) TickArts(worldDt);
        WorldClock += worldDt;
        if (Lamps != null) ResolveLamps();
        if (Play != null) DirectPlay(worldDt);
        foreach (var e in Foes) if (e.Alive) Think(e, worldDt);
        Separate();
        Camera.Track(Field, Player.Pos, dt, Foes);
        Foes.RemoveAll(e => !e.Alive);
        ScheduleNext(worldDt);
        if (Doors.Count == 0 && Wave == groups.Length && Foes.Count == 0 && (Assault == null || Assault.Sent == Assault.Total))
        {
            SlowMotion.Reset();
            spawnTimer += dt;
            // Let the final strike land, even when the first hit cleared the
            // room. Holding guard must never keep the exit locked.
            if (spawnTimer > 1.13f || spawnTimer > .58f && songs.Count == 0 && Mountain.Rank < 5)
                Cleared = true;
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
                    if (other.Lamp) e.Pos += part * 2;
                    else if (e.Lamp) other.Pos = Bounds(other.Pos - part * 2);
                    else { e.Pos += part; other.Pos = Bounds(other.Pos - part); }
                }
            }
            Vector2 gap = e.Pos - Player.Pos;
            if (Player.Action != Move.Dash && gap.Length() < e.Radius + .45f)
            {
                var repel = Dir(gap, Vector2.Up) * (e.Radius + .45f - gap.Length());
                if (e.Tough || e.Lamp) Player.Pos = Bounds(Player.Pos - repel); else e.Pos += repel;
            }
            e.Pos = Bounds(e.Pos);
        }
    }
}
