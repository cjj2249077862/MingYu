"""Build, export, save and render the MingYu field structures.

Run from the repository root with Blender 4.5:
  blender.exe -b --factory-startup --disable-autoexec -t 8 --python-exit-code 1 \
      --python tools/Blender/FieldStructures/build_structures.py

A normal run builds both meshes, exports the GLBs, saves the editable blend
and renders output/runtime-check/field-structures/structures-preview.png.
Flags after `--`: --draft (fast half-size review named draft-preview.png),
--no-render, --cpu. Destinations are fixed to the four allowed deliverable
directories of this asset task.
"""
from pathlib import Path
import sys
import time

HERE = Path(__file__).resolve().parent
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True

import bpy  # noqa: E402

from forge import bounds  # noqa: E402
from pillar import build_pillar  # noqa: E402
from studio import STAGE_COLLECTION, configure_render, setup_studio  # noqa: E402
from wall import build_wall  # noqa: E402

ROOT = HERE.parents[2]
SOURCE_DIR = ROOT / "art-source" / "field-structures"
SOURCE_BLEND = SOURCE_DIR / "FieldStructures.blend"
RUNTIME_DIR = ROOT / "MingYu" / "Art" / "FieldStructures"
OUTPUT_DIR = ROOT / "output" / "runtime-check" / "field-structures"

FLAGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def stamp(message):
    print(f"[{time.strftime('%Y-%m-%d %H:%M:%S')}] {message}", flush=True)


def export_glb(obj, destination):
    bpy.ops.object.select_all(action="DESELECT")
    obj.hide_set(False)
    obj.hide_render = False
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    result = bpy.ops.export_scene.gltf(
        filepath=str(destination),
        export_format="GLB",
        use_selection=True,
        export_apply=False,
        export_yup=True,
        export_normals=True,
        export_texcoords=False,
        export_tangents=False,
        export_materials="EXPORT",
        export_animations=False,
        export_skins=False,
        export_morph=False,
        export_cameras=False,
        export_lights=False,
        export_extras=True,
        export_shared_accessors=False,
        export_draco_mesh_compression_enable=False,
    )
    if "FINISHED" not in result:
        raise RuntimeError(f"glTF export did not finish for {destination}")
    stamp(f"EXPORTED {destination.relative_to(ROOT).as_posix()} {destination.stat().st_size} bytes")


def build():
    for folder in (SOURCE_DIR, RUNTIME_DIR, OUTPUT_DIR):
        folder.mkdir(parents=True, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    scene = bpy.context.scene
    scene.name = "MingYu FieldStructures"
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    stamp("Blender " + bpy.app.version_string + " | procedural field-structures build")

    col_pillar = bpy.data.collections.new("01 StonePillar")
    scene.collection.children.link(col_pillar)
    pillar_meta = {
        "asset": "StonePillar",
        "units": "meters",
        "pivot": "base centre, Blender +Z up",
        "collision_radius_m": 0.62,
        "description": "Qing-stone lantern pillar, four carved bell cartouches, emissive amber lantern",
    }
    pillar = build_pillar().to_object("StonePillar", col_pillar, pillar_meta)
    px0, px1, py0, py1, pz0, pz1 = bounds(pillar.data)
    stamp(
        f"BUILT StonePillar tris={len(pillar.data.polygons)} verts={len(pillar.data.vertices)} "
        f"materials={len(pillar.data.materials)} bounds=({px1-px0:.4f}, {py1-py0:.4f}, {pz1-pz0:.4f}) "
        f"z=[{pz0:.4f}, {pz1:.4f}]")

    col_wall = bpy.data.collections.new("02 StoneWall")
    scene.collection.children.link(col_wall)
    wall_meta = {
        "asset": "StoneWall",
        "units": "meters",
        "pivot": "footprint centre on floor, long axis X, Blender +Z up",
        "collision_size_x_m": 4.0,
        "collision_size_y_m": 0.85,
        "description": "Repeatable ashlar screen wall with roof-tile coping, bronze ridge and twin bell medallions",
    }
    wall = build_wall().to_object("StoneWall", col_wall, wall_meta)
    wx0, wx1, wy0, wy1, wz0, wz1 = bounds(wall.data)
    stamp(
        f"BUILT StoneWall tris={len(wall.data.polygons)} verts={len(wall.data.vertices)} "
        f"materials={len(wall.data.materials)} bounds=({wx1-wx0:.4f}, {wy1-wy0:.4f}, {wz1-wz0:.4f}) "
        f"z=[{wz0:.4f}, {wz1:.4f}]")

    # Runtime exports contain only the canonical selected asset object.
    pillar_glb = RUNTIME_DIR / "StonePillar.glb"
    wall_glb = RUNTIME_DIR / "StoneWall.glb"
    export_glb(pillar, pillar_glb)
    export_glb(wall, wall_glb)

    # Linked preview instances, night studio, lights and camera stay in the blend.
    stage = bpy.data.collections.new(STAGE_COLLECTION)
    scene.collection.children.link(stage)
    setup_studio(scene, stage, pillar, wall)

    note = bpy.data.texts.new("README FieldStructures")
    note.write(
        "《鸣狱》野场石质阻挡 · FieldStructures\n"
        "====================================\n\n"
        "01 StonePillar / StonePillar：原点在底面中心，Blender +Z 向上。\n"
        "  约 2.47 m 高；建议圆形碰撞半径 0.62 m（石座包络半径约 0.70 m）。\n"
        "02 StoneWall / StoneWall：原点在占地中心、底面 z=0，长轴为 X。\n"
        "  4.00 × 0.85 m 占地，约 1.63 m 高；两端在 x=±2.0 处齐平，可沿 X 接续。\n\n"
        "两个 01/02 集合内是位于原点的正式资产，默认隐藏以免重叠；\n"
        "03 Night Studio 中的 Preview_* 是共享网格数据的棚拍实例、背景、灯光与相机。\n"
        "按 F12 可重渲主预览。GLB 只导出正式对象，且仅含内嵌 PBR 颜色材质、\n"
        "静态三角网格与法线，无骨骼、动画、外部贴图依赖。\n\n"
        "重新生成：见 tools/Blender/FieldStructures/README.md。\n")

    draft = "--draft" in FLAGS
    preview = OUTPUT_DIR / ("draft-preview.png" if draft else "structures-preview.png")
    configure_render(scene, preview, draft=draft, cpu="--cpu" in FLAGS)

    # Make the source pleasant to inspect: show the studio and select nothing.
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = None
    SOURCE_BLEND.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE_BLEND), compress=True)
    stamp(f"SAVED {SOURCE_BLEND.relative_to(ROOT).as_posix()} {SOURCE_BLEND.stat().st_size} bytes")

    if "--no-render" not in FLAGS:
        stamp(f"RENDERING preview -> {preview.relative_to(ROOT).as_posix()} device={scene.cycles.device} samples={scene.cycles.samples}")
        started = time.time()
        bpy.ops.render.render(write_still=True)
        stamp(f"RENDERED {preview.relative_to(ROOT).as_posix()} {preview.stat().st_size} bytes in {time.time()-started:.1f}s")

    stamp("BUILD PASS")


if __name__ == "__main__":
    build()
