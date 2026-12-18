using Godot;
using System;
using System.Linq;
using static Figure;

// A presentation-only rig. The weapon, hit shapes and camera remain in world
// coordinates. Blender +Y becomes Godot -Z, and the golden arm is local +X.
sealed class LionRig
{
    const string Asset = "res://Art/Lion/BronzeLion.glb";
    const float Scale = 1.36f;
    readonly Node3D frame = new() { Name = "BronzeLion", Scale = Vector3.One * Scale };
    readonly MeshInstance3D shadow;
    readonly Skeleton3D bones;
    readonly AnimationPlayer player;
    readonly LionLayers layers;
    readonly int left, right;
    readonly Transform3D[] previous;
    string active;
    float started, duration, clock;
    LionClip sampled;
    Vector2 at, move, facing;
    public Vector3 Hand { get; private set; }
    public Vector3 Fist { get; private set; }
    public float Running { get; private set; }

    public LionRig(Node3D root)
    {
        root.AddChild(frame);
        shadow = Shapes.Attach(root, ContactShadow.Mesh, shadow: false);
        shadow.Scale = Vector3.One * 1.39f;
        var scene = ArtSource.Actor(Asset);
        frame.AddChild(scene);
        bones = scene.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().Single();
        player = scene.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().Single();
        player.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        foreach (var part in scene.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            part.MaterialOverride = StreetLight.Paint;
            part.ExtraCullMargin = 2.5f;
        }
        left = bones.FindBone("Grip_L");
        right = bones.FindBone("Grip_R");
        if (left < 0 || right < 0) throw new InvalidOperationException("Missing bronze lion grip joints");
        previous = new Transform3D[bones.GetBoneCount()];
        layers = new(bones,player);
    }

    public void Reset()
    {
        active = null;
        Running = 0;
        move = Vector2.Zero;
    }

    public void Pose(Fighter h, float time, bool title, float jump, float focus)
    {
        bool reset = active == null;
        float dt = reset ? 0 : Math.Max(0, time-clock);
        if (active != null && h.Pos.DistanceSquaredTo(at) > .000001f)
            move = (h.Pos-at).Normalized();
        var clip = LionClip.Sample(h, time, move, focus, title);
        // Rendering can sample one physics step twice. Reuse the completed
        // pose, including its cloth bend, for duplicate or paused frames.
        if (!reset && time == clock && clip == sampled && h.Pos == at && h.Face == facing) return;
        sampled = clip; at = h.Pos; facing = h.Face; clock = time;
        Running = Mathf.MoveToward(Running, clip.Name == "Run" ? 1 : 0, dt * 7.5f);
        frame.Position = W(at, jump);
        frame.Rotation = new(h.Flash * .72f, -h.Face.Angle() - MathF.PI / 2, 0);
        shadow.Position = W(at, .024f) + new Vector3(.07f, 0, .08f);
        if (active != clip.Name)
        {
            started = time;
            duration = active == null ? 0 : clip.Blend;
            if (duration > 0)
                for (int i=0; i<previous.Length; i++) previous[i] = bones.GetBonePose(i);
            active = clip.Name;
            bones.ResetBonePoses();
            player.Play(active);
        }
        // Seek without running an independent autoplay clock or firing events.
        player.Seek(clip.Time, true, true);
        layers.Pose(h,move,dt,reset);
        float elapsed = time-started;
        if (h.Action is Move.Swing or Move.Heavy or Move.Pull or Move.Punch or Move.Ultimate or Move.Dash)
            elapsed = Math.Max(elapsed,h.Age);
        if (elapsed < duration)
        {
            float k = Mathf.SmoothStep(0, duration, elapsed);
            for (int i=0; i<previous.Length; i++)
                bones.SetBonePose(i, previous[i].InterpolateWith(bones.GetBonePose(i), k));
        }
        Fist = Point(right);
        Hand = clip.LeftGrip ? Point(left).Lerp(Fist, Release(h)) : Fist;
    }

    static float Release(Fighter h)
    {
        if (h.Action is not (Move.Punch or Move.Ultimate)) return 0;
        float contact = h.Action == Move.Ultimate ? Fighter.UltimateTime :
            h.ReturnHit ? CounterImpact.Contact : Fighter.PunchTime;
        if (h.Age < contact && !h.ReturnHit)
            return 1-Mathf.SmoothStep(0,contact-.082f,h.Age);
        return Mathf.SmoothStep(contact+.075f,h.Length-.012f,h.Age);
    }

    Vector3 Point(int id) => bones.GlobalTransform * bones.GetBoneGlobalPose(id).Origin;
}
