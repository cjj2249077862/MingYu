using Godot;
using static Figure;
using static System.MathF;

// Place walls and props beyond the collision edge. The rear alley is a glimpse
// of the adjoining market, not a path that the player can become stuck inside.
internal sealed partial class Arena
{
    enum Booth { Masks, Tea, Herbs, Gate }

    void ShopStreet(Battlefield f)
    {
        bool row = f.Site == Site.LanternRow;
        float back = -f.Z, width = row ? 7.55f : 7.26f;
        const float gap = 2.2f;
        float middle = gap + width * .5f;
        // Extend the paved street into the side alleys and behind the stalls.
        m.Finish = Shapes.Surface.Slate;
        m.Quad(new(-26, -.064f, -24), new(26, -.064f, -24), new(26, -.064f, 24), new(-26, -.064f, 24), 0xabafc8);
        m.Finish = Shapes.Surface.Solid;
        Store(-middle, back, width, row ? Booth.Tea : Booth.Masks);
        Store(middle, back, width, row ? Booth.Herbs : Booth.Tea);
        Store(-middle - width, back, width, row ? Booth.Gate : Booth.Herbs);
        Store(middle + width, back, width, row ? Booth.Masks : Booth.Gate);
        LanternCord(0, back - 1.87f, 4.72f, 3.25f, 6);
        LanternCord(0, back - 4.9f, 5, 2.41f, 5);
        Seal(new(0, back - .33f), Vector2.Right, gap);

        foreach (int side in Sides)
        {
            float wall = side * (f.X + 1.54f);
            float rim = f.X + .89f;
            // Cropped eaves just outside each lateral alley.
            for (int k = -1; k <= 1; k += 2)
            {
                float z = k * (f.Z * .5f + 1.52f);
                float stretch = f.Z - 3;
                float x = wall + side * 1.73f;
                m.Box(x, 1.58f, z, 2.94f, 3.22f, stretch, 0x492635);
                // The end of each building faces the camera at the rail.
                // Carry the lattice around the corner under the curved eaves.
                float gable = z + stretch * .5f + .02f;
                m.Panel(new(x - 1.34f, 3.16f, gable), new(x + 1.34f, 3.16f, gable),
                    new(x + 1.34f, .27f, gable), new(x - 1.34f, .27f, gable),
                    new(.515f, .014f, .225f, .469f), .71f);
                m.Box(x, .16f, gable, 3.08f, .29f, .45f, 0x473241);
                m.Box(x, .34f, gable + .06f, 2.87f, .067f, .14f, 0xb17132);
                for (int j = -1; j <= 1; j++)
                {
                    float post = z + j * (stretch * .5f - .13f);
                    LacquerPost(wall + side * .24f, post, 3.32f);
                    PaperLight(wall, 2.14f, post, .83f);
                }
                StreetTileRoof(x, z, 3.15f, stretch + .6f, 4.1f, true);
                Fence(new(side * rim, k * 3.15f), new(side * rim, k * f.Z), false, false);
            }
            Seal(new(side * rim, 0), Vector2.Down, 3.1f);
            PaperParasol(side * (f.X + 1.9f), side == 1 ? -3.9f : 5.98f, 2.41f, 1.85f, side < 0);
            PaperParasol(side * (f.X + 1.55f), -7.26f, 2.51f, 1.31f, side > 0);
            Cart(side * (f.X + 1.12f), 2.61f * side);
            // South bank and its high roofs stay below the last playable row
            // after camera projection. Keep the central passage open.
            Fence(new(side * 2.76f, f.Z + 1.65f), new(side * (f.X + 1.1f), f.Z + 1.65f), false, false);
            for (int j = 0; j < 2; j++)
            {
                var x = (7.57f + j * 8.44f) * side;
                var z = f.Z + 6.42f;
                m.Box(x, 1.39f, z, 8.4f, 2.86f, 4.06f, 0x391e29);
                StreetTileRoof(x, z, 2.9f, 8.54f, 4.75f, false);
                PaperLight(x + side * 1.8f, 1.89f, z - 2.8f, 1.19f);
            }
            PaperParasol(side * (f.X - 2.65f), f.Z + 4.59f, 2.41f, 1.77f, side > 0);
            if (row)
            {
                LanternCord(side * 9, back - .71f, 12.48f, 3.52f, 10);
                LanternCord(side * 9, f.Z + 3.26f, 12.48f, 2.46f, 9);
            }
        }
        Seal(new(0, f.Z + 1.32f), Vector2.Right, 2.76f);
    }

