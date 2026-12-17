using Godot;
using System;
using System.Linq;

enum Screen { Title, Fight, Pick, Path, Pause, Abandon, Win, Death, PracticeDone, Guide }
enum Choice { None, Start, Crowd, Duel, Exit, Resume, Leave, Confirm, Sound, Shake, Numbers, Menu, First, Second, Third, Reroll, Guide }

public partial class Main : Node3D
{
    internal readonly Profile Prefs = new();
    internal Battle Fight;
    internal FightView View;
    internal Hud Hud;
    internal Screen Page = Screen.Title;
    internal Gift[] Cards;
    internal bool Reroll;
    internal float Timer, RoomIntro, PageAge;
    internal SoundBank Sounds;
    Random rng;
    readonly Controls controls = new();
    bool exiting;
    public override void _ExitTree() => Sounds?.Close();
    void Shutdown()
    {
        if (exiting) return;
        exiting = true;
        Sounds.Stop();
        // Allow the audio mixer to retire its playback references before freeing the scene.
        GetTree().CreateTimer(.12).Timeout += () => GetTree().Quit();
    }
    public override void _Ready()
    {
        string[] args = OS.GetCmdlineUserArgs();
        Prefs.Sandbox = args.Any(s => s.StartsWith("--qa-"));
        rng = Prefs.Sandbox ? new Random(279) : new Random();
        Prefs.Read();
        if (args.Contains("--qa-check")) { Checks.Run(this); return; }
        GetTree().AutoAcceptQuit = false;
        Sounds = new(this) { Muted = Prefs.Mute };
        View = new(this); Hud = new Hud { Game = this }; AddChild(Hud);
        Title(); SetupPreview(args);
    }
    Battle BuildFight() => new(Prefs.Sandbox ? 279 : null) { Effects = Hud.Spawn, Audio = Sounds.Trigger, Shake = View.Shake };
    void Title()
    {
        View.Clear(); Hud.Reset(); Fight = BuildFight(); Fight.Begin(Rooms.Finale); Fight.Doors.Clear();
        Fight.Player.Pos = new(-1.48f, 2.04f);
        Fight.Player.Face = new Vector2(.91f, -.4f);
        Fight.Foes.Add(new Mob(Role.King, new(2.23f, -.6f), 99) { Face = new Vector2(-.78f, .62f), SpawnTime = 0 });
        SetPage(Screen.Title);
    }
    void SetPage(Screen s)
    {
        Page = s; PageAge = 0; controls.Reset(); Fight.DiscardInput(); Hud.ClearButtons();
    }
    internal void Begin(int room, bool hard = false, bool practice = false, bool fresh = false)
    {
        if (fresh) Fight = BuildFight();
        View.Clear(); Hud.Reset(); Fight.Begin(room, hard, practice);
        RoomIntro = 2.18f;
        SetPage(Screen.Fight);
    }
    void Complete()
    {
        var b = Fight;
        if (b.Training) { SetPage(Screen.PracticeDone); return; }
        bool win = b.Stage == Rooms.Finale;
        Prefs.Record(b, win);
        if (win) { SetPage(Screen.Win); Sounds.Trigger(Sound.Victory); return; }
        Rooms.ApplyRecovery(b);
        Reroll = b.Hard; Cards = Blessings.Deal(b.Player.Gifts, rng);
        SetPage(Screen.Pick); Sounds.Trigger(Sound.Select);
    }
    internal void Select(Choice choice)
    {
        if (choice == Choice.None) return;
        Sounds.Trigger(Sound.Select);
        switch (choice)
        {
            case Choice.Exit: Shutdown(); return;
            case Choice.Start: Begin(1, fresh: true); return;
            case Choice.Crowd: Begin(Rooms.Siege, practice: true, fresh: true); return;
            case Choice.Duel: Begin(Rooms.Finale, practice: true, fresh: true); return;
            case Choice.Guide: SetPage(Screen.Guide); return;
            case Choice.Menu: Title(); return;
            case Choice.Resume: SetPage(Screen.Fight); return;
            case Choice.Leave: SetPage(Screen.Abandon); return;
            case Choice.Confirm: Prefs.Record(Fight); Title(); return;
            case Choice.Sound: Prefs.Mute = !Prefs.Mute; Prefs.Save(); break;
            case Choice.Shake: Prefs.Shake = !Prefs.Shake; Prefs.Save(); break;
            case Choice.Numbers: Prefs.Numbers = !Prefs.Numbers; Prefs.Save(); break;
            case Choice.Reroll:
                if (Page == Screen.Pick && Reroll) { Cards = Blessings.Deal(Fight.Player.Gifts, rng, Cards); Reroll = false; }
                return;
            case Choice.First:
            case Choice.Second:
            case Choice.Third:
                if (PageAge < .24f) return;
                int slot = choice - Choice.First;
                if (Page == Screen.Pick && slot < Cards.Length)
                {
                    Fight.Player.Gifts.Add(Cards[slot]);
                    if (Rooms.HasChoice(Fight.Stage + 1)) SetPage(Screen.Path);
                    else Begin(Fight.Stage + 1);
                }
                else if (Page == Screen.Path && slot < 2) Begin(Fight.Stage + 1, slot == 1);
                return;
        }
    }
    public override void _Input(InputEvent e)
    {
        if (Hud == null || exiting) return;
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            var k = key.Keycode;
            if (k == Key.F11)
            {
                GetWindow().Mode = GetWindow().Mode == Window.ModeEnum.Windowed ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed; return;
            }
            if (k == Key.Escape)
            {
                if (Page is Screen.Fight or Screen.Abandon) SetPage(Screen.Pause);
                else if (Page == Screen.Pause) Select(Choice.Resume);
                else if (Page is Screen.Guide or Screen.Win or Screen.Death or Screen.PracticeDone) Title();
                else if (Page == Screen.Title) Shutdown();
                return;
            }
            if (Page is Screen.Pick or Screen.Path)
            {
                Select(k switch { Key.Key1 => Choice.First, Key.Key2 => Choice.Second, Key.Key3 => Choice.Third, Key.Tab => Choice.Reroll, _ => Choice.None }); return;
            }
            if (Page == Screen.Title)
            {
                Select(k switch { Key.Enter => Choice.Start, Key.T => Choice.Crowd, Key.B => Choice.Duel, Key.H => Choice.Guide, _ => Choice.None }); return;
            }
            if (k == Key.Enter && PageAge > .3f && Page is Screen.Win or Screen.Death or Screen.PracticeDone)
            {
                Select(Fight.Training ? (Fight.Stage == Rooms.Finale ? Choice.Duel : Choice.Crowd) : Choice.Start); return;
            }
        }
        if (Page == Screen.Fight) controls.Read(e);
        else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
            Select(Hud.Hit(click.Position));
    }
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && Sounds != null) Shutdown();
        if (what == NotificationApplicationFocusOut && Page == Screen.Fight && !Prefs.Sandbox) SetPage(Screen.Pause);
    }
    public override void _PhysicsProcess(double delta)
    {
        if (exiting || Page != Screen.Fight || Prefs.Sandbox || Hud == null) return;
        StepGame((float)delta, controls.Poll(View.Ground(GetViewport().GetMousePosition())));
    }
    void StepGame(float dt, Command cmd)
    {
        Fight.Step(dt, cmd);
        if (Fight.Player.Life == 0) { Prefs.Record(Fight); SetPage(Screen.Death); Sounds.Trigger(Sound.Lose); }
        else if (Fight.Cleared) Complete();
    }
    public override void _Process(double delta)
    {
        if (Hud == null || exiting) return;
        float dt = Math.Min(.05f, (float)delta);
        PageAge += dt;
        if (Page is Screen.Fight or Screen.Title or Screen.Guide)
        {
            Timer += dt;
            if (Page == Screen.Fight) RoomIntro = Math.Max(0, RoomIntro - dt);
            Hud.UpdateFx(dt, Fight.SlowMotion.Rate);
        }
        else dt = 0;
        View.Draw(Fight, Timer, dt, Page is Screen.Title or Screen.Guide, Prefs.Shake);
        Sounds.Tick(dt, Fight.Stage == Rooms.Finale && Page == Screen.Fight, Prefs.Mute, Fight.SlowMotion.Strength);
        Hud.QueueRedraw();
        CapturePreview();
        if (tourEnabled) Tour();
    }
}
