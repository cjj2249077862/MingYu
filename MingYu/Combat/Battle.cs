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
    public readonly RoomClearBeat RoomClear = new();
    public readonly UltimateBeat UltimateImpact = new();
    public readonly FollowCamera Camera = new();
    public Battlefield Field { get; private set; } = Battlefield.Small;
    public readonly List<Mob> Foes = new();
    public readonly List<(Vector2 point, Role role)> Doors = new();
    public Action<Notice> Effects;
    public Action<Sound> Audio;
    public Action<float> Shake;
    public Action<Vector2> Impulse;
    public bool Cleared, Training;
    public ExpeditionRoom JourneyRoom { get; private set; }
    public ExpeditionRoom[] JourneyExits { get; private set; } = [];
    public readonly List<(int wave, Vector2 at, Vector2 hero, Role role, float health)> JourneySpawnLog = new();
    public bool InExpedition => JourneyRoom != null;
    public void SetJourneyExits(ExpeditionRoom[] exits) => JourneyExits = exits ?? [];
    public bool IsBossRoom => Stage == Rooms.Finale;
    // The hero's own attacks and movement also use this rate during a room
    // clear. Legacy rooms only ever have a non-1 rate from perfect parries.
    public float WorldRate => RoomClear.Active ? RoomClear.Rate : SlowMotion.Rate;
    public bool Duel => Training && Stage == Rooms.Finale;
    public DuelDrill Drill { get; private set; }
    public int Stage, Wave, Kills;
    public Vector2 LastKillAt { get; private set; }
    public float LastKillHeight { get; private set; } = .82f;
    public bool Hard;
    public float Time, SpawnIn, Stop;
    public double WorldClock { get; private set; }
    // Presentation clock for the launched-body time warp. It normally runs
    // with real simulation time; only UltimateImpact scales it.
    public double ImpactClock { get; private set; }
    public string Cause = "";
    public int Waves => groups.Length;
    public Mob Boss => Foes.Find(e => e.Boss);
    public bool ParryCue(Mob e) => e.Guardable &&
        e.TimeToHit <= SlowMotion.WorldAhead(GuardState.Window) + .00001f;
    Role[][] groups;
    int serial;
    bool clearArrivalRung;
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
        JourneyRoom = null;
        JourneyExits = [];
        JourneySpawnLog.Clear();
        Stage = stage; Wave = 0; Hard = hard; Cleared = false; Training = training;
        LastKillAt = Player.Pos; LastKillHeight = .82f;
        Formation = CrowdDrill.Waves;
        Field = Duel ? Battlefield.Dojo : Battlefield.For(stage, hard);
        ResetBreakables();
        ResetNavigation();
        Camera.Reset(Field);
        nextMelee = 0;
        Trial = Art.None;
        ResetArts();
        SlowMotion.Reset();
        RoomClear.Reset();
        UltimateImpact.Reset(); ImpactClock = 0; inhaled.Clear();
        clearArrivalRung = false;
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
        ResetBossDance();
        StartRoom();
    }

    // Start another room on the SAME Fighter. Life, learned ranks, seals,
    // cooldowns and run totals carry across; only the room and its enemies
    // are rebuilt. Unlike Begin(), this never learns or clears a school.
    public void BeginRoom(ExpeditionRoom room)
    {
        JourneyRoom = room;
        JourneyExits = [];
        JourneySpawnLog.Clear();
        Stage = room.Kind == ExpeditionRoomKind.Boss ? Rooms.Finale : Math.Min(room.Depth, 6);
        Wave = 0; Hard = room.Kind == ExpeditionRoomKind.Elite; Cleared = false; Training = false;
        LastKillAt = room.Layout.Entry; LastKillHeight = .82f;
        Formation = CrowdDrill.Waves; Trial = Art.None;
        Field = Battlefield.ForSite(room.Site, room.Kind != ExpeditionRoomKind.Boss);
        ResetBreakables();
        ResetNavigation();
        Camera.Reset(Field);
        nextMelee = 0;
        ResetArts();
        SlowMotion.Reset();
        RoomClear.Reset();
        UltimateImpact.Reset(); ImpactClock = 0; inhaled.Clear();
        clearArrivalRung = false;
        Lamps = null; Play = null; Assault = null; beatQueued = false;
        Player.Enter(room.Layout.Entry);
        Player.Face = Dir(room.Layout.Face, Vector2.Up);
        groups = room.Groups;
        serial = 0; spawnTimer = Stop = 0; WorldClock = 0;
        Foes.Clear(); Doors.Clear(); pulses.Clear(); DiscardInput();
        ResetBossDance();
        // The entry is at one end of a large hall, so settle the camera there
        // immediately rather than sliding from the old global centre.
        Camera.Track(Field, Player.Pos, 1f, Foes);
        PlanJourneyRoom(room);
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
        if (Player.Life <= 0 || Cleared && !InExpedition) return;
        Capture(cmd);
        if (cmd.Drum && DrumReady) beatQueued = true;
        if (Stop > 0) { Dec(ref Stop, dt); return; }
        Time += dt;
        UltimateImpact.Advance(dt);
        if (InExpedition && RoomClear.Active)
        {
            RoomClear.Advance(dt);
            if (!clearArrivalRung && RoomClear.Landed)
            {
                clearArrivalRung = true;
                SoundAt(Sound.Ding);
            }
            dt *= RoomClear.Rate;
        }
        if (Doors.Count > 0)
        {
            ClearGates();
            Dec(ref SpawnIn, dt * SlowMotion.Rate);
            if (SpawnIn <= 0) Spawn();
        }
        Control(dt, cmd);
        TickProps(dt);
        SlowMotion.Advance(dt, Player);
        // Control may have struck the bell this tick. Sample the rate after
        // that event and keep it consistent across all enemies in this step.
        float worldDt = dt * SlowMotion.Rate;
        // Launched-body presentation follows the normal world speed and only
        // adds the R impact beat on top. When a room is being cleared, Beat is
        // ended below and the room-clear slow automatically owns this clock.
        ImpactClock += worldDt * UltimateImpact.Rate;
        TickPulses(worldDt);
        if (Player.Arts.Active) TickArts(worldDt);
        WorldClock += worldDt;
        if (Lamps != null) ResolveLamps();
        if (Play != null) DirectPlay(worldDt);
        foreach (var e in Foes) if (e.Alive) Think(e, worldDt);
        TickRainSwords(worldDt);
        Separate();
        Camera.Track(Field, Player.Pos, dt, Foes);
        Foes.RemoveAll(e => !e.Alive);
        ScheduleNext(worldDt);
        if (InExpedition)
        {
            if (!RoomClear.Triggered)
            {
                if (Doors.Count == 0 && Wave >= groups.Length && Foes.Count == 0)
                {
                    SlowMotion.Reset();
                    UltimateImpact.Reset();
                    RoomClear.Start();
                    clearArrivalRung = false;
                    SoundAt(Sound.Toll);
                }
            }
            else if (!Cleared && !RoomClear.Active)
            {
                // The exits can now take focus. Main prepares the room's one
                // reward screen; walking to a gate resumes only afterwards.
                spawnTimer = 0;
                Cleared = true;
            }
            return;
        }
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
                    bool eHeld = Play?.Holds(e) == true, otherHeld = Play?.Holds(other) == true;
                    if (eHeld && otherHeld) continue;
                    if (Inhaling(e) && Inhaling(other)) continue;
                    if (eHeld) { other.Pos = MoveBody(other.Pos, -part * 2, other.Radius); continue; }
                    if (otherHeld) { e.Pos = MoveBody(e.Pos, part * 2, e.Radius); continue; }
                    if (!Field.Expanded)
                    {
                        if (other.Lamp) e.Pos += part * 2;
                        else if (e.Lamp) other.Pos = Bounds(other.Pos - part * 2);
                        else { e.Pos += part; other.Pos = Bounds(other.Pos - part); }
                    }
                    else if (other.Lamp) e.Pos = MoveBody(e.Pos, part * 2, e.Radius);
                    else if (e.Lamp) other.Pos = MoveBody(other.Pos, -part * 2, other.Radius);
                    else { e.Pos = MoveBody(e.Pos, part, e.Radius); other.Pos = MoveBody(other.Pos, -part, other.Radius); }
                }
            }
            Vector2 gap = e.Pos - Player.Pos;
            if (Player.Action != Move.Dash && gap.Length() < e.Radius + .45f)
            {
                var repel = Dir(gap, Vector2.Up) * (e.Radius + .45f - gap.Length());
                bool held = Play?.Holds(e) == true;
                if (!Field.Expanded)
                {
                    if (e.Tough || e.Lamp || held) Player.Pos = Bounds(Player.Pos - repel); else e.Pos += repel;
                }
                else if (e.Tough || e.Lamp || held) Player.Pos = MoveBody(Player.Pos, -repel, BodyRadius);
                else e.Pos = MoveBody(e.Pos, repel, e.Radius);
            }
            if (Field.Expanded) e.Pos = MoveBody(e.Pos, Vector2.Zero, e.Radius);
            else e.Pos = Bounds(e.Pos);
        }
    }
}
