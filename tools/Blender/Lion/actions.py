"""Bake deterministic FK tracks. Only the Hips joint translates. Root stays at the origin."""
from dataclasses import dataclass
from math import degrees, isfinite
from functools import partial
import bpy
from posing import Rig
import movement as mv
import strikes as hit


@dataclass
class Clip:
    name: str
    last: int
    sample: object
    moment: tuple = None

    def time(self, frame):
        if self.moment is None:
            return frame/60
        contact_frame, seconds, duration = self.moment
        if frame <= contact_frame:
            return seconds*frame/contact_frame
        return seconds+(duration-seconds)*(frame-contact_frame)/(self.last-contact_frame)


CLIPS = [
    Clip('Idle',144,mv.idle),
    Clip('Ready',144,mv.ready),
    Clip('Run',30,mv.run),
    Clip('Retreat',30,partial(mv.run,dy=-1)),
    Clip('StepLeft',30,partial(mv.run,dx=-1,dy=0)),
    Clip('StepRight',30,partial(mv.run,dx=1,dy=0)),
    Clip('March',42,mv.march),
    Clip('MarchBack',42,partial(mv.march,dy=-1)),
    Clip('MarchLeft',42,partial(mv.march,dx=-1,dy=0)),
    Clip('MarchRight',42,partial(mv.march,dx=1,dy=0)),
    Clip('Dash',11,mv.dash),
    Clip('Stagger',24,mv.stagger),
    Clip('Guard',72,mv.brace),
    Clip('Deflect',18,mv.deflect),
    Clip('SweepOut',22,partial(hit.sweep,hand=1), (5,5/60,.36)),
    Clip('SweepBack',22,partial(hit.sweep,hand=-1), (5,5/60,.36)),
    Clip('Finisher',31,partial(hit.slam,heavy=False), (16,.26,.52)),
    Clip('Charge',42,hit.charge),
    Clip('FullCharge',48,hit.hold),
    Clip('Heavy',32,partial(hit.slam,heavy=True), (13,.22,.54)),
    Clip('Pull',19,hit.pull,(9,.15,.31)),
    Clip('Punch',25,partial(hit.punch,kind='Punch'), (12,.20,.42)),
    Clip('Counter',25,partial(hit.punch,kind='Counter'), (9,.15,.42)),
    Clip('Toll',37,partial(hit.punch,kind='Toll'), (21,.35,.62))
]


def write_track(action, joint, prop, values):
    path = f'pose.bones["{joint}"].{prop}'
    for i, coords in enumerate(zip(*values)):
        if max(coords)-min(coords) < 1e-6 and (abs(coords[0])<1e-6 or abs(coords[0]-1)<1e-6):
            continue
        track = action.fcurves.new(data_path=path,index=i,action_group=joint)
        points = track.keyframe_points
        points.add(len(coords))
        points.foreach_set('co',[n for f,x in enumerate(coords) for n in (f,x)])
        for point in points:
            point.interpolation = 'LINEAR'
        track.update()


def soften(clip,values):
    # Ease elbow acceleration on rapid reversals. Contact, endpoints and the
    # suspended apex are authored keys, never averaged past the strike.
    anchors = {0,clip.last}
    if clip.moment and not clip.name.startswith('Sweep'):
        anchors.add(clip.moment[0])
    if clip.name in ('Finisher','Heavy'):
        anchors.add(8 if clip.name=='Finisher' else 5)
    for _ in range(2):
        source = list(values)
        for i,q in enumerate(source):
            if i not in anchors:
                a,b = source[i-1],source[i+1]
                values[i] = q.slerp(a.slerp(b,.5),.56)


def make_action(rig,solver,clip):
    action = bpy.data.actions.new(clip.name)
    action.use_fake_user = True
    action.slots.new('OBJECT', rig.name)
    if clip.moment:
        marker = action.pose_markers.new('Contact' if not clip.name.startswith('Sweep') else 'Sweep begins')
        marker.frame = clip.moment[0]
    rotations = {n: [] for n in solver.axes if n!='Root' and not n.startswith('Grip')}
    travel = []
    highest = (0,'',0)
    for f in range(clip.last+1):
        solver.solve(clip.sample(clip.time(f)))
        travel.append(solver.axes['Hips'].transposed() @ (solver.xyz['Hips']-solver.points['Hips']))
        for name, values in rotations.items():
            q = solver.local(name)
            assert all(isfinite(x) for x in q)
            if values:
                if q.dot(values[-1])<0:
                    q.negate()
            values.append(q)
    write_track(action,'Hips','location',travel)
    for name,values in rotations.items():
        if name.startswith(('Upper_', 'Fore_','Shoulder_','Pauldron_')):
            soften(clip,values)
        for f,(a,b) in enumerate(zip(values,values[1:])):
            highest = max(highest,(degrees(a.rotation_difference(b).angle),name,f+1))
        write_track(action,name,'rotation_quaternion',values)
    print('BAKE', clip.name, clip.last, 'largest step %.1f'%highest[0],*highest[1:])
    return action


def bake(rig,scene):
    solver = Rig(rig)
    rig.animation_data_create()
    actions = {clip.name:make_action(rig,solver,clip) for clip in CLIPS}
    rig.animation_data.action = actions['Idle']
    scene.frame_end = CLIPS[0].last
    scene.frame_set(0)
    bpy.context.view_layer.update()
    print('LION ACTIONS',len(actions),'clips',sum(c.last+1 for c in CLIPS),'samples',flush=True)
    return actions
