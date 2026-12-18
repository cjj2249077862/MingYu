using Godot;
using System.Linq;

// A silk thread is a live reference. A snapped thread leaves no invisible
// damage zone. No move that already has a red tell can be exchanged.
sealed partial class Battle
{
    void DirectPlay(float dt)
    {
        var show = Play;
        var master = show.Master;
        if (master == null) return;
        if (!master.Alive)
        {
            for (int i = 0; i < show.Actors.Length; i++) show.Release(i);
            show.Finish(0);
            Doors.Clear();
            Wave = Waves;
            return;
        }
        if (master.SpawnTime > 0) return;
        for (int i = 0; i < show.Actors.Length; i++)
        {
            if (show.Actors[i] is { Alive: true }) continue;
            show.Release(i);
            if (show.Cue != StageCue.Idle || show.Recovery > 1.1f) continue;
            var actor = Foes.FirstOrDefault(e => !e.Bound && e.Alive && e.SpawnTime <= 0 &&
                e.Kind is Role.Pike or Role.Blade && e.Intent is Intent.Track or Intent.Rest);
            if (actor == null) continue;
            actor.Bound = true;
            show.Actors[i] = actor;
        }
        if (show.Cue != StageCue.Idle)
        {
            master.Face = Dir(Player.Pos - master.Pos, master.Face);
            Dec(ref show.Remaining, dt);
            if (show.Cue == StageCue.Exchange) ExchangeActors();
            else SeverThreads();
            return;
        }

        Dec(ref show.Recovery, dt);
        if (show.Recovery > 0 || master.Intent != Intent.Track || master.Stagger > 0 ||
            !Camera.InCombatView(master.Pos) || SlowMotion.Active) return;
        if (!show.NextCut)
        {
            var actor = show.Actors.FirstOrDefault(a => a != null && a.Stagger <= 0 &&
                a.Intent == Intent.Track && a.Pos.DistanceTo(master.Pos) > 2.4f && Camera.InCombatView(a.Pos));
            if (actor != null)
            {
                show.Partner = actor;
                actor.Kick = Vector2.Zero;
                show.Begin(StageCue.Exchange, .98f);
                SoundAt(Sound.Spool);
                return;
            }
        }
        int marked = 0;
        for (int i = 0; i < show.Actors.Length; i++)
        {
            if (show.Actors[i] is not Mob a || !Camera.InCombatView(a.Pos)) continue;
            show.Marks[i] = a.Pos; // Lock the ground now, even if the puppet moves.
            show.Threatened[i] = true;
            marked++;
        }
        if (marked == 0) return;
        show.Begin(StageCue.Sever, 1.26f);
        SoundAt(Sound.Spool);
    }

    void ExchangeActors()
    {
        var show = Play;
        var partner = show.Partner;
        var master = show.Master;
        if (!partner.Alive || partner.Stagger > 0 || !Camera.InCombatView(partner.Pos))
        {
            show.Finish(.55f);
            return;
        }
        if (show.Remaining > 0) return;
        (master.Pos, partner.Pos) = (partner.Pos, master.Pos);
        partner.Kick = Vector2.Zero;
        master.Face = Dir(Player.Pos - master.Pos, master.Face);
        partner.Face = Dir(Player.Pos - partner.Pos, partner.Face);
        Fx(Effect.ThreadStep, master.Pos, 1.5f, .5f, 0xffcf73, end: partner.Pos);
        SoundAt(Sound.Pluck);
        show.Swaps++;
        show.Finish(1.08f);
    }

    void SeverThreads()
    {
        var show = Play;
        if (!show.Threatened.Contains(true)) { show.Finish(.65f); return; }
        if (show.Remaining > 0) return;
        bool covered = false;
        for (int i = 0; i < show.Actors.Length; i++)
        {
            if (!show.Threatened[i]) continue;
            var at = show.Marks[i];
            Fx(Effect.CutStrings, at, PuppetShow.Radius, .43f, 0xff5365);
            covered |= Player.Pos.DistanceSquaredTo(at) <= PuppetShow.Radius * PuppetShow.Radius;
            show.Release(i);
        }
        if (covered) Hurt(show.Master, 112, false);
        SoundAt(Sound.Pluck);
        show.Cuts++;
        show.Finish(2.02f);
    }
}
