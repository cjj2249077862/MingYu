using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
using static Figure;

sealed class FightView
{
    readonly Node3D root = new();
    readonly ArenaGallery scenery;
    readonly DriftingLeaves leaves;
    readonly Camera3D camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, KeepAspect = Camera3D.KeepAspectEnum.Width, Size = 27, Near = 11, Far = 48 };
    readonly Figure hero;
    readonly BronzeBell bell;
    readonly BellTrail trail;
    SpiritBells spirits;
    SpiritTowers towers;
    public readonly GroundImpact GroundHit;
    readonly Dictionary<Role, Costume> looks = new();
    readonly Dictionary<Mob, Figure> cast = new();
    readonly List<(Mob actor, Figure rig, float age)> bodies = new();
    float pitch = FollowCamera.TemplePitch;
    Vector2 drift;
    float tremor, focus;
    Vector2 kick;
    float kickAge;
    public float WorldTime { get; private set; }
    public float Focus => Mathf.SmoothStep(0, 1, focus);
    public float Scale => 1600 / camera.Size;
    public Vector2 BellAt;
    public Vector2 BellPixel => Project(BellAt, bell.Center.Y);
    public Vector3 BellCenter => bell.Center;
    public Vector2 FistPixel => Project(new(hero.Fist.X, hero.Fist.Z), hero.Fist.Y);
    public Vector2 SwordTip(Vector2 pos, Vector2 face) => CounterPose.SwordTip(pos, face, looks[Role.King].Size);
    public IReadOnlyList<Vector3> Lamps => scenery.Lights;
    public IReadOnlyList<Vector3> Steam => scenery.Steam;
    public FightView(Node3D parent)
    {
        parent.AddChild(root);
        StreetLight.Install(root);
        scenery = new(root);
        leaves = new(root);
        scenery.Show(Battlefield.Dojo);
        foreach (Role k in Enum.GetValues<Role>()) if (k != Role.Lantern) looks[k] = new(k);
        hero = new(root, looks[Role.Hero], Role.Hero); bell = new(root); trail = new(root);
        GroundHit = new(root);
        root.AddChild(camera); camera.Current = true;
        camera.Rotation = new(-pitch, 0, 0);
    }
    public void Clear()
    {
        hero.ResetCloth();
        camera.Size = FollowCamera.Width;
        drift = new(0, -.48f);
        spirits?.Clear();
        towers?.Clear();
        foreach (var f in cast.Values) f.Root.QueueFree();
        foreach (var s in bodies) s.rig.Root.QueueFree();
        bodies.Clear(); cast.Clear(); trail.Clear(); GroundHit.Clear(); tremor = focus = kickAge = 0; kick = Vector2.Zero;
    }
    public Vector2 Project(Vector2 p, float h = 0) => FollowCamera.Project(p, h, drift, Scale, pitch);
    public Vector2 Ground(Vector2 pixel) => FollowCamera.Ground(pixel, drift, Scale, pitch);
    public void FrameEntry(Battle battle)
    {
        drift = battle.Camera.Shot;
        pitch = battle.Stage == Rooms.Finale ? FollowCamera.TemplePitch : FollowCamera.Pitch;
    }
    public Vector2? HandPoint(Mob e) => cast.TryGetValue(e, out var a)
        ? Project(new(a.Hand.X, a.Hand.Z), a.Hand.Y) : null;
    public Vector2 MaskBar(Mob e)
    {
        float height = e.Kind switch
        {
            Role.King => 5.3f, Role.Weaver => 4.2f, Role.Pike => 3.59f,
            Role.Elite => 3.95f, _ => 3.13f
        };
        var q = Project(e.Pos, height);
        if (!cast.TryGetValue(e, out var actor)) return q;
        var pose = actor.MaskTransform;
        // A tilted or airborne mask can reach above the resting mark.
        // Use the screen-highest horn, not a fixed number above the feet.
        for (int s = -1; s <= 1; s += 2)
        {
            var tip = pose * new Vector3(-.055f,.53f,s*.36f);
            q.Y = Min(q.Y, Project(new(tip.X,tip.Z),tip.Y).Y-12);
        }
        return q;
    }
    public Vector2? StaffPoint(Mob e)
    {
        if (!cast.TryGetValue(e, out var figure)) return null;
        var tip = figure.StaffTip;
        return Project(new(tip.X, tip.Z), tip.Y);
    }
    public void Shake(float amt) => tremor = Max(tremor, amt);
    public void OnStrike(Vector2 impulse) { kick = impulse; kickAge = 0; }
    public void OnImpact(CounterImpact impact)
    {
        kick = impact.Direction * (impact.Tier switch
        {
            CounterTier.Break => .34f, CounterTier.Marked => .25f, _ => .18f
        });
        kickAge = 0;
    }
    public void Draw(Battle b, float t, float dt, bool title, bool shake)
    {
        var site = title ? Battlefield.Dojo : b.Field;
        // T-1/2/3 keep their compact training marks, while T-4 explicitly
        // preserves the original greybox for comparison.
        if (site.Site == Site.OldMarket && b.Formation != CrowdDrill.Compact)
            site = site with { Site = Site.Crossroads };
        scenery.Show(site);
        leaves.Draw(site, (float)b.WorldClock);
        float worldDt = dt * b.SlowMotion.Rate;
        WorldTime += worldDt;
        StreetLight.Tick(WorldTime);
        GroundHit.Draw(b.WorldClock);
        tremor = Max(0, tremor - dt * 1.26f);
        bool release = b.Player is { Action: Move.Punch, ReturnHit: true, Connected: true };
        focus = Mathf.MoveToward(focus, b.SlowMotion.Strength, dt * (b.SlowMotion.Active ? 10 : release ? 16 : 7.5f));
        // Zoom around the hero's projected position, keeping the aim under
        // the cursor stable. The existing camera option also disables zoom.
        float zoom = shake && !title ? .075f * Focus : 0;
        camera.Size = title ? 17.6f : FollowCamera.Width * (1 - zoom);
        drift = title ? new(-2.88f, -1.1f) : b.Camera.Shot;
        drift = drift.Lerp(b.Player.Pos, zoom);
        if (shake && !title)
        {
            drift += new Vector2(Cos(t * 253), Sin(t * 184)) * tremor;
            drift += kick * (Cos(kickAge * 51) * Exp(-17 * kickAge));
        }
        if (kick != Vector2.Zero && (kickAge += dt) >= .26f) kick = Vector2.Zero;
        pitch = title || b.Stage == Rooms.Finale ? FollowCamera.TemplePitch : FollowCamera.Pitch;
        camera.Rotation = new(-pitch, 0, 0);
        camera.Position = W(drift, 24) + Vector3.Back * (24 / Tan(pitch));
        if (b.Lamps != null) (towers ??= new(root)).Draw(b);
        foreach (var e in b.Foes)
        {
            if (e.Lamp) continue;
            if (!cast.TryGetValue(e, out var a))
            {
                a = new(root, looks[e.Kind], e.Kind); cast[e] = a;
            }
            float wind = e.Intent == Intent.Wind ? Min(1, (1 - e.Clock / e.Duration) * 3) : 0;
            float push = e.Intent == Intent.Impact ? 1 : e.Intent == Intent.Rest ? Max(0, 1 - (e.Recover - e.Clock) * 4) : 0;
            if (e.Intent == Intent.Strike)
            {
                float travel = 1 - e.Clock / GuardState.Travel;
                push = travel * travel;
                wind = 1 - push;
            }
            if (title) wind = .19f + .075f * Sin(t * 1.85f);
            var reaction = CounterPose.Reaction(e);
            float down = e.Intent == Intent.Broken && !e.CounterBroken ? .66f : 0;
            float flight = e.Air > 0 ? Sin(e.Air / .39f * PI) : 0;
            float turn = e.Light && e.Launch > 0 && e.Kick.LengthSquared() > .01f
                ? e.Face.Cross(e.Kick.Normalized()) * (.66f * flight + e.Shock * 3.4f) : 0;
            float flinch = e.Launch > 0 && e.Light ? Mathf.SmoothStep(0, .105f, e.Shock) : 0;
            var pose = !title && (b.Tactics || e.Boss) ? EnemyPose.Read(e, wind, push) : default;
            if (e.Kind == Role.Weaver && b.Play is { Cue: not StageCue.Idle } act)
                pose = WeaverDress.Conduct(act);
            a.Pose(e.Pos, e.Face, e.Moving ? e.Walk : WorldTime, e.Moving ? 1 : 0, push, wind, down,
                flight * (.67f + .53f * e.Launch), e.Shock * 7, counter: reaction, roll: turn, flinch: flinch, enemy: pose);
            a.Frame.Scale = Vector3.One * looks[e.Kind].Size * Max(.04f, 1 - e.SpawnTime / .38f);
        }
        foreach (var e in cast.Keys.Where(k => !k.Alive).ToArray())
        {
            bodies.Add((e, cast[e], 0)); cast.Remove(e);
        }
        for (int i = bodies.Count - 1; i >= 0; i--)
        {
            var (e, rig, age) = bodies[i];
            if (e.Launch == 0 || b.Stop <= 0) age += worldDt;
            if (age > .52f) { rig.Root.QueueFree(); bodies.RemoveAt(i); continue; }
            float k = age / .52f;
            var axis = Battle.Dir(e.Kick, -e.Face);
            float power = e.Launch * (e.Light ? 1 : .61f);
            float distance = power > 0 ? (1 - (1 - k) * (1 - k)) * (.86f + 2.09f * power) : k * 1.9f;
            var p = e.Pos + axis * distance;
            if (power > 0 || !b.Field.Fixed) p = b.Bounds(p);
            float height = power > 0 ? 4 * k * (1 - k) * (.62f + .97f * power) : Sin(k * PI) * 1.15f;
            // Hold the recoil silhouette through hit stop, then release each
            // body into the arc with a small, repeatable difference in spin.
            float flinch = power > 0 ? 1 - Mathf.SmoothStep(0, .27f, k) : 0;
            float roll = e.Face.Cross(axis) * power * (k * 1.66f + flinch * .35f) + Sin(e.Id * 13f) * power * k * .55f;
            if (power > 0) rig.Shadow.Scale = Vector3.One * looks[e.Kind].Size * Max(0, 1 - height * .22f - k * k);
            rig.Pose(p, e.Face, WorldTime, 0, 0, 0, -k * (1.58f + .94f * power), height, 0, roll: roll, flinch: flinch);
            rig.Frame.Scale = Vector3.One * looks[e.Kind].Size * (1 - Mathf.SmoothStep(.61f, 1, k)); bodies[i] = (e, rig, age);
        }
        if (b.Orbit.Count > 0 || b.Mountain.Rank == 5) (spirits ??= new(root)).Draw(b);
        else spirits?.Clear();
        PosePlayer(b.Player, t, title, title ? WorldTime : (float)b.WorldClock);
    }
    void PosePlayer(Fighter h, float t, bool title, float clothTime)
    {
        float lift = .84f + .046f * Sin(t * 3), reach = 1.23f, angle = .44f, tilt = .34f, push = 0, raise = 0;
        bool block = h.Action == Move.Guard;
        CounterPose counter = default;
        AttackPose motion = default;
        switch (h.Action)
        {
            case Move.Swing when h.Chain < 2: motion = AttackPose.Swing(h); break;
            case Move.Charge: motion = AttackPose.Charge(h); break;
            case Move.Heavy:
            case Move.Swing: motion = AttackPose.Slam(h); break;
            case Move.Pull: motion = AttackPose.Pull(h); break;
            case Move.Punch when h.ReturnHit:
                counter = CounterPose.WindUp(h.Age);
                push = counter.Extension;
                float follow = Mathf.SmoothStep(CounterImpact.Contact, CounterImpact.Contact + .05f, h.Age);
                reach = 1.02f + .11f * counter.Load - .15f * push + .36f * follow * push + .20f * Sin(PI * counter.Release);
                lift = 1.25f - .39f * counter.Release;
                tilt = -.43f * (1 - counter.Strike) + .33f * counter.Release;
                angle = 0;
                break;
            case Move.Free when h.Counter > 0:
                angle *= 1 - Focus;
                reach -= .21f * Focus;
                lift += .41f * Focus;
                tilt -= .77f * Focus;
                break;
            case Move.Ultimate:
            case Move.Punch: motion = AttackPose.Strike(h); break;
            case Move.Guard:
                reach = 1.02f; tilt = -.43f; angle = 0; lift = 1.28f; break;
            case Move.Dash: push = .89f; angle = 2.81f; break;
        }
        if (motion != default)
        {
            reach = motion.Reach; angle = motion.Angle; tilt = motion.Tilt;
            lift = motion.Lift; push = motion.Push; raise = motion.Raise;
        }
        if (title) { reach = 1.75f; lift = 1.19f; angle = .17f + .08f * Sin(t * 1.4f); tilt = .85f; push = .32f; }
        Vector2 dir = h.Face.Rotated(angle);
        BellAt = h.Pos + dir * reach;
        var body = motion.Turn != 0 ? h.Face.Rotated(motion.Turn) : h.Face;
        float size = MountainState.Scale(h);
        if (size > 1) lift += .64f * (size - 1);
        hero.Pose(h.Pos, body, h.Stepping ? h.Stride : t, h.Stepping ? 1 : 0, push, raise, 0,
            motion.Jump, h.Flash * 4, block, counter, motion, clothTime: clothTime);
        bell.Place(hero.Hand, W(BellAt, lift), dir, tilt, Focus > .08f || counter.Tension > .12f,
            Max(counter.Tension, motion.Tension), motion, h.Age, size);
        trail.Sample(h, bell.Center, dir);
        StreetLight.Ember(bell.Center, Max(.27f * motion.Heat, .135f * Abs(motion.Whip)));
    }
}
