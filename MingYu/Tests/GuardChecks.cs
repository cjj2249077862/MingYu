using Godot;
using System;
using System.Linq;

// Exercise the real GLB import and independent instances, even when headless.
static class GuardChecks
{
    public static void Run(Node parent, Action<bool,string> expect)
    {
        var stage = new Node3D();
        parent.AddChild(stage);
        try
        {
            foreach (var role in GuardModel.Roster)
            {
                CheckRole(stage,role,expect);
            }
            var horde = new GuardCast(stage);
            var game = new Battle(1);
            game.Begin(1);
            game.Foes.Clear();
            game.Doors.Clear();
            var x = new Mob(Role.Blade,Vector2.Zero,800) { SpawnTime=0 };
            game.Foes.Add(x);
            horde.Draw(game);
            var blade = horde.Find(x);
            x.Life = 0;
            game.Foes.Remove(x);
            horde.Draw(game);
            expect(horde.Find(x)==null && blade.Root.Visible,"a defeated actor is separate from the hit list");
            horde.Clear();
            expect(!blade.Root.Visible,"room reset clears the entire departing cast");
            var a = new Mob(Role.Blade,new(1,0),801) { SpawnTime=0 };
            game.Foes.Add(a);
            horde.Draw(game);
            expect(horde.Find(a)==blade && blade.Root.Visible && blade.Root.Position==Vector3.Right,
                "reused actor resets position and pose on entry");
            horde.Clear();
            Defeat(game,horde,expect);
        }
        finally { stage.Free(); }
    }

    static void Defeat(Battle game,GuardCast horde,Action<bool,string> expect)
    {
        game.Foes.Clear();
        for (int i=0; i<18; i++)
            game.Foes.Add(new Mob(Role.Blade,new(i*.1f,0),901+i)
                { SpawnTime=0, Launch=1.72f, Kick=Vector2.Right*13 });
        horde.Draw(game);
        var crowd=game.Foes.Select(foe=>(foe,actor:horde.Find(foe))).ToArray();
        foreach (var mob in game.Foes) mob.Life=0;
        game.Foes.Clear();
        horde.Draw(game);
        expect(crowd.Count(x=>x.actor.Weapon.Enabled)==4,"a mass clear releases at most four weapons");
        var (foe,actor)=crowd.First(x=>x.actor.Weapon.Enabled);
        actor.Fall(foe,.08,.08f,new(1,0),1.2f,1,.18f,.16f);
        var grip=actor.Tip-actor.Hand;
        actor.Fall(foe,.23,.23f,new(3,0),2.13f,1,1.13f,1.59f);
        Vector3 at=actor.Tip;
        actor.Fall(foe,.23,.23f,new(3,0),2.13f,1,1.13f,1.59f);
        expect(at.IsFinite() && actor.Tip.DistanceTo(at)<.0001f &&
            Math.Abs(grip.Length()-1.103f)<.02f && Math.Abs((at-actor.Hand).Length()-grip.Length())>.15f,
            "released blade has a separate trajectory that freezes during hit stop");
        horde.Clear();
        for (int i=0;i<crowd.Length;i++)
            game.Foes.Add(new Mob(Role.Blade,new(-1,0),1200+i) { SpawnTime=0 });
        horde.Draw(game);
        expect(crowd.All(x=>!x.actor.Weapon.Enabled &&
            Math.Abs(x.actor.Tip.DistanceTo(x.actor.Hand)-1.103f)<.02f),"pool resets grip on every previously disarmed soldier");
        horde.Clear();
    }

    static void CheckRole(Node3D stage, Role role, Action<bool,string> expect)
    {
        var model = new GuardModel(role);
        var actor = model.Take(stage);
        var bones = actor.Root.FindChildren("*","Skeleton3D",true,false).OfType<Skeleton3D>().Single();
        var player = actor.Root.FindChildren("*","AnimationPlayer",true,false).OfType<AnimationPlayer>().Single();
        var skins = actor.Root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
            .Where(s => s.MaterialOverride is ShaderMaterial).ToArray();
        bool compact = role is Role.Blade or Role.Pike or Role.Caster;
        bool correct = skins.All(s=>compact
            ? s.Skin==null && s.MaterialOverride is ShaderMaterial m && m.Shader.ResourcePath.EndsWith("Patrol.gdshader")
            : s.Skin!=null && s.MaterialOverride==StreetLight.Paint);
        expect(bones.GetBoneCount()>=26 && skins.Length>=2 && correct,
            $"{role} body and weapon use the intended skin");
        expect(player.GetAnimationList().Length>=15 && player.CallbackModeProcess==
            AnimationMixer.AnimationCallbackModeProcess.Manual,$"{role} manual clock and clip library");
        var mob = new Mob(role,Vector2.Zero,42) { SpawnTime = 0, Face = Vector2.Right };
        actor.Draw(mob,0);
        Vector3 here = actor.Tip;
        var duplicate = model.Take(stage);
        var target = new Mob(role,new(0,2),43) { SpawnTime=0, Face=Vector2.Left };
        duplicate.Draw(target,.33);
        expect(actor.Tip.IsEqualApprox(here) && !duplicate.Tip.IsEqualApprox(here),
            $"{role} simultaneous bodies have independent poses");
        var other = duplicate.Root.FindChildren("*","MeshInstance3D",true,false)
            .OfType<MeshInstance3D>().First(s=>s.MaterialOverride is ShaderMaterial);
        expect(skins.Any(s=>s.Mesh==other.Mesh),$"{role} instances share immutable mesh resources");
        if (compact)
        {
            var a = (ShaderMaterial)skins[0].MaterialOverride;
            var b = (ShaderMaterial)other.MaterialOverride;
            expect(a!=b && skins.All(s=>s.MaterialOverride==a) &&
                !a.GetShaderParameter("palette").AsVector4Array().SequenceEqual(b.GetShaderParameter("palette").AsVector4Array()),
                $"{role} shared geometry uses independent pose buffers");
        }
        model.Put(duplicate);
        var strike = role switch
        {
            Role.Pike or Role.Elite => Strike.Thrust,
            Role.Caster => Strike.Hex,
            Role.King => Strike.Cleave,
            _ => Strike.Slash
        };
        Attack(strike,actor,mob,player,expect);
        if (role==Role.Elite) Attack(Strike.Follow,actor,mob,player,expect);
        if (role==Role.Weaver) Conduct(actor,mob,player,expect);
        if (role==Role.King)
        {
            mob.Next=true;
            Attack(Strike.Cleave,actor,mob,player,expect);
            mob.Next=false;
            Attack(Strike.Follow,actor,mob,player,expect);
            Attack(Strike.Quake,actor,mob,player,expect);
            RoyalChecks.Duel(actor,mob,bones,player,expect);
            TempleChecks.Run(actor,player,expect);
        }
        model.Put(actor);
    }

