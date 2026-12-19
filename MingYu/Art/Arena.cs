using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

internal sealed partial class Arena
{
    readonly Random rng = new(613);
    Shapes m = new();
    public readonly List<Vector3> Lights = new();
    public readonly List<Vector3> Steam = new();
    public readonly List<Node3D> BreakableNodes = new();
    readonly Node3D floor;
    void Shade(float x, float z, float w, float d)
    {
        var stain = Shapes.Attach(floor, ContactShadow.Mesh, new(x,.069f,z), false);
        stain.Scale = new(w,1,d);
    }
    float F(float a, float b) => Mathf.Lerp(a, b, rng.NextSingle());
    const int Wood = 0x713a30, Red = 0xb74128, Roof = 0x26334c, Rim = 0x393c50, Gold = 0xd49646;
    public Arena(Node3D parent, Battlefield field)
    {
        floor = parent;
        if (field.Expanded)
        {
            BuildExpandedArena(parent, field);
            return;
        }
        if (!field.Fixed)
        {
            BuildField(parent, field);
            Shapes.Attach(parent, m.Bake());
            return;
        }
        bool temple = field.Site == Site.OldTemple;
        m.Box(0, -.34f, 0, 40, .5f, 34, temple ? 0x354561 : 0x405662);
        for (int j = -11; j <= 11; j++)
            for (int i = -10; i <= 10; i++)
            {
                float x = i * 1.58f + (j % 2) * .79f, z = j * 1.01f;
                int stone = temple ? 0x39496a : 0x506b74;
                float v = F(.935f, 1.04f) * (1 - Mathf.Clamp((Abs(z) - 4) * .09f, 0, .27f));
                v *= 1 - Mathf.Clamp((Abs(x) - 7) * .045f, 0, .23f);
                m.Box(x, -.067f, z, 1.572f, .13f, 1.002f, stone, 0, v);
                if (rng.Next(8) == 0) m.Box(x + .33f, .001f, z - .3f, .44f, .001f, .014f, temple ? 0x2d3e59 : 0x465f66, F(-.45f, .45f));
            }
        int stripe = temple ? 0x49536a : 0x435d64;
        m.Band(0, .007f, 0, 3.83f, .09f, stripe);
        m.Band(0, .008f, 0, 4.09f, .025f, stripe);
        m.Band(0, .006f, 0, 1.63f, .05f, stripe);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Tau / 8;
            m.Box(3.48f * Cos(a), .008f, 3.48f * Sin(a), .4f, .002f, .4f, stripe, a + Pi4);
            for (int j = 0; j < 3; j++) m.Box((2.44f + j * .25f) * Cos(a), .008f, (2.44f + j * .25f) * Sin(a), .105f, .002f, 1, stripe, a);
            m.Tri(new(1.6f * Cos(a), .009f, 1.6f * Sin(a)), new(.38f * Cos(a + .7f), .009f, .38f * Sin(a + .7f)), new(.38f * Cos(a - .7f), .009f, .38f * Sin(a - .7f)), stripe);
        }
        for (int i = -15; i < 16; i++)
        {
            foreach (int sign in new[] { 1, -1 })
            {
                m.Box(i, .021f, sign * 7.16f, .983f, .07f, .5f, temple ? 0x6d7790 : 0x758083);
                m.Box(sign * 11.42f, .022f, i, .45f, .07f, .98f, temple ? 0x7585a2 : 0x748185);
            }
        }
        Shapes.Attach(parent, m.Bake(), shadow: false);
        m = new();
        if (temple) Temple(); else Market();
        for (int i = 0; i < 210; i++)
        {
            float x = F(-13, 13), z = F(-8, 9), size = F(.025f, .108f);
            if (Abs(x) < 7 && Abs(z) < 4 && i % 3 != 0) continue;
            int color = i % 4 == 0 ? 0xdb903d : i % 4 == 1 ? 0xa3422c : 0xbd3722;
            var q = new Vector3(x, .028f, z);
            for (int j = 0; j < 3; j++)
            {
                float a = i + j * .94f;
                m.Tri(q, q + new Vector3(Cos(a) * size * 1.48f, 0, Sin(a) * size * 1.48f), q + new Vector3(Cos(a + .99f) * size, 0, Sin(a + .99f) * size), color);
            }
        }
        Shapes.Attach(parent, m.Bake());
    }
    const float Pi4 = PI * .25f;
    void Lamp(float x, float y, float z, float r) => PaperLight(x, y, z, r * .72f);
    void RoofTop(float x, float z, float y, float w, float d)
    {
        int count = (int)(w / .235f);
        for (int i = 0; i < count; i++)
        {
            float dx = w * ((i + .5f) / count - .5f);
            float lift = Pow(Abs(dx * 2 / w), 5) * .48f;
            foreach (int sign in new[] { 1, -1 })
            {
                var a = new Vector3(x + dx, y + .75f, z);
                var b = new Vector3(x + dx, y + .12f + lift * .52f, z + d * .32f * sign);
                var c = new Vector3(x + dx, y + lift, z + d * .5f * sign);
                m.Rod(a, b, .169f, .169f, i % 2 == 0 ? Roof : 0x33425b, 5); m.Rod(b, c, .169f, .169f, i % 2 == 0 ? Roof : 0x33425b, 5);
                if (i % 5 == 0) m.Gem(c.X, c.Y, c.Z, .075f, .073f, 1, Gold, 4);
            }
        }
        m.Box(x, y + .83f, z, w + .13f, .23f, .32f, 0x4f5462);
    }
    void House(float x, float z, float w)
    {
        m.Box(x, 1.45f, z, w, 2.95f, 2.8f, 0x3a2a31);
        m.Box(x, .19f, z + 1.43f, w, .34f, .35f, 0x5b5050);
        for (int i = -1; i <= 1; i++)
        {
            float px = x + w * .31f * i;
            m.Box(px, 1.58f, z + 1.419f, w * .245f, 1.37f, .11f, 0xc0662e);
            for (int k = -2; k <= 2; k++) m.Box(px + k * w * .05f, 1.57f, z + 1.51f, .054f, 1.62f, .12f, 0x462e31);
            for (int k = -1; k <= 1; k++) m.Box(px, 1.6f + .54f * k, z + 1.5f, w * .26f, .065f, .14f, 0x50292b);
        }
        foreach (int sign in new[] { -1, 1 })
        {
            m.Box(x + sign * w * .46f, 1.4f, z + 1.51f, .21f, 2.85f, .2f, Wood);
            Lamp(x + sign * w * .43f, 1.63f, z + 1.9f, 1.08f);
        }
        m.Box(x, 2.62f, z + 1.63f, w, .32f, .8f, Red);
        for (int i = 0; i < 8; i++) m.Box(x + (i - 3.5f) * w * .116f, 2.34f, z + 2.01f, w * .114f, .43f, .09f, i % 2 == 0 ? 0x9f3327 : 0xbf3821);
        RoofTop(x, z, 3, w + .7f, 3.9f);
    }
    void Gate(float x, float z)
    {
        foreach (int sign in new[] { -1, 1 })
        {
            float px = x + sign * 2.15f;
            m.Box(px, .33f, z, .72f, .66f, .72f, Rim);
            m.Tube(px, .48f, z, .225f, .205f, 3.32f, Red);
            m.Tube(px, .5f, z, .24f, .24f, .18f, Gold);
            m.Tube(px, 2.89f, z, .275f, .27f, .14f, Gold);
            Lamp(px - sign * .62f, 2.13f, z + .17f, 1.33f);
        }
        m.Box(x, 3.04f, z, 5.9f, .27f, .4f, Red);
        m.Box(x, 3.55f, z, 6.3f, .29f, .46f, Wood);
        m.Box(x, 3.19f, z + .275f, 1.5f, .8f, .18f, Gold); m.Box(x, 3.19f, z + .39f, 1.37f, .7f, .11f, 0x243038);
        RoofTop(x, z, 3.8f, 6.9f, 1.8f);
    }
    void Tree(float x, float z)
    {
        m.Rod(new(x, 0, z), new(x - .23f, 2.13f, z), .26f, .13f, 0x442931);
        for (int i = 0; i < 12; i++)
        {
            float dx = F(-1.65f, 1.65f), y = F(2.1f, 3.6f), dz = F(-1.25f, 1.25f);
            m.Rod(new(x, 1.1f, z), new(x + dx, y, z + dz), .14f, .03f, 0x3e2633, 5);
            m.Gem(x + dx, y, z + dz, F(.8f, 1.4f), F(.45f, .9f), .83f, i % 3 == 0 ? 0xe44b23 : i % 3 == 1 ? 0xa92128 : 0xcc3827, 6);
        }
    }
    void Rail(float x, float z, bool side, int n, bool stone)
    {
        int color = stone ? 0x8a97a8 : Red;
        for (int i = 0; i < n; i++)
        {
            float xx = x + (side ? 0 : i * 1.5f), zz = z + (side ? i * 1.5f : 0);
            m.Box(xx, .52f, zz, .25f, 1.04f, .25f, color);
            m.Box(xx, 1.06f, zz, .31f, .16f, .31f, stone ? 0xa4b2be : Gold);
            if (i == n - 1) break;
            for (int k = 0; k < 2; k++) m.Box(xx + (side ? 0 : .75f), .4f + k * .39f, zz + (side ? .75f : 0), side ? .125f : 1.52f, .155f, side ? 1.52f : .125f, color);
        }
    }
    void Market()
    {
        for (int i = 0; i < 2; i++) foreach (int t in new[] { -1, 1 }) House(t * (5.42f + i * 5.4f), -9.1f, 5.3f);
        Gate(0, -7.83f);
        foreach (int t in new[] { -1, 1 })
        {
            Rail(t * 11.67f, -7.3f, true, 12, false);
            for (int j = -1; j <= 1; j++)
            {
                float x = t * 12.88f, z = 5.64f * j;
                m.Tube(x, 0, z, .09f, .09f, 2.9f, Wood);
                m.Box(x - t * .4f, 2.74f, z, 1.14f, .12f, .12f, 0x4f3431);
                Lamp(x - t * .74f, 2.12f, z, 1.4f);
                for (int k = 0; k < 2; k++)
                {
                    float xx = x - t * .21f, zz = z - k - .72f;
                    m.Box(xx, .44f, zz, .91f, .87f, .88f, 0x865135);
                    m.Box(xx, .44f, zz, .95f, .1f, .91f, Wood);
                }
            }
            Rail(t < 0 ? -12 : 3, 7.58f, false, 7, false);
            Tree(t * 14.03f, 9.43f); Tree(t * 14.15f, -7.20f);
        }
        m.Box(0, .003f, 9.5f, 31, .05f, 3.7f, 0x1d414f);
        for (int j = 0; j < 120; j++) m.Box(F(-14, 14), .05f, F(7.8f, 11.5f), F(.15f, 1.27f), .008f, .033f, 0x326273);
        for (int i = 0; i < 18; i++) m.Box(0, .055f, 7.68f + i * .25f, 5.28f, .12f, .24f, 0x774236);
        Rail(2.6f, 7.61f, true, 4, false); Rail(-2.6f, 7.61f, true, 4, false);
    }
    void Temple()
    {
        for (int i = 0; i < 5; i++) m.Box(0, i * .19f, -7.3f - i * .61f, 10, .28f, .72f, 0x727f96);
        Gate(0, -8.4f);
        for (int i = 0; i < 85; i++)
        {
            float x = F(-15, 15), z = F(-9, 10);
            if (Abs(x) < 11.8f && Abs(z) < 8) continue;
            m.Gem(x, .12f, z, F(.52f, 1.7f), F(.18f, .64f), 1, 0x8795b5);
        }
        Rail(-11.85f, 7.59f, false, 17, true);
        foreach (int t in new[] { -1, 1 })
        {
            Rail(t * 11.68f, -7.45f, true, 11, true); Rail(t < 0 ? -11.7f : 4.2f, -7.3f, false, 6, true);
            Tree(t * 12.43f, t * 7.55f);
            for (int j = -1; j <= 1; j += 2)
            {
                float x = t * 9.76f, z = 6.56f * j;
                m.Tube(x, 0, z, .7f, .34f, 1, 0x32293b, 8); m.Tube(x, .77f, z, .34f, .74f, .41f, 0x9d673a, 8);
                for (int k = 0; k < 8; k++) m.Rod(new(x, 1.14f, z), new(x + F(-.42f, .42f), F(1.53f, 2.28f), z + F(-.37f, .37f)), .3f, .01f, k % 2 == 0 ? 0xff7a1b : 0xffd45b, 6, 1, 1.4f);
                Lights.Add(new(x, 1.64f, z));
            }
        }
    }
}
