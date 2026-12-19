using Godot;
using System;
using static System.MathF;

sealed partial class Battle
{
    void Hurt(Mob source, int damage, bool canGuard, Vector2? impactFrom = null, float invincibility = .48f, float shove = .23f)
    {
        var h = Player;
        if (h.Invincible > 0 || h.Life <= 0) return;
        Vector2 toward = Dir((impactFrom ?? source.Pos) - h.Pos, h.Face);
        bool facing = h.Face.Dot(toward) > .33f;
        if (Training && source.Boss && canGuard) h.Guard.Record(h.Action == Move.Guard, facing);
        if (canGuard && h.Action == Move.Guard && facing)
        {
            if (h.Guard.Perfect)
            {
                h.Guard.Close(); h.Counter = Fighter.CounterWindow; h.GiveEnergy(); h.Invincible = .18f;
                // Identify the weapon that met the bell even in a packed wave.
                Effects?.Invoke(new(Effect.Defend, h.Pos + toward * .79f, default, 2.4f, .37f,
                    0xffcf59, TargetId: source.Id));
                Fx(Effect.Text, h.Pos, 1, .85f, 0xffdb79, "完美格挡");
                if (h.Has(Gift.Shatter)) { source.Mark = 4; if (!source.Tough) source.Stagger = .8f; }
                Break(source, source.Boss ? source.Attack switch
                {
                    Strike.Verdict => 45, Strike.Rush => 38, _ => 30
                } : 30);
                if (source.Tough)
                {
                    SlowMotion.Start();
                    Fx(Effect.Sparks, h.Pos + toward * .82f, 1, .44f, 0xffcb54, end: toward);
                }
                SoundAt(source.Tough ? Sound.Parry : Sound.Ding);
                Freeze(.092f, .16f);
                return;
            }
            float cost = h.Has(Gift.Iron) ? 15 : 25;
            if (h.Stamina >= cost)
            {
                h.Stamina -= cost; h.EnergyRegen = .6f; damage = (int)Round(damage * .3f);
                Fx(Effect.Hit, h.Pos + toward * .4f, 1, .23f, 0x88d6ed);
                SoundAt(Sound.Guard);
            }
            else
            {
                h.Stun = .4f; h.Action = Move.Free; Fx(Effect.Text, h.Pos, 1, .75f, 0xff7952, "失衡");
            }
        }
        h.Life = Math.Max(0, h.Life - damage); h.Invincible = invincibility; h.Flash = .28f; h.Combo = 0;
        h.Pos = MoveBody(h.Pos, -toward * shove, BodyRadius);
        Cause = EnemyName(source.Kind);
        Fx(Effect.Damage, h.Pos, 1, .57f, 0xff613d, "−" + damage);
        SoundAt(Sound.Hurt); Shake?.Invoke(.14f);
        if (h.Life == 0) SlowMotion.Reset();
        if (h.Life == 0 && Training) { h.Life = 900; Fx(Effect.Text, h.Pos, 1, 1, 0xffdb79, "练习 · 复原"); }
    }
    public static string EnemyName(Role role) => role switch { Role.Pike => "枪卫", Role.Blade => "刀鬼", Role.Caster => "投符鬼",
        Role.Elite => "巡街统领", Role.Weaver => "傀儡戏师", Role.Lantern => "招魂灯塔", _ => "无面天王" };
    internal bool Break(Mob e, int amount, bool counter = false)
    {
        if (!e.Alive || !e.Boss || e.Intent == Intent.Broken) return false;
        e.Stance = Max(0, e.Stance - amount);
        if (e.Stance > 0) return false;
        e.Intent = Intent.Broken; e.Clock = CounterImpact.BrokenTime; e.Next = false;
        e.CounterBroken = counter;
        CancelAwakenedCast(e);
        // The E finisher has its own sound and the boss bar already shows the break.
        if (!counter) { Fx(Effect.Text, e.Pos, 1, 1, 0xffd354, "破势"); SoundAt(Sound.Crack); }
        return true;
    }
    void Deal(Mob e, int value, Vector2 force, bool active = true, bool gold = false, bool counter = false,
        float launch = 0, int strikeId = 0)
    {
        if (!e.Alive) return;
        if (e.Intent == Intent.Broken) value = (int)Round(value * 1.25f);
        e.Life = Max(0, e.Life - value); e.Shock = .126f; e.Launch = launch;
        if (active) { Player.ComboLeft = 2.5f; Player.Best = Math.Max(Player.Best, ++Player.Combo); }
        if (!e.Tough && !e.Lamp)
        {
            e.Kick += force * (e.Light ? 1 : .32f);
            if (e.Light && force.Length() > 1.8f)
            {
                e.Stagger = .28f; if (force.Length() > 9) e.Air = .39f;
                e.Intent = Intent.Track; e.Clock = .28f;
            }
        }
        if (!counter && strikeId == 0) Fx(Effect.Hit, e.Pos, gold ? 1.6f : .8f, .2f, gold ? 0xffbd29 : 0xffdd84);
        var offset = new Vector2(rand.NextSingle() * .44f - .22f, e.Boss ? -1.45f : 0);
        if (counter && e.Tough) offset.X += e.Pos.X > 8 ? -1.6f : 1.6f;
        Effects?.Invoke(new(Effect.Damage, e.Pos + offset, default, gold ? 1.25f : 1, .63f,
            gold ? 0xffca48 : 0xfff4db, value.ToString(), StrikeId: strikeId));
        if (!e.Alive)
        {
            // The branching-room exit symbols are born from the last body
            // that actually died, even when a delayed ring or orbiting bell
            // delivered the final hit rather than a swing from the hero.
            LastKillAt = e.Pos;
            LastKillHeight = e.Tough ? 1.05f : .78f;
            if (e.Lamp) return; // Its collapse is resolved once, after the swing or shockwave.
            if (e.Boss) CancelAwakenedCast(e);
            if (Assault != null) Assault.Fallen++;
            Kills++;
            if (launch > 0) Fx(Effect.Embers, e.Pos, launch, .49f, 0xffc157, end: Dir(force, e.Face));
            else Fx(Effect.Smash, e.Pos, 1.4f, .52f, 0x392c49, "", Dir(force, e.Face));
        }
    }
}
