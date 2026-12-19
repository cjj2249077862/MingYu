"""Independent disk audit for the FieldStructures deliverables.

Run in a fresh headless Blender process:
  blender.exe -b --factory-startup --disable-autoexec --python-exit-code 1 \
      --python tools/Blender/FieldStructures/verify_assets.py

It reopens the saved .blend, reads the binary GLB chunks/accessors directly,
re-imports each GLB into an empty Blender scene, and writes verification.json.
"""
import datetime
import hashlib
import json
import math
from pathlib import Path
import struct
import sys
import time

HERE = Path(__file__).resolve().parent
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True

import bmesh  # noqa: E402
import bpy  # noqa: E402

from materials import PALETTE  # noqa: E402

ROOT = HERE.parents[2]
SOURCE_BLEND = ROOT / "art-source" / "field-structures" / "FieldStructures.blend"
RUNTIME_DIR = ROOT / "MingYu" / "Art" / "FieldStructures"
OUTPUT_DIR = ROOT / "output" / "runtime-check" / "field-structures"
REPORT_JSON = OUTPUT_DIR / "verification.json"
PREVIEW_PNG = OUTPUT_DIR / "structures-preview.png"

TOL = 2.0e-5
ASSETS = {
    "StonePillar": {
        "glb": RUNTIME_DIR / "StonePillar.glb",
        "collection": "01 StonePillar",
        "tri_min": 500, "tri_max": 4000,
        "required_materials": {
            "FS_Stone_Deep", "FS_Stone_Blue", "FS_Stone_Cyan", "FS_Stone_Mist",
            "FS_Bronze_Dark", "FS_Bronze_Aged", "FS_Gold_Gilt", "FS_Lacquer_Oxblood", "FS_Cinnabar",
            "FS_Lantern_Honey", "FS_Lantern_Amber",
        },
    },
    "StoneWall": {
        "glb": RUNTIME_DIR / "StoneWall.glb",
        "collection": "02 StoneWall",
        "tri_min": 500, "tri_max": 4000,
        "required_materials": {
            "FS_Stone_Deep", "FS_Stone_Blue", "FS_Stone_Cyan", "FS_Stone_Mist",
            "FS_Bronze_Aged", "FS_Bronze_Dark", "FS_Gold_Gilt",
            "FS_Lacquer_Oxblood", "FS_Cinnabar",
        },
    },
}


def stamp(message):
    print(f"[{time.strftime('%Y-%m-%d %H:%M:%S')}] {message}", flush=True)


def sha256(path):
    digest = hashlib.sha256()
    with Path(path).open("rb") as handle:
        for block in iter(lambda: handle.read(1 << 20), b""):
            digest.update(block)
    return digest.hexdigest()


def close(a, b, tol=TOL):
    return abs(float(a) - float(b)) <= tol


