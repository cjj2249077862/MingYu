"""Build, pack, export, photograph and verify the MingYu ghost-market wood props.

Run from the repository root with Blender 4.5.18 LTS:

  blender -b --factory-startup -t 8 --python-exit-code 1 ^
      --python tools/Blender/FieldProps/build_props.py -- [--no-render] [--no-audit] [--draft]

The script only writes to tools/Blender/FieldProps/ (nothing generated there
except optional __pycache__, which is disabled), art-source/field-props/,
MingYu/Art/FieldProps/ and output/runtime-check/field-props/.
"""
from __future__ import annotations

import datetime as dt
import hashlib
import json
import struct
import subprocess
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True

import bpy  # noqa: E402

import woodprop_assets as assets  # noqa: E402
import woodprop_materials as wm  # noqa: E402

FLAGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SKIP_RENDER = "--no-render" in FLAGS
SKIP_AUDIT = "--no-audit" in FLAGS
DRAFT = "--draft" in FLAGS

SOURCE_DIR = REPO / "art-source" / "field-props"
TARGET_DIR = REPO / "MingYu" / "Art" / "FieldProps"
OUT_DIR = REPO / "output" / "runtime-check" / "field-props"
LOG_PATH = OUT_DIR / "build.log"
SOURCE_BLEND = SOURCE_DIR / "WoodProps.blend"


def now():
    return dt.datetime.now().astimezone().isoformat(timespec="seconds")


def append_log(text):
    with LOG_PATH.open("a", encoding="utf-8", newline="\n") as handle:
        handle.write(text + "\n")
    print(text, flush=True)


def sha256(path: Path):
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for chunk in iter(lambda: handle.read(1 << 20), b""):
            digest.update(chunk)
    return digest.hexdigest()


def glb_json(path: Path):
    blob = path.read_bytes()
    magic, version, total = struct.unpack_from("<4sII", blob, 0)
    if magic != b"glTF" or version != 2 or total != len(blob):
        raise ValueError(f"Invalid GLB framing: {path}")
    length, kind = struct.unpack_from("<II", blob, 12)
    if kind != 0x4E4F534A:
        raise ValueError(f"First GLB chunk is not JSON: {path}")
    return json.loads(blob[20:20 + length].decode("utf-8"))


def export_asset(final_objects, export_name, destination: Path, temp_collection):
    copies = []
    for obj in final_objects:
        cp = obj.copy()
        cp.data = obj.data.copy()
        temp_collection.objects.link(cp)
        copies.append(cp)
    for obj in list(bpy.context.selected_objects):
        obj.select_set(False)
    for cp in copies:
        cp.hide_render = False
        cp.hide_set(False)
        cp.select_set(True)
    bpy.context.view_layer.objects.active = copies[0]
    bpy.ops.object.join()
    joined = bpy.context.view_layer.objects.active
    joined.name = export_name
    joined.data.name = f"{export_name}_Mesh"
    if len(joined.data.materials) > 1:
        bpy.ops.object.material_slot_remove_unused()
    joined.data.update()
    joined.data.calc_loop_triangles()
    tris_before = len(joined.data.loop_triangles)
    started = time.perf_counter()
    result = bpy.ops.export_scene.gltf(
        filepath=str(destination), export_format="GLB", use_selection=True, export_yup=True,
        export_apply=False, export_texcoords=True, export_normals=True, export_tangents=False,
        export_materials="EXPORT", export_image_format="AUTO", export_vertex_color="NONE",
        export_all_vertex_colors=False, export_animations=False, export_skins=False,
        export_cameras=False, export_lights=False, export_morph=False, export_extras=False,
    )
    elapsed_ms = (time.perf_counter() - started) * 1000.0
    if "FINISHED" not in result:
        raise RuntimeError(f"glTF export did not finish: {result}")
    raw = glb_json(destination)
    append_log(
        f"[export] {export_name}: {elapsed_ms:.1f} ms, {destination.stat().st_size} bytes, "
        f"source tris joined={tris_before}, glTF nodes={[n.get('name') for n in raw.get('nodes', [])]}, "
        f"meshes={len(raw.get('meshes', []))}, primitives={sum(len(m['primitives']) for m in raw.get('meshes', []))}, "
        f"materials={len(raw.get('materials', []))}, images={len(raw.get('images', []))}"
    )
    for obj in list(bpy.context.selected_objects):
        obj.select_set(False)
    mesh = joined.data
    bpy.data.objects.remove(joined, do_unlink=True)
    if mesh.users == 0:
        bpy.data.meshes.remove(mesh)
    return elapsed_ms


