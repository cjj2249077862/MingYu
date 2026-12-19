using System;
using Godot;

// The north wall previously hid the hand and crown in both temple layouts.
// Inspect the animated sockets and the projection used by cursor aiming.
static class TempleChecks
{
    const float Dt = 1/60f;
    const float Scale = 1600 / FollowCamera.Width;

    public static void Run(GuardRig actor, AnimationPlayer player, Action<bool,string> expect)
    {
        var frame = new FollowCamera();
        frame.Reset(Battlefield.Dojo);
        var origin = new Vector2(5.194f,-6.042f);
        var king = new Mob(Role.King,origin,314)
            { SpawnTime = 0, Face = new Vector2(-1,-.173f).Normalized() };
        var hero = new Vector2(3.876f,-6.27f);
        frame.Track(Battlefield.Dojo,hero,Dt,[king]);
        var bottom = FollowCamera.Project(new(0,Battlefield.Dojo.Z),0,frame.Shot,Scale,FollowCamera.TemplePitch);
        expect(frame.Shot == TempleFrame.Drill && bottom.Y < 794,
            "fixed temple shot still leaves room for the control hints at the near rail");
        foreach (var (attack, linked, clip) in new[] {
            (Strike.Cleave,false,"LowCleave"), (Strike.Cleave,true,"LowDouble"), (Strike.Quake,false,"LowQuake") })
        {
            king.Attack = attack;
            king.Next = linked;
            var rail = Sample(actor,king,frame.Shot,player,clip,expect);
            king.Pos = Vector2.Zero;
            var open = Sample(actor,king,Vector2.Zero,player,clip[3..],expect);
            expect(rail.DistanceTo(open) < .002f, $"{clip} and its open stance have identical reach at contact");
            king.Pos = origin;
        }
        king.Place = origin;
        king.Pos = Vector2.Zero;
        expect(GuardStrike.Read(king).Name=="LowQuake",
            "the windup origin locks the take while the actor or camera moves");
        Campaign(king,expect);
    }

    static Vector3 Sample(GuardRig actor,Mob king,Vector2 shot,AnimationPlayer player,string clip,
        Action<bool,string> expect)
    {
        actor.Reset();
        king.Place = king.Pos;
        var motion = GuardStrike.Read(king);
        int wind = king.Guardable ? motion.Release : motion.Contact;
        king.Duration = wind * Dt;
        bool clear = true, timed = true;
        for (int i=0; i<=motion.Contact; i++)
        {
            king.Intent = i==motion.Contact ? Intent.Impact : i < wind ? Intent.Wind : Intent.Strike;
            king.Clock = king.Intent switch
            {
                Intent.Wind => (wind-i)*Dt,
                Intent.Strike => (motion.Contact-i)*Dt,
                _ => .16f-(king.Guardable ? GuardState.Travel : 0)
            };
            actor.Draw(king,i/60.0);
            var point = actor.Hand;
            var hand = FollowCamera.Project(new(point.X,point.Z),point.Y,shot,Scale,FollowCamera.TemplePitch);
            clear &= hand.Y > 10;
            timed &= player.CurrentAnimation == clip &&
                Math.Abs(player.CurrentAnimationPosition - i/60.0)<.0001;
        }
        expect(clear && timed,$"{clip} keeps the sword hand visible and follows every frame to contact");
        return actor.Tip-Figure.W(king.Pos);
    }

    static void Campaign(Mob king,Action<bool,string> expect)
    {
        king.Pos = new(10.664f,-3.774f);
        Vector2 hero = new(13,6.337f);
        var field = Battlefield.For(Rooms.Finale,false);
        var camera = new FollowCamera();
        var original = new FollowCamera();
        camera.Reset(field);
        original.Reset(field);
        bool smooth = true;
        Mob[] foes = [king];
        for (int frame=0;frame<150;frame++)
        {
            var before = camera.Shot;
            camera.Track(field,hero,Dt,foes);
            original.Track(field,hero,Dt);
            var cursor = FollowCamera.Project(hero,0,camera.Shot,Scale,FollowCamera.TemplePitch);
            smooth &= camera.Center == original.Center && camera.Shot.DistanceTo(before) < .19f &&
                hero.DistanceTo(FollowCamera.Ground(cursor,camera.Shot,Scale,FollowCamera.TemplePitch)) < .001f;
        }
        var high = FollowCamera.Project(king.Pos,5.95f,camera.Shot,Scale,FollowCamera.TemplePitch);
        var near = FollowCamera.Project(hero,0,camera.Shot,Scale,FollowCamera.TemplePitch);
        expect(smooth && high.Y > 70 && near.Y < 766 && near.X < 1460,
            "temple tracking protects the wrist, cursor and retreat without changing awareness");
        var last = camera.Shot;
        camera.Track(field,Vector2.Zero,0,foes);
        bool paused = camera.Shot == last;
        king.Life = 0;
        var beforeBow = camera.Center;
        camera.Track(field,Vector2.Zero,Dt,foes);
        bool follows = camera.Center.DistanceTo(beforeBow) > .001f && camera.Shot == camera.Center;
        camera.Track(field,Vector2.Zero,Dt,[]);
        expect(paused && follows && camera.Shot == camera.Center,
            "expanded temple freezes its shot on pause and keeps following smoothly after the last bow");
    }
}
