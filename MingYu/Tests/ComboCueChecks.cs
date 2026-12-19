using System;
using Godot;

// The linked-attack warning is presentation over states the enemy AI has
// already committed to. These checks read those states, then drive real mobs
// through Think/Prepare/Impact. No attack timing is changed by the cue.
static class ComboCueChecks
{
    const float Dt = 1f / 60f;
    static bool At(AttackChainState state, int total, int hit, bool handoff = false) =>
        state.Total == total && state.Hit == hit && state.Handoff == handoff && state.Active;

    static void PureStates(Action<bool, string> expect)
    {
        var blade = new Mob(Role.Blade, Vector2.Zero, 1, true) { SpawnTime = 0 };
        var weaver = new Mob(Role.Weaver, Vector2.Zero, 2) { SpawnTime = 0 };
        var elite = new Mob(Role.Elite, Vector2.Zero, 3) { SpawnTime = 0 };
        var king = new Mob(Role.King, Vector2.Zero, 4) { SpawnTime = 0 };
        var lamp = new Mob(Role.Lantern, Vector2.Zero, 5) { SpawnTime = 0 };
        blade.Next = false; blade.Attack = Strike.Slash; blade.Intent = Intent.Wind;
        weaver.Next = false; weaver.Attack = Strike.Slash; weaver.Intent = Intent.Wind;
        bool singleMobsQuiet = !EnemyAttackChain.Read(blade).Active && !EnemyAttackChain.Read(weaver).Active && weaver.Elite;
        lamp.Next = true; lamp.Attack = Strike.Cleave; lamp.Intent = Intent.Wind;
        bool lampQuiet = !EnemyAttackChain.Read(lamp).Active;

        elite.Next = true; elite.Attack = Strike.Thrust; elite.Intent = Intent.Wind;
        bool opening = At(EnemyAttackChain.Read(elite), 2, 1);
        elite.Intent = Intent.Strike;
        opening &= At(EnemyAttackChain.Read(elite), 2, 1);
        // First hit has resolved, second is already owed: advance the warning
        // immediately so it stays visible while the player decides to press E.
        elite.Intent = Intent.Impact;
        bool handoff = At(EnemyAttackChain.Read(elite), 2, 2, true);
        elite.Next = false; elite.Attack = Strike.Follow; elite.Intent = Intent.Wind;
        bool follow = At(EnemyAttackChain.Read(elite), 2, 2);
        elite.Intent = Intent.Strike;
        follow &= At(EnemyAttackChain.Read(elite), 2, 2);
        elite.Intent = Intent.Impact;
        bool settled = !EnemyAttackChain.Read(elite).Active;
        elite.Intent = Intent.Rest;
        settled &= !EnemyAttackChain.Read(elite).Active;
        float savedLife = elite.Life; elite.Life = 0;
        bool deadQuiet = !EnemyAttackChain.Read(elite).Active;
        elite.Life = savedLife;
        elite.Next = true; elite.Attack = Strike.Thrust; elite.Intent = Intent.Impact;
        bool handoffNeedsCommit = At(EnemyAttackChain.Read(elite), 2, 2, true);
        elite.Next = false;
        handoffNeedsCommit &= !EnemyAttackChain.Read(elite).Active;
        elite.Intent = Intent.Broken;
        bool brokenQuiet = !EnemyAttackChain.Read(elite).Active;

        // Unawakened King (legacy routes and scripted demonstrations): only
        // the old low-health cleave is followed by a return blow.
        king.Life = king.Health * .5f; king.Next = true; king.Attack = Strike.Cleave; king.Intent = Intent.Wind;
        bool legacyOpening = At(EnemyAttackChain.Read(king), 2, 1);
        king.Next = false; king.Attack = Strike.Follow; king.Intent = Intent.Wind;
        bool legacyFollow = At(EnemyAttackChain.Read(king), 2, 2);
        bool nullSafe = !EnemyAttackChain.Read(null).Active;

        // Awakened King: Double and Triple share the same display.
        king.Mind = new BossMind { FollowUps = 1 };
        king.Next = true; king.Attack = Strike.Cleave; king.Intent = Intent.Wind;
        bool doubleOpen = At(EnemyAttackChain.Read(king), 2, 1);
        king.Intent = Intent.Impact;
        bool doubleHandoff = At(EnemyAttackChain.Read(king), 2, 2, true);
        king.Mind.FollowUps = 0; king.Next = false; king.Attack = Strike.Follow; king.Intent = Intent.Wind;
        bool doubleFollow = At(EnemyAttackChain.Read(king), 2, 2);
        king.Intent = Intent.Impact;
        bool doubleDone = !EnemyAttackChain.Read(king).Active;

        king.Mind.FollowUps = 2; king.Next = true; king.Attack = Strike.Cleave; king.Intent = Intent.Wind;
        bool tripleOpen = At(EnemyAttackChain.Read(king), 3, 1);
        king.Intent = Intent.Impact;
        bool tripleToSecond = At(EnemyAttackChain.Read(king), 3, 2, true);
        king.Mind.FollowUps = 1; king.Next = true; king.Attack = Strike.Follow; king.Intent = Intent.Wind;
        bool tripleSecond = At(EnemyAttackChain.Read(king), 3, 2);
        king.Intent = Intent.Strike;
        tripleSecond &= At(EnemyAttackChain.Read(king), 3, 2);
        king.Intent = Intent.Impact;
        bool tripleToThird = At(EnemyAttackChain.Read(king), 3, 3, true);
        king.Mind.FollowUps = 0; king.Next = false; king.Attack = Strike.Verdict; king.Intent = Intent.Wind;
        bool tripleThird = At(EnemyAttackChain.Read(king), 3, 3);
        king.Intent = Intent.Strike;
        tripleThird &= At(EnemyAttackChain.Read(king), 3, 3);
        king.Intent = Intent.Impact;
        bool tripleDone = !EnemyAttackChain.Read(king).Active;

        king.Mind.FollowUps = 0; king.Next = false; king.Intent = Intent.Wind;
        bool awakenedSinglesQuiet = true;
        foreach (var single in new[] { Strike.Cleave, Strike.Quake, Strike.Rush, Strike.Rain })
        {
            king.Attack = single;
            awakenedSinglesQuiet &= !EnemyAttackChain.Read(king).Active;
        }
        king.Mind.FollowUps = 2; king.Next = true; king.Attack = Strike.Cleave; king.Intent = Intent.Broken;
        bool awakenedBrokenQuiet = !EnemyAttackChain.Read(king).Active;

        float row2 = Hud.ChainGlyphRowWidth(2, Hud.ChainAlertGlyphRadius, Hud.ChainAlertGlyphStep);
        float row3 = Hud.ChainGlyphRowWidth(3, Hud.ChainAlertGlyphRadius, Hud.ChainAlertGlyphStep);
        bool glyphs =
            Hud.ChainBadgeHeight(new(2, 1, false)) == Hud.ChainFirstHeight &&
            Hud.ChainBadgeHeight(new(2, 2, false)) == Hud.ChainSecondHeight &&
            Hud.ChainBadgeHeight(new(3, 2, true)) == Hud.ChainSecondHeight &&
            Hud.ChainBadgeHeight(new(3, 3, false)) == Hud.ChainSecondHeight &&
            Hud.ChainSecondHeight > Hud.ChainFirstHeight &&
            Hud.ChainSecondGlyphRadius > Hud.ChainFirstGlyphRadius &&
            Hud.ChainAlertHeight > Hud.ChainSecondHeight &&
            Hud.ChainAlertGlyphRadius > Hud.ChainSecondGlyphRadius &&
            row3 > row2 && row2 > Hud.ChainGlyphRowWidth(2, Hud.ChainFirstGlyphRadius, Hud.ChainFirstGlyphStep) &&
            Hud.ChainAlertHeight > 0;
        expect(singleMobsQuiet && lampQuiet && opening && handoff && follow && settled && deadQuiet &&
            handoffNeedsCommit && brokenQuiet && legacyOpening && legacyFollow && nullSafe,
            "linked cue state: only committed two-hit attacks flag; first -> handoff/second -> quiet when resolved, broken or dead");
        expect(doubleOpen && doubleHandoff && doubleFollow && doubleDone &&
            tripleOpen && tripleToSecond && tripleSecond && tripleToThird && tripleThird && tripleDone &&
            awakenedSinglesQuiet && awakenedBrokenQuiet,
            "linked cue state: awakened double stays 2 hits; triple advances 1/3 -> 2/3 -> 3/3 with handoffs; singles and broken stay quiet");
        expect(glyphs,
            "linked cue glyphs: one blade per committed hit, wider rows for triple, larger hotter follow-up seal");
    }

