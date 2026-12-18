using System;
using Godot;

// Check the actual imported point, not the source pose or its animation name.
static class RoyalChecks
{
    public static void Duel(GuardRig actor,Mob king,Skeleton3D bones,AnimationPlayer player,Action<bool,string> expect)
    {
        int rotor=bones.FindBone("Rotor");
        bool complete=rotor>=0;
        for (int i=0;i<12;i++) complete &= bones.FindBone($"Ray{i:00}")>=0;
        expect(complete,"twelve separate sections surround the king");

        king.Intent=Intent.Track;
        actor.Draw(king,2,null,true);
        var crown=bones.GetBonePose(rotor);
        actor.Draw(king,2.28,null,true);
        expect(player.CurrentAnimation=="Sentinel" && !bones.GetBonePose(rotor).IsEqualApprox(crown),
            "menu keeps the king breathing and the wheel turning");
        king.Life=king.Health*.5f;
        actor.Draw(king,2.76);
        expect(player.CurrentAnimation=="Struck","a hit at the phase boundary still reads as a hit");
        actor.Draw(king,2.985);
        crown=bones.GetBonePose(rotor);
        actor.Draw(king,2.985);
        expect(player.CurrentAnimation=="Wrath" && crown.IsEqualApprox(bones.GetBonePose(rotor))
            && crown.Basis.Scale.X>1.10f,"second phase expands the wheel and hit stop holds its phase");

        king.Intent=Intent.Impact; king.Attack=Strike.Cleave; king.Clock=.06f;
        king.Next=true;
        actor.Repel(king,3);
        actor.Draw(king,3);
        var at=actor.Tip;
        actor.Draw(king,3.04);
        king.Next=false;
        king.Intent=Intent.Wind; king.Attack=Strike.Follow; king.Duration=.49f; king.Clock=.455f;
        actor.Draw(king,3.095);
        expect(player.CurrentAnimation=="Repelled" && actor.Tip.Y>at.Y+1,
            "the first blade deflects in the correct direction as the next windup begins");
        king.Clock=.38f;
        actor.Draw(king,3.17);
        expect(player.CurrentAnimation=="Follow","return to the second warning before the next parry window");
        king.Intent=Intent.Impact; king.Clock=.06f;
        king.Life-=20;
        actor.Repel(king,3.65);
        actor.Draw(king,3.65);
        actor.Draw(king,3.677);
        expect(player.CurrentAnimation=="Turned","parrying the return swing is readable through passive damage");
        foreach (var tier in new[]{CounterTier.Normal,CounterTier.Marked})
        {
            king.Recoil=CounterImpact.Recoil;
            king.RecoilTier=tier;
            actor.Draw(king,tier==CounterTier.Normal ? 3.69 : 3.93);
            expect(player.CurrentAnimation==(tier==CounterTier.Normal ? "Counter" : "Marked"),
                $"king reads {tier} on first counter frame");
        }

        king.Intent=Intent.Broken;
        king.CounterBroken=true;
        king.RecoilTier=CounterTier.Break;
        king.RecoilDir=Vector2.Left;
        king.Clock=CounterImpact.BrokenTime;
        var start=king.Pos;
        Vector3 planted=default;
        bool clear=true, stable=true;
        float drift=0;
        for (int f=0;f<=150;f++)
        {
            king.Clock=CounterImpact.BrokenTime-f/60f;
            king.Recoil=Math.Max(0,CounterImpact.Recoil-f/60f);
            if (f==61) { king.Shock=.126f; king.Life-=40; }
            else king.Shock=0;
            actor.Draw(king,4+f/60.0);
            if (f<18) clear &= actor.Tip.Y>.09f;
            if (f==18) planted=actor.Tip;
            if (f>=18 && f<=130)
            {
                drift=Math.Max(drift,planted.DistanceTo(actor.Tip));
                stable &= actor.Root.Position.IsEqualApprox(Figure.W(start));
            }
            if (f==140) expect(player.CurrentAnimation=="Rise","regain footing in the existing recovery window");
        }
        expect(clear && planted.Y is > -.01f and < .071f,$"blade lands at 300 ms {planted}");
        expect(stable && drift<.018f,$"grounded sword stays put during the stun including extra hits, drift {drift:F5}m");
        king.Intent=Intent.Track;
        king.CounterBroken=false;
        actor.Draw(king,6.6);
        expect(player.CurrentAnimation=="Wrath" && king.Pos==start,"end of break returns to the correct stance");
        actor.Fall(king,6.78,.16f,king.Pos,0,1,0,0);
        expect(player.CurrentAnimation=="LastBow","the king falls in place");
    }
}
