using Godot;
using System;
using static System.MathF;

enum Role { Hero, Blade, Pike, Caster, Elite, King }

// Body parts are authored once for each silhouette and shared among actors.
sealed class Costume
{
    public readonly ArrayMesh Chest, Head, Weapon, Boot, Shin, Arm, Glove, Thigh, Shadow;
    public readonly float Size;
    public Costume(Role role)
    {
        bool hero = role == Role.Hero, boss = role == Role.King, mage = role == Role.Caster, elite = role == Role.Elite;
        bool armor = elite || boss || role == Role.Pike;
        int robe = hero ? 0x192030 : boss ? 0x25243b : mage ? 0x562752 : armor ? 0x252c46 : 0x43394a;
        int trim = hero ? 0xe93220 : boss || elite ? 0xd99b46 : mage ? 0xb66bd0 : armor ? 0x8990a6 : 0x726073;
        int skin = hero ? 0xe7a06b : 0x30283b, gold = 0xffbc46;
        Size = role switch { Role.Hero => 1.2f, Role.King => 2.32f, Role.Pike => 1.28f, Role.Elite => 1.52f, _ => 1 };
        var m = new Shapes();
        m.Tube(0, .01f, 0, .55f, .55f, .005f, 0x263040, 14, .74f);
        Shadow = m.Bake();
        m = new();
        m.Tube(0, .62f, 0, mage ? .43f : .34f, .245f, .39f, robe, 9, 1.22f);
        m.Tube(0, .98f, 0, .236f, .34f, .48f, robe, 9, 1.24f);
        m.Tube(0, .93f, 0, .274f, .276f, .115f, hero || boss ? 0xcd271d : trim, 9, 1.23f);
        m.Box(.27f, .985f, 0, .07f, .103f, .15f, gold);
        for (int i = -1; i <= 1; i += 2)
        {
            m.Rod(new(.236f, 1.398f, i * .22f), new(.245f, 1.065f, -i * .12f), .06f, .04f, armor ? trim : 0x50363a, 4);
            if (armor)
            {
                m.Tube(0, 1.26f, .4f * i, .26f, .2f, .28f, trim, 6);
                m.Tube(0, 1.46f, .4f * i, .258f, .05f, .166f, boss ? gold : robe, 6);
                m.Tube(0, .61f, i * .32f, .226f, .143f, .335f, trim, 5);
            }
            m.Rod(new(.2f, .97f, i * .15f), new(.33f, .5f, i * .24f), .066f, .037f, hero || boss ? 0xe63326 : robe, 4);
        }
        if (hero) m.Tube(0, 1.38f, 0, .31f, .26f, .14f, 0xf43b23, 8, 1.1f);
        Chest = m.Bake();
        m = new();
        m.Gem(0, 0, 0, .246f, .296f, .93f, hero ? skin : 0x201e30);
        if (hero)
        {
            m.Gem(-.055f, .11f, 0, .262f, .258f, 1, 0x151424);
            m.Gem(-.069f, .393f, 0, .12f, .146f, 1, 0x181421);
            m.Tube(-.074f, .297f, 0, .11f, .11f, .049f, gold);
            m.Rod(new(-.09f, .424f, 0), new(-.39f, .28f, 0), .115f, .067f, 0x171520, 5);
        }
        else
        {
            m.Gem(.134f, -.02f, 0, .189f, .31f, 1.19f, 0xffe7b6, 8);
            if (boss)
            {
                for (int j = 0; j < 14; j++)
                {
                    float a = j * Tau / 14, b = (j + 1) * Tau / 14;
                    Vector3 Ring(float t, float r) => new(-.215f, .137f + Cos(t) * r, Sin(t) * r);
                    m.Rod(Ring(a, .554f), Ring(b, .554f), .034f, .035f, gold, 5);
                    if (j % 2 == 0) m.Rod(Ring(a, .52f), Ring(a, .7f), .061f, .002f, gold, 4);
                }
                m.Rod(new(.3f, .21f, 0), new(.34f, 0, .019f), .02f, .027f, 0xf32c13, 5);
                m.Rod(new(.34f, 0, .019f), new(.3f, -.22f, 0), .027f, .02f, 0xf32c13, 5);
            }
            else foreach (int i in new[] { -1, 1 })
            {
                m.Rod(new(.112f, .13f, .17f * i), new(.03f, .42f, .3f * i), .078f, .003f, mage ? 0xb550d8 : 0xd4b693, 5);
                m.Box(.313f, 0, .094f * i, .04f, .07f, .085f, 0xe13713);
            }
            if (mage) m.Tube(0, .08f, 0, .47f, .07f, .31f, 0x913450, 9);
        }
        if (!boss) foreach (int i in new[] { -1, 1 }) m.Box(hero ? .218f : .32f, .011f, .095f * i, .042f, .042f, .071f, 0x201926);
        Head = m.Bake();
        ArrayMesh Segment(float a, float b, int color)
        {
            var g = new Shapes(); g.Tube(0, 0, 0, a, b, 1, color, 7); return g.Bake();
        }
        Arm = Segment(.126f, .11f, skin); Glove = Segment(.123f, .135f, hero || armor ? gold : robe);
        Thigh = Segment(.169f, .13f, robe); Shin = Segment(.113f, .086f, boss ? trim : 0x201e2d);
        m = new(); m.Box(.049f, .074f, 0, .35f, .148f, .207f, 0x181524); m.Box(.074f, .156f, 0, .22f, .038f, .214f, armor ? trim : 0x623f32); Boot = m.Bake();
        if (!hero) Weapon = MakeWeapon(role);
    }
    static ArrayMesh MakeWeapon(Role r)
    {
        var m = new Shapes();
        if (r is Role.Pike or Role.Elite or Role.Caster)
        {
            m.Tube(0, -.64f, 0, .047f, .047f, 2.56f, 0x78432a);
            m.Tube(0, 1.79f, 0, .135f, .04f, .23f, 0xea3426);
            if (r == Role.Caster) m.Gem(0, 2.06f, 0, .19f, .26f, 1, 0xf580fb);
            else m.Tube(0, 2.0f, 0, .152f, .002f, .48f, 0xe0c8a3, 5, .43f);
        }
        else
        {
            float h = r == Role.King ? 1.89f : .88f;
            m.Tube(0, -.27f, 0, .058f, .058f, .53f, 0x704732);
            m.Box(0, .224f, 0, .48f, .073f, .19f, 0xdd9a46);
            m.Box(0, h * .5f + .25f, 0, .19f * h, h, .105f, r == Role.King ? 0x535066 : 0xebe2cf);
            m.Box(.114f * h, h * .5f + .25f, 0, .047f * h, h, .095f, r == Role.King ? 0xff4221 : 0xbfa682);
        }
        return m.Bake();
    }
}
