"""Independent, fresh-process verification of exported props and source blend.

Run (build_props.py does this automatically):
  blender -b --factory-startup --disable-autoexec -t 4 --python-exit-code 1 ^
    --python tools/Blender/FieldProps/audit_props.py -- --log <build.log> --json <verification.json>

This module never trusts in-memory build data.  It parses both GLB containers
and their binary buffers, imports each GLB into an empty Blender scene, then
opens WoodProps.blend from disk and checks names, triangles, bounds, material
PBR slots, embedded textures and static-only status.
"""
from __future__ import annotations

import datetime as dt
import hashlib
import json
import math
import struct
import sys
import traceback
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
OUT_DIR = REPO / "output" / "runtime-check" / "field-props"
TARGET_DIR = REPO / "MingYu" / "Art" / "FieldProps"
SOURCE_BLEND = REPO / "art-source" / "field-props" / "WoodProps.blend"
TEXTURE_DIR = REPO / "art-source" / "field-props" / "textures"

FLAGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def _arg(flag, default=None):
    if flag in FLAGS:
        return FLAGS[FLAGS.index(flag) + 1]
    return default


LOG_PATH = Path(_arg("--log", str(OUT_DIR / "build.log")))
JSON_PATH = Path(_arg("--json", str(OUT_DIR / "verification.json")))


def log(message):
    with LOG_PATH.open("a", encoding="utf-8", newline="\n") as handle:
        handle.write(message + "\n")
    print(message, flush=True)


def sha256(data: bytes):
    return hashlib.sha256(data).hexdigest()


EXPECTED = {
    "Crate": {
        "triangles": 2994,
        "materials": [
            "Wood_Walnut", "Wood_Cedar", "Wood_Ochre", "Wood_Rose", "Core_Shadow",
            "Iron_Blued", "Brass_Aged", "Vermilion_Seal", "Gold_Ink", "Indigo_Enamel",
        ],
        "wood": ["Wood_Walnut", "Wood_Cedar", "Wood_Ochre", "Wood_Rose"],
        "primitives": 10,
        "objects": {
            "Crate_Woodwork": 1508, "Crate_Ironwork": 368, "Crate_Brasswork": 538,
            "Crate_Vermilion": 104, "Crate_Lettering": 432, "Crate_Inlay": 44,
        },
        "size_tolerance": 0.002,
    },
    "Barrel": {
        "triangles": 2828,
        "materials": [
            "Wood_Walnut", "Wood_Cedar", "Wood_Ochre", "Wood_Rose", "Core_Shadow",
            "Iron_Blued", "Brass_Aged", "Vermilion_Seal", "Gold_Ink",
        ],
        "wood": ["Wood_Walnut", "Wood_Cedar", "Wood_Ochre", "Wood_Rose"],
        "primitives": 9,
        "objects": {
            "Barrel_Staves": 796, "Barrel_Ironwork": 480, "Barrel_Brasswork": 754,
            "Barrel_LidWood": 280, "Barrel_Vermilion": 154, "Barrel_Lettering": 364,
        },
        "size_tolerance": 0.002,
    },
}

EXPECTED_PNG = {
    "props-preview.png": (1800, 1200),
    "crate-preview.png": (1200, 1200),
    "barrel-preview.png": (1200, 1200),
}

COMPONENT = {5120: ("b", 1), 5121: ("B", 1), 5122: ("h", 2), 5123: ("H", 2),
             5125: ("I", 4), 5126: ("f", 4)}
NCOMP = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}


