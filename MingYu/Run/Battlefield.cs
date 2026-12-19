using Godot;
using System;
using System.Linq;
using static System.MathF;

enum Site { OldMarket, OldTemple, Crossroads, LanternRow, SealedCourt, Bridgehead, Causeway, AgainstFlow, Sanctuary,
    SpiritMarket, Playhouse, Stairway }

// Width/Depth are the bounding extents of usable ground. Expanded battlefields
// use WorldMaps' union of rectangles; the two fixed practice fields keep the
// original analytic rectangle (and optional clipped corner).
readonly record struct Battlefield(Site Site, float Width, float Depth, float Cut = 0, bool Furnished = false)
{
    public float X => Width * .5f;
    public float Z => Depth * .5f;
    public bool Fixed => Site is Site.OldMarket or Site.OldTemple;
    public MapPlan Plan => WorldMaps.Get(Site, Furnished);
    public bool Expanded => Plan is { } plan && Abs(Width - plan.Width) < .001f && Abs(Depth - plan.Depth) < .001f;
    public float MinX => Expanded ? Plan.MinX : -X;
    public float MaxX => Expanded ? Plan.MaxX : X;
    public float MinY => Expanded ? Plan.MinY : -Z;
    public float MaxY => Expanded ? Plan.MaxY : Z;
    public static readonly Battlefield Small = new(Site.OldMarket, 21.34f, 12.54f);
    public static readonly Battlefield Dojo = new(Site.OldTemple, 21.34f, 12.54f);

    public static Battlefield For(int stage, bool hard) => stage switch
    {
        1 => FromPlan(Site.Crossroads),
        2 when hard => FromPlan(Site.SealedCourt),
        2 => FromPlan(Site.LanternRow),
        3 => FromPlan(Site.Bridgehead),
        4 when hard => FromPlan(Site.AgainstFlow),
        4 => FromPlan(Site.Causeway),
        Rooms.Fork when hard => FromPlan(Site.Playhouse),
        Rooms.Fork => FromPlan(Site.SpiritMarket),
        Rooms.Stairs => FromPlan(Site.Stairway),
        Rooms.Finale => FromPlan(Site.Sanctuary),
        _ => throw new ArgumentOutOfRangeException(nameof(stage))
    };
    static Battlefield FromPlan(Site site)
    {
        var plan = WorldMaps.Get(site);
        return new(site, plan.Width, plan.Depth);
    }
    public static Battlefield ForSite(Site site, bool furnished = false) => FromPlan(site) with { Furnished = furnished };

    public Vector2 Limit(Vector2 point)
    {
        if (Expanded) return Plan.ClampFree(point);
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

    public bool Free(Vector2 point, float radius) =>
        Expanded ? Plan.Free(point, radius) : Limit(point).DistanceSquaredTo(point) < .000001f;

    public bool ClearLine(Vector2 from, Vector2 to, float radius)
    {
        if (!Expanded) return true;
        int steps = Math.Max(1, (int)Ceiling(from.DistanceTo(to) / .24f));
        for (int i = 1; i < steps; i++)
            if (!Plan.Free(from.Lerp(to, i / (float)steps), radius)) return false;
        return Plan.Free(to, radius);
    }

    public Vector2[] Outline() => Expanded
        ? Plan.Edges.SelectMany(e => new[] { e.A, e.B }).Distinct().ToArray()
        : Cut == 0
        ? [new(-X, -Z), new(X, -Z), new(X, Z), new(-X, Z)]
        : [new(-X + Cut, -Z), new(X - Cut, -Z), new(X, -Z + Cut), new(X, Z - Cut),
           new(X - Cut, Z), new(-X + Cut, Z), new(-X, Z - Cut), new(-X, -Z + Cut)];
}
