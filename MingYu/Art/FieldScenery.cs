using Godot;
using static System.MathF;
using static Figure;

internal sealed partial class Arena
{
    void Surroundings(Battlefield f)
    {
        if (f.Site is Site.Crossroads or Site.LanternRow) { ShopStreet(f); return; }
        if (f.Site == Site.SpiritMarket) { NightStalls(f); return; }
        if (f.Site == Site.Playhouse) { OperaHouse(f); return; }
        if (f.Site == Site.Stairway) { TempleFlight(f); return; }
        float x = f.X, z = f.Z;
        bool causeway = f.Site == Site.Causeway;
        bool river = f.Site is Site.Bridgehead or Site.Causeway or Site.AgainstFlow;
        bool temple = f.Site == Site.Sanctuary;
        bool seal = f.Site is Site.SealedCourt or Site.AgainstFlow;
        var signs = new[] { -1, 1 };
        if (f.Site == Site.SealedCourt) LockedGate(f);
        else if (seal || temple) Gate(0, -z - 1.67f);
        if (f.Site == Site.Bridgehead) LionBridge(f);
        if (temple)
        {
            for (int i = 0; i < 6; i++)
                m.Box(0, i * .168f, -z - 1.02f - i * .54f, 10, .24f, .58f, 0x727f96);
            for (int i = 0; i < 150; i++)
            {
                var p = new Vector2(F(-x - 5, x + 5), F(-z - 6, z + 6));
                if (p.DistanceTo(f.Limit(p)) < 2.6f || Abs(p.X) < 5.42f && p.Y < 0) continue;
                m.Gem(p.X, -.11f, p.Y, F(.62f, 1.4f), F(.29f, .86f), 1, 0x8494ba);
            }
        }

        var path = f.Outline();
        for (int i = 0; i < path.Length; i++)
        {
            var a = path[i]; var b = path[(i + 1) % path.Length];
            var dir = (b - a).Normalized();
            var n = dir.Orthogonal();
            bool across = Abs(dir.X) > .99f;
            bool bevel = Abs(dir.X) > .1f && Abs(dir.Y) > .1f;
            bool passage = !bevel && (across || f.Site == Site.Bridgehead || seal);
            float gap = causeway ? 4.3f : 3.05f;
            // Front rails sit beyond their projected height. Tall fixtures
            // are mounted at the sides or on the rear bank.
            float margin = n.Y > .1f ? 1.59f : .97f;
            var center = (a + b) / 2;
            if (passage)
            {
                foreach (int s in signs)
                    Fence(center + dir * (gap * s) + n * margin,
                          (s < 0 ? a : b) + n * margin, !causeway, seal);
                if (river || n.Y > .5f || !across)
                    Deck(center, n, gap, river ? 0x725042 : 0x634036);
                Seal(center + n * margin, dir, gap);
            }
            else Fence(a + n * margin, b + n * margin, !causeway, seal);
        }

        foreach (int side in signs)
        {
            foreach (int end in signs)
            {
                float xx = side * (x + 1.46f);
                float zz = end * (z - f.Cut - .96f);
                if (seal || temple) Brazier(xx, zz);
                else LampPost(xx, zz, 1.05f);
                if (temple || f.Site == Site.SealedCourt)
                    Tree(side * (x + 2.95f), end * (z + (end > 0 ? 1.85f : -.5f)));
            }
            if (seal) Banner(side * (x + 1.44f), 3.64f);
            if (river || temple || seal)
            {
                float px = side * (causeway ? 5.24f : 3.96f);
                if (temple || seal) Brazier(px, -z - .84f);
                else LampPost(px, -z - 1.2f, 1.19f);
            }
            if (causeway || f.Site == Site.Bridgehead)
            {
                for (int j = 0; j <= 3; j++)
                {
                    float at = (j - 1.5f) * (causeway ? 5.93f : 4.13f);
                    if (causeway) LampPost(side * (x + 1.53f), at, .92f);
                    else if (Abs(at) > 3) Banner(side * (x + 1.14f), at);
                }
            }
        }
        if (river) RiverLights(f);
    }