def parse_glb(path: Path):
    blob = path.read_bytes()
    assert len(blob) > 100, f"{path} unexpectedly small"
    magic, version, total = struct.unpack_from("<4sII", blob, 0)
    assert magic == b"glTF", "bad GLB magic"
    assert version == 2, "not glTF 2.0"
    assert total == len(blob), "GLB header length differs from file size"
    offset = 12
    document = None
    binary = None
    chunks = []
    while offset < total:
        length, kind = struct.unpack_from("<II", blob, offset)
        offset += 8
        payload = blob[offset:offset + length]
        assert len(payload) == length, "truncated GLB chunk"
        chunks.append({"type": hex(kind), "length": length})
        if kind == 0x4E4F534A:
            document = json.loads(payload.decode("utf-8").rstrip("\x00 "))
        elif kind == 0x004E4942:
            binary = payload
        offset += length
    assert offset == total, "GLB chunks do not consume the file"
    assert document is not None and binary is not None, "missing JSON or BIN chunk"
    return blob, document, binary, chunks


def read_accessor(doc, binary, index):
    acc = doc["accessors"][index]
    bv = doc["bufferViews"][acc["bufferView"]]
    assert bv.get("buffer", 0) == 0, "unexpected secondary buffer"
    fmt, unit = COMPONENT[acc["componentType"]]
    count = NCOMP[acc["type"]]
    stride = bv.get("byteStride", unit * count)
    start = bv.get("byteOffset", 0) + acc.get("byteOffset", 0)
    data = []
    for i in range(acc["count"]):
        values = struct.unpack_from("<" + fmt * count, binary, start + i * stride)
        data.append(values if count > 1 else values[0])
    return data