def main():
    for folder in (SOURCE_DIR, TARGET_DIR, OUT_DIR):
        folder.mkdir(parents=True, exist_ok=True)
    LOG_PATH.write_text("", encoding="utf-8")
    append_log("============================================================")
    append_log(f"[build] MingYu 0.1.13 · FieldProps wooden crate & wine cask")
    append_log(f"[build] started {now()} | Blender {bpy.app.version_string} | repo {REPO}")
    append_log(f"[build] options: draft={DRAFT}, render={not SKIP_RENDER}, audit={not SKIP_AUDIT}")

    t_build0 = time.perf_counter()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.name = "MingYu_FieldProps_Source"
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.unit_settings.length_unit = "METERS"
    bpy.context.preferences.filepaths.save_version = 0

    # Bake and pack four tileable painted-grain maps.
    t0 = time.perf_counter()
    texture_paths = wm.bake_wood_textures(SOURCE_DIR / "textures", res=512)
    mats = wm.build_materials(texture_paths)
    append_log(f"[materials] baked/packed {len(texture_paths)} wood maps + {len(wm.SOLIDS)} solid finishes "
               f"in {(time.perf_counter() - t0) * 1000:.1f} ms")
    for name, path in texture_paths.items():
        append_log(f"[texture] {name}: {path.relative_to(REPO).as_posix()} | {path.stat().st_size} bytes | "
                   f"sha256 {sha256(path)[:16]}…")

    collections = {}
    for key in ("Crate", "Barrel"):
        coll = bpy.data.collections.new(f"ASSET_{key}")
        scene.collection.children.link(coll)
        collections[key] = coll

    builders = {}
    finalized = {}
    for key, builder_fn, seed_label in (("Crate", assets.build_crate, "封"),
                                         ("Barrel", assets.build_barrel, "酒")):
        t0 = time.perf_counter()
        builder = builder_fn(collections[key], mats)
        builders[key] = builder
        parts = builder.finalize()
        finalized[key] = parts
        elapsed = time.perf_counter() - t0
        total_tris = sum(n[2] for n in builder.notes)
        total_verts = sum(n[1] for n in builder.notes)
        lo, hi = builder.bbox
        append_log(f"[model] {key}: built in {elapsed:.3f}s | parts: {len(parts)} editable objects | "
                   f"{total_tris} tris / {total_verts} verts")
        for part_name, vertices, tris, mat_count, mat_names in builder.notes:
            append_log(f"[model]   {part_name}: {tris} tris, {vertices} verts, "
                       f"{mat_count} mats [{', '.join(mat_names)}]")
        append_log(f"[model] {key}: local bounds min=({lo[0]:.5f},{lo[1]:.5f},{lo[2]:.5f}) "
                   f"max=({hi[0]:.5f},{hi[1]:.5f},{hi[2]:.5f}) | "
                   f"size=({hi[0]-lo[0]:.4f},{hi[1]-lo[1]:.4f},{hi[2]-lo[2]:.4f}) m")

    # Export temporary joined copies, leaving the multi-part source intact.
    temp_collection = bpy.data.collections.new("_EXPORT_TEMP")
    scene.collection.children.link(temp_collection)
    for key, export_name, filename in (("Crate", "Crate", "Crate.glb"), ("Barrel", "Barrel", "Barrel.glb")):
        export_asset(finalized[key], export_name, TARGET_DIR / filename, temp_collection)
    bpy.data.collections.remove(temp_collection)

    # Glyphs are meshes now; keep the source free of build-machine font links.
    for font in list(bpy.data.fonts):
        bpy.data.fonts.remove(font)

    # Save the editable, packed source blend before any studio staging.
    for obj in list(bpy.context.selected_objects):
        obj.select_set(False)
    bpy.context.view_layer.objects.active = finalized["Crate"][0]
    t0 = time.perf_counter()
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE_BLEND), compress=True)
    append_log(f"[source] saved {SOURCE_BLEND.relative_to(REPO).as_posix()} in {(time.perf_counter()-t0)*1000:.1f} ms | "
               f"{SOURCE_BLEND.stat().st_size} bytes")
    for key in ("Crate", "Barrel"):
        append_log(f"[source] ASSET_{key}: {[o.name for o in finalized[key]]}")
    append_log(f"[build] modeling + export + source save: {time.perf_counter() - t_build0:.3f}s")

    render_results = []
    if not SKIP_RENDER:
        import woodprop_studio
        render_results = woodprop_studio.render_previews(scene, finalized, OUT_DIR, draft=DRAFT, log=append_log)
        for item in render_results:
            append_log(f"[preview] {item['file']} {item['width']}x{item['height']} "
                       f"render {item['seconds']}s samples={item['samples']} sha256 {sha256(Path(item['path']))}")
    else:
        append_log("[preview] skipped by --no-render")

    if not SKIP_AUDIT:
        append_log("[audit] launching fresh Blender process to reload GLBs and source .blend from disk…")
        audit_script = HERE / "audit_props.py"
        verification_json = OUT_DIR / "verification.json"
        cmd = [
            bpy.app.binary_path, "-b", "--factory-startup", "--disable-autoexec", "-t", "4",
            "--python-exit-code", "1", "--python", str(audit_script), "--",
            "--log", str(LOG_PATH), "--json", str(verification_json),
        ]
        completed = subprocess.run(cmd, cwd=str(REPO), capture_output=True, text=True,
                                   encoding="utf-8", errors="replace")
        if completed.returncode != 0:
            append_log("[audit] FAILED (exit code " + str(completed.returncode) + ")")
            append_log("[audit:stdout]\n" + completed.stdout[-6000:])
            append_log("[audit:stderr]\n" + completed.stderr[-6000:])
            raise SystemExit(completed.returncode)
        append_log("[audit] fresh-process verification exited 0 — both GLBs and the packed source passed")
    else:
        append_log("[audit] skipped by --no-audit")
    append_log(f"[build] completed {now()} | total {time.perf_counter() - t_build0:.2f}s")
    append_log("============================================================")


if __name__ == "__main__":
    main()
