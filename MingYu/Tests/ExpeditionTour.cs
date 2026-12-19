using Godot;
using System;
using System.Linq;

// Live menu checks for the branching expedition. Reward cards are taken with
// the same 1/2/3 input a player uses and exits are reached by walking through
// Battle.Step, not by calling Advance directly.
public partial class Main
{
    static Key DigitKey(int index) => index switch { 0 => Key.Key1, 1 => Key.Key2, _ => Key.Key3 };
    static Key SchoolKey(Art art) => art == Art.Soul ? Key.Key1 : art == Art.Orbit ? Key.Key2 : Key.Key3;

    int WalkToJourneyExit(int slot, int maxFrames = 3600)
    {
        var run = Journey;
        if (run == null || !Fight.InExpedition || !Fight.Cleared || run.RewardPending || run.Finished || Page != Screen.Fight)
            throw new Exception("Walk exit requires cleared room after its reward");
        if (slot < 0 || slot >= run.Exits.Length) throw new Exception("Invalid exit slot");
        var room = Fight.JourneyRoom;
        var target = room.Layout.Gate(run.Exits.Length, slot);
        int depth = room.Depth;
        int frames = 0;
        for (; frames < maxFrames && Page == Screen.Fight && Journey.Current.Depth == depth; frames++)
        {
            Vector2 from = Fight.Player.Pos;
            Vector2 dir = Fight.Guide(from, target, Battle.Dir(target - from, Vector2.Up));
            StepGame(1f / 60f, new(dir, target));
        }
        if (Journey == null || Journey.Current.Depth != depth + 1 || Page != Screen.Fight)
            throw new Exception($"Gate walk failed slot={slot} frames={frames} depth={depth} page={Page} pos={Fight.Player.Pos} target={target} dist={Fight.Player.Pos.DistanceTo(target):0.00} dwell={JourneyExitSlot}/{JourneyExitProgress:0.00}");
        return frames;
    }

    int JourneyTestReward(int[] priority, ExpeditionReward[] offers)
    {
        foreach (int type in priority)
            for (int i = 0; i < offers.Length; i++)
                if ((int)offers[i].Kind == type) return i;
        return 0;
    }

    int JourneyTestExit(Art school)
    {
        var run = Journey;
        if (run.Current.Depth >= ExpeditionRun.Floors - 1) return 0;
        bool wantsElite = Fight.Player.Arts.Total < Disciplines.Limit;
        int elite = Array.FindIndex(run.Exits, r => r.Kind == ExpeditionRoomKind.Elite);
        int normal = Array.FindIndex(run.Exits, r => r.Kind == ExpeditionRoomKind.Normal);
        return wantsElite && elite >= 0 ? elite : normal >= 0 ? normal : 0;
    }

