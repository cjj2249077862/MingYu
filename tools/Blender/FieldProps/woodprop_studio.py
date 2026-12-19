"""In-memory product-photography rig for the preview PNGs.

Nothing in this module is exported or saved into WoodProps.blend.  The source
file stays at the origin; light-weight copies of its meshes are staged after
the .blend and GLBs have been written.
"""
from __future__ import annotations

import math
import time
from pathlib import Path

import bpy
from mathutils import Vector

from woodprop_materials import srgb


def _look_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def _area_light(collection, name, location, target, energy, color_hex, size, shape="DISK", size_y=None):
    data = bpy.data.lights.new(name, "AREA")
    data.shape = shape
    data.size = size
    if shape == "RECTANGLE" and size_y is not None:
        data.size_y = size_y
    data.energy = energy
    data.color = srgb(color_hex)[:3]
    obj = bpy.data.objects.new(name, data)
    collection.objects.link(obj)
    obj.location = Vector(location)
    _look_at(obj, target)
    return obj


def _studio_surface(collection, material):
    """Floor sweeping up into a smooth round backdrop behind the props."""
    profile = []
    for i in range(13):
        y = -14.0 + (14.0 + 2.55) * i / 12.0
        profile.append((y, 0.0))
    radius = 2.25
    cy, cz = 2.55, radius
    for i in range(1, 17):
        angle = -math.pi * 0.5 + (math.pi * 0.5) * i / 16.0
        profile.append((cy + radius * math.cos(angle), cz + radius * math.sin(angle)))
    profile.append((cy + radius, 8.0))
    xs = [-15.0, 15.0]
    verts = [(x, y, z) for y, z in profile for x in xs]
    faces = []
    for j in range(len(profile) - 1):
        a = 2 * j
        faces.append((a, a + 1, a + 3, a + 2))
    mesh = bpy.data.meshes.new("Studio_Cyclorama")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    for poly in mesh.polygons:
        poly.use_smooth = True
    obj = bpy.data.objects.new("Studio_Cyclorama", mesh)
    collection.objects.link(obj)
    mesh.materials.append(material)
    return obj


