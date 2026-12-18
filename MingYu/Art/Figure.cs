using Godot;
using static System.MathF;

// The gameplay simulation owns positions. The rig interpolates joints to match them.
sealed class Figure
{
    public readonly Node3D Root = new(), Frame = new(), Torso = new();
    public readonly MeshInstance3D Shadow;
    readonly MeshInstance3D[] limbs = new MeshInstance3D[10];
    readonly MeshInstance3D chest, weapon, head, knuckles;
    static readonly StandardMaterial3D highlight = new()
    {
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        AlbedoColor = new(1, .66f, .21f, .31f)
    };
    bool lit;
    readonly Crown crown;
    readonly SilkTails cloth;
    readonly Role role;
    public Vector3 Hand { get; private set; }
    public Vector3 Fist { get; private set; }
    public Transform3D MaskTransform => head.GlobalTransform;
    public void ResetCloth() => cloth?.Reset();
    public Vector3 StaffTip => weapon.GlobalTransform * new Vector3(0, role == Role.Caster ? 2.06f : 2.48f, 0);
    public static Vector3 W(Vector2 p, float h = 0) => new(p.X, h, p.Y);
    public Figure(Node3D parent, Costume c, Role kind)
    {
        role = kind;
        parent.AddChild(Root); Root.AddChild(Frame); Frame.AddChild(Torso);
        Frame.Scale = Vector3.One * c.Size;
        chest = Shapes.Attach(Torso, c.Chest);
        head = Shapes.Attach(Torso, c.Head, new(0, 1.657f, 0));
        if (role == Role.Hero) head.Scale = Vector3.One * .94f;
        if (kind == Role.King) crown = new(head);
        Shadow = Shapes.Attach(Root, c.Shadow, new(.07f, .024f, .08f), false); Shadow.Scale = Frame.Scale;
        if (c.Weapon != null) weapon = Shapes.Attach(Frame, c.Weapon);
        for (int i = 0; i < 2; i++)
        {
            limbs[i * 5] = Shapes.Attach(Frame, c.Thigh); limbs[i * 5 + 1] = Shapes.Attach(Frame, c.Shin);
            limbs[i * 5 + 2] = Shapes.Attach(Frame, c.Boot); limbs[i * 5 + 3] = Shapes.Attach(Frame, c.Arm);
            limbs[i * 5 + 4] = Shapes.Attach(Frame, c.Glove);
        }
        if (kind == Role.Hero)
        {
            cloth = new SilkTails(Frame);
            var m = new Shapes();
            m.Box(0, 0, 0, .21f, .21f, .225f, 0xc17321);
            for (int j = -1; j <= 1; j++) m.Box(.062f, .024f, j * .077f, .13f, .17f, .062f, 0xffdb78);
            knuckles = Shapes.Attach(Frame, m.Bake());
        }
    }
    public static void Span(Node3D mesh, Vector3 a, Vector3 b, float width = 1)
    {
        Vector3 y = b - a; if (y.LengthSquared() < .000001f) y = Vector3.Up * .003f;
        Vector3 x = (Abs(y.Normalized().Dot(Vector3.Back)) < .94f ? y.Cross(Vector3.Back) : y.Cross(Vector3.Right)).Normalized();
        mesh.Transform = new Transform3D(new Basis(x * width, y, x.Cross(y).Normalized() * width), a);
    }
    void Flash(bool active)
    {
        if (lit == active) return;
        lit = active;
        var paint = active ? highlight : null;
        chest.MaterialOverlay = head.MaterialOverlay = paint;
        foreach (var limb in limbs) limb.MaterialOverlay = paint;
    }
    public void Pose(Vector2 pos, Vector2 dir, float clock, float walk, float push, float raise, float down, float air, float stun,
        bool guard = false, CounterPose counter = default, AttackPose attack = default, float roll = 0, float flinch = 0,
        EnemyPose enemy = default, float clothTime = 0)
    {
        Root.Position = W(pos);
        Frame.Position = W(counter.Shove, air + .044f * Abs(Sin(clock * 11)) * walk);
        float yaw = -Atan2(dir.Y, dir.X);
        float recoil = counter.Recoil, kneel = counter.Kneel;
        Frame.Rotation = new(0, yaw, -down * .9f + (recoil > 0 ? 0 : stun * .18f));
        float lean = push * .2f - down * .25f + walk * .073f;
        float load = counter.Load, drive = counter.Extension;
        float stance = role == Role.Hero ? .207f : role is Role.Pike or Role.Blade or Role.Elite ? .16f : 0;
        stance *= (1 - kneel) * (1 - System.Math.Clamp(down, 0, 1));
        Torso.Rotation = new(.09f * recoil, -.34f * push + .41f * (load + recoil) - .18f * drive,
            -lean + .44f * recoil - .44f * kneel + .10f * load - .13f * drive);
        Torso.Position = new(-lean + .22f * recoil - .28f * kneel - .23f * load - .11f * drive,
            -.13f * push - .12f * down - .33f * kneel - .145f * load + stance, 0);
        head.Rotation = new(0, .23f * push - .28f * load, .7f * lean + .15f * recoil - .30f * kneel);
        if (roll != 0) Frame.Rotation += new Vector3(roll, 0, 0);
        Flash(flinch > .56f);
        if (flinch > 0)
        {
            Torso.Rotation += new Vector3(.09f, .17f, .29f) * flinch;
            Torso.Position -= new Vector3(.12f, .09f, 0) * flinch;
            head.Rotation += new Vector3(0, -.16f, .24f) * flinch;
        }
        if (attack != default)
        {
            Torso.Rotation += new Vector3(-.14f * attack.Whip, attack.Twist, .15f * attack.Draw - .09f * attack.Brace);
            Torso.Position -= new Vector3(.13f * attack.Draw, .144f * attack.Brace, 0);
            head.Rotation -= new Vector3(0, .67f * attack.Twist, .09f * attack.Draw);
        }
        if (enemy.Blend > 0)
        {
            Torso.Rotation += enemy.Angles * enemy.Blend;
            Torso.Position += enemy.Torso * enemy.Blend;
            head.Rotation -= new Vector3(0, enemy.Angles.Y * .65f, enemy.Angles.Z) * enemy.Blend;
        }
        crown?.Pose(counter.Fracture, enemy.SecondPhase);
        if (knuckles != null) knuckles.Visible = counter.Punch || attack.Draw + attack.Punch > 0;
        float bounce = Sin(clock * 2.4f) * .028f;
        for (int j = 0; j < 2; j++)
        {
            int i = j * 5; float side = 2 * j - 1;
            float stride = Sin(clock * 11) * side * walk;
            Vector3 foot = new(side * (.154f + .17f * push) + stride * .29f, Max(0, Cos(clock * 11) * side) * .245f * walk, .204f * side);
            if (role == Role.Hero)
                foot += new Vector3(side * (.127f + push * .21f + .107f * drive), 0, .061f * side);
            else if (stance > 0) foot.X += side * (.065f + .079f * walk);
            if (j == 0) foot += new Vector3(-.27f * recoil, .09f * Sin(PI * Min(1, recoil)), 0);
            if (j == 1 && counter.Punch) foot += new Vector3(.12f * drive, .18f * Sin(PI * counter.Step), 0);
            var hip = new Vector3(-.09f * load, .868f - .12f * push - .12f * load + stance, side * .153f);
            if (enemy.Stance > 0)
            {
                foot += new Vector3(.164f * side, 0, .081f * side) * enemy.Stance;
                hip.Y -= .127f * enemy.Stance;
            }
            if (attack != default)
            {
                hip.Y -= .132f * attack.Brace;
                foot += new Vector3(.19f * side * attack.Brace - .28f * side * attack.Jump,
                    (.41f + side * .21f) * attack.Jump, .09f * side * attack.Brace);
            }
            var knee = foot.Lerp(hip, .5f) + new Vector3(.112f + push * .122f + foot.Y * .62f, 0, .049f * side);
            if (kneel > 0)
            {
                hip = hip.Lerp(new(.04f, .50f, side * .17f), kneel);
                foot = foot.Lerp(new(j == 0 ? .51f : -.44f, 0, side * .26f), kneel);
                knee = knee.Lerp(j == 0 ? new(.50f, .49f, -.25f) : new(.017f, .136f, .22f), kneel);
            }
            Span(limbs[i], hip, knee); Span(limbs[i + 1], knee, foot + Vector3.Up * .118f); limbs[i + 2].Position = foot;
            var shoulder = Torso.Transform * new Vector3(0, 1.353f, .338f * side);
            float reach = j == 1 ? push : push * .63f;
            Vector3 hand = shoulder + new Vector3(.26f + reach * .45f - .217f * stride, -.545f + .463f * reach + bounce, .055f * side);
            if (guard) hand = new(.52f, 1.45f, side * .116f);
            else if (raise > 0) hand = hand.Lerp(new Vector3(.21f, 1.96f, .22f * side), raise);
            if (j == 0 && role == Role.Hero && !guard) hand.X -= push * .68f;
            if (attack.Whip != 0)
            {
                float follow = j == 1 ? 1 : -.83f;
                hand = hand.Lerp(shoulder + new Vector3(.671f * follow, j == 1 ? .021f : -.254f,
                    .174f * attack.Whip * follow), Abs(attack.Whip));
            }
            if (attack.Draw + attack.Punch > 0)
            {
                var cocked = j == 0 ? new Vector3(-.43f, 1.12f, -.51f) : new Vector3(.49f, 1.45f, .28f);
                var contact = j == 0 ? new Vector3(.40f, 1.15f, -.04f) : new Vector3(.5f, 1.53f, .22f);
                hand = hand * (1 - attack.Draw - attack.Punch) + cocked * attack.Draw + contact * attack.Punch;
                if (j == 0) { knuckles.Position = hand; Fist = Frame.GlobalTransform * hand; }
            }
            if (counter.Punch)
            {
                Vector3 ready = j == 1 ? new(.54f - .24f * load, 1.48f + .11f * drive, .26f) :
                    new Vector3(.32f, 1.32f, -.28f).Lerp(new(.31f, 1.04f, -.04f), counter.Strike)
                        + new Vector3(-.79f, -.17f, -.30f) * load;
                hand = ready.Lerp(hand, counter.Release);
                if (j == 0)
                {
                    knuckles.Position = hand;
                    Fist = Frame.GlobalTransform * hand;
                }
            }
            if (enemy.Blend > 0) hand = hand.Lerp(j == 1 ? enemy.Hand : enemy.Support, enemy.Blend);
            hand += new Vector3(-.21f, .25f, side * .34f) * recoil;
            if (flinch > 0) hand += new Vector3(-.33f, .22f, side * .29f) * flinch;
            if (kneel > 0) hand = hand.Lerp(j == 0 ? new(.52f, .57f, -.25f) : CounterPose.FallenHand, kneel);
            var elbow = shoulder.Lerp(hand, .5f) + new Vector3(-.142f, -.093f, side * .11f);
            Span(limbs[i + 3], shoulder, elbow); Span(limbs[i + 4], elbow, hand);
            if (j == 1)
            {
                Hand = Frame.GlobalTransform * hand;
                if (weapon != null)
                {
                    float angle = role is Role.Pike or Role.Elite ? 1.07f + .55f * push - .43f * raise : .43f - 1.29f * raise + 1.31f * push;
                    weapon.Position = hand;
                    // Deflect out to the weapon side so the tip stays clear
                    // of the stance bar, then pitch down into the ground.
                    var deflect = new Vector3(1.30f, -.40f, role == Role.King ? -.61f : -.93f);
                    Vector3 grip = new(.12f, 0, -angle);
                    if (enemy.Blend > 0) grip = grip.Lerp(enemy.Weapon, enemy.Blend);
                    weapon.Rotation = grip.Lerp(deflect, Min(1, recoil)).Lerp(CounterPose.FallenBlade, kneel);
                }
            }
        }
        cloth?.Pose(Torso.Transform, dir, clothTime, walk, drive, attack);
    }
}