    void VerifyExpeditionMenus()
    {
        Send(Key.Enter);
        if (Page != Screen.Schools || ChoosingTrial) throw new Exception("Expedition school menu");
        Send(Key.Key0);
        if (Page != Screen.Schools) throw new Exception("Original campaign should no longer be a formal option");
        Send(Key.Key3);
        var run = Journey;
        if (Page != Screen.Fight || run == null || !Fight.InExpedition || run.BaseSchool != Art.Mountain ||
            Fight.Player.Arts[Art.Mountain] != 1 || Fight.Player.Arts.Total != 1 || Fight.Player.Gifts.Count != 0 ||
            Fight.Player.Life != 900 || Fight.Player.Pos != run.Current.Layout.Entry || Fight.Doors.Count != run.Current.Groups[0].Length)
            throw new Exception("Bad first expedition room");
        FinishPracticeRoom();
        if (Page != Screen.Reward || !Fight.RoomClear.Landed || Fight.RoomClear.Elapsed < RoomClearBeat.Total - .00001f ||
            run.Current.Depth != 1 || !run.RewardPending || run.Offers.Length != 3 ||
            run.Offers.Any(o => o.Kind is not (ExpeditionRewardKind.Heal or ExpeditionRewardKind.Gift)))
            throw new Exception("Normal room did not give its single heal/seal selection");
        var before = run.Offers.ToArray();
        Send(Key.Tab);
        if (Page != Screen.Reward || !run.Offers.SequenceEqual(before)) throw new Exception("Reward reroll leaked into expedition");
        int gift = Array.FindIndex(run.Offers, o => o.Kind == ExpeditionRewardKind.Gift);
        if (gift < 0) throw new Exception("Normal reward had no seal option");
        int life = Fight.Player.Life, gifts = Fight.Player.Gifts.Count;
        PageAge = 1; Send(DigitKey(gift));
        if (Page != Screen.Fight || run.RewardPending || Fight.Player.Gifts.Count != gifts + 1 ||
            Fight.Player.Arts.Total != 1 || Fight.Player.Life != life || !Fight.Cleared)
            throw new Exception("Single seal reward was not applied once");
        if (run.TakeReward(0, Fight.Player)) throw new Exception("A second reward was accepted in the same room");
        int elite = Array.FindIndex(run.Exits, r => r.Kind == ExpeditionRoomKind.Elite);
        if (elite < 0) throw new Exception("Opening must offer an elite route");
        int walk = WalkToJourneyExit(elite);
        if (run.Current.Depth != 2 || run.Current.Kind != ExpeditionRoomKind.Elite || Fight.Player.Arts[Art.Mountain] != 1 ||
            Fight.Player.Gifts.Count != gifts + 1 || Fight.Player.Life != life || Fight.Player.Pos != run.Current.Layout.Entry)
            throw new Exception("Walking into the elite gate lost the carried build or did not enter");
        FinishPracticeRoom();
        if (Page != Screen.Reward || run.Current.Depth != 2 || run.Offers.Length != 3 ||
            run.Offers.Any(o => o.Kind != ExpeditionRewardKind.School))
            throw new Exception("Elite room did not offer the existing schools");
        before = run.Offers.ToArray(); Send(Key.Tab);
        if (Page != Screen.Reward || !run.Offers.SequenceEqual(before)) throw new Exception("Elite reward reroll is not inert");
        int orbit = Array.FindIndex(run.Offers, o => o.Art == Art.Orbit && o.Kind == ExpeditionRewardKind.School);
        if (orbit < 0) throw new Exception("Elite did not offer an unlearned existing school");
        int rank = Fight.Player.Arts.Total; gifts = Fight.Player.Gifts.Count;
        PageAge = 1; Send(DigitKey(orbit));
        if (Page != Screen.Fight || Fight.Player.Arts[Art.Orbit] != 1 || Fight.Player.Arts.Total != rank + 1 ||
            Fight.Player.Gifts.Count != gifts || run.RewardPending)
            throw new Exception("Elite school reward was not the only reward applied");
        Title();
        if (Page != Screen.Title || Journey != null) throw new Exception("Expedition cleanup");
        GD.Print($"SCHOOLS PASS branching expedition / one reward per room / seal then school / walk-in elite exit in {walk} frames / reroll inert");
    }

