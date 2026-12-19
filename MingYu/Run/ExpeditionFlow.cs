using Godot;
using System;

// UI-side driver for the branching expedition. Combat itself remains in
// Battle; this file only owns the room chain transitions and the physical
// exit threshold the hero must reach after taking the room's reward.
public partial class Main
{
    internal const float JourneyExitReach = 1.38f, JourneyExitDwell = .24f;
    int exitSlot = -1;
    float exitDwell;
    internal int JourneyExitSlot => JourneyWalking ? exitSlot : -1;
    internal float JourneyExitProgress => exitSlot >= 0 ? Math.Clamp(exitDwell / JourneyExitDwell, 0, 1) : 0;
    internal bool JourneyWalking => Journey != null && Fight.InExpedition &&
        Fight.Cleared && !Journey.RewardPending && !Journey.Finished && Page == Screen.Fight;

    void StartExpedition(Art art)
    {
        Journey = new ExpeditionRun(art, rng.Next());
        Fight = BuildFight();
        Fight.Player.Arts.Learn(art);
        BeginJourneyRoom(Journey.Current);
    }

    void BeginJourneyRoom(ExpeditionRoom room)
    {
        View.Clear();
        Hud.Reset();
        Fight.BeginRoom(room);
        Fight.SetJourneyExits(Journey?.Exits ?? []);
        View.FrameEntry(Fight);
        RoomIntro = 0;
        exitSlot = -1;
        exitDwell = 0;
        SetPage(Screen.Fight);
    }

    void CompleteJourney()
    {
        if (Journey == null || !Fight.InExpedition) return;
        if (Journey.Current.Kind == ExpeditionRoomKind.Boss)
        {
            if (Journey.Finished) return;
            Journey.DefeatBoss(Fight.Player);
            Prefs.RecordExpedition(Journey, Fight.Player, victory: true);
            SetPage(Screen.Win);
            Sounds.Trigger(Sound.Victory);
            return;
        }
        if (Journey.PrepareReward(Fight.Player))
        {
            SetPage(Screen.Reward);
            Sounds.Trigger(Sound.Select);
        }
    }

    void TakeJourneyReward(int slot)
    {
        if (Page != Screen.Reward || PageAge < .24f || Journey == null) return;
        if (slot < 0 || slot >= Journey.Offers.Length) return;
        if (!Journey.TakeReward(slot, Fight.Player)) return;
        Sounds.Trigger(Sound.Select);
        exitSlot = -1;
        exitDwell = 0;
        SetPage(Screen.Fight);
        RoomIntro = 0;
    }

    int JourneyExitAt(Vector2 position)
    {
        if (Journey == null || !Fight.InExpedition || Journey.Exits.Length == 0) return -1;
        var layout = Journey.Current.Layout;
        int count = Journey.Exits.Length, best = -1;
        float nearest = JourneyExitReach * JourneyExitReach;
        for (int i = 0; i < count; i++)
        {
            float d = position.DistanceSquaredTo(layout.Gate(count, i));
            if (d <= nearest) { nearest = d; best = i; }
        }
        return best;
    }

    void StepJourney(float dt)
    {
        if (!JourneyWalking) { exitSlot = -1; exitDwell = 0; return; }
        int at = JourneyExitAt(Fight.Player.Pos);
        if (at < 0) { exitSlot = -1; exitDwell = 0; return; }
        if (at != exitSlot) { exitSlot = at; exitDwell = 0; }
        exitDwell += dt;
        if (exitDwell >= JourneyExitDwell) EnterJourneyExit(at);
    }

    bool EnterJourneyExit(int slot)
    {
        if (!JourneyWalking || slot < 0 || slot >= Journey.Exits.Length) return false;
        if (JourneyExitAt(Fight.Player.Pos) != slot) return false;
        var next = Journey.Exits[slot];
        if (!Journey.Advance(slot)) return false;
        Sounds.Trigger(Sound.Select);
        BeginJourneyRoom(next);
        return true;
    }
}