    void LacquerPost(float x, float z, float h)
    {
        m.Box(x, .14f, z, .53f, .33f, .53f, 0x716574);
        m.Tube(x, .23f, z, .289f, .212f, .27f, 0x544354, 8);
        m.Tube(x, .46f, z, .202f, .186f, h - .46f, 0x9a3527, 12);
        m.Finish = Shapes.Surface.Brass;
        foreach (float y in new[] { .45f, .62f, h - .43f, h - .26f })
            m.Tube(x, y, z, .211f, .212f, .073f, 0xb17839, 10);
        m.Finish = Shapes.Surface.Solid;
    }

    void Store(float x, float back, float width, Booth kind)
    {
        bool masks = kind == Booth.Masks;
        float front = back - (masks ? 1.04f : 1.38f);
        float h = masks ? 3.68f : 3.97f;
        float half = width * .5f;
        m.Box(x, 1.84f, front - 1.92f, width - .05f, 4.15f, 3.78f, 0x421f2a);
        m.Finish = Shapes.Surface.Carving;
        for (int i = 0; i < 6; i++)
        {
            float u = x + width * ((i + .5f) / 6 - .5f);
            m.Box(u, .049f, front + .36f, width / 6 - .018f, .18f, .86f, 0x706168, 0, F(.84f, 1.02f));
        }
        m.Finish = Shapes.Surface.Solid;
        m.Box(x, .19f, front + .08f, width - .1f, .22f, .45f, 0x703a2b);
        // Slight backward rake keeps the small carvings legible at 50 degrees.
        float top = front + .012f, low = front + .32f;
        var uv = new Rect2(((int)kind & 1) * .5f + .005f, (int)kind / 2 * .5f + .006f, .49f, .488f);
        float w = half - .19f;
        m.Panel(new(x - w, h, top), new(x + w, h, top), new(x + w, .24f, low), new(x - w, .24f, low), uv,
            kind == Booth.Gate ? .72f : .94f);
        foreach (int s in Sides)
        {
            float col = x + s * (half - .21f);
            LacquerPost(col, front + .34f, h + .19f);
            m.Box(col, h - .02f, front + .56f, .24f, .27f, .97f, 0x8f412b);
            m.Box(col, h + .16f, front + .57f, .47f, .13f, 1.14f, 0xb56831);
            m.Rod(new(col, h - .65f, front + .36f), new(col, h - .08f, front + 1.03f), .113f, .078f, Wood, 6);
            if (Abs(x) < 9 || s * x > 0)
            {
                float lx = col - s * .46f;
                float ly = masks ? 2.16f : 2.18f;
                m.Rod(new(col, h - .03f, front + .88f), new(lx, ly + .48f, front + .95f), .027f, .02f, 0x552c22, 5);
                PaperLight(lx, ly, front + .96f, masks ? .82f : .99f);
            }
        }
        m.Box(x, h + .05f, front + .17f, width, .25f, .36f, 0x94432d);
        m.Box(x, h + .03f, front + .34f, width, .05f, .048f, 0xbb753a);
        if (masks)
        {
            Awning(x, front + .25f, width - .26f, h + .67f);
            m.Box(x, .62f, front + .73f, width - 1.95f, 1.04f, .76f, 0x753029);
            m.Box(x, 1.14f, front + .73f, width - 1.8f, .14f, .82f, 0x9b5935);
            m.Panel(new(x - 2.5f, 1.19f, front + 1.16f), new(x + 2.5f, 1.19f, front + 1.16f),
                new(x + 2.5f, .18f, front + 1.16f), new(x - 2.5f, .18f, front + 1.16f), new Rect2(.049f, .36f, .4f, .102f));
            MaskSeller(x, front + .5f);
            Shade(x, front + 1.12f, 3.66f, 1.45f);
            for (int i = 0; i < 6; i++) MaskStand(x + (i < 3 ? -1 : 1) * (.997f + (i % 3) * .61f), front + .96f, i);
            PaperLight(x - 2.95f, .59f, front + 1.33f, .97f);
        }
        else if (kind == Booth.Tea)
        {
            TeaTable(x + .08f, front + .994f);
            Dumplings(x + 2.247f, front + .84f);
            PlumVase(x - half + .96f, front + 1.31f);
            PaperLight(x + 3.08f, .46f, front + 1.47f, .78f);
        }
        else if (kind == Booth.Herbs)
        {
            Cart(x + 1.7f, front + .98f);
            PlumVase(x - 1.91f, front + 1);
            PaperLight(x + .32f, .54f, front + 1.26f, 1.07f);
        }
        else
        {
            Cart(x - 1.77f, front + .99f);
            Cart(x + 2.2f, front + 1.22f);
        }
        StreetTileRoof(x, front - 1.72f, h + .37f, width + .12f, 4.75f, false);
    }
}
