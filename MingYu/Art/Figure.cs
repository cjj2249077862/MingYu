using Godot;
using static System.MathF;

// The gameplay simulation owns positions. The rig interpolates joints to match them.
sealed class Figure
{
    public readonly Node3D Root = new(), Frame = new(), Torso = new();
    public readonly MeshInstance3D Shadow;
    readonly Node3D[] limbs = new Node3D[10];
    readonly Node3D weapon, head;
    readonly Node3D[] cloth;
    readonly Role role;
    readonly float size;
    public Vector3 Hand { get; private set; }
    public static Vector3 W(Vector2 p, float h = 0) => new(p.X, h, p.Y);
    public Figure(Node3D parent, Costume c, Role kind)
    {
        role = kind; size = c.Size;
        parent.AddChild(Root); Root.AddChild(Frame); Frame.AddChild(Torso);
        Frame.Scale = Vector3.One * c.Size;
        Shapes.Attach(Torso, c.Chest);
        head = Shapes.Attach(Torso, c.Head, new(0, 1.657f, 0));
        Shadow = Shapes.Attach(Root, c.Shadow, new(.07f, .024f, .08f)); Shadow.Scale = Frame.Scale;
        if (c.Weapon != null) weapon = Shapes.Attach(Frame, c.Weapon);
        for (int i = 0; i < 2; i++)
        {
            limbs[i * 5] = Shapes.Attach(Frame, c.Thigh); limbs[i * 5 + 1] = Shapes.Attach(Frame, c.Shin);
            limbs[i * 5 + 2] = Shapes.Attach(Frame, c.Boot); limbs[i * 5 + 3] = Shapes.Attach(Frame, c.Arm);
            limbs[i * 5 + 4] = Shapes.Attach(Frame, c.Glove);
        }
        if (kind == Role.Hero)
        {
            var m = new Shapes(); m.Box(0, .5f, 0, .14f, 1, .032f, 0xf02e1e);
            var band = m.Bake(); cloth = new Node3D[10];
            for (int i = 0; i < cloth.Length; i++) cloth[i] = Shapes.Attach(Frame, band);
        }
    }
    public static void Span(Node3D mesh, Vector3 a, Vector3 b, float width = 1)
    {
        Vector3 y = b - a; if (y.LengthSquared() < .000001f) y = Vector3.Up * .003f;
        Vector3 x = (Abs(y.Normalized().Dot(Vector3.Back)) < .94f ? y.Cross(Vector3.Back) : y.Cross(Vector3.Right)).Normalized();
        mesh.Transform = new Transform3D(new Basis(x * width, y, x.Cross(y).Normalized() * width), a);
    }
    public void Pose(Vector2 pos, Vector2 dir, float clock, float walk, float push, float raise, float down, float air, float stun,
        bool guard = false, float recoil = 0, float fist = -1)
    {
        Root.Position = W(pos);
        Frame.Position = new(0, air + .044f * Abs(Sin(clock * 11)) * walk, 0);
        float yaw = -Atan2(dir.Y, dir.X);
        Frame.Rotation = new(0, yaw, -down * .9f + stun * .18f);
        float lean = push * .2f - down * .25f + walk * .073f - recoil * .32f;
        Torso.Rotation = new(0, -.34f * push, -lean);
        Torso.Position = new(-lean - recoil * .48f, -.13f * push - .12f * down, 0);
        head.Rotation = new(0, .23f * push, .7f * lean);
        float bounce = Sin(clock * 2.4f) * .028f;
        for (int j = 0; j < 2; j++)
        {
            int i = j * 5; float side = 2 * j - 1;
            float stride = Sin(clock * 11) * side * walk;
            Vector3 foot = new(side * (.154f + .17f * push) + stride * .29f, Max(0, Cos(clock * 11) * side) * .245f * walk, .204f * side);
            if (j == 0) foot += new Vector3(-.33f * recoil, .1f * Sin(PI * recoil), 0);
            var hip = new Vector3(0, .868f - .12f * push, side * .153f);
            var knee = foot.Lerp(hip, .5f) + new Vector3(.112f + push * .122f + foot.Y * .62f, 0, .049f * side);
            Span(limbs[i], hip, knee); Span(limbs[i + 1], knee, foot + Vector3.Up * .118f); limbs[i + 2].Position = foot;
            var shoulder = Torso.Transform * new Vector3(0, 1.353f, .338f * side);
            float reach = j == 1 ? push : push * .63f;
            Vector3 hand = shoulder + new Vector3(.26f + reach * .45f - .217f * stride, -.545f + .463f * reach + bounce, .055f * side);
            if (guard) hand = new(.52f, 1.45f, side * .116f);
            else if (raise > 0) hand = hand.Lerp(new Vector3(.21f, 1.96f, .22f * side), raise);
            if (j == 0 && role == Role.Hero && !guard) hand.X -= push * .68f;
            if (fist >= 0)
            {
                float draw = Mathf.SmoothStep(0, .08f, fist);
                float strike = Mathf.SmoothStep(.08f, Fighter.PunchTime, fist);
                float ease = Mathf.SmoothStep(Fighter.PunchTime, .42f, fist);
                // Left fist strikes the near wall of the bell. The right
                // hand holds the chain clear of the punching arm.
                Vector3 ready = j == 1 ? new(.51f, 1.55f, .22f) :
                    new Vector3(.32f, 1.32f, -.28f).Lerp(new(-.31f, 1.4f, -.52f), draw)
                        .Lerp(new(.39f, 1.04f, -.07f), strike);
                hand = ready.Lerp(hand, ease);
            }
            var elbow = shoulder.Lerp(hand, .5f) + new Vector3(-.142f, -.093f, side * .11f);
            Span(limbs[i + 3], shoulder, elbow); Span(limbs[i + 4], elbow, hand);
            if (j == 1)
            {
                Hand = Frame.GlobalTransform * hand;
                if (weapon != null)
                {
                    float angle = role is Role.Pike or Role.Elite ? 1.07f + .55f * push - .43f * raise : .43f - 1.29f * raise + 1.31f * push;
                    weapon.Position = hand; weapon.Rotation = new Vector3(.12f, 0, -angle);
                }
            }
        }
        if (cloth != null) for (int j = 0; j < 2; j++)
        {
            var start = Torso.Transform * new Vector3(-.19f, 1.421f, j * .166f - .083f);
            for (int k = 0; k < 5; k++)
            {
                var end = start + new Vector3(-.255f - j * .039f, .075f * Sin(clock * 6 - k * 1.25f + j) - .09f + walk * .1f, .087f * (2 * j - 1) + .096f * Cos(clock * 4 - k));
                Span(cloth[j * 5 + k], start, end, 1.37f - k * .143f); start = end;
            }
        }
    }
}
