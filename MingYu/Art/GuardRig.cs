using System;
using System.Linq;
using Godot;
using static System.MathF;
using static Figure;

// Baked skeleton motion lives below Frame. Knockback, spawn scale and the
// trajectory of a defeated enemy stay in the coordinate system of the fight.
sealed class GuardRig
{
    public readonly Node3D Root = new();
    public readonly GuardModel Model;
    public readonly FallingWeapon Weapon = new();
    readonly Node3D frame = new();
    readonly MeshInstance3D shadow;
    readonly Skeleton3D rig;
    readonly AnimationPlayer player;
    readonly MeshInstance3D[] skin;
    readonly Transform3D[] previous;
    readonly GuardMotion motion = new();
    BladeTrace trace;
    readonly RoyalMotion crown;
    readonly PatrolSkin palette;
    readonly int hand, head, weapon;
    bool lit;
    string active;
    double start;
    float duration;
    double last = -1;
    static readonly StandardMaterial3D Flash = new()
    {
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        AlbedoColor = new(1,.68f,.23f,.28f)
    };

    public GuardRig(Node3D parent, GuardModel model, Node3D actor)
    {
        Model = model;
        parent.AddChild(Root);
        Root.AddChild(frame);
        frame.AddChild(actor);
        shadow = Shapes.Attach(Root, ContactShadow.Mesh, new(.07f,.024f,.08f),false);
        rig = actor.FindChildren("*","Skeleton3D",true,false).OfType<Skeleton3D>().Single();
        player = actor.FindChildren("*","AnimationPlayer",true,false).OfType<AnimationPlayer>().Single();
        player.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        skin = actor.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToArray();
        foreach (var part in skin)
        {
            part.MaterialOverride = StreetLight.Paint;
            part.ExtraCullMargin = 2.6f;
        }
        palette = model.Skin(rig,skin);
        hand = rig.FindBone(model.Role == Role.Weaver ? "Grip_L" : "Grip_R");
        head = rig.FindBone("Head");
        weapon = rig.FindBone("Weapon");
        if (hand < 0 || head < 0 || weapon < 0)
            throw new InvalidOperationException($"Missing sockets on {model.Role}");
        if (model.Role==Role.King) crown = new(rig);
        previous = new Transform3D[rig.GetBoneCount()];
    }

    public Vector3 Hand => Joint(hand).Origin;
    public Vector3 Tip => Joint(weapon) * (Vector3.Up * Model.TipLength);
    public Vector3 Crest => Joint(head) * (Vector3.Up * Model.Clearance);
    Transform3D Joint(int joint) => rig.GlobalTransform * rig.GetBoneGlobalPose(joint);

    public void Reset()
    {
        palette?.Reset();
        motion.Reset();
        trace?.Clear();
        Weapon.Arm(false);
        crown?.Reset();
        active = null;
        last = -1;
        Root.Visible = true;
        Accent(false);
    }

    public void Repel(Mob foe,double time) => motion.Repel(foe,time);

    void Accent(bool on)
    {
        if (lit == on) return;
        lit = on;
        if (palette != null) return;
        foreach (var part in skin) part.MaterialOverlay = lit ? Flash : null;
    }

    void Animate(GuardPose pose, double now)
    {
        if (active != pose.Name)
        {
            start = now;
            duration = active == null ? 0 : pose.Blend;
            if (duration > 0)
                for (int i=0; i<previous.Length; i++) previous[i] = rig.GetBonePose(i);
            active = pose.Name;
            rig.ResetBonePoses();
            player.Play(active);
        }
        player.Seek(pose.Time,true,true);
        float age = (float)(now-start);
        if (age < duration)
        {
            float k = Mathf.SmoothStep(0,duration,age);
            for (int i=0; i<previous.Length; i++)
                rig.SetBonePose(i,previous[i].InterpolateWith(rig.GetBonePose(i),k));
        }
    }

    void Place(Vector2 at, Vector2 facing, float height, float scale, float tilt, float roll)
    {
        Root.Position = W(at);
        frame.Transform = new Transform3D(Basis.FromEuler(new(tilt,-facing.Angle()-PI/2,roll))
            .Scaled(Vector3.One*(scale*Model.Scale)),Vector3.Up*height);
        shadow.Scale = Vector3.One * (Model.Scale*Max(.002f,scale-height*.25f));
    }

    public void Draw(Mob foe, double now, PuppetShow show = null, bool title = false)
    {
        if (last == now) return;
        last = now;
        float lift = foe.Air > 0 ? Sin(PI*foe.Air/.39f)*(.67f+.53f*foe.Launch) : 0;
        float scale = Max(.04f,1-foe.SpawnTime/.38f);
        float kick = foe.Intent==Intent.Broken || foe.Recoil>0 ? 0 : foe.Shock * (foe.Light ? 1.15f : .66f);
        float roll = foe.Light && foe.Kick.LengthSquared() > .01f ?
            foe.Face.Cross(foe.Kick.Normalized())*(.51f*lift+kick) : 0;
        var recoil = CounterPose.Reaction(foe);
        Place(foe.Pos+recoil.Shove,foe.Face,lift,scale,kick,roll);
        Accent(foe.Shock > .059f && foe.Launch > 0);
        var pose = title && foe.Boss ? new GuardPose("Sentinel",(float)(now%2.4)) :
            motion.Pose(foe,now,Model.Scale,show);
        Animate(pose,now);
        palette?.Apply(lit);
        crown?.Advance(foe,now,recoil);
        if (foe.Intent == Intent.Strike) trace ??= new(Root);
        trace?.Draw(this, foe, now);
    }

    public void Fall(Mob foe, double now, float age, Vector2 pos, float height, float scale, float tilt, float roll)
    {
        trace?.Clear();
        Place(pos,foe.Face,height,scale,tilt,roll);
        Accent(age < .043f && foe.Launch > 0);
        Animate(GuardMotion.Fallen(foe,age),now);
        Weapon.Draw(foe,age,rig,weapon);
        palette?.Apply(lit);
        crown?.Advance(foe,now,default);
    }
}