    void PlayLiveJourneyToWin(Art school)
    {
        int winsBefore = Prefs.Wins;
        Send(Key.Enter);
        if (Page != Screen.Schools || ChoosingTrial) throw new Exception("Second expedition school menu");
        Send(SchoolKey(school));
        if (Page != Screen.Fight || Journey == null || !Fight.InExpedition || Journey.BaseSchool != school ||
            Fight.Player.Arts[school] != 1 || Fight.Player.Arts.Total != 1)
            throw new Exception("Second expedition start");
        int rewards = 0, normalRewards = 0, eliteRewards = 0, guard = 0;
        while (Page != Screen.Win && guard++ < 220000)
        {
            if (Page == Screen.Fight)
            {
                if (Fight.Player.Life <= 0) throw new Exception("Autoplay died in live expedition");
                StepGame(1f / 60f, Autoplay.Decide(Fight));
                continue;
            }
            if (Page != Screen.Reward) throw new Exception("Unexpected live expedition page " + Page);
            var run = Journey;
            var hero = Fight.Player;
            if (run == null || !run.RewardPending || !Fight.Cleared || !Fight.RoomClear.Landed ||
                Fight.RoomClear.Elapsed < RoomClearBeat.Total - .00001f || hero.Life <= 0 ||
                run.Current.Depth != rewards + 1 || run.Offers.Length != 3)
                throw new Exception($"Bad reward page depth={run?.Current.Depth} rewards={rewards}");
            var offers = run.Offers;
            if (run.Current.Kind == ExpeditionRoomKind.Normal)
            {
                if (offers.Any(o => o.Kind is not (ExpeditionRewardKind.Heal or ExpeditionRewardKind.Gift)) ||
                    offers.Count(o => o.Kind == ExpeditionRewardKind.Heal) != 1)
                    throw new Exception("Normal reward set is not heal + two seals");
                normalRewards++;
            }
            else
            {
                bool capped = hero.Arts.Total >= Disciplines.Limit;
                if (!capped && offers.Any(o => o.Kind != ExpeditionRewardKind.School))
                    throw new Exception("Elite reward below cap is not a school choice");
                eliteRewards++;
            }
            int pick = Array.FindIndex(offers, o => o.Kind == ExpeditionRewardKind.School && o.Art == school);
            if (pick < 0)
            {
                int type = hero.Life < 450 ? (int)ExpeditionRewardKind.Heal :
                    hero.Arts.Total < Disciplines.Limit ? (int)ExpeditionRewardKind.School : (int)ExpeditionRewardKind.Gift;
                pick = JourneyTestReward([type, (int)ExpeditionRewardKind.Gift, (int)ExpeditionRewardKind.Heal, (int)ExpeditionRewardKind.School], offers);
            }
            var chosen = offers[pick];
            int life = hero.Life, giftCount = hero.Gifts.Count, ranks = hero.Arts.Total;
            int artBefore = chosen.Kind == ExpeditionRewardKind.School ? hero.Arts[chosen.Art] : 0;
            PageAge = 1; Send(DigitKey(pick));
            if (Page != Screen.Fight || run.RewardPending) throw new Exception("Live expedition reward did not close");
            if (chosen.Kind == ExpeditionRewardKind.Heal) { if (hero.Life != Math.Min(900, life + chosen.Amount) || hero.Gifts.Count != giftCount || hero.Arts.Total != ranks) throw new Exception("Heal reward mismatch"); }
            else if (chosen.Kind == ExpeditionRewardKind.Gift) { if (hero.Life != life || hero.Gifts.Count != giftCount + 1 || hero.Arts.Total != ranks) throw new Exception("Seal reward mismatch"); }
            else if (hero.Life != life || hero.Gifts.Count != giftCount || hero.Arts.Total != ranks + 1 || hero.Arts[chosen.Art] != artBefore + 1)
                throw new Exception("School reward mismatch");
            rewards++;
            int exit = JourneyTestExit(school);
            WalkToJourneyExit(exit);
            if (Journey.ClearedRooms != rewards) throw new Exception("Room clear count diverged from reward count");
        }
        if (Page != Screen.Win || guard >= 220000 || Journey == null || !Journey.Finished ||
            Journey.ClearedRooms != ExpeditionRun.Floors || Journey.Visited.Count != ExpeditionRun.Floors ||
            Journey.Visited.Select(r => r.Depth).Distinct().Count() != ExpeditionRun.Floors ||
            Fight.Player.Arts.Total > Disciplines.Limit || Prefs.Wins != winsBefore + 1)
            throw new Exception($"Live expedition did not finish cleanly page={Page} guard={guard} depth={Journey?.Current.Depth}");
        if (rewards != ExpeditionRun.Floors - 1 || normalRewards + eliteRewards != rewards || eliteRewards == 0)
            throw new Exception($"Unexpected live reward mix rewards={rewards} normal={normalRewards} elite={eliteRewards}");
        GD.Print($"LIVE RUN {school} WIN hp={Fight.Player.Life} kills={Fight.Kills} rewards={rewards} normal={normalRewards} elite={eliteRewards} arts={Fight.Player.Arts.Summary()} gifts={Fight.Player.Gifts.Count}");
    }
}