    // The entrance decks are scenery. A low chain and seals keep the edge
    // legible without placing a high gate between the camera and the actor.
    void Seal(Vector2 p, Vector2 right, float half)
    {
        var middle = W(p, .45f);
        for (int s = -1; s <= 1; s += 2)
        {
            var end = W(p + right * (half * s), .94f);
            m.Rod(middle, end, .037f, .048f, 0xcd803d, 6);
            for (int i = 0; i < 2; i++)
            {
                var tag = middle.Lerp(end, .34f + i * .38f);
                m.Box(tag.X, tag.Y - .14f, tag.Z, .186f, .41f, .075f, Red, right.Angle());
                m.Box(tag.X, tag.Y - .078f, tag.Z, .125f, .072f, .083f, Gold, right.Angle());
            }
        }
        m.Gem(p.X, .44f, p.Y, .166f, .214f, 1, Gold, 5);
    }

    void RiverLights(Battlefield f)
    {
        // Reflections now come from the same light map as the wet paving.
        foreach (int side in Sides)
            foreach (int end in new[] { -1, 1 })
            {
                var q = new Vector2(side * (f.X - f.Cut - 2.36f), end * (f.Z + 3.16f));
                for (int j = 0; j < 5; j++)
                {
                    Vector2 p = q + new Vector2(F(-2.65f, 2.65f), F(-1.34f, 1.46f));
                    float s = F(.16f, .32f);
                    m.Band(p.X, -.53f, p.Y, s * 1.7f, .027f, 0x54747d, 18);
                    m.Tube(p.X, -.56f, p.Y, s * .76f, s * 1.2f, .112f, 0xae3923, 6);
                    m.Gem(p.X, -.39f, p.Y, s * .82f, .12f, 1, 0xff912d, 6);
                    m.Tube(p.X, -.28f, p.Y, s * .34f, .015f, .16f, 0xffea91, 5);
                    Lights.Add(W(p, -.23f));
                }
            }
    }

    void Deck(Vector2 from, Vector2 axis, float half, int color)
    {
        for (int i = 0; i < 24; i++)
        {
            Vector2 p = from + axis * (.94f + i * .34f);
            m.Finish = Shapes.Surface.Plank;
            m.Box(p.X, -.052f, p.Y, .332f, .12f, half * 2, color, axis.Angle(), F(.85f, 1.15f));
            m.Finish = Shapes.Surface.Solid;
        }
        for (int s = -1; s <= 1; s += 2)
        {
            var p = from + axis.Orthogonal() * half * s;
            Fence(p + axis * 1.53f, p + axis * 8.44f, false, false);
        }
    }

    void Fence(Vector2 a, Vector2 b, bool stone, bool chain)
    {
        int count = (int)Ceiling(a.DistanceTo(b) / (chain ? 2.85f : 1.92f));
        int color = stone ? 0x768291 : Red;
        m.Finish = stone ? Shapes.Surface.Carving : Shapes.Surface.Plank;
        Vector2 prev = a;
        for (int j = 0; j <= count; j++)
        {
            Vector2 p = a.Lerp(b, j / (float)count);
            m.Box(p.X, .48f, p.Y, .31f, .96f, .31f, chain ? Wood : color);
            m.Box(p.X, .99f, p.Y, .365f, .13f, .365f, stone && !chain ? 0xaab6c9 : Gold);
            m.Box(p.X, .158f, p.Y, .436f, .271f, .436f, chain ? Rim : color);
            if (stone && !chain)
            {
                m.Tube(p.X, 1.047f, p.Y, .181f, .128f, .091f, 0xb4a8a2, 8);
                m.Gem(p.X, 1.211f, p.Y, .159f, .14f, 1, 0x9da4a4, 9);
                m.Box(p.X, .41f, p.Y, .334f, .068f, .334f, 0x514d66);
            }
            if (j > 0)
            {
                if (chain)
                {
                    Vector2 middle = prev.Lerp(p, .5f);
                    m.Rod(W(prev, .89f), W(middle, .43f), .069f, .07f, 0xc79954, 5);
                    m.Rod(W(middle, .43f), W(p, .89f), .069f, .069f, 0xc79954, 5);
                    m.Box(middle.X, .36f, middle.Y, .34f, .46f, .27f, 0x9f3525);
                }
                else
                {
                    var mid = (p + prev) / 2;
                    if (stone)
                    {
                        m.Box(mid.X, .49f, mid.Y, prev.DistanceTo(p) - .136f, .375f, .127f, 0x546174, (p - prev).Angle());
                        var axis = (p - prev).Normalized();
                        for (int j2 = -1; j2 <= 1; j2++)
                        {
                            var at = mid + axis * j2 * .28f;
                            m.Box(at.X, .5f, at.Y, .076f, .311f, .17f, 0x827886, (p - prev).Angle());
                        }
                    }
                    for (int k = 0; k < 2; k++)
                        m.Box(mid.X, .31f + k * .41f, mid.Y, prev.DistanceTo(p), .145f, .121f, color, (p - prev).Angle());
                }
            }
            prev = p;
        }
        m.Finish = Shapes.Surface.Solid;
    }