def parse_glb(path, spec):
    raw = path.read_bytes()
    if len(raw) < 20:
        raise AssertionError(f"{path.name}: too small for GLB")
    magic, version, declared_length = struct.unpack_from("<4sII", raw, 0)
    assert magic == b"glTF", f"{path.name}: bad GLB magic"
    assert version == 2, f"{path.name}: unexpected GLB version {version}"
    assert declared_length == len(raw), f"{path.name}: declared length differs from file size"
    offset = 12
    chunks = []
    while offset < len(raw):
        assert offset + 8 <= len(raw), f"{path.name}: truncated chunk header"
        chunk_length, chunk_type = struct.unpack_from("<II", raw, offset)
        offset += 8
        assert offset + chunk_length <= len(raw), f"{path.name}: truncated chunk body"
        chunks.append((chunk_type, raw[offset:offset + chunk_length]))
        offset += chunk_length
    assert offset == len(raw), f"{path.name}: trailing bytes after chunks"
    assert len(chunks) == 2, f"{path.name}: expected JSON + BIN chunks"
    assert chunks[0][0] == 0x4E4F534A, f"{path.name}: first chunk is not JSON"
    assert chunks[1][0] == 0x004E4942, f"{path.name}: second chunk is not BIN"
    doc = json.loads(chunks[0][1].rstrip(b" \t\r\n\x00").decode("utf-8"))
    binary = chunks[1][1]

    assert doc["asset"]["version"] == "2.0"
    assert len(doc["scenes"]) == 1, f"{path.name}: expected one scene"
    assert doc["scenes"][0]["nodes"] == [0], f"{path.name}: expected one root node"
    assert len(doc["nodes"]) == 1, f"{path.name}: stray nodes in runtime GLB"
    node = doc["nodes"][0]
    assert node["name"] == path.stem, f"{path.name}: node renamed to {node['name']!r}"
    for transform_key in ("translation", "rotation", "scale", "matrix", "children"):
        assert transform_key not in node, f"{path.name}: unexpected node transform/key {transform_key}"
    assert "mesh" in node and len(doc["meshes"]) == 1
    for forbidden in ("animations", "skins", "images", "textures", "samplers", "cameras"):
        assert not doc.get(forbidden), f"{path.name}: unexpected {forbidden}"
    assert not doc.get("extensionsRequired"), f"{path.name}: required extensions present"

    assert len(doc["buffers"]) == 1
    assert "uri" not in doc["buffers"][0], f"{path.name}: external buffer URI present"
    byte_length = doc["buffers"][0]["byteLength"]
    assert byte_length <= len(binary) and len(binary) - byte_length < 4
    assert len(doc["bufferViews"]) > 0 and len(doc["accessors"]) > 0
    for view in doc["bufferViews"]:
        start = view.get("byteOffset", 0)
        assert start >= 0 and view["byteLength"] > 0 and start + view["byteLength"] <= byte_length

    accessors = doc["accessors"]
    views = doc["bufferViews"]

    def unpack_accessor(index, expected_components, allowed_types):
        acc = accessors[index]
        assert acc["type"] in allowed_types
        key = (acc["componentType"], acc["type"])
        formats = {
            (5126, "VEC3"): ("<3f", 12), (5126, "VEC2"): ("<2f", 8),
            (5123, "SCALAR"): ("<H", 2), (5125, "SCALAR"): ("<I", 4),
            (5121, "VEC4"): ("<4B", 4),
        }
        assert key in formats, f"{path.name}: unsupported accessor layout {key}"
        fmt, element_size = formats[key]
        assert acc["componentType"] != 5126 or acc["type"] in ("VEC2", "VEC3")
        expected_components = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[acc["type"]]
        view = views[acc["bufferView"]]
        stride = view.get("byteStride", element_size)
        assert stride >= element_size
        start = view.get("byteOffset", 0) + acc.get("byteOffset", 0)
        count = acc["count"]
        assert count > 0 and start >= 0
        assert start + (count - 1) * stride + element_size <= view.get("byteOffset", 0) + view["byteLength"]
        return [struct.unpack_from(fmt, binary, start + i * stride) for i in range(count)]

    assert len(doc["materials"]) > 0
    materials = []
    for material in doc["materials"]:
        name = material["name"]
        assert name in PALETTE, f"{path.name}: material outside shared palette: {name}"
        pbr = material.get("pbrMetallicRoughness")
        assert pbr is not None, f"{path.name}: {name} missing PBR block"
        base = pbr.get("baseColorFactor")
        assert base is not None and len(base) == 4 and all(math.isfinite(x) for x in base)
        assert all(0.0 <= x <= 1.0 for x in base), f"{path.name}: {name} baseColorFactor out of range"
        assert "baseColorTexture" not in pbr, f"{path.name}: {name} references a base-colour texture"
        assert "normalTexture" not in material and "occlusionTexture" not in material and "emissiveTexture" not in material
        for field, default in (("metallicFactor", 1.0), ("roughnessFactor", 1.0)):
            value = pbr.get(field, default)
            assert math.isfinite(value) and 0.0 <= value <= 1.0
        for ext_name in material.get("extensions", {}):
            assert ext_name == "KHR_materials_emissive_strength", f"{path.name}: unexpected material extension {ext_name}"
        materials.append({
            "name": name,
            "baseColorFactor": [round(v, 6) for v in base],
            "metallicFactor": round(pbr.get("metallicFactor", 1.0), 6),
            "roughnessFactor": round(pbr.get("roughnessFactor", 1.0), 6),
            "emissiveFactor": material.get("emissiveFactor"),
            "emissiveStrength": material.get("extensions", {}).get(
                "KHR_materials_emissive_strength", {}).get("emissiveStrength"),
        })

    primitives = doc["meshes"][0]["primitives"]
    assert len(primitives) == len(materials), f"{path.name}: expected one primitive per material"
    used_materials = []
    triangles = 0
    triangles_from_indices = 0
    position_vertices = 0
    normal_vertices = 0
    global_min = [math.inf] * 3
    global_max = [-math.inf] * 3
    for primitive in primitives:
        assert primitive.get("mode", 4) == 4, f"{path.name}: non-triangle primitive"
        assert "material" in primitive and 0 <= primitive["material"] < len(materials)
        used_materials.append(materials[primitive["material"]]["name"])
        attrs = primitive["attributes"]
        assert "POSITION" in attrs and "NORMAL" in attrs, f"{path.name}: missing vertex attributes"
        assert "TEXCOORD_0" not in attrs and "COLOR_0" not in attrs
        positions = unpack_accessor(attrs["POSITION"], 3, ("VEC3",))
        normals = unpack_accessor(attrs["NORMAL"], 3, ("VEC3",))
        assert len(normals) == len(positions)
        pos_acc = accessors[attrs["POSITION"]]
        assert pos_acc["componentType"] == 5126
        assert len(pos_acc["min"]) == 3 and len(pos_acc["max"]) == 3
        mins = [min(p[i] for p in positions) for i in range(3)]
        maxs = [max(p[i] for p in positions) for i in range(3)]
        for axis in range(3):
            assert close(mins[axis], pos_acc["min"][axis]) and close(maxs[axis], pos_acc["max"][axis]), (
                f"{path.name}: POSITION accessor min/max mismatch on axis {axis}")
            global_min[axis] = min(global_min[axis], mins[axis])
            global_max[axis] = max(global_max[axis], maxs[axis])
        for p in positions:
            assert all(math.isfinite(v) for v in p)
        for n in normals:
            assert all(math.isfinite(v) for v in n)
            length = math.sqrt(sum(v * v for v in n))
            assert 0.98 <= length <= 1.02, f"{path.name}: non-unit normal length {length}"
        position_vertices += len(positions)
        normal_vertices += len(normals)

        assert "indices" in primitive, f"{path.name}: indexed triangles expected"
        index_acc = accessors[primitive["indices"]]
        assert index_acc["type"] == "SCALAR" and index_acc["componentType"] in (5123, 5125)
        assert index_acc["count"] % 3 == 0
        indices = [value[0] for value in unpack_accessor(primitive["indices"], 1, ("SCALAR",))]
        assert len(indices) == index_acc["count"]
        assert min(indices) >= 0 and max(indices) < len(positions), f"{path.name}: index out of range"
        # Degenerate triangles would not contribute a rendered surface.
        for k in range(0, len(indices), 3):
            a, b, c = indices[k:k + 3]
            assert len({a, b, c}) == 3, f"{path.name}: repeated-index triangle"
        tri_count = len(indices) // 3
        triangles_from_indices += tri_count
        triangles = triangles_from_accessor = sum(
            accessors[p["indices"]]["count"] // 3 for p in primitives)
    assert len(set(used_materials)) == len(used_materials)
    assert set(used_materials) == set(spec["required_materials"]), (
        f"{path.name}: required material set differs: {sorted(set(used_materials) ^ spec['required_materials'])}")

    extents = [global_max[i] - global_min[i] for i in range(3)]
    # glTF: X right, Y up, Z toward Blender -Y. Return both coordinate conventions.
    blender_min = [global_min[0], -global_max[2], global_min[1]]
    blender_max = [global_max[0], -global_min[2], global_max[1]]
    dims_blender = [blender_max[i] - blender_min[i] for i in range(3)]
    assert spec["tri_min"] <= triangles <= spec["tri_max"], f"{path.name}: triangle budget {triangles}"

    if path.stem == "StonePillar":
        assert 2.1 <= dims_blender[2] <= 2.5, f"{path.name}: height {dims_blender[2]} not in 2.1–2.5 m"
        assert close(dims_blender[0], dims_blender[1], 0.002), "pillar footprint should be radially balanced"
        assert close(blender_min[0], -blender_max[0], 0.002) and close(blender_min[1], -blender_max[1], 0.002)
        assert any(m["emissiveFactor"] and max(m["emissiveFactor"]) > 0.05 for m in materials), "missing lantern emission"
    else:
        assert close(dims_blender[0], 4.0, 0.002), f"wall length {dims_blender[0]} != 4.0 m"
        assert close(dims_blender[1], 0.85, 0.003), f"wall thickness {dims_blender[1]} != 0.85 m"
        assert 1.4 <= dims_blender[2] <= 1.7, f"wall height {dims_blender[2]} not in 1.4–1.7 m"
        assert close(blender_min[0], -2.0, 0.002) and close(blender_max[0], 2.0, 0.002)
        assert close(blender_min[1], -0.425, 0.003) and close(blender_max[1], 0.425, 0.003)
    assert close(blender_min[2], 0.0, 1e-5), f"{path.name}: bottom is not on z=0 ({blender_min[2]})"
    assert triangles == triangles_from_accessor

    info = {
        "path": path.relative_to(ROOT).as_posix(),
        "file_bytes": path.stat().st_size,
        "sha256": sha256(path),
        "glb_version": version,
        "generator": doc["asset"].get("generator"),
        "node_names": [node["name"]],
        "mesh_names": [doc["meshes"][0].get("name")],
        "primitive_count": len(primitives),
        "triangles": triangles,
        "indexed_vertices": position_vertices,
        "vertex_normals": normal_vertices,
        "material_count": len(materials),
        "material_names": [m["name"] for m in materials],
        "materials": materials,
        "extensions_used": doc.get("extensionsUsed", []),
        "external_dependencies": [],
        "animations": 0,
        "skins": 0,
        "bounds_gltf_y_up": {"min": [round(v, 6) for v in global_min], "max": [round(v, 6) for v in global_max]},
        "dimensions_gltf_x_height_z": [round(v, 6) for v in extents],
        "bounds_blender": {"min": [round(v, 6) for v in blender_min], "max": [round(v, 6) for v in blender_max]},
        "dimensions_blender_xyz": [round(v, 6) for v in dims_blender],
        "extras": node.get("extras", {}),
        "checks": {
            "binary_glb_header_and_chunks": True,
            "single_identity_root_node": True,
            "accessor_minmax_matches_binary_positions": True,
            "unit_normals": True,
            "indices_in_range_non_degenerate": True,
            "pbr_factors_only_no_textures": True,
            "no_animation_skin_external_uri": True,
        },
    }
    stamp(
        f"GLB PASS {path.stem}: tris={triangles} materials={len(materials)} "
        f"Blender-space bounds=({dims_blender[0]:.4f}, {dims_blender[1]:.4f}, {dims_blender[2]:.4f}) "
        f"sha256={info['sha256']}")
    return info


def inspect_source():
    assert SOURCE_BLEND.is_file(), "FieldStructures.blend missing"
    bpy.ops.wm.open_mainfile(filepath=str(SOURCE_BLEND), load_ui=False, use_scripts=False)
    assert not bpy.data.libraries, "source blend must not link external libraries"
    assert not bpy.data.armatures, "source blend must not contain armatures"
    assert not bpy.data.actions, "source blend must not contain animations"
    collections = {c.name for c in bpy.data.collections}
    for needed in ("01 StonePillar", "02 StoneWall", "03 Night Studio"):
        assert needed in collections, f"missing collection {needed}"
    assert "Preview_StonePillar" in bpy.data.objects and "Preview_StoneWall" in bpy.data.objects
    result = {}
    for name, spec in ASSETS.items():
        obj = bpy.data.objects.get(name)
        assert obj is not None and obj.type == "MESH", f"missing mesh object {name}"
        assert spec["collection"] in {c.name for c in obj.users_collection}, f"{name} is in the wrong collection"
        assert obj.hide_render is True, f"canonical {name} should be hidden from render to avoid origin overlap"
        assert all(abs(v) < 1e-7 for v in obj.location), f"{name}: location is not origin"
        assert all(abs(v) < 1e-7 for v in obj.rotation_euler), f"{name}: rotation is not identity"
        assert all(abs(v - 1.0) < 1e-7 for v in obj.scale), f"{name}: scale is not identity"
        assert len(obj.modifiers) == 0, f"{name}: unexpected modifiers"
        preview = bpy.data.objects.get(f"Preview_{name}")
        assert preview is not None and preview.data is obj.data, f"Preview_{name} is not linked to canonical mesh"
        mesh = obj.data
        mesh.calc_loop_triangles()
        tris = len(mesh.loop_triangles)
        assert len(mesh.polygons) == tris, f"{name}: source mesh is not fully triangulated"
        assert all(p.loop_total == 3 for p in mesh.polygons)
        mat_names = [m.name for m in mesh.materials]
        assert set(mat_names) == set(spec["required_materials"]), f"{name}: material set mismatch"
        assert len(mat_names) == len(set(mat_names))
        assert all(p.material_index < len(mat_names) for p in mesh.polygons)
        for mat in mesh.materials:
            assert mat.use_nodes and mat.node_tree
            assert any(n.type == "BSDF_PRINCIPLED" for n in mat.node_tree.nodes), f"{mat.name}: no Principled BSDF"
            assert not any(n.type in {"TEX_IMAGE", "TEX_ENVIRONMENT"} for n in mat.node_tree.nodes), (
                f"{mat.name}: source material relies on an image")
        xs = [v.co.x for v in mesh.vertices]
        ys = [v.co.y for v in mesh.vertices]
        zs = [v.co.z for v in mesh.vertices]
        dims = [max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)]
        assert close(min(zs), 0.0, 1e-6), f"{name}: source bottom not at z=0"
        assert spec["tri_min"] <= tris <= spec["tri_max"]
        bm = bmesh.new()
        bm.from_mesh(mesh)
        non_manifold = sum(1 for e in bm.edges if not e.is_manifold)
        loose_verts = sum(1 for v in bm.verts if not v.link_edges)
        opposite = sum(1 for e in bm.edges if not e.is_contiguous)
        degenerate = sum(1 for f in bm.faces if f.calc_area() <= 1e-12)
        volume = bm.calc_volume(signed=True)
        edge_count = len(bm.edges)
        bm.free()
        assert non_manifold == 0 and loose_verts == 0 and opposite == 0 and degenerate == 0, (
            f"{name}: topology defect nm={non_manifold} loose={loose_verts} opposite={opposite} degenerate={degenerate}")
        assert volume > 0.02, f"{name}: unexpected enclosed volume {volume}"
        result[name] = {
            "collection": spec["collection"],
            "object_type": obj.type,
            "location": [round(v, 6) for v in obj.location],
            "rotation": [round(v, 6) for v in obj.rotation_euler],
            "scale": [round(v, 6) for v in obj.scale],
            "vertices": len(mesh.vertices),
            "triangles": tris,
            "material_count": len(mat_names),
            "material_names": mat_names,
            "bounds_blender": {"min": [round(min(xs), 6), round(min(ys), 6), round(min(zs), 6)],
                               "max": [round(max(xs), 6), round(max(ys), 6), round(max(zs), 6)]},
            "dimensions_blender_xyz": [round(v, 6) for v in dims],
            "edge_count": edge_count,
            "non_manifold_edges": non_manifold,
            "non_contiguous_edges": opposite,
            "degenerate_triangles": degenerate,
            "signed_volume_m3": round(volume, 6),
            "custom_properties": {k: obj[k] for k in obj.keys() if not k.startswith("_")},
        }
        stamp(f"SOURCE PASS {name}: tris={tris} verts={len(mesh.vertices)} closed-manifold=True volume={volume:.4f}m3")
    assert "README FieldStructures" in bpy.data.texts
    return {
        "path": SOURCE_BLEND.relative_to(ROOT).as_posix(),
        "file_bytes": SOURCE_BLEND.stat().st_size,
        "sha256": sha256(SOURCE_BLEND),
        "blender_version": bpy.app.version_string,
        "collections": sorted(c.name for c in bpy.data.collections),
        "assets": result,
        "studio_objects": sorted(o.name for o in bpy.data.objects if o.type in {"LIGHT", "CAMERA"} or o.name.startswith("Studio_") or o.name.startswith("Preview_")),
        "readme_text_block": True,
        "external_libraries": 0,
        "armatures": 0,
        "actions": 0,
    }


