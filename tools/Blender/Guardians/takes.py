"""Bake frame-exact motion with contact and end-of-wind markers."""
from math import degrees,isfinite
from functools import partial
from dataclasses import dataclass
import bpy
from geometry import V,Z
from actions import write_track
from specter import Animator
import patrol
import drill
import recoil
import choreography as play
import judgment
import dethroned
import edict


@dataclass
class Take:
    name: str
    last: int
    sample: object
    contact: int=0
    launch: int=0


def walking(role,p,period=36):
    idle=144 if role=='King' else 96
    result=[Take('Idle',idle,lambda f:patrol.breathe(p,f/idle,role))]
    def walk(x,y):
        return lambda f:patrol.travel(p,f/period,role,x,y)
    for name,x,y in [('Advance',0,1),('Retreat',0,-1),('CrossL',-1,0),('CrossR',1,0)]:
        result.append(Take(name,period,walk(x,y)))
    return result


def injuries(p,role):
    clips=[
        Take('SweepL',17,partial(recoil.swipe,p,side=-1)),
        Take('SweepR',17,partial(recoil.swipe,p,side=1))]
    for name in ('Crush','Catch','Struck','Repelled','Shock','Brace'):
        if (name=='Catch' and role not in ('Blade','Caster')) or \
           (name=='Brace' and role in ('Blade','Caster')) or (name=='Repelled' and role=='Caster'):
            continue
        clips.append(Take(name,24,partial(recoil.stagger,p,kind=name)))
    for name in ('Topple','Fold','Spin'):
        clips.append(Take(name,31,partial(recoil.collapse,p,mode=name)))
    return clips


def tracks(role):
    p=patrol.ready(role)
    if role=='King':
        clips=[Take('Sentinel',144,partial(judgment.throne,p))]
        for name,wrath in [('Idle',False),('Wrath',True)]:
            clips.append(Take(name,144,partial(judgment.wait,p,wrath=wrath)))
            clips.append(Take('Pursue' if wrath else 'Advance',48,partial(judgment.move,p,wrath=wrath)))
        return clips+[
            Take('Cleave',111,partial(judgment.hew,p),66,60),
            Take('Double',111,partial(judgment.hew,p,linked=True),66,60),
            Take('Follow',84,partial(judgment.reverse,p),35,29),
            Take('Quake',143,partial(judgment.quake,p),84,77),
            Take('LowCleave',111,partial(judgment.hew,p,low=True),66,60),
            Take('LowDouble',111,partial(judgment.hew,p,linked=True,low=True),66,60),
            Take('LowQuake',143,partial(judgment.quake,p,low=True),84,77),
            Take('Repelled',23,partial(dethroned.repel,p)),
            Take('Turned',23,partial(dethroned.repel,p,second=True)),
            Take('Counter',21,partial(dethroned.echo,p,gold=False)),
            Take('Marked',21,partial(dethroned.echo,p,gold=True)),
            Take('Break',18,partial(dethroned.sink,p,heavy=True),18,14),
            Take('Buckle',18,partial(dethroned.sink,p,heavy=False),18,14),
            Take('Kneel',60,lambda f:dethroned.kneel(p,f/60)),
            Take('Rise',19,partial(dethroned.rise,p)),
            Take('LastBow',31,partial(dethroned.last_bow,p))
        ]+[c for c in injuries(p,role) if c.name in ('SweepL','SweepR','Crush','Struck','Shock')]+[
            Take('Rush',96,partial(edict.rush,p),48,42),
            Take('Verdict',126,partial(edict.verdict,p),60,54),
            Take('Rain',180,partial(edict.rain,p),92)
        ]
    if role=='Weaver':
        return walking(role,p)+[Take('Cut',94,partial(play.cut_silk,p),59,53),
                                Take('Exchange',86,partial(play.exchange,p),59,46),
                                Take('Sever',104,partial(play.snip,p),76,67)]+injuries(p,role)
    if role=='Elite':
        return walking(role,p)+[Take('Thrust',96,partial(play.lunge,p),62,56),
                                Take('Follow',67,partial(play.backswing,p),35,29)]+injuries(p,role)
    skill={'Blade':Take('Cut',73,partial(drill.cut,p),46,40),
           'Pike':Take('Thrust',89,partial(drill.thrust,p),62,56),
           'Caster':Take('Invoke',95,partial(drill.invoke,p),67,57)}[role]
    return walking(role,p)+[skill]+injuries(p,role)


def bake_motion(rig,solver,clip):
    action=bpy.data.actions.new(clip.name)
    action.use_fake_user=True
    action.slots.new('OBJECT',rig.name)
    if clip.contact:
        # An unblockable cast has only a Contact apex; no Release marker.
        if clip.launch:
            action.pose_markers.new('Release').frame=clip.launch
        action.pose_markers.new('Contact').frame=clip.contact
    tracks={n:[] for n in solver.axes if n!='Root' and not n.startswith('Grip')}
    travel=[]
    offsets={name:[] for name in tracks if name in ('Weapon','Wheel') or name.startswith('Ray')}
    greatest=(0,'',0)
    for f in range(clip.last+1):
        solver.solve(clip.sample(f))
        travel.append(solver.axes['Hips'].transposed()@(solver.xyz['Hips']-solver.points['Hips']))
        for name,positions in offsets.items():
            parent=solver.rot[solver.parents[name]]
            positions.append(solver.axes[name].transposed()@parent.transposed()@
                             (solver.xyz[name]-solver.start(name)))
        for name,values in tracks.items():
            q=solver.local(name)
            assert all(isfinite(x) for x in q)
            if values:
                if q.dot(values[-1])<0:
                    q.negate()
                greatest=max(greatest,(degrees(values[-1].rotation_difference(q).angle),name,f))
            values.append(q)
        if f==clip.contact and f>0:
            tip=solver.xyz['Weapon']+solver.rot['Weapon']@Z*solver.rest['Weapon'].length
            print('IMPACT',rig.name,clip.name,tuple(round(x,4) for x in tip))
    write_track(action,'Hips','location',travel)
    for name,positions in offsets.items():
        if any(v.length>1e-6 for v in positions):
            write_track(action,name,'location',positions)
    for name,values in tracks.items():
        write_track(action,name,'rotation_quaternion',values)
    print('TAKE',clip.name,clip.last,'fastest rotation %.2f'%greatest[0],*greatest[1:])
    return action


def bake(rig,scene):
    solver=Animator(rig)
    rig.animation_data_create()
    clips=tracks(rig.name)
    actions={c.name:bake_motion(rig,solver,c) for c in clips}
    rig.animation_data.action=actions['Idle']
    scene.frame_end=clips[0].last
    scene.frame_set(0)
    bpy.context.view_layer.update()
    print('GUARD CLIPS',len(actions),sum(c.last+1 for c in clips),'samples')
    return actions,clips