    static Mob Standalone(Battle battle, Role role, Vector2 at)
    {
        battle.Doors.Clear();
        battle.Wave = battle.Waves;
        battle.Foes.Clear();
        var foe = new Mob(role, at, 7) { SpawnTime = 0 };
        battle.Foes.Add(foe);
        battle.Player.Life = 100000;
        return foe;
    }

    static void LiveElite(Action<bool, string> expect)
    {
        var battle = new Battle(279);
        battle.Begin(Rooms.Finale);
        battle.Player.Pos = new(0, 2.2f);
        battle.Player.Face = Vector2.Down;
        var elite = Standalone(battle, Role.Elite, new(0, -.8f));
        int warnings = 0;
        battle.Audio += sound => { if (sound == Sound.ChainWarning) warnings++; };
        bool opening = false, handoff = false, secondWind = false, secondStrike = false, quietAfter = false;
        for (int frame = 0; frame < 1200 && elite.Alive; frame++)
        {
            battle.Step(Dt, new(Vector2.Zero, elite.Pos));
            var state = EnemyAttackChain.Read(elite);
            if (At(state, 2, 1) && elite.Attack == Strike.Thrust &&
                elite.Intent is Intent.Wind or Intent.Strike or Intent.Impact)
                opening = true;
            if (At(state, 2, 2, true) && elite.Attack == Strike.Thrust && elite.Intent == Intent.Impact)
                handoff = true;
            if (At(state, 2, 2) && elite.Attack == Strike.Follow && elite.Intent == Intent.Wind)
                secondWind = true;
            if (At(state, 2, 2) && elite.Attack == Strike.Follow && elite.Intent == Intent.Strike)
                secondStrike = true;
            if (secondStrike && !state.Active)
            {
                quietAfter = elite.Intent == Intent.Impact && elite.Attack == Strike.Follow && !elite.Next;
                break;
            }
        }
        expect(opening && handoff && secondWind && secondStrike && quietAfter && warnings == 1,
            "linked cue live elite: captain thrust shows 1/2, handoff and follow sweep keep 2/2; one two-tick follow-up sound");
    }

