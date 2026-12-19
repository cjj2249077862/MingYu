"""PBR palette and the small, self-contained wood-grain texture bakery.

Only four colour maps are generated.  They are written as ordinary PNGs,
packed into the editable .blend and embedded by Blender's glTF exporter.
All other finishes are plain Principled BSDF values.
"""
from __future__ import annotations

import struct
import zlib
from pathlib import Path

import bpy
import numpy as np


def _srgb_to_linear(channel: float) -> float:
    return channel / 12.92 if channel <= 0.04045 else ((channel + 0.055) / 1.055) ** 2.4


def srgb(hex_value: str) -> tuple[float, float, float, float]:
    value = hex_value.lstrip("#")
    r, g, b = (int(value[i:i + 2], 16) / 255.0 for i in (0, 2, 4))
    return (_srgb_to_linear(r), _srgb_to_linear(g), _srgb_to_linear(b), 1.0)


def _chunk(tag: bytes, payload: bytes) -> bytes:
    return struct.pack(">I", len(payload)) + tag + payload + struct.pack(">I", zlib.crc32(tag + payload) & 0xFFFFFFFF)


def write_png(path: Path, rgb: np.ndarray) -> None:
    """Write an 8-bit RGB PNG without depending on Pillow."""
    rgb = np.ascontiguousarray(rgb.astype(np.uint8))
    height, width, _ = rgb.shape
    raw = b"".join(b"\x00" + rgb[row].tobytes() for row in range(height))
    header = struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0)
    path.write_bytes(
        b"\x89PNG\r\n\x1a\n"
        + _chunk(b"IHDR", header)
        + _chunk(b"IDAT", zlib.compress(raw, 7))
        + _chunk(b"IEND", b"")
    )


WOODS = {
    "Walnut": {
        "seed": 101,
        "rings": 31,
        "roughness": 0.62,
        # shadow, dark grain, body, lit ridge -- sRGB
        "colors": [(27, 15, 13), (51, 27, 20), (84, 45, 29), (132, 82, 48)],
    },
    "Cedar": {
        "seed": 211,
        "rings": 27,
        "roughness": 0.58,
        "colors": [(52, 27, 16), (95, 49, 25), (150, 86, 39), (202, 133, 66)],
    },
    "Ochre": {
        "seed": 337,
        "rings": 34,
        "roughness": 0.56,
        "colors": [(68, 34, 17), (125, 69, 27), (183, 117, 49), (229, 163, 82)],
    },
    "Rose": {
        "seed": 409,
        "rings": 24,
        "roughness": 0.56,
        "colors": [(37, 13, 16), (73, 25, 24), (121, 45, 34), (174, 82, 53)],
    },
}


def _spectral_noise(res: int, seed: int, sigma_along: float, sigma_across: float) -> np.ndarray:
    """Periodic, anisotropic band-limited noise. x is the grain direction."""
    rng = np.random.default_rng(seed)
    white = rng.standard_normal((res, res)).astype(np.float32)
    spectrum = np.fft.rfft2(white)
    fy = np.fft.fftfreq(res)[:, None].astype(np.float32)
    fx = np.fft.rfftfreq(res)[None, :].astype(np.float32)
    kernel = np.exp(-2.0 * (np.pi ** 2) * ((sigma_along * fx) ** 2 + (sigma_across * fy) ** 2))
    filtered = np.fft.irfft2(spectrum * kernel, s=(res, res))
    return (filtered - filtered.mean()) / (filtered.std() + 1e-6)


