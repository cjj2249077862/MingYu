"""Non-exported camera, seamless floor and three-point lighting for inspection."""
from math import sin, cos, radians as deg
import bpy
from geometry import V


def aim(obj, point):
    obj.rotation_euler = (V(point) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def setup(scene, collection):
    cam = bpy.data.objects.new('Orthographic • portrait', bpy.data.cameras.new('Turntable'))
    collection.objects.link(cam)
    scene.camera = cam
    cam.data.type = 'ORTHO'
    view(cam, 19, 9, 3.53, (.142,-.045,1.19))
    for name,at,energy,color,size in [
        ('Key', (3.7,4.2,6.4), 530, (1,.82,.67), 3.0),
        ('Fill', (-3.2,3.0,3.7), 265, (.64,.74,1), 4.2),
        ('Rim', (-1.2,-3.5,4), 510, (1,.62,.29), 2.2)]:
        light = bpy.data.lights.new(name,'AREA')
        light.energy, light.color, light.size = energy, color, size
        lamp = bpy.data.objects.new(name,light)
        collection.objects.link(lamp)
        lamp.location = at
        aim(lamp,(0,0,1.25))
    mesh = bpy.data.meshes.new('Slate')
    mesh.from_pydata([(-160,-160,-.012),(160,-160,-.012),(160,160,-.012),(-160,160,-.012)],[],[(0,1,2,3)])
    floor = bpy.data.objects.new('Studio ground • not exported',mesh)
    collection.objects.link(floor)
    mat = bpy.data.materials.new('Slate blue')
    mat.diffuse_color = (.093,.117,.158,1)
    mesh.materials.append(mat)
    world = bpy.data.worlds.new('Warm studio')
    scene.world = world
    world.color = (.31,.345,.42)
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 9
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 2
    scene.render.resolution_x = scene.render.resolution_y = 900
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Medium High Contrast'
    scene.render.image_settings.file_format = 'PNG'
    scene.render.use_file_extension = True
    return cam


def view(cam, yaw, pitch, size, focus=(0,0,1.19)):
    a, b = deg(yaw), deg(pitch)
    cam.location = V(focus)+V((sin(a)*cos(b), cos(a)*cos(b), sin(b))) * 10
    aim(cam,focus)
    cam.data.ortho_scale = size


def arrange(scene,stage,cam,clips):
    # Open on the character in solid vertex-color shading. Helpers stay in
    # the file for F12, but never cover the model while posing or go to Godot.
    stage.hide_viewport = True
    scene.render.filepath = '//preview/'
    for screen in bpy.data.screens:
        for area in screen.areas:
            space = area.spaces.active
            if area.type == 'VIEW_3D':
                space.shading.type = 'SOLID'
                space.shading.color_type = 'VERTEX'
                space.shading.show_cavity = True
                space.shading.cavity_type = 'WORLD'
                space.shading.show_specular_highlight = False
                space.overlay.show_extras = False
                space.overlay.show_relationship_lines = False
                space.overlay.show_floor = False
                space.overlay.show_axis_x = False
                space.overlay.show_axis_y = False
                space.overlay.show_cursor = False
                space.region_3d.view_perspective = 'ORTHO'
                space.region_3d.view_distance = 4.8
                space.region_3d.view_location = (.16,-.04,1.19)
                space.region_3d.view_rotation = cam.rotation_euler.to_quaternion()
            elif screen.name == 'Layout' and area.type=='DOPESHEET_EDITOR':
                space.mode = 'ACTION'
                space.show_region_ui = False
    note = bpy.data.texts.new('铜狮镇卫 · 动作索引')
    note.write('《鸣狱》 0.1.9    铜狮镇卫    60 fps\n\n'
               '选中 Warden，在动作编辑器切换下列动作。默认循环为 Idle。\n'
               '按 F12 查看灯光渲染。选择姿态模式可调整骨骼。\n'
               'Grip_R 为金臂，Grip_L 为扶钟手。钟、锁链、跳跃高度和战斗特效由游戏驱动。\n'
               '场景中只有角色和检查灯光。March 系列只取下半身进行叠加。\n\n')
    for name,action in clips.items():
        note.write(f'{name:16} 0–{int(action.frame_range[1])}\n')