def reimport_glb(info, spec):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    path = ROOT / info["path"]
    result = bpy.ops.import_scene.gltf(filepath=str(path))
    assert "FINISHED" in result, f"{path.name}: import operator did not finish"
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    others = [o for o in bpy.data.objects if o.type not in {"MESH", "EMPTY"}]
    assert len(meshes) == 1, f"{path.name}: expected exactly one mesh object after import, got {len(meshes)}"
    assert not others, f"{path.name}: unexpected cameras/lights/armatures after import: {[o.name for o in others]}"
    assert len(bpy.data.actions) == 0 and len(bpy.data.armatures) == 0
    obj = meshes[0]
    mesh = obj.data
    mesh.calc_loop_triangles()
    tris = len(mesh.loop_triangles)
    assert tris == info["triangles"], f"{path.name}: reimported triangles {tris} != raw GLB {info['triangles']}"
    mat_names = [m.name for m in mesh.materials]
    assert len(mat_names) == info["material_count"], f"{path.name}: reimported material count differs"
    assert len({m.name for m in mesh.materials}) == len(mat_names)
    coords = [obj.matrix_world @ v.co for v in mesh.vertices]
    mins = [min(co[i] for co in coords) for i in range(3)]
    maxs = [max(co[i] for co in coords) for i in range(3)]
    dims = [maxs[i] - mins[i] for i in range(3)]
    for i in range(3):
        assert close(mins[i], info["bounds_blender"]["min"][i], 2e-4), (
            f"{path.name}: reimport min axis {i} {mins[i]} != {info['bounds_blender']['min'][i]}")
        assert close(maxs[i], info["bounds_blender"]["max"][i], 2e-4), (
            f"{path.name}: reimport max axis {i} {maxs[i]} != {info['bounds_blender']['max'][i]}")
    assert obj.name == path.stem, f"{path.name}: reimport object renamed to {obj.name}"
    imported = {
        "object_names": [o.name for o in meshes],
        "triangles": tris,
        "material_count": len(mat_names),
        "material_names": mat_names,
        "dimensions_blender_xyz": [round(v, 6) for v in dims],
        "bounds_blender": {"min": [round(v, 6) for v in mins], "max": [round(v, 6) for v in maxs]},
        "load_result": "FINISHED",
    }
    stamp(f"REIMPORT PASS {path.stem}: object={obj.name} tris={tris} materials={len(mat_names)} dims={[round(v, 4) for v in dims]}")
    return imported


