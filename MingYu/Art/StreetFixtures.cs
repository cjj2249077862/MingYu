using Godot;
using static System.MathF;

// The stalls have low counters, no tall awning across an attack area. Big
// silhouettes stay on perimeter buildings. Reuse the original market craft.
internal sealed partial class Arena
{
    void StreetFixture(SolidWall wall, Site site)
    {
        float x = wall.Center.X, z = wall.Center.Y;
        switch (wall.Model)
        {
            case Fixture.Tea:
                TeaTable(x, z);
                break;
            case Fixture.Masks:
                Shade(x, z, 1.9f, 1.1f);
                m.Finish = Shapes.Surface.Plank;
                m.Box(x, .57f, z, 2.55f, 1.14f, 1, Wood);
                m.Box(x, 1.13f, z, 2.8f, .13f, 1.16f, 0xa7592c);
                m.Finish = Shapes.Surface.Solid;
                for (int i = -1; i <= 1; i++)
                {
                    float u = x + i * .82f;
                    m.Box(u, .79f, z + .52f, .79f, .52f, .05f, i == 0 ? 0x214452 : Red);
                    m.Box(u, .56f, z + .55f, .78f, .035f, .04f, Gold);
                    MaskStand(u, z, i + 1);
                }
                break;
            case Fixture.Lanterns:
                Shade(x, z, 1.65f, .83f);
                foreach (int s in Signs)
                {
                    float u = x + s * 1.08f;
                    m.Box(u, .19f, z, .32f, .38f, .68f, Rim);
                    m.Tube(u, .3f, z, .08f, .064f, 1.62f, Wood);
                    m.Gem(u, 1.94f, z, .093f, .17f, 1, Gold);
                }
                m.Box(x, .56f, z, 2.2f, .13f, .23f, Wood);
                m.Box(x, 1.79f, z, 2.44f, .12f, .21f, Red);
                for (int i = -1; i <= 1; i++)
                {
                    float u = x + i * .68f;
                    m.Tube(u, 1.48f, z, .02f, .02f, .28f, Gold, 5);
                    if (site == Site.SpiritMarket) GhostLight(new Vector3(u, 1.22f, z), .27f);
                    else PaperLight(u, 1.23f, z, .72f);
                }
                break;
            case Fixture.Cart:
                CargoCart(x, z);
                break;
            case Fixture.Brazier:
                Shade(x, z, 1.03f, 1.05f);
                Brazier(x, z);
                break;
        }
        m.Finish = Shapes.Surface.Solid;
    }

    void CargoCart(float x, float z)
    {
        Shade(x, z, 1.85f, 1.24f);
        m.Finish = Shapes.Surface.Plank;
        m.Box(x, .57f, z, 2.53f, .2f, 1.16f, Wood);
        foreach (int s in Signs)
        {
            float edge = z + s * .54f;
            m.Box(x, .97f, edge, 2.58f, .26f, .1f, 0x915134);
            m.Box(x + s * 1.19f, .91f, z, .12f, .59f, 1.15f, Wood);
            foreach (int t in Signs) m.Box(x + t * 1.04f, .87f, edge, .11f, .74f, .14f, Gold);
            float axle = z + s * .67f;
            var hub = new Vector3(x, .52f, axle);
            Vector3 RimAt(int n) => hub + new Vector3(Cos(n * PI / 8), Sin(n * PI / 8), 0) * .47f;
            for (int i = 0; i < 16; i++)
            {
                m.Rod(RimAt(i), RimAt(i + 1), .061f, .061f, 0x482832, 6);
                if (i % 2 == 0) m.Rod(hub, RimAt(i), .036f, .025f, Gold, 5);
            }
            m.Rod(hub, hub + Vector3.Back * s * .12f, .124f, .086f, Gold, 8);
        }
        m.Finish = Shapes.Surface.Solid;
        for (int i = -1; i <= 1; i++)
        {
            float u = x + i * .7f;
            int fabric = i == 0 ? 0x326070 : 0xbf5c32;
            m.Box(u, .99f, z, .67f, .68f, .86f, fabric);
            m.Box(u, 1.34f, z, .075f, .03f, .87f, 0xecd29d);
            m.Box(u, 1.34f, z, .68f, .035f, .068f, 0xecd29d);
            m.Gem(u, 1.38f, z, .069f, .07f, 1, Gold);
        }
    }
}
