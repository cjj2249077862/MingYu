using Godot;
using System;

// Visit all nine first chapter layouts at gameplay zoom. Play real inputs,
// including the opening swing, without moving enemies or changing damage.
public partial class Main
{
    bool marketMovie;
    int marketRoom, marketTick;
    static readonly (int stage, bool hard, int ticks, Site site)[] MarketRoute =
    [
        (1, false, 342, Site.Crossroads), (2, false, 190, Site.LanternRow),
        (2, true, 167, Site.SealedCourt), (3, false, 188, Site.Bridgehead),
        (4, false, 161, Site.Causeway), (4, true, 172, Site.AgainstFlow),
        (5, false, 202, Site.SpiritMarket), (5, true, 208, Site.Playhouse),
        (6, false, 217, Site.Stairway)
    ];

    Command MarketInput(Site site, int t)
    {
        var h = Fight.Player;
        var nearest = Autoplay.Target(Fight);
        var aim = nearest?.Pos ?? new Vector2(1, -4);
        if (site == Site.Crossroads)
        {
            if (t < 44) return new(new(-1, -.58f), new(1, -2.5f));
            if (t < 119) return new(Vector2.Zero, h.Pos + new Vector2(4, -.62f), Swing: true);
            if (t < 167) return new(new(.76f,-.52f), aim, E: t == 124, Dodge: t == 154);
            return Autoplay.Decide(Fight);
        }
        if (site == Site.LanternRow && t < 108)
            return new(Vector2.Right, h.Pos + Vector2.Right * 4, Dodge: t == 24, Swing: t > 67);
        if (site == Site.AgainstFlow && t < 105)
            return new(new(-1, -.85f), aim, Dodge: t == 43, Q: t == 84);
        if (site == Site.Playhouse && t < 82)
            return new(new(-1, -.72f), aim, Held: t is > 19 and < 79, Release: t == 79);
        if (site == Site.SpiritMarket && t < 78)
            return new(new(1, -.88f), aim, Dodge: t == 29, Swing: t > 58);
        if (site == Site.Stairway && t < 110)
            return new(Vector2.Up, new(0,-15), Dodge: t == 35, Q: t == 92);
        if (site is Site.SealedCourt or Site.Bridgehead or Site.Causeway && t < 101)
            return new(Vector2.Up, new(0,-15), Dodge: t == 32, Held: t is >= 49 and < 99, Release: t == 99);
        return Autoplay.Decide(Fight);
    }

    void MarketTour()
    {
        try
        {
            var (stage, hard, duration, site) = MarketRoute[marketRoom];
            int t = marketTick;
            if (t == 0) Begin(stage, hard, fresh: true);
            if (!Prefs.Sandbox || Page != Screen.Fight || Fight.Field.Site != site)
                throw new Exception($"Failed to enter {site} at {t}");
            if (t > 2)
            {
                var hero = Fight.Player.Pos;
                var camera = GetViewport().GetCamera3D();
                var foot = camera.UnprojectPosition(Figure.W(hero));
                var hook = camera.UnprojectPosition(Figure.W(View.BellAt, 1.37f));
                if (foot.DistanceTo(View.Project(hero)) > .25f ||
                    hook.DistanceTo(View.Project(View.BellAt, 1.37f)) > .25f ||
                    View.Ground(foot).DistanceTo(hero) > .01f)
                    throw new Exception($"Camera drift in {site} at {t}");
            }
            if (previewPath != null && (t is 35 or 74 or 98 or 120 or 151 or 183 ||
                marketRoom == 0 && (t is 53 or 55 or 57 or 59 or 61 or 64 or 69 or 82 or 105 or 137 or 165 ||
                    t > 202 && t % 12 == 3)))
            {
                TourShot($"market-{site}-{t}");
                GD.Print($"MARKET {site} {t} {Fight.Player.Action} {Fight.Player.Age:F3} " +
                    $"at={Fight.Player.Pos} kills={Fight.Kills} combo={Fight.Player.Combo}");
            }
            StepGame(1/60f, MarketInput(site,t));
            if (++marketTick < duration) return;
            if (marketRoom == 0 && Fight.Kills == 0) throw new Exception("No street contact");
            marketTick = 0;
            if (++marketRoom < MarketRoute.Length) return;
            GD.Print("MARKET TOUR PASS");
            marketMovie = false;
            Shutdown();
        }
        catch (Exception error)
        {
            marketMovie = false;
            GD.PrintErr("MARKET TOUR FAIL ", error);
            GetTree().Quit(1);
        }
    }
}