    static void LiveKing(Action<bool, string> expect)
    {
        var battle = new Battle(279);
        battle.Begin(Rooms.Finale);
        battle.Player.Pos = new(0, 2.4f);
        battle.Player.Face = Vector2.Down;
        var king = Standalone(battle, Role.King, new(0, -1.3f));
        int warnings = 0;
        battle.Audio += sound => { if (sound == Sound.ChainWarning) warnings++; };
        bool earlyQuiet = true;
        for (int frame = 0; frame < 900 && king.Sequence < 1; frame++)
        {
            battle.Step(Dt, new(Vector2.Zero, king.Pos));
            earlyQuiet &= !EnemyAttackChain.Read(king).Active;
        }
        // Cross the real second-phase threshold without touching any timing.
        king.Life = king.Health * .5f;
        bool linkedOpening = false, handoff = false, secondWind = false, secondStrike = false, quietAfter = false;
        for (int frame = 0; frame < 3600 && king.Alive; frame++)
        {
            battle.Step(Dt, new(Vector2.Zero, king.Pos));
            var state = EnemyAttackChain.Read(king);
            if (At(state, 2, 1) && king.Next && king.Attack == Strike.Cleave &&
                king.Intent is Intent.Wind or Intent.Strike or Intent.Impact)
                linkedOpening = true;
            if (At(state, 2, 2, true) && king.Next && king.Attack == Strike.Cleave && king.Intent == Intent.Impact)
                handoff = true;
            if (At(state, 2, 2) && king.Attack == Strike.Follow && king.Intent == Intent.Wind)
                secondWind = true;
            if (At(state, 2, 2) && king.Attack == Strike.Follow && king.Intent == Intent.Strike)
                secondStrike = true;
            if (secondStrike && !state.Active)
            {
                quietAfter = king.Intent == Intent.Impact && king.Attack == Strike.Follow && !king.Next;
                break;
            }
        }
        expect(earlyQuiet && linkedOpening && handoff && secondWind && secondStrike && quietAfter && warnings == 1,
            "linked cue live legacy king: full-health single cleave stays unmarked and silent; linked cleave -> return strike shows 1/2 -> 2/2, one warning, then quiet");
    }

