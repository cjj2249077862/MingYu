using Godot;
using System.Collections.Generic;
using static System.MathF;
using static Figure;

sealed class FightView
{
    readonly Node3D root = new();
    readonly ArenaGallery scenery;
    readonly DriftingLeaves leaves;
    readonly JourneyGates journeyGates;
    readonly Camera3D camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, KeepAspect = Camera3D.KeepAspectEnum.Width, Size = 27, Near = 11, Far = 48 };
    readonly LionRig hero;
    readonly GuardCast guards;
    readonly AttackWarnings warnings;
    readonly BronzeBell bell;
    readonly BellTrail trail;
    SpiritBells spirits;
    SpiritTowers towers;
    public readonly GroundImpact GroundHit;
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
    public Vector2? SwordRest => guards.SwordRest;
    public IReadOnlyList<Vector3> Lamps => scenery.Lights;
    public IReadOnlyList<Vector3> Steam => scenery.Steam;
    public FightView(Node3D parent)
    {
        parent.AddChild(root);
        StreetLight.Install(root);
        scenery = new(root);
        journeyGates = new(root);
        leaves = new(root);
        scenery.Show(Battlefield.Dojo);
        guards = new(root);
        warnings = new(root);
        hero = new(root); bell = new(root); trail = new(root);
        GroundHit = new(root);
        root.AddChild(camera); camera.Current = true;
        camera.Rotation = new(-pitch, 0, 0);
    }
    public void Clear()
    {
        hero.Reset();
        guards.Clear();
        warnings.Clear();
        journeyGates.Clear();
        camera.Size = FollowCamera.Width;
        drift = new(0, -.48f);
        spirits?.Clear();
        towers?.Clear();
        trail.Clear(); GroundHit.Clear(); tremor = focus = kickAge = 0; kick = Vector2.Zero;
    }
    public Vector2 Project(Vector2 p, float h = 0) => FollowCamera.Project(p, h, drift, Scale, pitch);
    public Vector2 Ground(Vector2 pixel) => FollowCamera.Ground(pixel, drift, Scale, pitch);
    public void FrameEntry(Battle battle)
    {
        drift = battle.Camera.Shot;
        pitch = battle.Stage == Rooms.Finale ? FollowCamera.TemplePitch : FollowCamera.Pitch;
    }
    Vector2 Pixel(Vector3 v) => Project(new(v.X,v.Z),v.Y);
    public void Repel(int id, double time) => guards.Repel(id,time);
    public Vector2? HandPoint(Mob e) => guards.Find(e) is GuardRig rig ? Pixel(rig.Hand) : null;
    public Vector2 MaskBar(Mob e)
    {
        float height = e.Kind switch
        {
            Role.King => 5.3f, Role.Weaver => 4.2f, Role.Pike => 3.59f,
            Role.Elite => 3.95f, _ => 3.13f
        };
        var q = Project(e.Pos, height);
        if (guards.Find(e) is GuardRig rig)
        {
            // The King's stacked health and stance bars are taller than a
            // small mob's single bar, so keep both rows above his crest.
            float clearance = e.Boss ? Hud.BossBarClearance : 12;
            q.Y = Min(q.Y,Pixel(rig.Crest).Y-clearance);
        }
        return q;
    }
    public Vector2? StaffPoint(Mob e) => guards.Find(e) is GuardRig rig ? Pixel(rig.Tip) : null;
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
        scenery.SyncBreakables(b);
        journeyGates.Draw(b);
        leaves.Draw(site, (float)b.WorldClock);
        float worldDt = dt * b.WorldRate;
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
        drift = title ? new(-2.88f, -1.82f) : b.Camera.Shot;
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
        PosePlayer(b.Player, t, title, title ? WorldTime : b.Time);
        guards.Draw(b,title ? WorldTime : null);
        if (title) warnings.Clear(); else warnings.Draw(b);
        if (b.Orbit.Count > 0 || b.Mountain.Rank == 5) (spirits ??= new(root)).Draw(b);
        else spirits?.Clear();
    }
    void PosePlayer(Fighter h, float t, bool title, float clock)
    {
        float lift = .84f + .046f * Sin(t * 3), reach = 1.23f, angle = .44f, tilt = .34f;
        CounterPose counter = default;
        AttackPose motion = default;
        switch (h.Action)
        {
            case Move.Swing when h.Chain < 2: motion = AttackPose.Swing(h); break;
            case Move.Charge: motion = AttackPose.Charge(h); break;
            case Move.Heavy:
            case Move.Swing: motion = AttackPose.Slam(h); break;
            case Move.Punch when h.ReturnHit:
                counter = CounterPose.WindUp(h.Age);
                float push = counter.Extension;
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
            case Move.Dash: angle = 2.81f; break;
        }
        if (motion != default)
        {
            reach = motion.Reach; angle = motion.Angle; tilt = motion.Tilt;
            lift = motion.Lift;
        }
        hero.Pose(h, clock, title, motion.Jump, Focus);
        if (title) { reach = 1.75f; lift = 1.19f; angle = .17f + .08f * Sin(t * 1.4f); tilt = .85f; }
        else if (hero.Running > 0 && h.Counter <= 0 &&
            (h.Action == Move.Free || h.Action is Move.Swing or Move.Charge or Move.Ultimate ||
             h.Action == Move.Punch && !h.ReturnHit))
        {
            // Gather a trailing bell during wind-up. The original trajectories
            // take over completely before the first active sweep at 80 ms.
            float carry = Mathf.SmoothStep(0, 1, hero.Running);
            if (h.Action != Move.Free) carry *= 1 - Mathf.SmoothStep(0, .065f, h.Age);
            angle = Mathf.LerpAngle(angle, 2.48f, carry);
            reach = Mathf.Lerp(reach, 1.94f, carry);
            tilt = Mathf.Lerp(tilt, .98f, carry);
            lift = Mathf.Lerp(lift, 1 + .046f * Sin(t * 3), carry);
        }
        Vector2 dir = h.Face.Rotated(angle);
        BellAt = h.Pos + dir * reach;
        float size = MountainState.Scale(h);
        if (size > 1) lift += .64f * (size - 1);
        bell.Place(hero.Hand, W(BellAt, lift), dir, tilt, Focus > .08f || counter.Tension > .12f,
            Max(counter.Tension, motion.Tension), motion, h.Age, size);
        trail.Sample(h, bell.Center, dir);
        StreetLight.Ember(bell.Center, Max(.27f * motion.Heat, .135f * Abs(motion.Whip)));
    }
}
