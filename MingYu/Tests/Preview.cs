using System;
using System.Linq;
using Godot;
public partial class Main
{
    int preview = -1;
    string previewPath;
    void SetupPreview(string[] args)
    {
        if (args.Contains("--qa-1080"))
        {
            // Avoid losing the title bar height to the Windows work area.
            GetWindow().Borderless = true;
            GetWindow().Size = new Vector2I(1920,1080);
        }
        if (args.Contains("--qa-impacts") || args.Contains("--qa-warnings"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            previewPath = args[^1];
            // Tick reads Prefs.Mute every frame. Keep the isolated visual
            // tours silent even if they quit in the middle of an attack.
            Prefs.Mute = Sounds.Muted = true;
            if (args.Contains("--qa-impacts")) { impactScene = 0; return; }
            warningFrame = 0;
            Send(Key.T);
            Send(Key.Key2);
            return;
        }
        if (args.Contains("--qa-king-rush"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            if (args[^1] != "--qa-king-rush")
            {
                previewPath = args[^1];
                // The screenshot tour ends on the same frame as the hit.
                Sounds.Muted = true;
            }
            kingRushShow = true;
            return;
        }
        if (args.Contains("--qa-duels"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            if (args[^1] != "--qa-duels") previewPath = args[^1];
            duelMovie = true;
            return;
        }
        if (args.Contains("--qa-guardians"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            previewPath = args[^1];
            guardShot = 0;
            return;
        }
        if (args.Contains("--qa-lion"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            previewPath = args[^1];
            lionShot = 0;
            return;
        }
        if (args.Contains("--qa-load"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            pressure = new(this, args.Contains("--quick"));
            return;
        }
        if (args.Contains("--qa-world") || args.Contains("--qa-streets"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            previewPath = args[^1];
            streetMovie = args.Contains("--qa-streets");
            worldMovie = true;
            return;
        }
        if (args.Contains("--qa-break"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            previewPath = args[^1];
            breakMovie = true;
            return;
        }
        if (args.Contains("--qa-market"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            if (args[^1] != "--qa-market") previewPath = args[^1];
            marketMovie = true;
            return;
        }
        if (args.Contains("--qa-night"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            if (args[^1] != "--qa-night") previewPath = args[^1];
            nightMovie = true;
            return;
        }
        if (args.Contains("--qa-fields"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            if (args[^1] != "--qa-fields") previewPath = args[^1];
            fieldMovie = true;
            return;
        }
        if (args.Contains("--qa-arts"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            if (args[^1] != "--qa-arts") previewPath = args[^1];
            artMovie = true;
            Send(Key.V);
            return;
        }
        if (args.Contains("--qa-combat"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            if (args[^1] != "--qa-combat") previewPath = args[^1];
            combatMovie = true;
            return;
        }
        if (args.Contains("--qa-tour") || args.Contains("--qa-counter"))
        {
            RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), RenderingServer.ViewportUpdateMode.Always);
            tourEnabled = true;
            if (args.Contains("--qa-counter"))
            {
                counterMovie = checkingGuard = true;
                Send(Key.B);
            }
            else previewPath = args[^1];
            return;
        }
        if (!args.Contains("--qa-preview")) return;
        preview = 0; previewPath = args[^1];
    }
    void CapturePreview()
    {
        if (preview < 0) return;
        preview++;
        if (preview < 6 || preview % 6 != 0) return;
        string[] scenes = { "title", "fight", "crowd", "king", "pick", "guide" };
        int i = preview / 6 - 1;
        if (DisplayServer.GetName() != "headless")
        {
            using var image = GetViewport().GetTexture().GetImage();
            GD.Print("Screenshot ", scenes[i], " ", image.SavePng(previewPath + "/" + scenes[i] + ".png"));
        }
        Command cmd;
        switch (i)
        {
            case 0:
                Begin(1, fresh: true);
                cmd = new(Vector2.Zero, new(0, -4), true);
                for (int j = 0; j < 175; j++) Fight.Step(1 / 60f, cmd with { Swing = j >= 164 });
                RoomIntro = 0; PageAge = 9; break;
            case 1:
                Begin(Rooms.Siege, practice: true, fresh: true);
                for (int j = 0; j < 115; j++) Fight.Step(1 / 60f, new(Vector2.Zero, new(0, -4), R: j == 81));
                RoomIntro = 0; break;
            case 2:
                Begin(Rooms.Finale, practice: true, fresh: true);
                for (int j = 0; j < 108; j++) Fight.Step(1 / 60f, new(Vector2.Zero, new(1, -2)));
                RoomIntro = 0; break;
            case 3: Begin(1, fresh: true); Complete(); break;
            case 4: Title(); SetPage(Screen.Guide); break;
            default: Shutdown(); break;
        }
    }
}