    void LampPost(float x, float z, float s)
    {
        m.Box(x, .27f, z, .71f, .52f, .71f, Rim);
        m.Tube(x, .43f, z, .16f, .112f, 2.51f * s, Wood);
        m.Box(x, 2.84f * s, z, 1.81f, .147f, .15f, Wood);
        Lamp(x - .64f, 2.23f * s, z, 1.29f);
        Lamp(x + .64f, 2.23f * s, z, 1.29f);
        m.Tube(x, 2.84f * s, z, .21f, .014f, .52f, Gold, 6);
    }

    void Banner(float x, float z)
    {
        m.Tube(x, 0, z, .089f, .06f, 3.42f, 0x542f29);
        m.Tube(x, 3.31f, z, .142f, .01f, .43f, Gold, 6);
        m.Box(x, 3.12f, z, 1.44f, .106f, .117f, Gold);
        // A woven jacquard band lifted off the mast by the crossbar.
        for (int k = 0; k < 8; k++)
        {
            float a = k / 8f, b = (k + 1) / 8f;
            Vector3 Edge(float t, float v) => new(x + (t - .5f) * 1.19f, 3.086f - v * (2.29f + .072f * Cos(t * 9)),
                z + .12f + .11f * Sin(t * 11) + v * .26f);
            m.Panel(Edge(a, 0), Edge(b, 0), Edge(b, 1), Edge(a, 1),
                new(2.506f + .484f * a, .511f, .484f / 8, .475f));
            if (k % 2 == 0) m.Rod(Edge(a, 1), Edge(a, 1.097f), .026f, .043f, Gold, 6);
        }
        m.Gem(x, 2.082f, z + .323f, .126f, .206f, .41f, Gold, 6);
    }

    void Brazier(float x, float z)
    {
        m.Finish = Shapes.Surface.Carving;
        m.Loft(0x47394a, 10, new(.014f, .592f, .592f, x, z), new(.178f, .611f, .611f, x, z),
            new(.29f, .458f, .458f, x, z), new(.784f, .305f, .305f, x, z));
        m.Finish = Shapes.Surface.Brass;
        m.Tube(x, .764f, z, .372f, .696f, .394f, 0x93532a, 14);
        m.Tube(x, 1.119f, z, .749f, .749f, .115f, 0x653729, 14);
        m.Tube(x, 1.206f, z, .763f, .718f, .071f, Gold, 14);
        m.Tube(x, 1.281f, z, .644f, .644f, .026f, 0x2d1621, 14);
        m.Finish = Shapes.Surface.Embers;
        for (int k = 0; k < 10; k++)
        {
            var p = new Vector3(x + .33f * Cos(k * 2.4f), 1.316f, z + .33f * Sin(k * 2.4f));
            var mid = p + new Vector3(.117f, .39f, .052f);
            var tip = mid + new Vector3(F(-.21f, .06f), F(.09f, .79f), -.087f);
            m.Rod(p, mid, .22f, .121f, k % 2 == 0 ? 0xef3511 : 0xff8e17, 6);
            m.Rod(mid, tip, .122f, .001f, k % 2 == 0 ? 0xe84b0b : 0xff961e, 6);
        }
        m.Gem(x, 1.502f, z + .234f, .306f, .34f, 1, 0xffc239);
        m.Finish = Shapes.Surface.Solid;
        Lights.Add(new(x, 1.64f, z));
    }
}
