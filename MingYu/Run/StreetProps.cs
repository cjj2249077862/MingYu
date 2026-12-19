using Godot;
using System;
using static Fixture;

// Hand-placed pockets just outside each charge lane. The same rectangles
// determine steering, body collision and the placement of the visible props.
static class StreetProps
{
    static SolidWall Set(Fixture model, float x, float y)
    {
        (float w, float d) = model switch
        {
            Tea => (3.5f, 1.16f), Masks => (2.8f, 1.15f), Cart => (2.65f, 1.5f),
            Lanterns => (2.44f, .72f), Brazier => (1.44f, 1.44f), Wall => (3.6f, .9f),
            _ => throw new ArgumentOutOfRangeException(nameof(model))
        };
        return new(model.ToString(), x - w / 2, y - d / 2, x + w / 2, y + d / 2, model);
    }

    static BreakableSpec Box(float x, float y) => new(BreakableKind.Crate, new(x, y));
    static BreakableSpec Keg(float x, float y) => new(BreakableKind.Barrel, new(x, y));

    public static MapPlan Place(MapPlan map) => map.Site switch
    {
        Site.Crossroads => map.Furnish(
            [Set(Tea, -25, 9), Set(Masks, -15, 16), Set(Lanterns, -5, 8), Set(Cart, -5, -6),
             Set(Tea, 7, 1), Set(Masks, 13, -10), Set(Lanterns, -6, -15), Set(Cart, 24, -7)],
            [Box(-21, 5), Keg(-22.3f, 5.3f), Box(-14, 8), Keg(-13, 8.8f),
             Box(7, -7), Keg(7.4f, -5.7f), Box(-1, -14), Keg(10, -15)]),
        Site.LanternRow => map.Furnish(
            [Set(Lanterns, 16, 12), Set(Cart, 9, 20), Set(Tea, -4, 12), Set(Masks, -8, 3),
             Set(Tea, 6, 6), Set(Lanterns, -15, -2), Set(Masks, 20, 6), Set(Cart, -6, -14)],
            [Box(10, 12), Keg(11.3f, 12), Box(3.5f, -5), Keg(4.8f, -5.3f), Box(-13, -9),
             Keg(-14.3f, -9), Box(19, -3), Keg(20.3f, -3)]),
        Site.SealedCourt => map.Furnish(
            [Set(Wall, -15, -2), Set(Wall, 15, -2), Set(Brazier, -7, 6), Set(Brazier, 7, 6),
             Set(Lanterns, -8, -9), Set(Lanterns, 8, -9), Set(Cart, 0, 14)],
            [Box(-20, 1), Keg(-21.3f, 1), Box(20, -4), Keg(21.3f, -4),
             Box(-5, -4), Keg(-6.3f, -4), Box(5, -4), Keg(6.3f, -4)]),
        Site.Bridgehead => map.Furnish(
            [Set(Cart, -13, 16), Set(Lanterns, 14, 14), Set(Brazier, -6, 10), Set(Brazier, 6, 10),
             Set(Cart, -15, 3), Set(Cart, 15, -3), Set(Lanterns, -10, -14), Set(Lanterns, 10, -14)],
            [Box(-4, 22), Keg(-2.7f, 22), Box(-10, 3), Keg(-11.3f, 3),
             Box(10, -3), Keg(11.3f, -3), Box(-6, -9), Keg(-6.1f, -10.35f),
             Box(6, -9), Keg(6.1f, -10.35f), Box(10, -20), Keg(11.3f, -20)]),
        Site.Causeway => map.Furnish(
            [Set(Cart, -21, 11), Set(Tea, -6, 15), Set(Cart, 13, 8), Set(Lanterns, 2, 14),
             Set(Brazier, -9, 1), Set(Brazier, 6, -4), Set(Cart, -11, -14), Set(Lanterns, 11, -12)],
            [Box(-14, 9), Keg(-12.7f, 9), Box(8.8f, 15), Keg(7, 15), Box(-5, 2),
             Keg(-6.3f, 2.3f), Box(-6, -8), Keg(-6, -9.3f), Box(5, -12), Keg(6.3f, -12)]),
        Site.AgainstFlow => map.Furnish(
            [Set(Lanterns, 30, 6), Set(Cart, 20, -2), Set(Tea, 11, 10), Set(Brazier, 4, -5),
             Set(Wall, -6, 3), Set(Lanterns, -17, 6), Set(Cart, -15, -9), Set(Masks, 1, -15)],
            [Box(19, 8.9f), Keg(17.7f, 9), Box(10, -5), Keg(11.3f, -5),
             Box(-19, -4), Keg(-20.3f, -4), Box(-5, -14), Keg(-5, -15.3f)]),
        Site.SpiritMarket => map.Furnish(
            [Set(Lanterns, -13, 11), Set(Lanterns, 13, 11), Set(Tea, -23, 3), Set(Tea, 23, 3),
             Set(Brazier, -6, -1), Set(Brazier, 6, -1), Set(Lanterns, -7, -17), Set(Lanterns, 7, -17)],
            [Box(-21, 8), Keg(-22.3f, 8), Box(21, 8), Keg(22.3f, 8),
             Box(-14, -3.4f), Keg(-15.3f, -3.4f), Box(14, -3.4f), Keg(15.3f, -3.4f),
             Box(-1, -7), Keg(.3f, -7)]),
        Site.Playhouse => map.Furnish(
            [Set(Masks, -16, 10), Set(Masks, 16, 10), Set(Tea, 0, 14), Set(Lanterns, -9, -8),
             Set(Lanterns, 9, -8), Set(Masks, 0, 8)],
            [Box(-14, 1.5f), Keg(-15.3f, 1.5f), Box(14, 1.5f), Keg(15.3f, 1.5f),
             Box(-6, -.5f), Keg(-7.3f, -.5f), Box(6, -.5f), Keg(7.3f, -.5f)]),
        Site.Stairway => map.Furnish(
            [Set(Cart, -26, 12), Set(Cart, 26, 12), Set(Brazier, -12, 17), Set(Brazier, 12, 17),
             Set(Lanterns, -11, 6), Set(Lanterns, 11, 6), Set(Brazier, -5, -12), Set(Brazier, 5, -12),
             Set(Wall, -20, -8), Set(Wall, 20, -8)],
            [Box(-16, 19), Keg(-17.3f, 19), Box(16, 19), Keg(17.3f, 19),
             Box(-6, 12), Keg(-7.3f, 12), Box(6, 12), Keg(7.3f, 12),
             Box(-14.9f, -14), Keg(-13, -14), Box(14.9f, -14), Keg(13, -14)]),
        Site.Sanctuary => map.Furnish(
            [Set(Brazier, -16, -5), Set(Brazier, 16, -5), Set(Lanterns, -15, 7), Set(Lanterns, 15, 7),
             Set(Wall, 0, 7), Set(Brazier, -7, -12), Set(Brazier, 7, -12)],
            [Box(-19, -3), Keg(-20.3f, -3), Box(19, -3), Keg(20.3f, -3),
             Box(-5, -3), Keg(-6.3f, -3), Box(5, -3), Keg(6.3f, -3)]),
        _ => throw new ArgumentOutOfRangeException(nameof(map))
    };
}
