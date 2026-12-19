using System;
using Godot;

// Boss and elite gauges are drawn above the models, not in the top-right
// header. Their bars stay visibly longer than a small mob's while small mobs
// keep their damage/cast-only trigger.
static class BossHudChecks
{
    static void AdvanceUntil(Battle battle, Func<bool> ready)
    {
        var room = battle.JourneyRoom;
        var cmd = new Command(Vector2.Zero, room?.Layout.Face ?? Vector2.Up);
        for (int frame = 0; frame < 180 && !ready(); frame++) battle.Step(1f / 60f, cmd);
    }

    public static void Run(Action<bool, string> expect)
    {
        var king = new Mob(Role.King, new(2, 0), 1) { SpawnTime = 0 };
        var elite = new Mob(Role.Elite, new(2, 0), 2) { SpawnTime = 0 };
        var weaver = new Mob(Role.Weaver, new(2, 0), 3) { SpawnTime = 0 };
        var blade = new Mob(Role.Blade, new(2, 0), 4) { SpawnTime = 0 };

        bool bossMeters = Hud.ShowsHealthBar(king) && Hud.ShowsStanceBar(king) &&
            Hud.HealthBarWidth(king) == Hud.BossBarWidth && Hud.StanceBarWidth(king) == Hud.BossStanceWidth;
        bool eliteMeters = Hud.ShowsHealthBar(elite) && Hud.ShowsHealthBar(weaver) &&
            !Hud.ShowsStanceBar(elite) && !Hud.ShowsStanceBar(weaver) &&
            Hud.HealthBarWidth(elite) == Hud.EliteBarWidth && Hud.HealthBarWidth(weaver) == Hud.EliteBarWidth;
        bool lengths = Hud.SmallBarWidth == 48 && Hud.EliteBarWidth == 112 && Hud.BossBarWidth == 320 &&
            Hud.BossStanceWidth == Hud.BossBarWidth &&
            Hud.EliteBarWidth > Hud.SmallBarWidth && Hud.BossBarWidth > Hud.EliteBarWidth &&
            Hud.StanceBarWidth(king) == Hud.HealthBarWidth(king);
        bool thickness = Hud.SmallBarHeight == 4 && Hud.BossBarHeight == 6 && Hud.BossStanceHeight == Hud.BossBarHeight &&
            Hud.BossBarClearance == 27 && Hud.StanceBarHeight(king) == Hud.HealthBarHeight(king) &&
            Hud.StanceBarHeight(elite) == 0 &&
            Hud.HealthBarHeight(king) == Hud.BossBarHeight && Hud.HealthBarHeight(elite) == Hud.SmallBarHeight &&
            Hud.HealthBarHeight(weaver) == Hud.SmallBarHeight && Hud.HealthBarHeight(blade) == Hud.SmallBarHeight &&
            Hud.HealthBarHeight(king) > Hud.HealthBarHeight(elite);
        bool smallAtFull = !Hud.ShowsHealthBar(blade);
        blade.Life = blade.Health - 1;
        bool smallHurt = Hud.ShowsHealthBar(blade) && Hud.HealthBarWidth(blade) == Hud.SmallBarWidth;
        blade.Life = blade.Health;
        blade.Intent = Intent.Wind;
        bool smallWinding = Hud.ShowsHealthBar(blade);

        var room = new ExpeditionRoom
        {
            Depth = ExpeditionRun.Floors, Kind = ExpeditionRoomKind.Boss, Site = Site.Sanctuary,
            Name = "寂照寺 · 无面天王", Groups = [[Role.King]]
        };
        var bossRoom = new Battle(279);
        bossRoom.BeginRoom(room);
        AdvanceUntil(bossRoom, () => bossRoom.Boss != null);
        bool liveBoss = bossRoom.Boss is { Kind: Role.King } live &&
            Hud.ShowsHealthBar(live) && Hud.ShowsStanceBar(live);

        expect(bossMeters && eliteMeters && lengths && thickness && smallAtFull && smallHurt && smallWinding && liveBoss,
            "overhead bars: boss health and stance match at double width and thicker; elite stays longer than small mobs and has no stance bar");
    }
}
