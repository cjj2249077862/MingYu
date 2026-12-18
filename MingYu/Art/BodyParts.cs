using Godot;
using static System.MathF;

// Upper arms and legs run from 0 to 1 on local Y. The same poses now
// articulate separate shoulders, elbows, bracers, knees and wrapped boots.
static class BodyParts
{
    const int Boots = 0x221f2c, Leather = 0x51332e, Copper = 0xb67435;
    public static ArrayMesh Arm(bool hero, bool plated, int cloth)
    {
        var m = new Shapes();
        if (hero)
        {
            m.Loft(0xc57b51, 12,
                new(-.31f, .062f, .084f), new(-.16f, .143f, .146f), new(.08f, .171f, .164f),
                new(.32f, .162f, .145f), new(.57f, .148f, .143f, .017f), new(.84f, .115f, .109f),
                new(1.08f, .098f, .098f));
            m.Oval(new(.048f, .52f, 0), .111f, .299f, .133f, 0xe09c71);
            m.Oval(new(0, .05f, 0), .159f, .33f, .153f, 0xeaab7e);
            m.Tube(0, .8f, 0, .123f, .113f, .124f, 0x613630);
        }
        else
        {
            m.Loft(cloth, 9, new(-.28f, .124f, .108f), new(.09f, .179f, .181f),
                new(.66f, .151f, .139f), new(.77f, .164f, .162f), new(.85f, .13f, .139f), new(1.13f, .119f, .125f));
            m.Tube(0, .63f, 0, .161f, .151f, .115f, plated ? Copper : 0x753531, 9);
        }
        return m.Bake();
    }

    public static ArrayMesh Bracer(bool hero, bool plated)
    {
        var m = new Shapes();
        m.Loft(0x322632, 9, new(-.14f, .096f, .092f), new(.09f, .135f, .128f),
            new(.72f, .097f, .087f), new(.97f, .089f, .089f));
        bool ornate = hero || plated;
        if (ornate)
        {
            m.Finish = Shapes.Surface.Brass;
            m.Loft(hero ? 0xb57934 : 0x54453b, 10, new(.04f, .151f, .14f), new(.26f, .148f, .141f),
                new(.32f, .123f, .126f), new(.69f, .107f, .098f));
            m.Tube(0, .05f, 0, .16f, .16f, .078f, 0xf2bd64, 10);
            m.Tube(0, .65f, 0, .115f, .115f, .083f, 0xedad4c, 10);
            if (hero)
                for (int i = 0; i < 5; i++)
                {
                    Vector3 p = new(Cos(i * Tau / 5), 0, Sin(i * Tau / 5));
                    m.Rod(p * .149f + Vector3.Up * .17f, p * .101f + Vector3.Up * .6f, .023f, .013f, 0xfbd778, 5);
                }
            m.Finish = Shapes.Surface.Solid;
        }
        else for (int k = 0; k < 3; k++)
            m.Tube(0, .13f + k * .2f, 0, .142f - k * .01f, .132f - k * .01f, .087f, Leather, 8);
        m.Oval(new(0, .952f, 0), .119f, .244f, .108f, hero ? 0x54302a : 0x2b2532, 8);
        if (hero)
            for (int j = -1; j <= 1; j++)
                m.Oval(new(.07f, 1.039f, j * .063f), .062f, .117f, .046f, 0xdaa353, 6);
        return m.Bake();
    }

    public static ArrayMesh Breeches(int cloth)
    {
        var m = new Shapes();
        m.Loft(cloth, 9, new(-.16f, .146f, .138f), new(.22f, .212f, .189f),
            new(.61f, .189f, .188f, -.011f), new(.78f, .192f, .185f, .019f),
            new(.895f, .144f, .152f), new(1.16f, .123f, .134f));
        m.Tube(0, .59f, 0, .19f, .208f, .129f, cloth, 9);
        return m.Bake();
    }

    public static ArrayMesh Gaiter(bool ornate)
    {
        var m = new Shapes();
        m.Loft(Boots, 9, new(-.149f, .077f, .119f), new(.04f, .143f, .152f),
            new(.315f, .146f, .141f), new(.75f, .101f, .098f), new(1.13f, .095f, .095f));
        m.Tube(0, .16f, 0, .159f, .153f, .114f, Leather, 9);
        m.Tube(0, .68f, 0, .123f, .107f, .18f, 0x523635, 9);
        if (ornate)
        {
            m.Finish = Shapes.Surface.Brass;
            m.Tube(0, .11f, 0, .161f, .16f, .059f, Copper, 9);
            m.Tube(0, .79f, 0, .121f, .119f, .057f, 0xc38e48, 9);
        }
        return m.Bake();
    }

    public static ArrayMesh Boot(bool ornate)
    {
        var m = new Shapes();
        m.Loft(Boots, 10, new(.008f, .219f, .125f, .073f), new(.072f, .222f, .129f, .073f),
            new(.142f, .204f, .12f, .065f), new(.207f, .139f, .111f, .008f), new(.269f, .115f, .102f));
        m.Tube(.076f, .038f, 0, .221f, .225f, .027f, ornate ? 0xc08a4e : Leather, 10, .59f);
        m.Tube(0, .179f, 0, .142f, .127f, .067f, Leather, 9, .85f);
        return m.Bake();
    }
}
