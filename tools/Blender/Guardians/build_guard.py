"""Rebuild a single Blender actor or a family of guards. See README for examples."""
import sys
from pathlib import Path
import json,struct,math
import bpy
import bmesh
HERE=Path(__file__).resolve().parent
sys.path[:0]=[str(HERE),str(HERE.parent/'Lion')]
sys.dont_write_bytecode=True
from build_lion import export
import studio
import geometry as geo
from forge import Cast
import specter,garments,visages,armsmith,takes,captain,opera,regalia,lotus

REPO=HERE.parents[2]
WORK=REPO/'output/runtime-check/guardian-studio'
SOURCE=REPO/'art-source/ghost-market'
TARGET=REPO/'MingYu/Art/Guardians'
FLAGS=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []


def shape(role):
    g=Cast()
    if role=='Blade':
        garments.imp(g)
        visages.imp(g)
    elif role=='Pike':
        garments.watch(g)
        visages.watch(g)
    elif role=='Caster':
        garments.diviner(g)
        visages.diviner(g)
    elif role=='Elite':
        captain.dress(g)
    elif role=='Weaver':
        opera.dress(g)
    elif role=='King':
        regalia.dress(g)
    else:
        raise KeyError(role)
    return g


def mesh(builder,name,material,cast,rig):
    obj=builder.build(name,material,cast,rig)
    obj.modifiers[0].name='Skin • '+rig.name
    # A left and right decorative casting can have opposite path winding.
    bm=bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    assert all(v.groups and len(v.groups)<=4 and abs(sum(u.weight for u in v.groups)-1)<.0001
               for v in obj.data.vertices)
    return obj


def check(filename,rig,clips,meshes):
    with filename.open('rb') as binary:
        magic,version,size,n,kind=struct.unpack('<4sIII4s',binary.read(20))
        assert magic==b'glTF' and version==2 and kind==b'JSON' and size==filename.stat().st_size
        data=json.loads(binary.read(n))
    joints={data['nodes'][i]['name'] for skin in data['skins'] for i in skin['joints']}
    assert joints==set(rig.data.bones.keys())
    assert len(data['meshes'])==len(meshes)
    for node in data['meshes']:
        for part in node['primitives']:
            required={'POSITION','NORMAL','TEXCOORD_0','COLOR_0','JOINTS_0','WEIGHTS_0'}
            assert required.issubset(part['attributes'])
    animations={a['name']:a for a in data['animations']}
    assert len(animations)==len(clips)
    for clip in clips:
        a=animations[clip.name]
        duration=max(data['accessors'][s['input']]['max'][0] for s in a['samplers'])
        assert math.isclose(duration,clip.last/60,abs_tol=.00001),clip.name
        for channel in a['channels']:
            name=data['nodes'][channel['target']['node']]['name']
            assert name in joints and name!='Root'
    print('GUARD VERIFIED',rig.name,len(animations),'takes',len(joints),'bones',size,'bytes',flush=True)


def setup_view(scene,camera,stage,rig,clips):
    role=rig.name
    focus={'Blade':(0,.182,1.18),'Pike':(-.235,.226,1.47),'Caster':(.016,.15,1.28),
           'Elite':(-.207,.196,1.31),'Weaver':(.125,.116,1.453),'King':(.361,.04,1.49)}
    size={'Blade':3.27,'Pike':3.86,'Caster':3.39,'Elite':3.92,'Weaver':4.05,'King':4.116}
    studio.view(camera,9 if role=='King' else 19,11,size[role],focus[role])
    scene.cycles.samples=6
    if '--test' in FLAGS:
        scene.cycles.samples=2
        scene.render.resolution_percentage=70
    studio.arrange(scene,stage,camera,clips)
    text=next(iter(bpy.data.texts))
    text.clear()
    text.name=specter.NAMES[role]+' · 动作索引'
    text.write('《鸣狱》  '+specter.NAMES[role]+'   60 fps\n\n'
               f'选中 {role}，在动作编辑器中切换动作。按 F12 查看灯光渲染。\n'
               'Weapon 是武器挂点，骨骼尾端是攻击提示位置。实际位移和伤害由游戏控制。\n\n')
    for name,action in clips.items():
        timing=' '.join(m.name+' '+str(m.frame) for m in action.pose_markers)
        text.write(f'{name:16} 0–{int(action.frame_range[1]):3}   {timing}\n')


def build(role):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.name='Ming Yu • '+role
    scene.render.fps=60
    scene.frame_start=0
    cast=bpy.data.collections.new('01 • '+specter.NAMES[role])
    scene.collection.children.link(cast)
    rig=specter.make(cast,role)
    mat=geo.material()
    mat.name='Ghost market • lacquer and porcelain'
    body=shape(role)
    weapon=Cast()
    armsmith.outfit(weapon,role,rig.data.bones['Weapon'].head_local)
    parts=[mesh(body,'Costume',mat,cast,rig),mesh(weapon,'Implement',mat,cast,rig)]
    if role=='King':
        wheel=Cast()
        lotus.mandorla(wheel)
        parts.append(mesh(wheel,'Halo',mat,cast,rig))
    print('GUARD MESH',role,sum(len(obj.data.vertices) for obj in parts),'vertices',
          sum(len(obj.data.loop_triangles) for obj in parts),'triangles',flush=True)
    actions,clips=takes.bake(rig,scene)
    stage=bpy.data.collections.new('02 • Studio')
    scene.collection.children.link(stage)
    camera=studio.setup(scene,stage)
    bpy.context.preferences.filepaths.save_version=0
    source,target=(SOURCE,TARGET) if '--publish' in FLAGS else (WORK,WORK)
    for folder in [WORK,source,target]:
        folder.mkdir(parents=True,exist_ok=True)
    model=target/(role+'.glb')
    export(cast,model)
    check(model,rig,clips,parts)
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=rig
    rig.select_set(True)
    rig.animation_data.action=actions['Idle']
    scene.frame_set(0)
    setup_view(scene,camera,stage,rig,actions)
    bpy.ops.wm.save_as_mainfile(filepath=str(source/(role+'.blend')),compress=True)
    if '--render' in FLAGS or '--test' in FLAGS:
        scene.render.filepath=str(WORK/(role+'.png'))
        bpy.ops.render.render(write_still=True)


if __name__=='__main__':
    roster=[r for r in FLAGS if not r.startswith('--')]
    for role in roster or list(specter.NAMES):
        build(role)
