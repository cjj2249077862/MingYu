"""Self-contained PBR palette for the ghost-market field structures.

Every runtime material uses only Principled BSDF factors. No image textures,
external files, or game-specific shaders are required by either GLB.
"""
from dataclasses import dataclass

import bpy


@dataclass(frozen=True)
class Finish:
    srgb: str
    metallic: float = 0.0
    roughness: float = 0.5
    emission: str | None = None
    emission_strength: float = 0.0


# Shared palette: cold Qing stone, aged bronze, warm gilt, oxblood lacquer,
# and two emissive shades for the lantern panes of the pillar.
PALETTE = {
    "FS_Stone_Deep": Finish("18222c", 0.0, 0.86),
    "FS_Stone_Blue": Finish("2e3f4b", 0.0, 0.80),
    "FS_Stone_Cyan": Finish("49616e", 0.0, 0.75),
    "FS_Stone_Mist": Finish("81969e", 0.0, 0.70),
    "FS_Bronze_Dark": Finish("38281f", 0.64, 0.46),
    "FS_Bronze_Aged": Finish("9d682e", 0.74, 0.36),
    "FS_Gold_Gilt": Finish("e8b65a", 0.84, 0.25),
    "FS_Lacquer_Oxblood": Finish("5c1b21", 0.05, 0.32),
    "FS_Cinnabar": Finish("a3362a", 0.06, 0.28),
    "FS_Lantern_Honey": Finish("ec8626", 0.0, 0.46, "ff6410", 1.15),
    "FS_Lantern_Amber": Finish("ffba52", 0.0, 0.42, "ff9a28", 2.35),
}

# Short aliases keep the modelling modules readable without hiding the
# runtime material names written into the GLB.
DEEP = "FS_Stone_Deep"
BLUE = "FS_Stone_Blue"
CYAN = "FS_Stone_Cyan"
MIST = "FS_Stone_Mist"
BRONZE_DARK = "FS_Bronze_Dark"
BRONZE = "FS_Bronze_Aged"
GOLD = "FS_Gold_Gilt"
OXBLOOD = "FS_Lacquer_Oxblood"
CINNABAR = "FS_Cinnabar"
HONEY = "FS_Lantern_Honey"
AMBER = "FS_Lantern_Amber"


def srgb_to_linear(channel: float) -> float:
    if channel <= 0.04045:
        return channel / 12.92
    return ((channel + 0.055) / 1.055) ** 2.4


def hex_to_linear_rgb(value: str) -> tuple[float, float, float]:
    text = value.lstrip("#")
    if len(text) != 6:
        raise ValueError(f"Expected RRGGBB, got {value!r}")
    return tuple(srgb_to_linear(int(text[i:i + 2], 16) / 255.0) for i in (0, 2, 4))


def get_material(name: str):
    """Return one cached PBR material, creating it on first use."""
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    if name not in PALETTE:
        raise KeyError(f"Unknown palette entry: {name}")
    finish = PALETTE[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.use_backface_culling = True
    base = hex_to_linear_rgb(finish.srgb)
    mat.diffuse_color = (*base, 1.0)
    mat.metallic = finish.metallic
    mat.roughness = finish.roughness
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf is None:
        raise RuntimeError(f"Material {name} has no Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*base, 1.0)
    bsdf.inputs["Metallic"].default_value = finish.metallic
    bsdf.inputs["Roughness"].default_value = finish.roughness
    if finish.emission:
        bsdf.inputs["Emission Color"].default_value = (*hex_to_linear_rgb(finish.emission), 1.0)
        bsdf.inputs["Emission Strength"].default_value = finish.emission_strength
    else:
        bsdf.inputs["Emission Strength"].default_value = 0.0
    return mat