def _wood_rgb(res: int, spec: dict) -> np.ndarray:
    seed = spec["seed"]
    along = (np.arange(res, dtype=np.float32) + 0.5) / res
    across = (np.arange(res, dtype=np.float32) + 0.5) / res

    # The flow of the grain across the board is smoothly warped.
    drift = _spectral_noise(res, seed + 1, 82.0, 19.0)
    ripple = _spectral_noise(res, seed + 2, 24.0, 5.0)
    phase = across[:, None] * spec["rings"] + 1.50 * drift + 0.32 * ripple
    rings01 = 0.5 + 0.5 * np.sin(2.0 * np.pi * phase)
    # Thin latewood veins sit in the troughs; a faint secondary harmonic
    # gives the grain a hand-painted, slightly inked rhythm.
    veins = np.exp(-(rings01 / 0.12) ** 2)
    vein_echo = 0.5 + 0.5 * np.cos(2.0 * np.pi * phase)
    streak = _spectral_noise(res, seed + 3, 52.0, 0.95)
    pores = _spectral_noise(res, seed + 4, 15.0, 0.42)
    broad = _spectral_noise(res, seed + 5, 118.0, 25.0)
    tint = _spectral_noise(res, seed + 6, 42.0, 10.0)

    tone = (
        0.56
        + 0.135 * broad
        + 0.075 * (rings01 - 0.5)
        - 0.160 * veins
        + 0.045 * (vein_echo - 0.5)
        + 0.036 * streak
        + 0.018 * np.clip(pores, -2.2, 2.2)
        + 0.025 * np.clip(streak, -1.2, 1.8)
    )
    # Softly squared-up ramp keeps the dark veins crisp and the ridges luminous.
    tone = np.clip(tone, 0.0, 1.0)
    colors = np.asarray(spec["colors"], dtype=np.float32) / 255.0
    stops = np.array([0.0, 0.30, 0.61, 1.0], dtype=np.float32)
    rgb = np.empty((res, res, 3), dtype=np.float32)
    for channel in range(3):
        rgb[:, :, channel] = np.interp(tone, stops, colors[:, channel])
    # gentle warm/cool temperature drift: deeper red in latewood, honey in sapwood
    rgb[:, :, 0] += 0.012 * tint
    rgb[:, :, 1] += 0.006 * tint
    rgb[:, :, 2] += 0.004 * broad
    rgb += np.random.default_rng(seed + 77).uniform(-0.5 / 255, 0.5 / 255, size=rgb.shape).astype(np.float32)
    return np.clip(rgb * 255.0 + 0.5, 0, 255).astype(np.uint8)


def bake_wood_textures(textures_dir: Path, res: int = 512) -> dict[str, Path]:
    textures_dir.mkdir(parents=True, exist_ok=True)
    paths: dict[str, Path] = {}
    for name, spec in WOODS.items():
        filename = f"wood_{name.lower()}.png"
        path = textures_dir / filename
        write_png(path, _wood_rgb(res, spec))
        paths[name] = path
    return paths


SOLIDS = {
    # name: (sRGB hex, metallic, roughness)
    "Iron_Blued": ("#1C2A3D", 0.70, 0.36),
    "Brass_Aged": ("#D2A04A", 0.68, 0.31),
    "Gold_Ink": ("#FFD973", 0.10, 0.30),
    "Vermilion_Seal": ("#A9291F", 0.0, 0.36),
    "Indigo_Enamel": ("#122740", 0.20, 0.25),
    "Core_Shadow": ("#1B100D", 0.0, 0.84),
}


def _principled(name: str):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.use_backface_culling = True
    nodes = mat.node_tree.nodes
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    output.location = (320, 0)
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (0, 0)
    mat.node_tree.links.new(bsdf.outputs["BSDF"], output.inputs["Surface"])
    return mat, bsdf


def build_materials(texture_paths: dict[str, Path]):
    mats: dict[str, bpy.types.Material] = {}
    for name, path in texture_paths.items():
        mat, bsdf = _principled(f"Wood_{name}")
        bsdf.inputs["Roughness"].default_value = WOODS[name]["roughness"]
        bsdf.inputs["Metallic"].default_value = 0.0
        image = bpy.data.images.load(str(path), check_existing=False)
        image.name = f"T_Wood_{name}"
        image.colorspace_settings.name = "sRGB"
        image.pack()
        node = mat.node_tree.nodes.new("ShaderNodeTexImage")
        node.name = f"Grain_{name}"
        node.label = f"Baked grain · {name}"
        node.image = image
        node.interpolation = "Linear"
        node.extension = "REPEAT"
        node.location = (-360, 120)
        mat.node_tree.links.new(node.outputs["Color"], bsdf.inputs["Base Color"])
        mat.diffuse_color = (0.48, 0.25, 0.11, 1.0)
        mats[mat.name] = mat

    for name, (hex_color, metallic, roughness) in SOLIDS.items():
        mat, bsdf = _principled(name)
        color = srgb(hex_color)
        bsdf.inputs["Base Color"].default_value = color
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        mat.diffuse_color = color
        mat.metallic = metallic
        mat.roughness = roughness
        mats[name] = mat
    return mats