def inspect_png(path):
    if not path.is_file():
        return {"path": path.relative_to(ROOT).as_posix(), "exists": False}
    raw = path.read_bytes()
    assert raw[:8] == b"\x89PNG\r\n\x1a\n", "preview is not a PNG"
    length, kind = struct.unpack_from(">I4s", raw, 8)
    assert kind == b"IHDR" and length == 13
    width, height, bit_depth, color_type, _, _, _ = struct.unpack_from(">IIBBBBB", raw, 16)
    assert raw[-8:-4] == b"IEND", "preview missing IEND"
    assert bit_depth == 8 and color_type == 2, "expected 8-bit RGB preview"
    assert width * 2 == height * 3 or width * 9 == height * 16, "preview must be 3:2 or 16:9"
    stamp(f"PREVIEW PASS {path.name}: PNG {width}x{height} RGB8 {len(raw)} bytes")
    return {
        "path": path.relative_to(ROOT).as_posix(), "exists": True, "format": "PNG",
        "width": width, "height": height, "aspect_ratio": "3:2" if width * 2 == height * 3 else "16:9",
        "bit_depth": bit_depth, "color_type": "RGB", "file_bytes": len(raw), "sha256": sha256(path),
    }


def main():
    started = time.time()
    stamp(f"VERIFY START Blender {bpy.app.version_string} from fresh process")
    for path in (SOURCE_BLEND, RUNTIME_DIR / "StonePillar.glb", RUNTIME_DIR / "StoneWall.glb", PREVIEW_PNG):
        assert path.is_file() and path.stat().st_size > 0, f"missing deliverable {path}"
    preview = inspect_png(PREVIEW_PNG)
    report = {
        "schema": "mingyu.field-structures.verification.v1",
        "generated_at": datetime.datetime.now().astimezone().isoformat(timespec="seconds"),
        "blender_version": bpy.app.version_string,
        "root": str(ROOT),
        "preview": preview,
        "source": inspect_source(),
        "glb": {},
        "reimport": {},
    }
    for name, spec in ASSETS.items():
        raw_info = parse_glb(spec["glb"], spec)
        report["glb"][name] = raw_info
        source = report["source"]["assets"][name]
        assert source["triangles"] == raw_info["triangles"], f"{name}: source/GLB triangle mismatch"
        assert source["material_count"] == raw_info["material_count"], f"{name}: source/GLB material count mismatch"
        assert source["material_names"] == raw_info["material_names"], f"{name}: source/GLB material set/order mismatch"
        for axis in range(3):
            assert close(source["dimensions_blender_xyz"][axis], raw_info["dimensions_blender_xyz"][axis], 2e-5)
        report["reimport"][name] = reimport_glb(raw_info, spec)
    # A quick summary table useful when reading logs without opening JSON.
    stamp("SUMMARY name | tris | material_count | Blender-space W x D x H (m) | sha256")
    for name, raw_info in report["glb"].items():
        dims = raw_info["dimensions_blender_xyz"]
        stamp(f"SUMMARY {name} | {raw_info['triangles']} | {raw_info['material_count']} | "
              f"{dims[0]:.6f} x {dims[1]:.6f} x {dims[2]:.6f} | {raw_info['sha256']}")
    stamp(f"SOURCE blend sha256={report['source']['sha256']} bytes={report['source']['file_bytes']}")
    godot_path = OUTPUT_DIR / "godot-smoke-result.json"
    if godot_path.is_file():
        report["godot_runtime_load"] = json.loads(godot_path.read_text(encoding="utf-8"))
        stamp("GODOT runtime smoke result attached from godot-smoke-result.json")
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    REPORT_JSON.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    stamp(f"WROTE {REPORT_JSON.relative_to(ROOT).as_posix()} ({REPORT_JSON.stat().st_size} bytes)")
    stamp(f"VERIFY PASS all checks in {time.time() - started:.2f}s")


if __name__ == "__main__":
    main()
