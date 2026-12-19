"""Reopen the six editable scenes. Compare the baked motion to the rig solver per frame."""
import math
from pathlib import Path
import sys

import bpy

here=Path(__file__).resolve().parent
sys.path[:0]=[str(here),str(here.parent/'Lion')]
sys.dont_write_bytecode=True
from build_guard import SOURCE,TARGET,check
from specter import Animator,NAMES
from takes import tracks


def inspect(role):
    bpy.ops.wm.open_mainfile(filepath=str(SOURCE/(role+'.blend')),load_ui=False,use_scripts=False)
    scene=bpy.context.scene
    rig=bpy.data.objects[role]
    parts=[obj for obj in rig.children if obj.type=='MESH']
    assert len(parts)==(3 if role=='King' else 2)
    assert scene.render.fps==60 and scene.frame_start==0 and scene.camera
    assert NAMES[role]+' · 动作索引' in bpy.data.texts
    assert rig.animation_data.action.name=='Idle'
    for part in parts:
        assert part.find_armature()==rig
        assert part.data.color_attributes.active_color.name=='Enamel'
        assert 'Finish' in part.data.uv_layers
        for v in part.data.vertices:
            assert 1<=len(v.groups)<=4 and abs(sum(q.weight for q in v.groups)-1)<.0001
            for entry in v.groups:
                assert part.vertex_groups[entry.group].name in rig.data.bones
    data=TARGET/(role+'.glb')
    clips=tracks(role)
    check(data,rig,clips,parts)
    assert set(a.name for a in bpy.data.actions)==set(t.name for t in clips)
    joints=rig.pose.bones
    solver=Animator(rig)
    frames=0
    peak=position_error=0.
    worst=None
    for take in clips:
        action=bpy.data.actions[take.name]
        # Clear a previous clip's optional translation tracks before sampling.
        rig.animation_data.action=None
        for bone in joints:
            bone.matrix_basis.identity()
        rig.animation_data.action=action
        assert tuple(action.frame_range)==(0.,float(take.last))
        if take.contact:
            assert action.pose_markers['Contact'].frame==take.contact
            if take.launch:
                assert action.pose_markers['Release'].frame==take.launch
            else:
                assert 'Release' not in action.pose_markers
        prev={}
        for k in range(take.last+1):
            scene.frame_set(k)
            solver.solve(take.sample(k))
            assert joints['Root'].head.length<.00001
            for b in joints:
                assert all(math.isfinite(x) for x in b.head) and all(math.isfinite(x) for x in b.tail)
                expected=solver.xyz[b.name]
                error=(expected-b.head).length
                position_error=max(position_error,error)
                assert error<.0002,(role,take.name,k,b.name,error)
                old=prev.get(b.name)
                q=b.rotation_quaternion.copy()
                if old is not None:
                    change=math.degrees(q.rotation_difference(old).angle)
                    change=min(change,360-change)
                    if change>peak:
                        peak=change
                        worst=(take.name,k,b.name)
                prev[b.name]=q
            frames+=1
    assert peak<95,(role,peak,worst)
    vertex_count=sum(len(o.data.vertices) for o in parts)
    triangles=sum(len(o.data.loop_triangles) for o in parts)
    print('REOPEN PASS',role,vertex_count,'verts',triangles,'triangles',len(joints),'joints',
          len(clips),'actions',frames,'samples','peak %.2f'%peak,worst,'error %.8f'%position_error,flush=True)
    return (vertex_count,triangles,len(joints),len(clips),frames)


if __name__=='__main__':
    roles=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    results=[inspect(name) for name in roles or NAMES]
    print('AUDIT PASS',len(results),'actors',*map(sum,zip(*results)))
