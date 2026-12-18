"""Blender entry point. All paths are relative to this repository, not the user's startup file."""
import sys
from pathlib import Path
import bpy

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True
import geometry as geo
import harness, portrait, lion, limbs, skeleton, studio, actions, verify_asset

REPO = HERE.parents[2]
WORK = REPO / 'output/runtime-check/lion-studio'
SOURCE = REPO / 'art-source/bronze-lion'
TARGET = REPO / 'MingYu/Art/Lion'
FLAGS = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []


def assemble():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.name = 'Ming Yu • Bronze Lion'
    scene.render.fps = 60
    scene.frame_start = 0
    collection = bpy.data.collections.new('01 • Bronze Lion')
    scene.collection.children.link(collection)
    rig = skeleton.make_armature(collection)
    mat = geo.material()
    for name, parts in [('Face', [portrait.build]), ('Gorget', [harness.cuirass]),
                        ('Lion', [lion.pauldron, lion.offhand]), ('Tassets', [harness.tassets]),
                        ('Arms', [limbs.arms]), ('Boots', [limbs.legs]), ('Scarlet', [harness.scarf])]:
        builder = geo.Builder()
        for part in parts:
            part(builder)
        builder.build(name, mat, collection, rig)
    triangles = sum(len(o.data.loop_triangles) for o in collection.objects if o.type=='MESH')
    print('LION MESH', triangles,'triangles',len(rig.pose.bones),'bones',flush=True)
    return rig, collection


def export(collection, path):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in collection.objects:
        obj.select_set(True)
    result = bpy.ops.export_scene.gltf(
        filepath=str(path), use_selection=True, export_format='GLB', export_yup=True,
        export_texcoords=True, export_normals=True, export_materials='NONE', export_vertex_color='ACTIVE',
        export_all_vertex_colors=False, export_skins=True, export_leaf_bone=False,
        export_animations=True, export_animation_mode='ACTIONS', export_force_sampling=True,
        export_anim_single_armature=True, export_merge_animation='NONE',
        export_frame_range=False, export_optimize_animation_size=True,
        export_optimize_animation_keep_anim_armature=False,
        export_cameras=False, export_lights=False, export_morph=False)
    assert 'FINISHED' in result


def main():
    WORK.mkdir(parents=True, exist_ok=True)
    rig, collection = assemble()
    scene = bpy.context.scene
    takes = actions.bake(rig,scene)
    stage = bpy.data.collections.new('02 • Lighting and floor')
    scene.collection.children.link(stage)
    cam = studio.setup(scene,stage)
    bpy.context.preferences.filepaths.save_version = 0
    project, game = (SOURCE,TARGET) if '--publish' in FLAGS else (WORK,WORK)
    for folder in [project,game]:
        folder.mkdir(parents=True,exist_ok=True)
    asset = game/'BronzeLion.glb'
    export(collection,asset)
    verify_asset.verify(asset,rig,collection)
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    rig.animation_data.action = takes['Idle']
    scene.frame_set(0)
    studio.arrange(scene,stage,cam,takes)
    bpy.ops.wm.save_as_mainfile(filepath=str(project/'BronzeLion.blend'),compress=True)
    if '--render' in FLAGS:
        scene.render.filepath = str(WORK/'model.png')
        bpy.ops.render.render(write_still=True)

if __name__ == '__main__':
    main()
