using Godot;
using System;
using System.Linq;

enum Screen { Title, Fight, Pick, Path, Pause, Abandon, Win, Death, PracticeDone, Guide, Schools, Night, Summit, Reward }
enum Choice { None, Start, Crowd, Duel, Exit, Resume, Leave, Confirm, Sound, Shake, Numbers, Menu, First, Second, Third, Reroll, Guide,
    Trial, Original, TrainSoul, TrainOrbit, TrainMountain, Night, Again, EnterTemple, NextSchool }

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
    internal ExpeditionRun Journey;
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
        controls.Replay = Prefs.Sandbox;
        rng = Prefs.Sandbox ? new Random(279) : new Random();
        Prefs.Read();
        if (args.Contains("--qa-check")) { Checks.Run(this); return; }
        GetTree().AutoAcceptQuit = false;
        Sounds = new(this) { Muted = Prefs.Mute };
        View = new(this); Hud = new Hud { Game = this }; AddChild(Hud);
        Title(); SetupPreview(args);
    }
    Battle BuildFight() => new(Prefs.Sandbox ? 279 : null)
        { Effects = ShowEffect, Audio = Sounds.Trigger, Shake = View.Shake, Impulse = View.OnStrike,
            CounterLanded = View.OnImpact, EnemyReleased = View.Ink.Release };
    void ShowEffect(Notice n)
    {
        if (n.Kind == Effect.Fracture) View.GroundHit.Strike(n, Fight.WorldClock);
        if (n.Kind == Effect.Defend) View.Repel(n.TargetId,Fight.WorldClock);
        Hud.Spawn(n);
    }
    void Title()
    {
        Journey = null;
        View.Clear(); Hud.Reset(); Fight = BuildFight(); Fight.Begin(Rooms.Finale); Fight.Doors.Clear();
        Fight.Player.Pos = new(-1.48f, 2.04f);
        Fight.Player.Face = new Vector2(.91f, -.4f);
        Fight.Foes.Add(new Mob(Role.King, new(2.23f, -.6f), 99) { Face = new Vector2(-.78f, .62f), SpawnTime = 0 });
        SetPage(Screen.Title);
    }
    void SetPage(Screen s)
    {
        if (s == Screen.Pause) NextArt = Fight.Player.Arts.Last;
        Page = s; PageAge = 0; controls.Reset(); Fight.DiscardInput(); Hud.ClearButtons();
    }
    internal void Begin(int room, bool hard = false, bool practice = false, bool fresh = false,
        DuelDrill drill = DuelDrill.Standard)
    {
        if (fresh) Fight = BuildFight();
        View.Clear(); Hud.Reset(); Fight.Begin(room, hard, practice, drill);
        View.FrameEntry(Fight);
        RoomIntro = 2.18f;
        SetPage(Screen.Fight);
    }
    void BeginCrowd(CrowdDrill drill)
    {
        Begin(Rooms.Siege, practice: true, fresh: true);
        Fight.ArrangeCrowd(drill);
        View.FrameEntry(Fight);
    }
    void Complete()
    {
        var b = Fight;
        if (b.Training) { SetPage(Screen.PracticeDone); return; }
        if (b.InExpedition) { CompleteJourney(); return; }
        bool win = b.Stage == Rooms.Finale;
        Prefs.Record(b, win);
        if (win) { SetPage(Screen.Win); Sounds.Trigger(Sound.Victory); return; }
        if (b.Stage == Rooms.Stairs)
        {
            SetPage(Screen.Summit);
            Sounds.Trigger(Sound.Select);
            return;
        }
        Rooms.ApplyRecovery(b);
        NextArt = b.Player.Arts.Last;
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
            case Choice.Night: SetPage(Screen.Night); return;
            case Choice.Again: ReplayNight(); return;
            case Choice.NextSchool: CycleNight(1); return;
            case Choice.EnterTemple:
                if (Page == Screen.Summit && PageAge > .28f) Begin(Rooms.Finale);
                return;
            case Choice.Start:
                if (Page == Screen.Title || Fight.Player.Arts.Active) OpenSchools(false);
                else Begin(1, fresh: true);
                return;
            case Choice.Original: Begin(1, fresh: true); return;
            case Choice.Trial:
                if (Page == Screen.PracticeDone && Fight.InTrial) StartArt(Fight.Trial, true, Fight.Player.Arts.Total);
                else OpenSchools(true);
                return;
            case Choice.TrainSoul:
            case Choice.TrainOrbit:
            case Choice.TrainMountain:
                NextArt = Disciplines.Schools[choice - Choice.TrainSoul];
                return;
            case Choice.Crowd: BeginCrowd(Page == Screen.PracticeDone ? Fight.Formation : CrowdDrill.Waves); return;
            case Choice.Duel: Begin(Rooms.Finale, practice: true, fresh: true); return;
            case Choice.Guide: SetPage(Screen.Guide); return;
            case Choice.Menu: Title(); return;
            case Choice.Resume: SetPage(Fight.Cleared && Fight.Stage == Rooms.Stairs ? Screen.Summit : Screen.Fight); return;
            case Choice.Leave: SetPage(Screen.Abandon); return;
            case Choice.Confirm:
                if (Journey != null) Prefs.RecordExpedition(Journey, Fight.Player);
                else Prefs.Record(Fight);
                Title(); return;
            case Choice.Sound: Prefs.Mute = !Prefs.Mute; Prefs.Save(); break;
            case Choice.Shake: Prefs.Shake = !Prefs.Shake; Prefs.Save(); break;
            case Choice.Numbers: Prefs.Numbers = !Prefs.Numbers; Prefs.Save(); break;
            case Choice.Reroll:
                if (Page == Screen.Pick && Reroll) { Cards = Blessings.Deal(Fight.Player.Gifts, rng, Cards); Reroll = false; }
                return;
            case Choice.First:
            case Choice.Second:
            case Choice.Third:
                int slot = choice - Choice.First;
                if (Page == Screen.Reward) { TakeJourneyReward(slot); return; }
                if (Page == Screen.Night) { BeginNight(slot); return; }
                if (Page == Screen.Schools) { StartArt(Disciplines.Schools[slot], ChoosingTrial); return; }
                if (PageAge < .24f) return;
                if (Page == Screen.Pick && slot < Cards.Length)
                {
                    if (Fight.Player.Arts.Active && Rooms.GivesRank(Fight.Stage)) Fight.Player.Arts.Learn(NextArt);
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
        if (!Prefs.Sandbox) HandleInput(e);
    }
    void HandleInput(InputEvent e)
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
                if (Page == Screen.Abandon && Fight.Cleared) SetPage(Screen.Summit);
                else if (Page is Screen.Fight or Screen.Abandon) SetPage(Screen.Pause);
                else if (Page == Screen.Pause) Select(Choice.Resume);
                else if (Page is Screen.Guide or Screen.Schools or Screen.Win or Screen.Death or Screen.PracticeDone or Screen.Night) Title();
                else if (Page == Screen.Summit) SetPage(Screen.Abandon);
                else if (Page == Screen.Title) Shutdown();
                return;
            }
            if (NightKey(k) || ArtKey(k)) return;
            if (Page is Screen.Pick or Screen.Path or Screen.Schools or Screen.Reward)
            {
                Select(k switch { Key.Key1 => Choice.First, Key.Key2 => Choice.Second, Key.Key3 => Choice.Third, Key.Tab => Choice.Reroll, _ => Choice.None }); return;
            }
            if (Page == Screen.Fight && Fight.Duel && k is Key.Key1 or Key.Key2 or Key.Key3)
            {
                var drill = k == Key.Key2 ? DuelDrill.Marked : k == Key.Key3 ? DuelDrill.Break : DuelDrill.Standard;
                Begin(Rooms.Finale, practice: true, fresh: true, drill: drill);
                return;
            }
            if (Page == Screen.Fight && k == Key.Enter && JourneyWalking)
            {
                int at = JourneyExitAt(Fight.Player.Pos);
                if (at >= 0) { EnterJourneyExit(at); return; }
            }
            if (Page is Screen.Fight or Screen.PracticeDone && Fight.Crowd && k is Key.Key1 or Key.Key2 or Key.Key3 or Key.Key4 or Key.T)
            {
                BeginCrowd(k switch { Key.Key1 => CrowdDrill.Melee, Key.Key2 => CrowdDrill.Gather,
                    Key.Key3 => CrowdDrill.Toll, Key.Key4 => CrowdDrill.Compact, _ => CrowdDrill.Waves });
                return;
            }
            if (Page == Screen.Title)
            {
                Select(k switch { Key.Enter => Choice.Start, Key.N => Choice.Night, Key.V => Choice.Trial, Key.T => Choice.Crowd, Key.B => Choice.Duel, Key.H => Choice.Guide, _ => Choice.None }); return;
            }
            if (k == Key.Enter && PageAge > .3f && Page is Screen.Win or Screen.Death or Screen.PracticeDone)
            {
                if (Fight.NightPractice) Select(Choice.Again);
                else if (Fight.Duel) Begin(Rooms.Finale, practice: true, fresh: true, drill: Fight.Drill);
                else if (Fight.InTrial) Select(Choice.Trial);
                else Select(Fight.Training ? Choice.Crowd : Choice.Start);
                return;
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
        if (pressure != null && !exiting) { pressure.Step((float)delta); return; }
        if (exiting || Page != Screen.Fight || Prefs.Sandbox || Hud == null) return;
        StepGame((float)delta, controls.Poll(View.Ground(GetViewport().GetMousePosition())));
    }
    void StepGame(float dt, Command cmd)
    {
        Fight.Step(dt, cmd);
        if (Fight.Player.Life == 0)
        {
            if (Journey != null) Prefs.RecordExpedition(Journey, Fight.Player);
            else Prefs.Record(Fight);
            SetPage(Screen.Death); Sounds.Trigger(Sound.Lose);
        }
        else if (Fight.Cleared)
        {
            if (Fight.InExpedition)
            {
                if (Journey?.Finished == true) return;
                if (Journey?.RewardPending == true) return;
                if (Journey == null || Journey.Offers.Length == 0) Complete();
                else StepJourney(dt);
            }
            else Complete();
        }
    }
    public override void _Process(double delta)
    {
        if (Hud == null || exiting) return;
        float dt = Math.Min(.05f, (float)delta);
        if (pressure != null && pressure.Measure()) { Shutdown(); return; }
        if (lionShot >= 0) { LionStudy(); return; }
        if (guardShot >= 0) { GuardStudy(); return; }
        if (worldMovie) { WorldTour(); if (exiting) return; }
        if (breakMovie) { BreakTour(); if (exiting) return; }
        if (duelMovie) { DuelTour(); if (exiting) return; }
        // Read the fully rendered frame before advancing the next physics tick.
        if (impactScene >= 0) { ImpactPreview(); if (exiting) return; }
        if (warningFrame >= 0) { WarningPreview(); if (exiting) return; }
        if (kingRushShow) { KingRushShowcase(); if (exiting) return; return; }
        if (combatMovie) { CombatTour(); if (exiting) return; }
        if (artMovie) { ArtTour(); if (exiting) return; }
        if (fieldMovie) { FieldTour(); if (exiting) return; }
        if (marketMovie) { MarketTour(); if (exiting) return; }
        if (nightMovie) { NightTour(); if (exiting) return; }
        PageAge += dt;
        if (Page is Screen.Fight or Screen.Title or Screen.Guide)
        {
            Timer += dt;
            if (Page == Screen.Fight) RoomIntro = Math.Max(0, RoomIntro - dt);
            Hud.UpdateFx(dt, Fight.WorldRate);
        }
        else dt = 0;
        View.Draw(Fight, Timer, dt, Page is Screen.Title or Screen.Guide, Prefs.Shake);
        Sounds.Tick(dt, Fight.Stage == Rooms.Finale && Page == Screen.Fight, Prefs.Mute, Fight.SlowMotion.Strength,
            Page == Screen.Fight && Fight.Player.Action == Move.Charge && !Fight.Player.Full);
        Hud.QueueRedraw();
        CapturePreview();
        if (tourEnabled) Tour();
    }
}
