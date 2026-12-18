using Godot;
using static System.MathF;

// Seven rigid pieces form an unbroken wheel until the king's stance collapses.
sealed class Crown
{
    const int Pieces = 7;
    readonly Node3D[] arcs = new Node3D[Pieces];
    bool closed = true;
    bool awakened;

    public Crown(Node3D head)
    {
        for (int i = 0; i < Pieces; i++)
        {
            var m = new Shapes();
            float a = Tau * i / Pieces;
            Vector3 Ring(float offset, float r = .554f) => new(-.215f, .137f + Cos(a + offset) * r, Sin(a + offset) * r);
            for (int j = -1; j <= 0; j++)
                m.Rod(Ring(j * PI / Pieces), Ring((j + 1) * PI / Pieces), .036f, .036f, 0xffbc46, 5);
            m.Rod(Ring(0, .52f), Ring(0, .7f), .061f, .002f, 0xffbc46, 4);
            m.Rod(Ring(.92f * PI / Pieces), Ring(PI / Pieces), .039f, .03f, 0xffdf88, 5, 1, 1.26f);
            arcs[i] = Shapes.Attach(head, m.Bake());
        }
    }

    public void Pose(float split, bool second)
    {
        if (closed && split == 0 && awakened == second) return;
        awakened = second;
        closed = split == 0;
        for (int i = 0; i < Pieces; i++)
        {
            float a = Tau * i / Pieces, side = i % 2 == 0 ? 1 : -1;
            float r = split * (.19f + .06f * side) + (second ? .144f + .06f * side : 0);
            arcs[i].Position = new(.076f * side * split, Cos(a) * r, Sin(a) * r);
            arcs[i].Rotation = new(.055f * side * split + (second ? .27f : 0), .21f * side * split, -.1f * split);
        }
    }
}
