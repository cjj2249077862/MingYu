using Godot;
using System;

// Recorded at one physical tick per frame. All three clips enter via the
// title and practice controls. No teleports, fake enemies or scripted hits.
public partial class Main
{
    bool nightMovie;
    int nightClip, nightTick, cutTick;
    float nightError;
    static readonly string[] NightNames = ["market", "stage", "stairs"];
    static readonly int[] NightLength = [798, 715, 854];

    Command NightInput()
    {
        var b = Fight;
        var h = b.Player;
        if (nightClip == 1 && nightTick < 443)
        {
            if (Autoplay.CutDanger(b, out var escape))
                return new(escape, h.Pos + escape, Dodge: b.Play.Remaining < .31f);
            Vector2 move = nightTick < 107 ? Vector2.Zero :
                nightTick < 165 ? Vector2.Right : nightTick < 283 ? Vector2.Up :
                nightTick < 376 ? Vector2.Left : Vector2.Down;
            return new(move, b.Play.Master?.Pos ?? Vector2.Up);
        }
        if (nightClip == 2 && nightTick < 149)
            return new(nightTick < 62 ? Vector2.Up : Vector2.Zero, new(0, -14));
        var cmd = ArtRoutes.Play(b, NightArt);
        if (nightClip == 2 && b.DrumReady) cmd = cmd with { Drum = true };
        if (nightClip == 2 && nightTick is >= 245 and < 288 && h.Energy == 4)
            cmd = cmd with { R = true, Held = false, Release = false };
        return cmd;
    }

    void NightTour()
    {
        try
        {
            if (nightTick == 0)
            {
                Send(Key.N);
                if (nightClip == 0) Send(Key.Key1);
                else if (nightClip == 1) { Send(Key.Right); Send(Key.Right); Send(Key.Key2); }
                else { Send(Key.Left); Send(Key.Left); Send(Key.Key3); }
            }
            var b = Fight;
            string scene = NightNames[nightClip];
            if (!b.NightPractice || Page != Screen.Fight && Page != Screen.PracticeDone)
                throw new Exception("Failed to enter " + scene);
            if (nightTick > 2)
            {
                Vector2 test = b.Player.Pos + new Vector2(.73f, -.53f);
                var actual = GetViewport().GetCamera3D().UnprojectPosition(Figure.W(test));
                nightError = Math.Max(nightError, View.Project(test).DistanceTo(actual));
            }
            void Save(string tag)
            {
                if (previewPath != null) TourShot("night-" + scene + "-" + tag);
            }
            if (nightTick % 48 == 39)
            {
                GD.Print($"NIGHT {scene} {nightTick} art={NightArt} kills={b.Kills} alive={b.Foes.Count} stage={b.Play?.Cue} lamps={b.Lamps?.Broken} mob={b.Assault?.Peak} G={b.Assault?.Beats}");
                Save(nightTick.ToString());
            }
            if (b.Play is { Cue: not StageCue.Idle, Progress: > .46f }) Save(b.Play.Cue.ToString());
            if (b.Lamps?.Sources.Count > 0) Save("summon");
            if (b.Lamps?.Broken > 0) Save("burst");
            if (b.Play?.Cuts > 0)
            {
                if (cutTick == 0) cutTick = nightTick;
                Save("cut-impact");
                if (nightTick == cutTick + 7) Save("cut-recoil");
            }
            if (b.DrumReady) Save("drum");
            if (b.Assault?.Peak >= StairAssault.Limit) Save("crowd");
            if (Page == Screen.Fight) StepGame(1 / 60f, NightInput());
            if (++nightTick < NightLength[nightClip]) return;
            // The old 798-frame clip can end at the second shrine. Let the
            // unchanged controller finish the third before entering the stage.
            if (nightClip == 0 && Page == Screen.Fight && b.Lamps?.Broken < LanternRite.Shrines.Length &&
                nightTick < 60 * 60) return;
            GD.Print($"NIGHT END {scene} broken={b.Lamps?.Broken} swaps={b.Play?.Swaps} cuts={b.Play?.Cuts} peaks={b.Assault?.Peak} drums={b.Assault?.Beats}");
            if (nightClip == 0 && b.Lamps?.Broken != LanternRite.Shrines.Length ||
                nightClip == 1 && b.Play is not { Swaps: > 0, Cuts: > 0 } ||
                nightClip == 2 && b.Assault is not { Beats: > 0, Peak: StairAssault.Limit })
                throw new Exception("Missing battle event in " + scene);
            nightTick = 0;
            if (++nightClip < NightNames.Length) return;
            GD.Print($"NIGHT projection error={nightError:F4}px");
            if (nightError > .25f || Prefs.Stage > 0) throw new Exception("Night capture failed");
            GD.Print("NIGHT TOUR PASS");
            nightMovie = false;
            Shutdown();
        }
        catch (Exception e)
        {
            nightMovie = false;
            GD.PrintErr("NIGHT TOUR FAIL ", e);
            GetTree().Quit(1);
        }
    }
}
