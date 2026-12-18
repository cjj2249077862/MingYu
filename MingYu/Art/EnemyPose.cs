using Godot;
using static System.MathF;

// Wind and strike come from the attack's actual combat clock. These are joint
// targets in the actor's space (+X forward), not extra animation timers.
readonly record struct EnemyPose(float Blend, Vector3 Torso, Vector3 Angles, Vector3 Hand, Vector3 Support,
    Vector3 Weapon, float Stance, bool SecondPhase)
{
    public static EnemyPose Read(Mob e, float wind, float push)
    {
        bool second = e.Boss && e.Life <= e.Health * .5f;
        var idle = new EnemyPose { SecondPhase = second };
        if (e.Intent is not (Intent.Wind or Intent.Strike or Intent.Impact or Intent.Rest)
            || e.Recoil > 0 || e.Stagger > 0) return idle;
        float load = wind + push;
        if (load <= 0 && !(e.Attack == Strike.Follow && e.Intent == Intent.Wind)) return idle;
        float hit = load > 0 ? push / load : 0;
        float draw = 1 - hit;
        Vector3 twist, torso, grip, left, rotation;
        float brace;
        switch (e.Attack)
        {
            case Strike.Thrust:
                // Drop behind the shaft and draw the butt past the hip.
                // On contact both hands drive along the locked spear line.
                brace = .85f;
                twist = new(.04f, .59f * draw - .18f * hit, .14f * draw - .08f * hit);
                torso = new(-.116f * draw + .18f * hit, -.206f * draw, 0);
                grip = new(-.28f + .91f * hit, .916f + .078f * hit, .243f);
                left = grip + new Vector3(.55f - .28f * hit, .03f, -.13f);
                rotation = new(.06f, -.055f * draw, -1.51f - .084f * hit);
                break;
            case Strike.Slash:
                brace = .51f;
                twist = new(-.12f, -.63f * draw + .54f * hit, .11f * draw);
                torso = new(-.057f * draw + .12f * hit, -.084f, 0);
                grip = new(-.09f + .91f * hit, 1.87f - .99f * hit, .57f - .79f * hit);
                left = new(.35f - .57f * hit, 1.23f, -.53f);
                rotation = new(.13f, -.45f + .82f * hit, .91f - 2.96f * hit);
                break;
            case Strike.Hex:
                // Raise a sigil with the free hand, keeping the wand upright.
                brace = .18f;
                twist = new(.061f, -.61f * draw, .09f);
                torso = new(0, .103f * draw, 0);
                grip = new(.14f, 1.1f, .65f);
                left = new(.34f + .47f * hit, 1.86f - .76f * hit, -.56f);
                rotation = new(.27f * draw, 0, -.21f - 1.07f * hit);
                break;
            case Strike.Follow:
                // The backhand winds up across the opposite shoulder.
                brace = .72f;
                twist = new(.03f, .92f - 1.54f * hit, -.13f);
                torso = new(-.12f * draw, -.136f, 0);
                grip = new(.567f, 1.19f - .32f * hit, -.46f + .98f * hit);
                left = new(.23f, 1.06f, -.46f * hit - .12f);
                rotation = new(0, 1.32f - 2.13f * hit, -1.24f - .41f * hit);
                if (e.Intent == Intent.Wind)
                {
                    // Carry the impact pose through the second windup.
                    grip = (e.Boss ? new Vector3(.57f, .83f, -.36f) : new(.63f, .994f, .243f)).Lerp(grip, wind);
                    rotation = (e.Boss ? new Vector3(0, .94f, -1.87f) : new(.06f, 0, -1.594f)).Lerp(rotation, wind);
                    load = 1;
                }
                break;
            case Strike.Quake:
                brace = .35f;
                twist = new(0, 0, -.23f * hit);
                torso = new(0, .12f * draw - .2f * hit, 0);
                grip = new(.42f, 2.02f - .74f * hit, .07f);
                left = grip + new Vector3(.04f, -.15f, -.12f);
                rotation = new(0, 0, -2.39f - .71f * hit);
                break;
            default:
                // Preserve the first boss telegraph. Holding the sword
                // across the body after a linked cut signals its return.
                if (!e.Next || push == 0) return idle;
                load = push;
                brace = .69f;
                twist = new(0, .66f, -.05f);
                torso = new(-.04f, -.086f, 0);
                grip = new(.57f, .83f, -.36f);
                left = new(.13f, 1.06f, -.63f);
                rotation = new(0, .94f, -1.87f);
                break;
        }
        return new(load, torso, twist, grip, left, rotation, brace * load, second);
    }
}
