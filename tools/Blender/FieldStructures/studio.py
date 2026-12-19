"""Night-market studio: linked preview instances, cyclorama, lights and camera.

Studio objects are never exported. The original asset collections remain at
world origin; linked copies in "03 Night Studio" are moved for the hero shot.
"""
import math

import bpy
from mathutils import Vector

from materials import hex_to_linear_rgb

STAGE_COLLECTION = "03 Night Studio"
PREVIEW_PILLAR_POS = (-2.05, -0.28, 0.0)
PREVIEW_WALL_POS = (0.98, 0.24, 0.0)
PREVIEW_WALL_ROT_Z = math.radians(-7.0)


def _aim(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def _stage_material(name):
    mat = bpy.data.materials.get(name)
    if mat is not None:
        return mat
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()

    out = nodes.new("ShaderNodeOutputMaterial")
    out.location = (760, 80)
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (460, 80)
    tex = nodes.new("ShaderNodeTexCoord")
    tex.location = (-920, 80)

    # Slow cool cloud drift in the painted midnight cove.
    noise = nodes.new("ShaderNodeTexNoise")
    noise.location = (-650, 240)
    noise.noise_dimensions = "3D"
    noise.inputs["Scale"].default_value = 0.42
    noise.inputs["Detail"].default_value = 4.0
    noise.inputs["Roughness"].default_value = 0.56
    noise.inputs["Distortion"].default_value = 0.28
    ramp = nodes.new("ShaderNodeValToRGB")
    ramp.location = (-350, 250)
    ramp.color_ramp.interpolation = "EASE"
    low = ramp.color_ramp.elements[0]
    high = ramp.color_ramp.elements[1]
    low.position = 0.22
    low.color = (*hex_to_linear_rgb("07111e"), 1.0)
    high.position = 0.82
    high.color = (*hex_to_linear_rgb("15283c"), 1.0)

    # Fine stone-dust grain gives the sweep a tactile studio surface.
    grain = nodes.new("ShaderNodeTexNoise")
    grain.location = (-650, -220)
    grain.noise_dimensions = "3D"
    grain.inputs["Scale"].default_value = 11.0
    grain.inputs["Detail"].default_value = 3.0
    grain.inputs["Roughness"].default_value = 0.62
    bump = nodes.new("ShaderNodeBump")
    bump.location = (130, -240)
    bump.inputs["Strength"].default_value = 0.075
    bump.inputs["Distance"].default_value = 0.03

    links.new(tex.outputs["Object"], noise.inputs["Vector"])
    links.new(tex.outputs["Object"], grain.inputs["Vector"])
    links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
    links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    links.new(grain.outputs["Fac"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    # A painted midnight horizon: smooth vertical glow on the cove, independent
    # of light placement, so there is no hotspot or hard light-edge on the sweep.
    sep = nodes.new("ShaderNodeSeparateXYZ")
    sep.location = (-650, -520)
    height = nodes.new("ShaderNodeMapRange")
    height.location = (-420, -520)
    height.clamp = True
    height.inputs["From Min"].default_value = 0.0
    height.inputs["From Max"].default_value = 9.0
    height.inputs["To Min"].default_value = 0.0
    height.inputs["To Max"].default_value = 1.0
    sky = nodes.new("ShaderNodeValToRGB")
    sky.location = (-150, -520)
    sky.color_ramp.interpolation = "EASE"
    sky.color_ramp.elements[0].position = 0.0
    sky.color_ramp.elements[0].color = (*hex_to_linear_rgb("040a12"), 1.0)
    sky.color_ramp.elements[1].position = 1.0
    sky.color_ramp.elements[1].color = (*hex_to_linear_rgb("03070e"), 1.0)
    for position, color in (
        (0.10, "091728"), (0.24, "102a45"), (0.39, "1b3e5e"),
        (0.55, "102940"), (0.75, "071321"),
    ):
        stop = sky.color_ramp.elements.new(position)
        stop.color = (*hex_to_linear_rgb(color), 1.0)
    links.new(tex.outputs["Object"], sep.inputs["Vector"])
    links.new(sep.outputs["Z"], height.inputs["Value"])
    links.new(height.outputs["Result"], sky.inputs["Fac"])
    links.new(sky.outputs["Color"], bsdf.inputs["Emission Color"])
    bsdf.inputs["Emission Strength"].default_value = 0.80

    bsdf.inputs["Metallic"].default_value = 0.04
    bsdf.inputs["Roughness"].default_value = 0.47
    bsdf.inputs["Specular IOR Level"].default_value = 0.38
    if "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = 0.06
        bsdf.inputs["Coat Roughness"].default_value = 0.24
    mat.diffuse_color = (*hex_to_linear_rgb("121f30"), 1.0)
    return mat


def _make_cyclorama(stage_col):
    name = "Studio_Midnight_Cyclorama"
    if name in bpy.data.objects:
        return bpy.data.objects[name]
    rows = [(-15.0, -0.003), (-8.0, -0.003), (-2.0, -0.003), (2.0, -0.003), (4.2, -0.003)]
    radius = 4.0
    center_y, center_z = 4.2, 3.997
    arc_steps = 20
    for i in range(1, arc_steps + 1):
        t = -math.pi / 2.0 + (math.pi / 2.0) * i / arc_steps
        rows.append((center_y + radius * math.cos(t), center_z + radius * math.sin(t)))
    rows.extend([(8.2, 7.5), (8.2, 15.0)])
    half_width = 26.0
    verts = []
    for y, z in rows:
        verts.append((-half_width, y, z))
        verts.append((half_width, y, z))
    faces = []
    for i in range(len(rows) - 1):
        a, b = i * 2, i * 2 + 1
        c, d = (i + 1) * 2 + 1, (i + 1) * 2
        faces.append((a, b, c, d))
    mesh = bpy.data.meshes.new("Studio_Midnight_CycloramaMesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update(calc_edges=True)
    for poly in mesh.polygons:
        poly.use_smooth = True
    mesh.materials.append(_stage_material("STAGE_Midnight_Cove"))
    obj = bpy.data.objects.new(name, mesh)
    stage_col.objects.link(obj)
    return obj


def _make_area(stage_col, name, loc, target, energy, size, color, size_y=None):
    data = bpy.data.lights.new(name, type="AREA")
    data.energy = energy
    data.shape = "RECTANGLE" if size_y else "DISK"
    data.size = size
    if size_y:
        data.size_y = size_y
    data.color = color
    obj = bpy.data.objects.new(name, data)
    obj.location = loc
    _aim(obj, target)
    stage_col.objects.link(obj)
    return obj


def _make_point(stage_col, name, loc, energy, color, radius):
    data = bpy.data.lights.new(name, type="POINT")
    data.energy = energy
    data.color = color
    data.shadow_soft_size = radius
    obj = bpy.data.objects.new(name, data)
    obj.location = loc
    stage_col.objects.link(obj)
    return obj


def _make_preview(source, name, location, rot_z, stage_col):
    inst = source.copy()
    inst.data = source.data
    inst.name = name
    stage_col.objects.link(inst)
    inst.location = location
    inst.rotation_euler = (0.0, 0.0, rot_z)
    inst.hide_render = False
    inst.hide_set(False)
    return inst


def setup_studio(scene, stage_col, pillar_src, wall_src):
    """Hide canonical sources from render and add linked hero-preview copies."""
    pillar_src.hide_render = True
    pillar_src.hide_set(True)
    wall_src.hide_render = True
    wall_src.hide_set(True)

    pillar = _make_preview(pillar_src, "Preview_StonePillar", PREVIEW_PILLAR_POS, 0.0, stage_col)
    wall = _make_preview(wall_src, "Preview_StoneWall", PREVIEW_WALL_POS, PREVIEW_WALL_ROT_Z, stage_col)

    _make_cyclorama(stage_col)

    # Cool moon key, blue fill, amber and gold rim lights, backdrop wash.
    _make_area(stage_col, "Light_Moon_Key", (-4.8, -5.8, 7.4), (-0.4, -0.1, 0.95),
               1000.0, 4.4, (0.64, 0.79, 1.0))
    _make_area(stage_col, "Light_Blue_Fill", (5.8, -5.6, 3.6), (0.4, 0.0, 0.8),
               290.0, 5.0, (0.42, 0.60, 0.95))
    _make_area(stage_col, "Light_Gilt_Accent", (3.6, -5.8, 4.8), (0.6, 0.1, 1.2),
               280.0, 2.4, (1.0, 0.80, 0.55))
    _make_area(stage_col, "Light_Amber_Rim", (4.8, 3.8, 5.2), (0.2, 0.1, 1.0),
               1050.0, 3.2, (1.0, 0.63, 0.31))
    _make_area(stage_col, "Light_Gold_Top", (-2.6, 2.2, 7.2), (-0.3, 0.0, 1.15),
               500.0, 2.8, (1.0, 0.77, 0.50))
    _make_point(stage_col, "Light_Lantern_Glow",
                (PREVIEW_PILLAR_POS[0] - 0.12, PREVIEW_PILLAR_POS[1] - 0.55, 1.70),
                22.0, (1.0, 0.34, 0.08), 0.22)

    cam_data = bpy.data.cameras.new("StudioCamera")
    cam_data.lens = 55.0
    cam_data.sensor_width = 36.0
    cam_data.clip_start = 0.05
    cam_data.clip_end = 200.0
    cam = bpy.data.objects.new("Studio_Camera", cam_data)
    cam.location = (3.65, -9.45, 6.45)
    _aim(cam, (0.16, 0.16, 0.95))
    stage_col.objects.link(cam)
    scene.camera = cam
    return pillar, wall, cam


def configure_render(scene, output_path, draft=False, cpu=False):
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU" if cpu else "GPU"
    if not cpu:
        try:
            prefs = bpy.context.preferences.addons["cycles"].preferences
            prefs.compute_device_type = "CUDA"
            prefs.get_devices()
            found = False
            for device in prefs.devices:
                device.use = device.type == "CUDA"
                found = found or device.use
            if not found:
                scene.cycles.device = "CPU"
        except Exception as exc:  # portable fallback for machines without CUDA
            print(f"STUDIO note: CUDA unavailable ({exc}); using CPU", flush=True)
            scene.cycles.device = "CPU"

    scene.cycles.use_adaptive_sampling = True
    scene.cycles.use_denoising = True
    try:
        scene.cycles.denoiser = "OPENIMAGEDENOISE"
    except Exception:
        pass
    scene.cycles.max_bounces = 7
    scene.cycles.diffuse_bounces = 3
    scene.cycles.glossy_bounces = 3
    scene.cycles.transmission_bounces = 2
    scene.cycles.transparent_max_bounces = 4
    scene.cycles.adaptive_threshold = 0.035 if draft else 0.015
    scene.cycles.samples = 28 if draft else 112
    scene.cycles.adaptive_min_samples = 8 if draft else 24

    scene.render.resolution_x = 1800
    scene.render.resolution_y = 1200
    scene.render.resolution_percentage = 55 if draft else 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    scene.render.image_settings.color_depth = "8"
    scene.render.image_settings.compression = 25
    scene.render.film_transparent = False
    scene.render.use_file_extension = True
    scene.render.filepath = str(output_path)
    scene.render.use_compositing = True
    scene.render.use_sequencer = False

    scene.view_settings.view_transform = "AgX"
    scene.view_settings.exposure = 0.25
    scene.view_settings.gamma = 1.0
    try:
        scene.view_settings.look = "AgX - Medium High Contrast"
    except Exception:
        scene.view_settings.look = "None"

    # Deep navy ambient plus the luminous cove wash.
    world = bpy.data.worlds.get("World_Night_Studio")
    if world is None:
        world = bpy.data.worlds.new("World_Night_Studio")
        world.use_nodes = True
        bg = world.node_tree.nodes.get("Background")
        bg.inputs["Color"].default_value = (*hex_to_linear_rgb("0a1528"), 1.0)
        bg.inputs["Strength"].default_value = 0.18
    scene.world = world

    # Restrained optical bloom for the emissive lantern only.
    scene.use_nodes = True
    tree = scene.node_tree
    tree.nodes.clear()
    layers = tree.nodes.new("CompositorNodeRLayers")
    layers.location = (-320, 0)
    glare = tree.nodes.new("CompositorNodeGlare")
    glare.location = (-20, 0)
    glare.glare_type = "BLOOM"
    glare.quality = "HIGH"
    for key, value in (("Threshold", 1.35), ("Smoothness", 0.35), ("Strength", 0.28),
                       ("Size", 0.33), ("Saturation", 1.0)):
        if key in glare.inputs:
            glare.inputs[key].default_value = value
    composite = tree.nodes.new("CompositorNodeComposite")
    composite.location = (300, 0)
    tree.links.new(layers.outputs["Image"], glare.inputs["Image"])
    tree.links.new(glare.outputs["Image"], composite.inputs["Image"])
    return glare
