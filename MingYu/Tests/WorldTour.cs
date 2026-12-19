using Godot;
using System;

// Capture the ten expanded campaign halls through the normal camera and HUD.
// Three stations per hall (entry, first far post, last far post) exercise every
// lazily built Arena mesh, model prefab and breakable instance.
public partial class Main
{
    bool worldMovie, streetMovie;
    int worldClip, worldPoint, worldWait;
    bool worldEntered, worldArmed;
    Vector2[] worldSpots = [];
    static readonly (int stage, bool hard, Site site)[] WorldClips =
    [
        (1, false, Site.Crossroads), (2, false, Site.LanternRow), (2, true, Site.SealedCourt),
        (3, false, Site.Bridgehead), (4, false, Site.Causeway), (4, true, Site.AgainstFlow),
        (Rooms.Fork, false, Site.SpiritMarket), (Rooms.Fork, true, Site.Playhouse),
        (Rooms.Stairs, false, Site.Stairway), (Rooms.Finale, false, Site.Sanctuary)
    ];

    void WorldTour()
    {
        try
        {
            if (streetMovie) { StreetTour(); return; }
            if (worldWait > 0) { worldWait--; return; }
            if (worldClip >= WorldClips.Length)
            {
                GD.Print("WORLD TOUR PASS ten halls / thirty stations");
                worldMovie = false;
                Shutdown();
                return;
            }
            var (stage, hard, site) = WorldClips[worldClip];
            var plan = WorldMaps.Get(site);
            if (!worldEntered)
            {
                Begin(stage, hard, fresh: true);
                worldEntered = true;
                worldPoint = 0;
                worldSpots = [Fight.Player.Pos, plan.Posts[0], plan.Posts[plan.Posts.Length - 1]];
                worldWait = 2;
                return;
            }
            if (Page != Screen.Fight || Fight.Field.Site != site)
                throw new Exception($"World hall closed early: {site}");
            var spots = worldSpots;
            if (worldArmed)
            {
                worldArmed = false;
                string tag = worldPoint == 0 ? "entry" : worldPoint == 1 ? "far0" : "far1";
                if (previewPath != null) TourShot($"world-{site}-{tag}");
                GD.Print($"WORLD {site} {tag} pos={Fight.Player.Pos} center={Fight.Camera.Center} lamps={View.Lamps.Count}");
                worldPoint++;
                worldWait = 2;
                if (worldPoint >= spots.Length) { worldClip++; worldEntered = false; }
                return;
            }
            var at = spots[worldPoint];
            Fight.Player.Pos = at;
            Fight.Player.Face = Vector2.Up;
            Fight.Camera.Reset(Fight.Field);
            for (int i = 0; i < 180; i++) Fight.Camera.Track(Fight.Field, at, 1f / 60, Fight.Foes);
            RoomIntro = 0;
            PageAge = 10;
            worldArmed = true;
            worldWait = 2;
        }
        catch (Exception error)
        {
            worldMovie = false;
            GD.PrintErr("WORLD TOUR FAIL ", error);
            GetTree().Quit(1);
        }
    }

    // Inspect an actual fourth-room normal and elite offer on every map.
    // Cover both the side entrance with its guards and the mid-room bend.
    void StreetTour()
    {
        if (worldWait > 0) { worldWait--; return; }
        if (worldClip == WorldClips.Length * 2)
        {
            GD.Print("STREET TOUR PASS ten halls / normal and elite approaches");
            worldMovie = false;
            Shutdown();
            return;
        }
        Site site = WorldClips[worldClip / 2].site;
        bool elite = worldClip % 2 == 1;
        if (!worldEntered)
        {
            for (int seed = 0; seed < 500; seed++)
            {
                var run = new ExpeditionRun(Art.Soul, seed);
                var hero = new Fighter(); hero.Arts.Learn(Art.Soul);
                for (int i = 0; i < 3; i++) { run.PrepareReward(hero); run.TakeReward(0, hero); run.Advance(0); }
                if (run.Current.Site != site || (run.Current.Kind == ExpeditionRoomKind.Elite) != elite) continue;
                Journey = run;
                Fight = BuildFight();
                Fight.Player.Arts.Learn(Art.Soul);
                BeginJourneyRoom(run.Current);
                worldEntered = true;
                break;
            }
            if (!worldEntered) throw new Exception($"Missing route {site}/{elite}");
            worldPoint = 0;
        }
        if (worldArmed)
        {
            TourShot($"street-{site}-{(elite ? "elite" : "normal")}-{worldPoint}");
            worldArmed = false;
            if (++worldPoint == 2) { worldEntered = false; worldClip++; }
            return;
        }
        if (worldPoint == 0)
            for (int i = 0; i < 53; i++) Fight.Step(1 / 60f, ArtRoutes.Play(Fight, Art.Soul));
        else
        {
            for (int i = 0; i < 2700 && Fight.Wave < 3 && Fight.Player.Life > 0; i++)
            {
                Fight.Step(1 / 60f, ArtRoutes.Play(Fight, Art.Soul));
                Hud.UpdateFx(1 / 60f, Fight.WorldRate);
            }
            if (Fight.Wave < 3) throw new Exception($"Mid-room approach failed on {site}/{elite}");
            View.FrameEntry(Fight);
        }
        worldArmed = true;
        worldWait = 3;
    }
}
