using Godot;
using System;
using System.Collections.Generic;

// Compare both endpoints on the same wave. The recording uses the V menu,
// the normal training shortcuts and one player's input per physics tick.
public partial class Main
{
    bool artMovie;
    int artFrame, clip, clipTick;
    readonly Dictionary<Effect, int> observed = new();
    static readonly int[] ClipLength = [185, 185, 170, 170, 184, 184];
    static readonly int[] ExpectedKills = [4, 9, 1, 9, 4, 8];

    void TrackTechnique(Notice n)
    {
        if (n.Kind is not (Effect.SoulRing or Effect.SoulFall or Effect.Choir or Effect.OrbitCut or Effect.Tide
            or Effect.Vortex or Effect.Quake or Effect.Descent or Effect.Fracture)) return;
        observed[n.Kind] = observed.GetValueOrDefault(n.Kind) + 1;
        if (observed[n.Kind] is 1 or 5)
            GD.Print($"ART {artFrame} tick={clipTick} {n.Kind} #{observed[n.Kind]}");
    }

    void ArtPhotos()
    {
        string name = (clip, clipTick) switch
        {
            (1, 120) => "soul", (1, 143) => "choir",
            (3, 59) => "orbit", (3, 93) => "tide",
            (5, 88) => "mountain", (5, 134) => "sky", (5, 154) => "descent",
            _ => null
        };
        if (name != null) TourShot("arts-" + name);
    }

    static Command Demonstrate(Art a, int t, Vector2 pos)
    {
        Vector2 dir = Vector2.FromAngle(-.31f);
        Command cmd = new(Vector2.Zero, pos + dir * 2.5f);
        return a switch
        {
            Art.Soul => cmd with { Swing = t == 54, E = t == 77 },
            Art.Orbit => cmd with { MoveDir = t < 50 ? Vector2.Zero : t < 106 ? dir : -dir,
                Dodge = t == 66 },
            _ => cmd with { Held = t >= 33 && t < 90, Release = t == 90 }
        };
    }

    void ArtTour()
    {
        try
        {
            if (artFrame < 114)
            {
                if (artFrame == 48 && previewPath != null) TourShot("arts-menu");
                artFrame++;
                return;
            }
            var art = Disciplines.Schools[clip / 2];
            int rank = clip % 2 == 0 ? 1 : 5;
            if (clipTick == 0)
            {
                if (rank == 1) Send(art switch { Art.Soul => Key.Key1, Art.Orbit => Key.Key2, _ => Key.Key3 });
                else Send(Key.Tab);
                Send(Key.Tab);
                observed.Clear();
                Fight.Effects += TrackTechnique;
                if (Page != Screen.Fight || !Fight.InTrial || Fight.Trial != art || Fight.Player.Arts[art] != rank ||
                    Fight.Kills != 0 || Fight.Doors.Count != 9 || Fight.Player.Gifts.Count != 0)
                    throw new Exception("Unclean trial start");
            }
            if (previewPath != null) ArtPhotos();
            if (Page != Screen.Fight) throw new Exception($"Unexpected page {Page} in {clip}");
            StepGame(1 / 60f, Demonstrate(art, clipTick, Fight.Player.Pos));
            artFrame++;
            if (++clipTick < ClipLength[clip]) return;
            GD.Print($"CLIP {clip} {art}/{rank} frame={artFrame} kills={Fight.Kills} HP={Fight.Player.Life} " +
                $"chain={Fight.LastChain} contacts={Fight.Orbit.Contacts} effects={string.Join(",", observed)}");
            int Count(Effect effect) => observed.GetValueOrDefault(effect);
            bool triggered = clip switch
            {
                0 => Fight.LastChain == 3 && Count(Effect.SoulFall) == 0,
                1 => Fight.LastChain == 9 && Count(Effect.Choir) == 1 && Count(Effect.SoulFall) == 11,
                2 => Fight.Orbit.Count == 1 && Count(Effect.Tide) == 0,
                3 => Fight.Orbit.Count == 4 && Count(Effect.Tide) == 5,
                4 => Count(Effect.Fracture) == 1 && Count(Effect.Quake) == 0,
                _ => Count(Effect.Vortex) == 1 && Count(Effect.Quake) == 1 && Count(Effect.Descent) == 1
            };
            if (!triggered || Fight.Kills != ExpectedKills[clip] || Fight.Player.Life != 900)
                throw new Exception($"Trial result changed in clip {clip}");
            clipTick = 0;
            if (++clip < ClipLength.Length) return;
            artMovie = false;
            GD.Print("ART TOUR PASS");
            Shutdown();
        }
        catch (Exception e)
        {
            GD.PrintErr("ART TOUR FAIL ", e);
            artMovie = false;
            GetTree().Quit(1);
        }
    }
}
