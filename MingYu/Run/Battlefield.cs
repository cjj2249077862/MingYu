using Godot;
using System;
using static System.MathF;

enum Site { OldMarket, OldTemple, Crossroads, LanternRow, SealedCourt, Bridgehead, Causeway, AgainstFlow, Sanctuary,
    SpiritMarket, Playhouse, Stairway }

// All dimensions describe usable ground, not the size of the decorative mesh.
// A clipped corner is a single sloping wall. Every arena remains convex so a
// straight pursuit, dodge or chain pull cannot get trapped behind scenery.
readonly record struct Battlefield(Site Site, float Width, float Depth, float Cut = 0)
{
    public float X => Width * .5f;
    public float Z => Depth * .5f;
    public bool Fixed => Site is Site.OldMarket or Site.OldTemple;
    public static readonly Battlefield Small = new(Site.OldMarket, 21.34f, 12.54f);
    public static readonly Battlefield Dojo = new(Site.OldTemple, 21.34f, 12.54f);

    public static Battlefield For(int stage, bool hard) => stage switch
    {
        1 => new(Site.Crossroads, 30, 20),
        2 when hard => new(Site.SealedCourt, 28, 22, 4.5f),
        2 => new(Site.LanternRow, 34, 18),
        3 => new(Site.Bridgehead, 36, 24, 3),
        4 when hard => new(Site.AgainstFlow, 32, 22, 5),
        4 => new(Site.Causeway, 24, 28, 2),
        Rooms.Fork when hard => new(Site.Playhouse, 24, 17.8f, 1.55f),
        Rooms.Fork => new(Site.SpiritMarket, 36, 19),
        Rooms.Stairs => new(Site.Stairway, 30, 32, 3),
        Rooms.Finale => new(Site.Sanctuary, 26, 18, 2),
        _ => throw new ArgumentOutOfRangeException(nameof(stage))
    };

    public Vector2 Limit(Vector2 point)
    {
        float x = Math.Clamp(point.X, -X, X), z = Math.Clamp(point.Y, -Z, Z);
        if (Cut > 0)
        {
            float excess = Abs(x) + Abs(z) - (X + Z - Cut);
            if (excess > 0)
            {
                x -= CopySign(excess * .5f, x);
                z -= CopySign(excess * .5f, z);
            }
        }
        return new(x, z);
    }

    public Vector2[] Outline() => Cut == 0
        ? [new(-X, -Z), new(X, -Z), new(X, Z), new(-X, Z)]
        : [new(-X + Cut, -Z), new(X - Cut, -Z), new(X, -Z + Cut), new(X, Z - Cut),
           new(X - Cut, Z), new(-X + Cut, Z), new(-X, Z - Cut), new(-X, -Z + Cut)];
}