    static void LiveAwakenedTriple(Action<bool, string> expect)
    {
        var battle = new Battle(279);
        battle.Begin(Rooms.Finale);
        battle.Doors.Clear(); battle.Wave = battle.Waves; battle.Foes.Clear();
        var king = new Mob(Role.King, Vector2.Zero, 7) { SpawnTime = 0, Stagger = 0 };
        battle.AwakenKing(king);
        king.Life = king.Health * .5f; // Wrath opens with Rain, then the first Triple.
        battle.Foes.Add(king);
        int warnings = 0;
        battle.Audio += sound => { if (sound == Sound.ChainWarning) warnings++; };
        bool first = false, toSecond = false, second = false, toThird = false, third = false, quiet = false, wrongCount = false;
        for (int frame = 0; frame < 6000 && king.Alive; frame++)
        {
            battle.Player.Pos = king.Pos + new Vector2(3.8f, 0);
            battle.Player.Face = Vector2.Left;
            battle.Player.Invincible = 1e9f;
            battle.Step(Dt, new Command(Vector2.Zero, king.Pos));
            var state = EnemyAttackChain.Read(king);
            if (!state.Active)
            {
                if (third && king.Attack == Strike.Verdict && king.Intent == Intent.Impact)
                {
                    quiet = true;
                    break;
                }
                continue;
            }
            if (state.Total != 3) { wrongCount = true; continue; }
            if (At(state, 3, 1) && king.Attack == Strike.Cleave && !state.Handoff) first = true;
            if (At(state, 3, 2, true) && king.Attack == Strike.Cleave) toSecond = true;
            if (At(state, 3, 2) && king.Attack == Strike.Follow && king.Intent == Intent.Wind) second = true;
            if (At(state, 3, 3, true) && king.Attack == Strike.Follow) toThird = true;
            if (At(state, 3, 3) && king.Attack == Strike.Verdict && king.Intent == Intent.Wind) third = true;
        }
        expect(!wrongCount && first && toSecond && second && toThird && third && quiet && warnings == 2,
            "linked cue live awakened king: Rain stays unmarked and silent; real Triple advances 1/3 -> handoff 2/3 -> 3/3 with two follow-up sounds, clears after Verdict");
    }

    static void WarningBounds(Action<bool, string> expect)
    {
        var e = new Mob(Role.King, Vector2.Zero, 1) { Attack = Strike.Cleave, Intent = Intent.Wind,
            Duration = 1, Clock = 1, AttackDist = 5.53f, Angle = 1.07f, Aim = Vector2.Right };
        expect(AttackWarnings.Active(e) && AttackWarnings.Charge(e) == 0 &&
            e.Covers(new(5.60f,0)) && !e.Covers(new(5.62f,0)) &&
            e.Covers(Vector2.FromAngle(1.10f)) && !e.Covers(Vector2.FromAngle(1.12f)),
            "cinnabar: sweep includes contact margins on radius and both sides");
        e.Clock = 0;
        float windEnd = AttackWarnings.Charge(e);
        e.Intent = Intent.Strike; e.Clock = GuardState.Travel;
        bool continuous = AttackWarnings.Active(e) && windEnd == AttackWarnings.Charge(e);
        e.Intent = Intent.Broken;
        expect(continuous && !AttackWarnings.Active(e), "cinnabar: no restart on travel, clears on break");
        e.Intent = Intent.Wind; e.Attack = Strike.Thrust;
        bool lance = e.Covers(new(5.62f,.57f)) && !e.Covers(new(5.64f,0)) && !e.Covers(new(1,.59f));
        e.Attack = Strike.Rush;
        expect(lance && e.Covers(new(1,.71f)) && !e.Covers(new(1,.73f)) && !e.Covers(new(-.01f,0)),
            "cinnabar: distinct lance and rush half-widths, captured origin and tip");
        e.Attack = Strike.Quake; e.Mind = new(); e.Clock = .1f;
        bool disk = AttackWarnings.Active(e) && e.Covers(Vector2.Left * 5.6f) && !new Battle().ParryCue(e);
        e.Attack = Strike.Rain;
        expect(disk && !AttackWarnings.Active(e), "cinnabar: quake all around, rain only at independent landings");
    }

    public static void Run(Action<bool, string> expect)
    {
        WarningBounds(expect);
        PureStates(expect);
        LiveElite(expect);
        LiveKing(expect);
        LiveAwakenedTriple(expect);
    }
}