def _backdrop_material():
    mat = bpy.data.materials.new("Studio_IndigoSlate")
    mat.use_nodes = True
    nt = mat.node_tree
    nodes, links = nt.nodes, nt.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial"); output.location = (500, 0)
    bsdf = nodes.new("ShaderNodeBsdfPrincipled"); bsdf.location = (220, 0)
    links.new(bsdf.outputs["BSDF"], output.inputs["Surface"])
    bsdf.inputs["Roughness"].default_value = 0.43
    bsdf.inputs["Specular IOR Level"].default_value = 0.34
    coord = nodes.new("ShaderNodeTexCoord"); coord.location = (-850, 0)
    mapping = nodes.new("ShaderNodeMapping"); mapping.location = (-680, 0)
    mapping.inputs["Scale"].default_value = (0.42, 0.42, 0.42)
    links.new(coord.outputs["Object"], mapping.inputs["Vector"])
    noise = nodes.new("ShaderNodeTexNoise"); noise.location = (-470, 80)
    noise.inputs["Scale"].default_value = 2.9
    noise.inputs["Detail"].default_value = 2.6
    noise.inputs["Roughness"].default_value = 0.52
    noise.inputs["Distortion"].default_value = 0.28
    links.new(mapping.outputs["Vector"], noise.inputs["Vector"])
    ramp = nodes.new("ShaderNodeValToRGB"); ramp.location = (-200, 110)
    cr = ramp.color_ramp
    cr.elements[0].position = 0.22
    cr.elements[0].color = srgb("#04101D")
    cr.elements[1].position = 0.82
    cr.elements[1].color = srgb("#17415D")
    mid = cr.elements.new(0.54)
    mid.color = srgb("#0B2135")
    links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
    links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    bump = nodes.new("ShaderNodeBump"); bump.location = (-80, -190)
    bump.inputs["Strength"].default_value = 0.055
    bump.inputs["Distance"].default_value = 0.012
    fine = nodes.new("ShaderNodeTexNoise"); fine.location = (-470, -210)
    fine.inputs["Scale"].default_value = 12.0
    fine.inputs["Detail"].default_value = 2.5
    fine.inputs["Roughness"].default_value = 0.55
    links.new(mapping.outputs["Vector"], fine.inputs["Vector"])
    links.new(fine.outputs["Fac"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def _setup_world(scene):
    world = bpy.data.worlds.new("Studio_NavyAmbience")
    world.use_nodes = True
    scene.world = world
    bg = world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (0.012, 0.032, 0.065, 1.0)
    bg.inputs["Strength"].default_value = 0.65


def _setup_camera_collection(scene, collection):
    cam_data = bpy.data.cameras.new("Studio_Camera")
    cam_data.sensor_width = 36.0
    cam_data.sensor_fit = "AUTO"
    cam_data.lens = 52.0
    cam = bpy.data.objects.new("Studio_Camera", cam_data)
    collection.objects.link(cam)
    scene.camera = cam
    return cam


def render_previews(scene, assets, out_dir: Path, draft=False, log=print):
    """Stage linked copies of both assets and render the three requested shots.

    assets: {"Crate": [bpy meshes...], "Barrel": [...]}
    """
    out_dir.mkdir(parents=True, exist_ok=True)
    started = time.perf_counter()
    sources = [o for objs in assets.values() for o in objs]
    for obj in sources:
        obj.hide_render = True

    studio = bpy.data.collections.new("STUDIO_Preview_InMemory")
    scene.collection.children.link(studio)
    backdrop = _studio_surface(studio, _backdrop_material())
    _setup_world(scene)
    cam = _setup_camera_collection(scene, studio)

    key = _area_light(studio, "Studio_Key_WarmSilk", (-3.35, -4.15, 5.20), (-0.25, 0.05, 0.48),
                      910.0, "#FFE4C4", 4.2)
    fill = _area_light(studio, "Studio_Fill_CoolSky", (4.35, -3.5, 3.25), (0.2, 0.0, 0.57),
                       700.0, "#7FA9FF", 4.8)
    rim = _area_light(studio, "Studio_Rim_Amber", (2.55, 2.75, 4.25), (0.20, 0.12, 0.68),
                      1280.0, "#FFAE50", 2.6, shape="RECTANGLE", size_y=1.9)
    # Soft low warm echo on the camera-left flank, as if lantern light bounced
    # off the paving.  It is deliberately weak and only broadens the palette.
    echo = _area_light(studio, "Studio_Echo_Tungsten", (-3.9, 0.8, 1.35), (-0.5, 0.0, 0.55),
                       160.0, "#FF9E58", 2.2)
    _ = (key, fill, rim, echo, backdrop)  # referenced by the scene graph

    receivers = bpy.data.collections.new("STAGE_Props")
    studio.children.link(receivers)
    # Warm rim and amber echo are linked to the props so the blue slate sweep
    # stays nocturnal instead of turning muddy ochre.
    for light_obj in (rim, echo):
        try:
            light_obj.light_linking.receiver_collection = receivers
        except Exception as exc:
            log(f"[render] note: light linking unavailable ({exc}); continuing with global lights")

    staging = {}
    for asset_name, objs in assets.items():
        copies = []
        for obj in objs:
            cp = obj.copy()
            cp.data = obj.data  # linked mesh data is safe; we only move the object
            cp.name = f"Stage_{asset_name}_{obj.name}"
            receivers.objects.link(cp)
            cp.hide_render = False
            copies.append(cp)
        staging[asset_name] = copies

    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 28 if draft else 72
    scene.cycles.use_adaptive_sampling = True
    scene.cycles.adaptive_threshold = 0.035
    scene.cycles.use_denoising = True
    try:
        scene.cycles.denoiser = "OPENIMAGEDENOISE"
    except Exception:
        pass
    scene.cycles.max_bounces = 6
    scene.cycles.diffuse_bounces = 3
    scene.cycles.glossy_bounces = 4
    scene.cycles.transparent_max_bounces = 4
    scene.cycles.volume_bounces = 0
    scene.cycles.use_light_tree = True
    scene.render.film_transparent = False
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    scene.render.image_settings.color_depth = "8"
    scene.render.image_settings.compression = 28
    scene.render.resolution_percentage = 100
    scene.render.use_file_extension = True
    scene.render.use_border = False
    scene.render.use_persistent_data = False
    scene.view_settings.view_transform = "AgX"
    try:
        scene.view_settings.look = "AgX - Punchy"
    except Exception:
        pass
    scene.view_settings.exposure = 0.36
    scene.view_settings.gamma = 1.0

    def place(active, offsets):
        for asset_name, copies in staging.items():
            visible = asset_name in active
            dx, dy, dz = offsets.get(asset_name, (0.0, 0.0, 0.0))
            for cp in copies:
                cp.hide_render = not visible
                cp.location = Vector((dx, dy, dz))

    quality = 0.7 if draft else 1.0
    shots = [
        {
            "name": "props-preview.png", "res": (1800, 1200),
            "cam": (1.85, -6.15, 6.30), "target": (0.00, 0.10, 0.57), "lens": 65.0,
            "active": {"Crate", "Barrel"},
            "offsets": {"Crate": (-1.02, -0.08, 0.0), "Barrel": (0.995, 0.14, 0.0)},
        },
        {
            "name": "crate-preview.png", "res": (1200, 1200),
            "cam": (1.62, -3.35, 3.22), "target": (0.0, -0.005, 0.555), "lens": 66.0,
            "active": {"Crate"}, "offsets": {"Crate": (0.0, 0.0, 0.0)},
        },
        {
            "name": "barrel-preview.png", "res": (1200, 1200),
            "cam": (1.42, -3.35, 3.35), "target": (0.0, 0.0, 0.630), "lens": 69.0,
            "active": {"Barrel"}, "offsets": {"Barrel": (0.0, 0.0, 0.0)},
        },
    ]
    results = []
    for shot in shots:
        place(shot["active"], shot["offsets"])
        cam.location = Vector(shot["cam"])
        _look_at(cam, shot["target"])
        cam.data.lens = shot["lens"]
        w, h = shot["res"]
        scene.render.resolution_x = int(round(w * quality))
        scene.render.resolution_y = int(round(h * quality))
        scene.render.resolution_percentage = 100
        path = out_dir / shot["name"]
        scene.render.filepath = str(path)
        log(f"[render] {shot['name']}  {scene.render.resolution_x}x{scene.render.resolution_y}  "
            f"Cycles CPU  samples={scene.cycles.samples}  lens={shot['lens']}mm")
        t0 = time.perf_counter()
        bpy.ops.render.render(write_still=True)
        elapsed = time.perf_counter() - t0
        results.append({"file": shot["name"], "width": scene.render.resolution_x,
                        "height": scene.render.resolution_y, "samples": scene.cycles.samples,
                        "seconds": round(elapsed, 3), "path": str(path)})
        log(f"[render] {shot['name']} finished in {elapsed:.2f}s, {path.stat().st_size} bytes")
    log(f"[render] all studio shots finished in {time.perf_counter() - started:.2f}s")
    return results