    static void Attack(Strike attack,GuardRig actor,Mob mob,AnimationPlayer player,Action<bool,string> expect)
    {
        var role=mob.Kind;
        mob.Attack=attack;
        var skill=GuardStrike.Read(mob);
        mob.Intent=Intent.Wind; mob.Clock=mob.Duration=1;
        actor.Draw(mob,.1);
        mob.Clock=0;
        actor.Draw(mob,1.1);
        bool start=player.CurrentAnimation==skill.Name && Math.Abs(player.CurrentAnimationPosition-
            (mob.Guardable ? skill.Release : skill.Contact)/60.0)<.0001;
        if (mob.Guardable)
        {
            mob.Intent=Intent.Strike; mob.Clock=GuardState.Travel/2;
            actor.Draw(mob,1.15);
            start &= Math.Abs(player.CurrentAnimationPosition - (skill.Release+skill.Contact)/120.0)<.0001;
        }
        mob.Intent=Intent.Impact; mob.Clock=.16f-(mob.Guardable ? GuardState.Travel : 0);
        actor.Draw(mob,1.2);
        expect(start && Math.Abs(player.CurrentAnimationPosition-skill.Contact/60.0)<.0001,
            $"{role} wind, travel and contact follow the telegraph");
        Vector3 at = actor.Tip;
        actor.Draw(mob,1.2);
        expect(at.IsFinite() && actor.Hand.IsFinite() && actor.Crest.IsFinite() && actor.Tip.IsEqualApprox(at),
            $"{role} sockets freeze through hit stop");
        float reach = role switch
        {
            Role.Pike => 3.93f,
            Role.Elite => attack==Strike.Thrust ? 4.3f : 3.7f,
            Role.Weaver => 3.32f,
            Role.King when attack==Strike.Cleave => 5.53f,
            Role.King when attack==Strike.Follow => 5.38f,
            _ => 0
        };
        if (attack==Strike.Quake)
            expect(at.Y is > -.01f and < .071f && Math.Abs(at.X-5.96f)<.04f && Math.Abs(at.Z)<.04f,
                $"quake hits the floor on its ring {at}");
        if (reach>0)
            expect(Math.Abs(at.Z)<.05f && Math.Abs(at.X-reach)<.08f,
                $"{role} {attack} tip lines up with {reach}m warning {at}");
    }

    static void Conduct(GuardRig actor,Mob mob,AnimationPlayer player,Action<bool,string> expect)
    {
        var show = new PuppetShow { Master=mob };
        mob.Intent=Intent.Track;
        show.Begin(StageCue.Exchange,.98f);
        actor.Draw(mob,2,show);
        show.Remaining=.48f;
        actor.Draw(mob,2.5,show);
        var pull = actor.Hand;
        expect(player.CurrentAnimation=="Exchange" && pull.Y>2.72f,"the thread rises with the left hand");
        show.Remaining=.01f;
        actor.Draw(mob,2.97,show);
        show.Finish(.55f);
        actor.Draw(mob,2.98,show);
        expect(player.CurrentAnimation=="Idle","even late cancellations drop the exchange");
        show.Begin(StageCue.Sever,1.26f);
        actor.Draw(mob,3.7,show);
        show.Remaining=.31f;
        actor.Draw(mob,4.65,show);
        var high=actor.Hand;
        show.Remaining=.016f;
        actor.Draw(mob,4.944,show);
        show.Cuts++;
        show.Finish(2.02f);
        actor.Draw(mob,4.96,show);
        expect(player.CurrentAnimation=="Sever" && high.Y-actor.Hand.Y>1 &&
            Math.Abs(player.CurrentAnimationPosition-76/60.0)<.001f,"the strings snap on the cut");
        actor.Draw(mob,5.45,show);
        expect(player.CurrentAnimation=="Idle","return to idle after dropping the fan");
    }
}