def raw_verify(asset, path: Path):
    exp = EXPECTED[asset]
    blob, doc, binary, chunks = parse_glb(path)
    assert doc["asset"]["version"] == "2.0"
    assert not doc.get("animations"), "unexpected animation"
    assert not doc.get("skins"), "unexpected skin"
    assert not doc.get("cameras"), "unexpected camera"
    assert not doc.get("extensionsUsed"), f"unexpected glTF extensions: {doc.get('extensionsUsed')}"
    nodes = doc.get("nodes", [])
    assert len(nodes) == 1 and nodes[0].get("name") == asset, f"node names wrong: {nodes}"
    node = nodes[0]
    for transform in ("translation", "rotation", "scale", "matrix"):
        assert transform not in node, f"node has unexpected {transform}"
    assert len(doc.get("meshes", [])) == 1
    mesh = doc["meshes"][0]
    primitives = mesh["primitives"]
    assert len(primitives) == exp["primitives"]
    mats = doc.get("materials", [])
    mat_names = [m["name"] for m in mats]
    assert sorted(mat_names) == sorted(exp["materials"]), f"materials differ: {mat_names}"
    for material in mats:
        assert not material.get("doubleSided", False), f"double sided material {material['name']}"
        pbr = material.get("pbrMetallicRoughness")
        assert pbr is not None
        metallic = pbr.get("metallicFactor", 1.0)
        roughness = pbr.get("roughnessFactor", 1.0)
        assert 0.0 <= metallic <= 1.0 and 0.0 <= roughness <= 1.0
        if material["name"] in exp["wood"]:
            assert "baseColorTexture" in pbr, f"{material['name']} lost its wood texture"
        else:
            assert "baseColorTexture" not in pbr, f"{material['name']} should be a solid PBR finish"
            assert "baseColorFactor" in pbr
    # Images must be PNGs embedded in the BIN chunk, no external URI.
    images = doc.get("images", [])
    assert len(images) == 4
    embedded = []
    for image in images:
        assert "uri" not in image, "external image URI should not exist"
        assert image.get("mimeType") == "image/png"
        bv = doc["bufferViews"][image["bufferView"]]
        raw = binary[bv.get("byteOffset", 0): bv.get("byteOffset", 0) + bv["byteLength"]]
        assert raw[:8] == b"\x89PNG\r\n\x1a\n", "embedded texture is not PNG"
        width, height = struct.unpack_from(">II", raw, 16)
        assert (width, height) == (512, 512), "unexpected texture resolution"
        embedded.append({"name": image.get("name"), "bytes": len(raw), "width": width,
                         "height": height, "sha256": sha256(raw)})
    assert len(doc.get("textures", [])) == 4
    for tex in doc["textures"]:
        assert "uri" not in tex and "source" in tex
    # Read actual vertex/index buffers; do not merely trust min/max metadata.
    lo = [float("inf")] * 3
    hi = [float("-inf")] * 3
    tris = 0
    prim_info = []
    for prim in primitives:
        assert prim.get("mode", 4) == 4, "non-triangle primitive"
        attrs = prim["attributes"]
        assert {"POSITION", "NORMAL", "TEXCOORD_0"} <= set(attrs), f"missing attributes: {attrs}"
        pos = read_accessor(doc, binary, attrs["POSITION"])
        idx = read_accessor(doc, binary, prim["indices"])
        assert len(idx) % 3 == 0 and len(idx) > 0
        assert max(idx) < len(pos) and min(idx) >= 0, "index out of bounds"
        assert len(read_accessor(doc, binary, attrs["NORMAL"])) == len(pos)
        assert len(read_accessor(doc, binary, attrs["TEXCOORD_0"])) == len(pos)
        for p in pos:
            assert all(math.isfinite(float(v)) for v in p), "non-finite POSITION"
            for k in range(3):
                lo[k] = min(lo[k], p[k]); hi[k] = max(hi[k], p[k])
        meta = doc["accessors"][attrs["POSITION"]]
        for k in range(3):
            assert abs(meta["min"][k] - min(p[k] for p in pos)) < 1e-5
            assert abs(meta["max"][k] - max(p[k] for p in pos)) < 1e-5
        tris += len(idx) // 3
        prim_info.append({"material": mat_names[prim["material"]], "vertices": len(pos),
                          "triangles": len(idx) // 3})
    assert tris == exp["triangles"], f"{asset} tris {tris} != {exp['triangles']}"
    size = [hi[k] - lo[k] for k in range(3)]
    # glTF is Y-up; both assets must be centred in X/Z and rest on Y=0.
    assert abs(lo[0] + hi[0]) < 1e-5, "not centred in glTF X"
    assert abs(lo[2] + hi[2]) < 1e-5, "not centred in glTF Z"
    assert abs(lo[1]) < 1e-5, "base is not on glTF Y=0"
    if asset == "Crate":
        assert abs(size[0] - 1.216) < exp["size_tolerance"]
        assert abs(size[2] - 1.216) < exp["size_tolerance"]
        assert abs(size[1] - 1.1073) < exp["size_tolerance"]
    else:
        assert 1.0 <= size[0] <= size[2] <= 1.10
        assert abs(size[1] - 1.2505) < exp["size_tolerance"]
    info = {
        "path": str(path), "relative_path": path.relative_to(REPO).as_posix(),
        "bytes": len(blob), "sha256": sha256(blob), "generator": doc["asset"].get("generator"),
        "gltf_version": doc["asset"]["version"], "chunks": chunks,
        "nodes": [n.get("name") for n in nodes], "mesh": mesh.get("name"),
        "primitives": prim_info, "triangles": tris,
        "raw_bounds_gltf_y_up": {"min": lo, "max": hi, "size": size},
        "materials": mat_names, "material_count": len(mats),
        "material_details": [{"name": m["name"],
                              "metallic": m.get("pbrMetallicRoughness", {}).get("metallicFactor", 1.0),
                              "roughness": m.get("pbrMetallicRoughness", {}).get("roughnessFactor", 1.0),
                              "textured": "baseColorTexture" in m.get("pbrMetallicRoughness", {}),
                              "double_sided": m.get("doubleSided", False)} for m in mats],
        "embedded_images": embedded, "animations": 0, "skins": 0,
        "extensions_used": [],
    }
    log(f"[audit:glb-raw] {asset}: glTF 2.0 valid | {len(blob)} bytes | sha256={info['sha256']}")
    log(f"[audit:glb-raw] {asset}: tris={tris} ({len(primitives)} primitives) | "
        f"materials={len(mats)} | embedded PNG={len(embedded)} | animations=0 skins=0 cameras=0")
    log(f"[audit:glb-raw] {asset}: glTF Y-up bounds min={[round(v, 5) for v in lo]} "
        f"max={[round(v, 5) for v in hi]} size={[round(v, 4) for v in size]}")
    return info


def imported_bounds(obj):
    values = [obj.matrix_world @ v.co for v in obj.data.vertices]
    lo = [min(v[k] for v in values) for k in range(3)]
    hi = [max(v[k] for v in values) for k in range(3)]
    return lo, hi


def import_verify(asset, raw):
    import bpy
    exp = EXPECTED[asset]
    path = TARGET_DIR / f"{asset}.glb"
    bpy.ops.wm.read_factory_settings(use_empty=True)
    result = bpy.ops.import_scene.gltf(filepath=str(path))
    assert "FINISHED" in result, f"glTF importer returned {result}"
    scene = bpy.context.scene
    objs = list(scene.objects)
    meshes = [o for o in objs if o.type == "MESH"]
    assert len(objs) == 1 and len(meshes) == 1, f"unexpected imported objects: {[o.type for o in objs]}"
    obj = meshes[0]
    assert obj.name == asset, f"imported object named {obj.name}, expected {asset}"
    assert not bpy.data.armatures and not bpy.data.actions, "unexpected rig or animation data"
    matrix = obj.matrix_world
    identity = [(1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1)]
    assert all(abs(matrix[r][c] - identity[r][c]) < 1e-5 for r in range(4) for c in range(4)), \
        f"non-identity imported matrix: {matrix}"
    mesh = obj.data
    mesh.calc_loop_triangles()
    tris = len(mesh.loop_triangles)
    assert tris == raw["triangles"] == exp["triangles"]
    lo, hi = imported_bounds(obj)
    raw_lo = raw["raw_bounds_gltf_y_up"]["min"]; raw_hi = raw["raw_bounds_gltf_y_up"]["max"]
    expected_lo = [raw_lo[0], -raw_hi[2], raw_lo[1]]
    expected_hi = [raw_hi[0], -raw_lo[2], raw_hi[1]]
    assert all(abs(lo[k] - expected_lo[k]) < 1e-4 and abs(hi[k] - expected_hi[k]) < 1e-4
               for k in range(3)), f"import bounds mismatch {lo},{hi} vs {expected_lo},{expected_hi}"
    assert abs(lo[2]) < 1e-5, "re-imported base not at Blender Z=0"
    assert abs(lo[0] + hi[0]) < 1e-4 and abs(lo[1] + hi[1]) < 1e-4, "re-imported asset not centred in XY"
    # Geometry sanity: finite positions, non-degenerate triangles, valid UVs and normals.
    assert all(math.isfinite(c) for v in mesh.vertices for c in v.co)
    areas = [t.area for t in mesh.loop_triangles]
    assert min(areas) > 1e-13, f"degenerate triangle found (min area {min(areas)})"
    assert len(mesh.uv_layers) >= 1
    uv = mesh.uv_layers.active.data
    assert len(uv) == len(mesh.loops) and all(math.isfinite(c) for item in uv for c in item.uv)
    normals = mesh.corner_normals
    assert len(normals) == len(mesh.loops)
    assert all(math.isfinite(c) and Vector_len(n.vector) > 0.9 for n in normals for c in n.vector)
    mats = [m for m in mesh.materials if m is not None]
    mat_names = [m.name for m in mats]
    assert sorted(mat_names) == sorted(exp["materials"]), f"imported materials differ: {mat_names}"
    loaded_images = []
    for mat in mats:
        assert mat.use_nodes
        bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        assert bsdf is not None, f"{mat.name} missing Principled BSDF"
        tex_nodes = [n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and n.image]
        if mat.name in exp["wood"]:
            assert len(tex_nodes) == 1, f"{mat.name} lost colour texture"
            base_links = [link for link in mat.node_tree.links
                          if link.to_node == bsdf and link.to_socket.name == "Base Color"]
            assert base_links and base_links[0].from_node == tex_nodes[0]
            image = tex_nodes[0].image
            assert tuple(image.size) == (512, 512) and image.has_data
            loaded_images.append(image.name)
    assert len(set(loaded_images)) == 4, f"expected four loaded wood maps, got {loaded_images}"
    info = {
        "import_result": sorted(result), "object": obj.name, "mesh": mesh.name,
        "triangles": tris, "vertices": len(mesh.vertices), "polygons": len(mesh.polygons),
        "bounds_blender_z_up": {"min": lo, "max": hi, "size": [hi[k] - lo[k] for k in range(3)]},
        "materials": mat_names, "material_count": len(mat_names),
        "uv_layers": [layer.name for layer in mesh.uv_layers],
        "min_triangle_area": min(areas), "max_triangle_area": max(areas),
        "texture_images_loaded": sorted(set(loaded_images)), "rig_count": 0, "action_count": 0,
    }
    log(f"[audit:glb-import] {asset}: reloaded from disk in fresh Blender | object={obj.name} | "
        f"tris={tris} | verts={len(mesh.vertices)} | materials={len(mat_names)} | all UVs/normals finite | min tri area={min(areas):.3e}")
    log(f"[audit:glb-import] {asset}: Blender Z-up bounds min={[round(v, 5) for v in lo]} "
        f"max={[round(v, 5) for v in hi]} size={[round(v, 4) for v in (hi[0]-lo[0], hi[1]-lo[1], hi[2]-lo[2])]}")
    return info


def Vector_len(v):
    return math.sqrt(float(v[0]) ** 2 + float(v[1]) ** 2 + float(v[2]) ** 2)


def verify_source():
    import bpy
    exp_objects = {name: tris for name, tris in EXPECTED["Crate"]["objects"].items()}
    exp_objects.update(EXPECTED["Barrel"]["objects"])
    raw = SOURCE_BLEND.read_bytes()
    assert len(raw) > 100_000
    result = bpy.ops.wm.open_mainfile(filepath=str(SOURCE_BLEND), load_ui=False, use_scripts=False)
    assert "FINISHED" in result, f"open_mainfile returned {result}"
    scene = bpy.context.scene
    assert scene.name == "MingYu_FieldProps_Source"
    assert abs(scene.unit_settings.scale_length - 1.0) < 1e-8
    assert not bpy.data.libraries, "source blend links an external library"
    assert not bpy.data.armatures and not bpy.data.actions, "static source should have no rig/action"
    assert not bpy.data.fonts, "build-time fonts were not purged from the source"
    assert all(obj.type == "MESH" for obj in bpy.data.objects), "non-mesh helper left in source"
    coll_names = {c.name for c in scene.collection.children}
    assert coll_names == {"ASSET_Crate", "ASSET_Barrel"}, f"unexpected root collections {coll_names}"
    source_info = {"path": str(SOURCE_BLEND), "relative_path": SOURCE_BLEND.relative_to(REPO).as_posix(),
                   "bytes": len(raw), "sha256": sha256(raw), "scene": scene.name,
                   "unit_scale": scene.unit_settings.scale_length, "collections": {}}
    log(f"[audit:source] opened {SOURCE_BLEND.relative_to(REPO).as_posix()} | {len(raw)} bytes | sha256={source_info['sha256']}")
    all_used = set()
    for asset in ("Crate", "Barrel"):
        exp = EXPECTED[asset]
        collection = bpy.data.collections[f"ASSET_{asset}"]
        objs = list(collection.objects)
        names = sorted(o.name for o in objs)
        assert names == sorted(exp["objects"].keys()), f"{asset} object names differ: {names}"
        total_tris = 0
        total_verts = 0
        entries = {}
        lo = [float("inf")] * 3; hi = [float("-inf")] * 3
        for obj in sorted(objs, key=lambda o: o.name):
            mesh = obj.data
            assert obj.type == "MESH" and obj.matrix_world.is_identity
            mesh.calc_loop_triangles()
            tris = len(mesh.loop_triangles)
            assert tris == exp["objects"][obj.name], f"{obj.name} tris {tris} != {exp['objects'][obj.name]}"
            assert not obj.modifiers, f"{obj.name} retains an unapplied modifier"
            mats = [m.name for m in mesh.materials]
            all_used.update(mats)
            assert len(mesh.uv_layers) >= 1
            for v in mesh.vertices:
                p = obj.matrix_world @ v.co
                for k in range(3):
                    lo[k] = min(lo[k], p[k]); hi[k] = max(hi[k], p[k])
            total_tris += tris; total_verts += len(mesh.vertices)
            entries[obj.name] = {"triangles": tris, "vertices": len(mesh.vertices),
                                 "materials": mats, "uv_layers": [l.name for l in mesh.uv_layers]}
            log(f"[audit:source] {collection.name}/{obj.name}: tris={tris}, verts={len(mesh.vertices)}, "
                f"mats=[{', '.join(mats)}]")
        assert total_tris == exp["triangles"]
        assert abs(lo[0] + hi[0]) < 1e-6 and abs(lo[1] + hi[1]) < 1e-6
        assert abs(lo[2]) < 1e-6
        if asset == "Barrel":
            assert abs((hi[0] - lo[0]) - 1.06414) < exp["size_tolerance"]
            assert abs((hi[1] - lo[1]) - 1.07726) < exp["size_tolerance"]
            assert abs((hi[2] - lo[2]) - 1.2505) < exp["size_tolerance"]
        else:
            assert abs((hi[0] - lo[0]) - 1.216) < exp["size_tolerance"]
            assert abs((hi[1] - lo[1]) - 1.216) < exp["size_tolerance"]
            assert abs((hi[2] - lo[2]) - 1.1073) < exp["size_tolerance"]
        source_info["collections"][collection.name] = {
            "object_count": len(objs), "objects": {k: entries[k] for k in sorted(entries)},
            "triangles": total_tris, "vertices": total_verts,
            "bounds_blender_z_up": {"min": lo, "max": hi, "size": [hi[k] - lo[k] for k in range(3)]},
        }
        log(f"[audit:source] {collection.name}: {len(objs)} editable objects, {total_tris} tris, "
            f"bounds size=({hi[0]-lo[0]:.4f},{hi[1]-lo[1]:.4f},{hi[2]-lo[2]:.4f}) m, "
            f"origin centred XY and grounded Z=0")
    all_expected_mats = set(EXPECTED["Crate"]["materials"])
    assert all_used == all_expected_mats, f"source material set differs: {sorted(all_used)}"
    mats = []
    for name in sorted(all_used):
        mat = bpy.data.materials[name]
        assert mat.use_backface_culling, f"{name} should be single-sided"
        bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        assert bsdf is not None
        tex_nodes = [n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and n.image]
        mats.append({"name": name, "users": mat.users, "textured_nodes": len(tex_nodes)})
        if name in EXPECTED["Crate"]["wood"]:
            assert len(tex_nodes) == 1
            image = tex_nodes[0].image
            assert image.packed_file is not None and image.packed_file.size > 1000
            assert tuple(image.size) == (512, 512)
    images = sorted(bpy.data.images, key=lambda im: im.name)
    assert len(images) == 4
    expected_images = sorted(f"T_{n}" for n in EXPECTED["Crate"]["wood"])
    assert [i.name for i in images] == expected_images
    image_info = []
    for image in images:
        assert image.packed_file is not None and image.packed_file.size > 1000
        assert tuple(image.size) == (512, 512)
        image_info.append({"name": image.name, "packed": True, "packed_bytes": image.packed_file.size,
                           "size": list(image.size), "path": image.filepath})
    source_info["materials"] = mats
    source_info["packed_images"] = image_info
    source_info["fonts"] = 0
    source_info["libraries"] = 0
    log(f"[audit:source] {len(all_used)} materials OK, {len(images)} colour maps packed in .blend, "
        f"fonts=0, linked libraries=0, armatures/actions=0")
    return source_info


def verify_previews():
    import bpy
    import numpy as np
    info = []
    for filename, (width, height) in EXPECTED_PNG.items():
        path = OUT_DIR / filename
        assert path.is_file(), f"missing preview {filename}"
        raw = path.read_bytes()
        assert raw[:8] == b"\x89PNG\r\n\x1a\n", f"{filename} is not PNG"
        got = struct.unpack_from(">II", raw, 16)
        assert got == (width, height), f"{filename} is {got}, expected {(width, height)}"
        assert raw[24] == 8 and raw[25] == 2, f"{filename} is not 8-bit RGB PNG"
        image = bpy.data.images.load(str(path), check_existing=False)
        pixels = np.empty(len(image.pixels), dtype=np.float32)
        image.pixels.foreach_get(pixels)
        rgb = pixels.reshape((-1, 4))[:, :3]
        assert np.isfinite(rgb).all()
        mean = float(rgb.mean()); std = float(rgb.std())
        vmin = float(rgb.min()); vmax = float(rgb.max())
        assert mean > 0.01 and std > 0.03 and vmax - vmin > 0.2, "render looks blank or flat"
        bpy.data.images.remove(image)
        entry = {"file": filename, "relative_path": path.relative_to(REPO).as_posix(),
                 "width": width, "height": height, "bytes": len(raw), "sha256": sha256(raw),
                 "rgb_mean": round(mean, 4), "rgb_std": round(std, 4)}
        info.append(entry)
        log(f"[audit:png] {filename}: PNG 8-bit RGB {width}x{height}, {len(raw)} bytes, sha256={entry['sha256']}")
    return info


def main():
    import bpy
    log(f"[audit] fresh process started {dt.datetime.now().astimezone().isoformat(timespec='seconds')} | "
        f"Blender {bpy.app.version_string} | pid-independent from build")
    report = {"verified_at": dt.datetime.now().astimezone().isoformat(timespec="seconds"),
              "blender": bpy.app.version_string, "roots": {"source": str(SOURCE_BLEND), "game": str(TARGET_DIR)}}
    report["assets"] = {}
    for asset in ("Crate", "Barrel"):
        path = TARGET_DIR / f"{asset}.glb"
        assert path.is_file() and path.stat().st_size > 100_000
        raw_info = raw_verify(asset, path)
        import_info = import_verify(asset, raw_info)
        report["assets"][asset] = {"raw": raw_info, "reloaded_in_blender": import_info}
    report["source_blend"] = verify_source()
    report["previews"] = verify_previews()
    # Final file-level acceptance summary.
    for asset, record in report["assets"].items():
        raw = record["raw"]; imp = record["reloaded_in_blender"]
        size = imp["bounds_blender_z_up"]["size"]
        log(f"[audit:summary] {asset}.glb | {raw['bytes']} bytes | SHA-256 {raw['sha256']}")
        log(f"[audit:summary] {asset} | triangles={raw['triangles']} | materials={raw['material_count']} | "
            f"Blender Z-up W x D x H = {size[0]:.4f} x {size[1]:.4f} x {size[2]:.4f} m | base Z=0 | centred XY")
    report["result"] = "PASS"
    JSON_PATH.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    log("[audit] RESULT: PASS — GLB raw checks, fresh Blender re-import, source .blend and PNG previews all verified")
    print(json.dumps({"result": "PASS", "json": str(JSON_PATH)}, ensure_ascii=False), flush=True)


if __name__ == "__main__":
    try:
        main()
    except Exception as exc:
        try:
            log(f"[audit] RESULT: FAIL — {type(exc).__name__}: {exc}")
            log(traceback.format_exc())
        except Exception:
            pass
        raise
