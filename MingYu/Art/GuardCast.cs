using System;
using System.Collections.Generic;
using Godot;
using static System.MathF;

// A room can show an outgoing wave and freshly spawned reinforcements at once.
// Keep a defeated body until its animation ends, then recycle its entire rig.
sealed class GuardCast
{
    public const float Lifetime = .52f;
    const int MaxLooseWeapons = 4;
    readonly Node3D root;
    readonly Dictionary<Role,GuardModel> models = new();
    readonly Dictionary<Mob,GuardRig> active = new();
    readonly List<Mob> removed = new();
    readonly List<(Mob foe, GuardRig actor, double start, bool slowed)> departing = new();

    public GuardCast(Node3D parent)
    {
        root = parent;
        foreach (Role role in GuardModel.Roster) models.Add(role,new(role));
    }

    public Vector2? SwordRest { get; private set; }
    public GuardRig Find(Mob foe) => active.GetValueOrDefault(foe);

    public void Repel(int id,double time)
    {
        foreach (var (foe,actor) in active)
            if (foe.Id == id) { actor.Repel(foe,time); return; }
    }

    public void Clear()
    {
        foreach (var actor in active.Values) actor.Model.Put(actor);
        foreach (var (_,actor,_,_) in departing) actor.Model.Put(actor);
        SwordRest = null;
        active.Clear();
        departing.Clear();
        removed.Clear();
    }

    public void Draw(Battle b, double? titleTime = null)
    {
        double now = titleTime ?? b.WorldClock;
        foreach (var e in b.Foes)
        {
            if (e.Lamp) continue;
            var model = models[e.Kind];
            if (!active.TryGetValue(e,out var actor))
            {
                actor = model.Take(root);
                active.Add(e,actor);
            }
            actor.Draw(e,now,b.Play,titleTime.HasValue);
            if (e.Boss && e.CounterBroken && e.Clock <= CounterImpact.SwordTime && SwordRest == null)
            {
                var tip = actor.Tip;
                SwordRest = new(tip.X,tip.Z);
            }
            if (e.Boss && !e.CounterBroken) SwordRest = null;
        }
        removed.Clear();
        int loose = 0;
        foreach (var body in departing)
            if (body.actor.Weapon.Enabled) loose++;
        foreach (var (e,actor) in active)
        {
            if (e.Alive) continue;
            // The mass clear and a fully charged smash can disarm a few
            // defeated soldiers. Leave space to see the next red warning.
            if (!e.Tough && e.Launch>=1.3f && loose<MaxLooseWeapons &&
                (e.Launch<1.6f ? e.Id%2==0 : e.Id%3==1))
            {
                actor.Weapon.Arm(true);
                loose++;
            }
            // Defeated targets of 万鬼归寂 sample their launch on ImpactClock,
            // which eases them back while hit fragments linger. Living foes,
            // the shockwave, timers and all combat positions keep WorldClock.
            bool slowed = e.ImpactStamp >= 0;
            departing.Add((e,actor,slowed ? b.ImpactClock : now,slowed));
            removed.Add(e);
        }
        foreach (var e in removed) active.Remove(e);
        for (int i=departing.Count-1; i>=0; i--)
        {
            var (e,actor,start,slowed) = departing[i];
            float age = (float)((slowed ? b.ImpactClock : now)-start);
            if (age >= Lifetime)
            {
                actor.Model.Put(actor);
                departing.RemoveAt(i);
                continue;
            }
            float k = age/Lifetime;
            if (e.Boss)
            {
                // The king stays on his mark. The sword, armor and fragments
                // fall in the baked action, before the room can finish.
                actor.Fall(e,now,age,e.Pos,0,Max(.025f,1-Mathf.SmoothStep(.75f,1,k)),0,0);
                continue;
            }
            var axis = Battle.Dir(e.Kick,-e.Face);
            float power = e.Launch*(e.Light ? 1 : .61f);
            float distance = power > 0 ? (1-(1-k)*(1-k))*(.86f+2.09f*power) : k*1.9f;
            var p = e.Pos+axis*distance;
            if (power > 0 || !b.Field.Fixed) p = b.Bounds(p);
            float height = power > 0 ? 4*k*(1-k)*(.62f+.97f*power) : Sin(PI*k)*1.15f;
            float side = e.Face.Cross(axis);
            float spin = Sin(e.Id*13f);
            float roll = side*power*(k*1.66f+.28f*Exp(-12*k)) + spin*power*k*.55f;
            float tilt = k*(1.45f+.92f*power);
            if (power > 1.5f)
            {
                if (e.Id%3==0) tilt = -k*3.86f;
                if (e.Id%3==1) { roll += Sign(spin)*k*2.6f; tilt *= .56f; }
            }
            actor.Fall(e,now,age,p,height,Max(.04f,1-Mathf.SmoothStep(.61f,1,k)),tilt,roll);
        }
    }
}
