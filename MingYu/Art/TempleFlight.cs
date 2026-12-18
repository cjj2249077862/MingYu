using Godot;
using static System.MathF;
using static Figure;

internal sealed partial class Arena
{
    void StairCarpet(Battlefield f, Palette c)
    {
        // The fight plays on one horizontal landing. Recessed joints and
        // stone lips align with the real flights beyond the end rails.
        for (int i = -14; i <= 14; i++)
        {
            float z = i * f.Depth / 30;
            foreach (int side in new[] { -1, 1 })
            {
                float len = Min(14.45f, f.X + f.Z - f.Cut - Abs(z) - .6f) - 3;
                m.Box(side * (3 + .5f * len), .006f, z, len, .004f, .126f, 0x282c40);
                m.Box(side * (3 + .5f * len), .009f, z - .084f, len, .003f, .061f, 0x6c7082);
            }
        }
        m.Box(0, .006f, 0, 6.01f, .007f, 31.68f, 0x582a3b);
        for (int j = -7; j <= 7; j++)
        {
            float z = j * 2.08f;
            m.Box(0, .011f, z, 5.4f, .001f, 2.05f, j % 2 == 0 ? 0x712f39 : 0x68313b);
            foreach (int side in new[] { -1, 1 })
            {
                float x = 2.71f * side;
                m.Box(x, .014f, z, .086f, .002f, 2.12f, c.Accent);
                m.Box(x * .925f, .014f, z, .04f, .002f, 2.12f, c.Accent);
                m.Box(x, .017f, z, .35f, .002f, .35f, 0xc59459, Pi4);
                m.Box(x, .019f, z, .187f, .001f, .187f, 0x7e3737, Pi4);
                if (j % 3 != 0)
                    Beam(new(0, z - .42f), new(side * 1.21f, z + .25f), .017f, .063f, 0x965443);
            }
            if (j % 3 == 0)
            {
                m.Band(0, .018f, z, 1.32f, .081f, c.Accent, 12);
                m.Band(0, .018f, z, 1.12f, .04f, c.Accent, 12);
                m.Box(0, .019f, z, 1.12f, .002f, 1.12f, c.Accent, Pi4);
                m.Box(0, .021f, z, .64f, .002f, .64f, 0x812d36, Pi4);
            }
        }
    }

    void WarDrum(float x, float z)
    {
        Vector3 at = new(x, 1.37f, z);
        Vector3 axis = new Vector3(-Sign(x) * .44f, .47f, .69f).Normalized();
        m.Box(x, .16f, z, 1.78f, .32f, 1.62f, Rim);
        m.Box(x, .57f, z, .86f, .8f, 1.18f, Wood);
        m.Rod(at - axis * .52f, at, .89f, 1.04f, Red, 16);
        m.Rod(at, at + axis * .52f, 1.04f, .89f, Red, 16);
        m.Rod(at + axis * .5f, at + axis * .6f, .95f, .97f, Gold, 16);
        m.Rod(at + axis * .6f, at + axis * .63f, .856f, .856f, 0xffcb8a, 16);
        m.Rod(at + axis * .63f, at + axis * .66f, .36f, .36f, 0xa63b25, 12);
        m.Rod(at + axis * .66f, at + axis * .68f, .21f, .21f, Gold, 12);
    }

    void GuardianGate(float z)
    {
        // A gilded stone relief shares the silhouette of the king's crown.
        m.Box(0, 2.74f, z, 10.5f, 6.4f, 1.15f, 0x16162b);
        foreach (int s in new[] { -1, 1 })
        {
            m.Box(s * 2.29f, 2.41f, z + .65f, 4.47f, 4.82f, .39f, 0x401c2d);
            for (int k = 0; k < 4; k++) m.Tube((k * 1.12f + .48f) * s, .37f, z + .9f, .11f, .11f, 4.32f, 0x612836);
            m.Box(s * .07f, 2.32f, z + 1.01f, .076f, 4.55f, .13f, 0xffb242);
            m.Tube(s * 5.17f, .14f, z + 1, .54f, .44f, 5.62f, Red, 8);
            m.Tube(s * 5.17f, .06f, z + 1, .69f, .54f, .83f, Gold, 8);
            m.Gem(1.45f * s, 1.91f, z + 1.13f, .82f, .82f, .77f, 0x283046);
            Lamp(4.2f * s, 2.84f, z + 1.35f, 2.07f);
        }
        m.Gem(0, 2.02f, z + 1.14f, 1.56f, 1.38f, .76f, 0x22223a);
        for (int i = -6; i <= 6; i++)
        {
            var d = new Vector3(Sin(.276f * i), Cos(.276f * i), 0);
            var at = new Vector3(0, 3.21f, z + 1.42f);
            m.Rod(at + d * 1.18f, at + d * (i % 2 == 0 ? 2.21f : 1.84f), .174f, .022f, Gold, 5);
        }
        m.Gem(0, 3.24f, z + 1.55f, .91f, 1.16f, .61f, 0xe1bd89);
        m.Rod(new(.11f, 4.18f, z + 2.04f), new(-.16f, 3.21f, z + 2.16f), .041f, .061f, Red);
        m.Rod(new(-.16f, 3.21f, z + 2.16f), new(.07f, 2.38f, z + 2.06f), .061f, .033f, Red);
        RoofTop(0, z, 5.62f, 13.87f, 3.12f);
    }

    void TempleFlight(Battlefield f)
    {
        GuardianGate(-f.Z - 3.02f);
        for (int i = 0; i < 9; i++)
        {
            m.Box(0, -.05f + i * .075f, -f.Z - .61f - i * .43f, 26, .16f, .44f, 0x555975);
            m.Box(0, -.07f - i * .074f, f.Z + .74f + i * .54f, 26, .16f, .55f, 0x48485f);
        }
        foreach (int s in new[] { -1, 1 })
        {
            for (int k = -2; k <= 2; k++)
            {
                float z = 5.83f * k;
                if (k % 2 == 0) WarDrum(s * (f.X + 1.72f), z);
                else Banner(s * (f.X + 1.42f), z);
                Brazier(s * (f.X + 1.26f), z + 2.24f);
            }
            Fence(new(s * (f.X + .74f), -12.94f), new(s * (f.X + .74f), 12.94f), true, false);
            Fence(new(3 * s, -f.Z - .74f), new(12 * s, -f.Z - .74f), true, false);
            Fence(new(3 * s, f.Z + 1.33f), new(12 * s, f.Z + 1.33f), true, false);
            for (int i = 0; i < 3; i++) Brazier((3.47f + i * 3.72f) * s, -f.Z - .8f);
            Banner(12.2f * s, -f.Z - .75f);
        }
        Seal(new(0, -f.Z - .55f), Vector2.Right, 3.12f);
        Seal(new(0, f.Z + 1.39f), Vector2.Right, 3.12f);
    }
}
