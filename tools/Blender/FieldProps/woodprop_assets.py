"""Art direction and construction of the two destructible ghost-market props.

CRATE  -- "封" cargo crate: staggered hand-planed boards, deep walnut frame,
          blue-black iron corner armour, brass nail heads, a hanging
          vermilion seal and a coin-lock medallion.
CASK   -- "酒" wine cask: sixteen gabled rosewood staves, blued iron and aged
          brass hoops, clipped-plank lid, an octagonal wine cartouche and a
          gold plum-blossom seal.  Both share the same PBR/wood family.
"""
from __future__ import annotations

import math
from pathlib import Path

import bpy
from mathutils import Vector

from woodprop_geometry import (
    UV_TILE_U, UV_TILE_V, PropBuilder, clipped_circle_band, create_glyph,
    create_lathe_z, create_rivet, create_slab_xz, create_slab_xy, zero_uv,
)


def _mat(mats, key):
    if key not in mats:
        raise KeyError(f"Unknown material {key}")
    return mats[key]


# ===========================================================================
# 1. SEALED CARGO CRATE
# ===========================================================================
def build_crate(collection, mats):
    b = PropBuilder("Crate", collection, seed=1218)
    wood = lambda key: _mat(mats, f"Wood_{key}")
    iron = _mat(mats, "Iron_Blued")
    brass = _mat(mats, "Brass_Aged")
    gold = _mat(mats, "Gold_Ink")
    red = _mat(mats, "Vermilion_Seal")
    indigo = _mat(mats, "Indigo_Enamel")
    shadow = _mat(mats, "Core_Shadow")

    W = 0.576                    # half-width of the timber carcase
    GUARD = 0.018                # iron plate thickness outside the carcase
    EXT = W + GUARD              # 0.594: outer reach of the corner armour (nail heads add a little)
    RIM_TOP = 1.083
    RIM_BOT = 0.975
    RIM_H = RIM_TOP - RIM_BOT
    RIM_W = 0.100
    RIM_Z = (RIM_TOP + RIM_BOT) * 0.5
    EMBLEM_Z = 0.600

    # ---- heavy skids: they lift the body just clear of the paving ------------
    for label, sx in (("L", -1), ("R", 1)):
        b.box(f"Skid_{label}", (sx * 0.392, 0.0, 0.0375), (0.156, 1.132, 0.075),
              wood("Walnut"), "Woodwork", bevel=0.020, grain=(0.0, 1.0, 0.0))

    # Darkness behind the board joints.  Its top is also seen in lid gaps.
    b.box("Carcass", (0.0, 0.0, 0.535), (1.074, 1.074, 0.900), shadow,
          "Woodwork", bevel=0.0, grain=(1.0, 0.0, 0.0))

    # ---- corner posts --------------------------------------------------------
    post_w = 0.106
    post_c = W - post_w * 0.5
    for label, sx, sy in (("FR", 1, -1), ("FL", -1, -1), ("BR", 1, 1), ("BL", -1, 1)):
        b.box(f"Post_{label}", (sx * post_c, sy * post_c, 0.5325),
              (post_w, post_w, 0.921), wood("Walnut"), "Woodwork",
              bevel=0.018, grain=(0.0, 0.0, 1.0))

    # ---- side boards ---------------------------------------------------------
    gaps = 0.0105
    heights = [0.207, 0.198, 0.192, 0.2015]
    outer = [0.5665, 0.5705, 0.5670, 0.5695]
    thick = [0.070, 0.067, 0.072, 0.069]
    sides = [
        ("Front", (0.0, -1.0), ("Cedar", "Ochre", "Cedar", "Rose"), (1.0, 0.0, 0.0)),
        ("Right", (1.0, 0.0), ("Ochre", "Cedar", "Rose", "Cedar"), (0.0, 1.0, 0.0)),
        ("Back", (0.0, 1.0), ("Rose", "Cedar", "Ochre", "Cedar"), (1.0, 0.0, 0.0)),
        ("Left", (-1.0, 0.0), ("Cedar", "Rose", "Cedar", "Ochre"), (0.0, 1.0, 0.0)),
    ]
    for side_index, (side_name, (nx, ny), finishes, grain) in enumerate(sides):
        z = 0.153
        for row, (height, finish) in enumerate(zip(heights, finishes)):
            outer_face = outer[(row + side_index) % 4]
            thickness = thick[(row + 2 * side_index) % 4]
            centre_z = z + height * 0.5
            if nx:
                centre = (nx * (outer_face - thickness * 0.5), 0.0, centre_z)
                size = (thickness, 0.992, height)
            else:
                centre = (0.0, ny * (outer_face - thickness * 0.5), centre_z)
                size = (0.992, thickness, height)
            b.box(f"Plank_{side_name}_{row + 1:02d}", centre, size,
                  wood(finish), "Woodwork", bevel=0.0165, grain=grain,
                  tile_u=0.92, tile_v=0.57)
            z += height + gaps

    # ---- belt rails at the foot --------------------------------------------
    rail_outer = W + 0.003
    rail_thick = 0.084
    rail_h = 0.094
    rail_z = 0.117
    for label, ny in (("Front", -1), ("Back", 1)):
        b.box(f"FootRail_{label}", (0.0, ny * (rail_outer - rail_thick * 0.5), rail_z),
              (0.964, rail_thick, rail_h), wood("Walnut"), "Woodwork",
              bevel=0.016, grain=(1.0, 0.0, 0.0))
    for label, nx in (("Right", 1), ("Left", -1)):
        b.box(f"FootRail_{label}", (nx * (rail_outer - rail_thick * 0.5), 0.0, rail_z),
              (rail_thick, 0.964, rail_h), wood("Walnut"), "Woodwork",
              bevel=0.016, grain=(0.0, 1.0, 0.0))

    # ---- crown frame --------------------------------------------------------
    centre_offset = W - RIM_W * 0.5
    b.box("Crown_Front", (0.0, -centre_offset, RIM_Z), (2.0 * W, RIM_W, RIM_H),
          wood("Walnut"), "Woodwork", bevel=0.021, grain=(1.0, 0.0, 0.0))
    b.box("Crown_Back", (0.0, centre_offset, RIM_Z), (2.0 * W, RIM_W, RIM_H),
          wood("Walnut"), "Woodwork", bevel=0.021, grain=(1.0, 0.0, 0.0))
    side_length = 2.0 * W - 2.0 * RIM_W
    for label, sx in (("Right", 1), ("Left", -1)):
        b.box(f"Crown_{label}", (sx * centre_offset, 0.0, RIM_Z),
              (RIM_W, side_length, RIM_H), wood("Walnut"), "Woodwork",
              bevel=0.021, grain=(0.0, 1.0, 0.0))

    # ---- four unequal lid boards inside the crown ---------------------------
    lid_start = -(2.0 * W - 2.0 * RIM_W) * 0.5
    lid_gap = 0.0085
    lid_widths = [0.241, 0.231, 0.233, 0.2395]
    lid_tops = [1.0710, 1.0740, 1.0705, 1.0725]
    lid_finishes = ["Ochre", "Cedar", "Ochre", "Cedar"]
    lid_bottom = 1.004
    cursor = lid_start
    for i, (width, top, finish) in enumerate(zip(lid_widths, lid_tops, lid_finishes)):
        centre_x = cursor + width * 0.5
        b.box(f"Lid_{i + 1:02d}", (centre_x, 0.0, (top + lid_bottom) * 0.5),
              (width, 0.974, top - lid_bottom), wood(finish), "Woodwork",
              bevel=0.015, grain=(0.0, 1.0, 0.0), tile_u=0.92, tile_v=0.59)
        cursor += width + lid_gap

    # ---- blued iron corner armour -------------------------------------------
    cap_w = 0.132
    cap_z0 = RIM_TOP - 0.006
    cap_z1 = 1.0925
    arm = 0.152
    top_guard_z0, top_guard_z1 = 0.878, cap_z0 + 0.002
    bot_guard_z0, bot_guard_z1 = 0.070, 0.219
    for label, sx, sy in (("FR", 1, -1), ("FL", -1, -1), ("BR", 1, 1), ("BL", -1, 1)):
        # L-shaped vertical wrap on the two outside faces of each corner.
        for z0, z1, tier in ((top_guard_z0, top_guard_z1, "Top"), (bot_guard_z0, bot_guard_z1, "Foot")):
            height = z1 - z0
            zc = (z0 + z1) * 0.5
            b.box(f"{tier}Guard_{label}_X", (sx * (W + GUARD * 0.5), sy * (EXT - arm * 0.5), zc),
                  (GUARD, arm, height), iron, "Ironwork", bevel=0.0, grain=(0.0, 0.0, 1.0))
            b.box(f"{tier}Guard_{label}_Y", (sx * (EXT - arm * 0.5), sy * (W + GUARD * 0.5), zc),
                  (arm, GUARD, height), iron, "Ironwork", bevel=0.0, grain=(0.0, 0.0, 1.0))
        # Chunky bevelled lid-side corner shoe.
        cx = sx * (EXT - cap_w * 0.5)
        cy = sy * (EXT - cap_w * 0.5)
        b.box(f"CornerShoe_{label}", (cx, cy, (cap_z0 + cap_z1) * 0.5),
              (cap_w, cap_w, cap_z1 - cap_z0), iron, "Ironwork", bevel=0.0060,
              grain=(1.0, 0.0, 0.0))
        # Brass nail heads: one big boss per shoe, one per vertical guard arm.
        b.add(create_rivet(f"Rivet_Shoe_{label}", (cx, cy, cap_z1 + 0.0008),
                           (0.0, 0.0, 1.0), 0.031, 0.014, brass, collection,
                           sides=8, shoulder_fraction=0.68, shoulder_radius=0.57), "Brasswork")
        for tier, zr, radius, height in (("Top", 0.960, 0.024, 0.014), ("Foot", 0.153, 0.020, 0.011)):
            b.add(create_rivet(f"Rivet_{tier}_{label}_X", (sx * EXT, sy * (EXT - arm * 0.5), zr),
                               (sx, 0.0, 0.0), radius, height, brass, collection, sides=6),
                  "Brasswork")
            b.add(create_rivet(f"Rivet_{tier}_{label}_Y", (sx * (EXT - arm * 0.5), sy * EXT, zr),
                               (0.0, sy, 0.0), radius, height, brass, collection, sides=6),
                  "Brasswork")

    # ---- vermilion seal crossing the lid and folding down the front ----------
    seal_w = 0.232
    band_z0 = RIM_TOP + 0.001
    band_h = 0.011
    band_top = band_z0 + band_h        # 1.095
    band_y0, band_y1 = -0.593, 0.579
    b.box("SealBand_Lid", (0.0, (band_y0 + band_y1) * 0.5, band_z0 + band_h * 0.5),
          (seal_w, band_y1 - band_y0, band_h), red, "Vermilion",
          bevel=0.0030, grain=(0.0, 1.0, 0.0))
    tail_half = seal_w * 0.5
    tail = [(-tail_half, 0.794), (0.0, 0.848), (tail_half, 0.794),
            (tail_half, 1.094), (-tail_half, 1.094)]
    tail_obj = create_slab_xz("Crate_SealTail", tail, -0.589, -0.600, red, collection,
                              chamfer=0.0, grain=(0.0, 0.0, 1.0))
    b.add(tail_obj, "Vermilion")

    # Gold tooling around the seal.
    strip_x = 0.100
    strip_w = 0.0075
    strip_t = 0.0038
    strip_z = band_top + strip_t * 0.5 - 0.0004
    strip_y0, strip_y1 = -0.574, 0.559
    for sx in (-1, 1):
        b.box(f"SealBorder_Top_{'L' if sx < 0 else 'R'}",
              (sx * strip_x, (strip_y0 + strip_y1) * 0.5, strip_z),
              (strip_w, strip_y1 - strip_y0, strip_t), gold, "Lettering",
              bevel=0.0, grain=(0.0, 1.0, 0.0))
        b.box(f"SealBorder_Tail_{'L' if sx < 0 else 'R'}",
              (sx * 0.095, -0.600 + strip_t * 0.5 - 0.0006, 0.974),
              (strip_w, strip_t, 0.220), gold, "Lettering",
              bevel=0.0, grain=(0.0, 0.0, 1.0))
    for label, y in (("Front", -0.562), ("Back", 0.547)):
        b.box(f"SealBorder_End_{label}", (0.0, y, strip_z),
              (2.0 * strip_x - strip_w + 0.003, 0.0080, strip_t), gold, "Lettering",
              bevel=0.0, grain=(1.0, 0.0, 0.0))

    # A heavier seal-script weight makes 封 remain legible from the game's high camera.
    glyph = create_glyph("Glyph_Feng", "封", gold, collection, target_height=0.171,
                         thickness=0.0054, x=0.0, y_center=-0.012, z=0.0,
                         top_z=band_top, embed=0.0013,
                         font_path=Path("C:/Windows/Fonts/simhei.ttf"), weight_offset=0.0030)
    b.add(glyph, "Lettering")

    # ---- coin-lock medallion on the front face -------------------------------
    # All layers stay inside the depth envelope of the corner armour.
    b.box("Medallion_BrassDiamond", (0.0, -0.574, EMBLEM_Z), (0.292, 0.016, 0.292),
          brass, "Brasswork", bevel=0.007, rotation=(0.0, math.radians(45.0), 0.0))
    b.box("Medallion_RedDiamond", (0.0, -0.580, EMBLEM_Z), (0.250, 0.016, 0.250),
          red, "Vermilion", bevel=0.006, rotation=(0.0, math.radians(45.0), 0.0))
    coin_r = 0.136
    coin_bevel = 0.004
    coin_t = 0.014
    coin_back_y = -0.5835
    coin_rows = [(coin_r - coin_bevel, 0.0), (coin_r, coin_bevel),
                 (coin_r, coin_t - coin_bevel), (coin_r - coin_bevel, coin_t)]
    coin_xform = (Matrix_translation((0.0, coin_back_y, EMBLEM_Z))
                  @ Matrix_rotation_x(math.pi * 0.5))
    coin = create_lathe_z("Crate_CoinLock", coin_rows, 16, brass, collection,
                          cap_top=True, cap_bottom=False, transform=coin_xform,
                          uv_offset=b.uv_offset())
    b.add(coin, "Brasswork")
    coin_face_y = coin_back_y - coin_t
    b.box("Medallion_IndigoInlay", (0.0, coin_face_y - 0.0004, EMBLEM_Z), (0.090, 0.0052, 0.090),
          indigo, "Inlay", bevel=0.0022)
    # Raised gold square border framing the dark "cash hole".
    frame_y = coin_face_y - 0.0036
    frame_t = 0.0045
    fm = 0.0455
    fw = 0.0095
    fl = 0.1005
    b.box("CashFrame_Top", (0.0, frame_y, EMBLEM_Z + fm), (fl, frame_t, fw),
          gold, "Lettering", bevel=0.0)
    b.box("CashFrame_Bottom", (0.0, frame_y, EMBLEM_Z - fm), (fl, frame_t, fw),
          gold, "Lettering", bevel=0.0)
    b.box("CashFrame_Right", (fm, frame_y, EMBLEM_Z), (fw, frame_t, fl),
          gold, "Lettering", bevel=0.0)
    b.box("CashFrame_Left", (-fm, frame_y, EMBLEM_Z), (fw, frame_t, fl),
          gold, "Lettering", bevel=0.0)
    # Four small struck lozenges on the coin's diagonals.
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box(f"CoinStar_{'R' if sx > 0 else 'L'}{'T' if sz > 0 else 'B'}",
                  (sx * 0.080, coin_face_y - 0.0012, EMBLEM_Z + sz * 0.080),
                  (0.029, 0.0042, 0.029), gold, "Lettering", bevel=0.0,
                  rotation=(0.0, math.radians(45.0), 0.0))
    return b


def Matrix_translation(vector):
    from mathutils import Matrix
    return Matrix.Translation(Vector(vector))


def Matrix_rotation_x(angle):
    from mathutils import Matrix
    return Matrix.Rotation(angle, 4, "X")


# ===========================================================================
# 2. "JIU" WINE CASK
# ===========================================================================
STAVE_LEVELS = [(0.024, 0.442), (0.240, 0.486), (0.600, 0.512), (0.970, 0.490), (1.238, 0.465)]
STAVE_FINISHES = [
    "Ochre", "Cedar", "Rose", "Ochre", "Cedar", "Rose", "Walnut", "Ochre",
    "Cedar", "Rose", "Ochre", "Cedar", "Rose", "Walnut", "Ochre", "Cedar",
]


def _barrel_radius(z):
    if z <= STAVE_LEVELS[0][0]:
        return STAVE_LEVELS[0][1]
    for (z0, r0), (z1, r1) in zip(STAVE_LEVELS, STAVE_LEVELS[1:]):
        if z <= z1:
            t = (z - z0) / (z1 - z0)
            return r0 + (r1 - r0) * t
    return STAVE_LEVELS[-1][1]


def _octagon(cx, cz, half_w, half_h, cut):
    return [
        (cx - half_w + cut, cz - half_h), (cx + half_w - cut, cz - half_h),
        (cx + half_w, cz - half_h + cut), (cx + half_w, cz + half_h - cut),
        (cx + half_w - cut, cz + half_h), (cx - half_w + cut, cz + half_h),
        (cx - half_w, cz + half_h - cut), (cx - half_w, cz - half_h + cut),
    ]


def build_barrel(collection, mats):
    from woodprop_geometry import _recalc_closed, assign_stave_uv

    b = PropBuilder("Barrel", collection, seed=2318)
    wood = lambda key: _mat(mats, f"Wood_{key}")
    iron = _mat(mats, "Iron_Blued")
    brass = _mat(mats, "Brass_Aged")
    gold = _mat(mats, "Gold_Ink")
    red = _mat(mats, "Vermilion_Seal")
    shadow = _mat(mats, "Core_Shadow")

    sides = 16
    step = 2.0 * math.pi / sides
    gap_half = 0.0115
    half_span = step * 0.5 - gap_half
    label_z = 0.695
    hoop_offset = 0.0265

    # ---- sixteen gabled staves with real dark joints -----------------------
    for k in range(sides):
        centre_angle = -math.pi * 0.5 + k * step
        left_angle = centre_angle - half_span
        right_angle = centre_angle + half_span
        verts = []
        for z, r in STAVE_LEVELS:
            ridge_r = r + 0.006
            edge_r = r - 0.004
            inner_r = r - 0.042
            verts.extend([
                (edge_r * math.cos(left_angle), edge_r * math.sin(left_angle), z),       # L
                (ridge_r * math.cos(centre_angle), ridge_r * math.sin(centre_angle), z), # C
                (edge_r * math.cos(right_angle), edge_r * math.sin(right_angle), z),     # R
                (inner_r * math.cos(left_angle), inner_r * math.sin(left_angle), z),     # IL
                (inner_r * math.cos(right_angle), inner_r * math.sin(right_angle), z),   # IR
            ])
        faces = []
        for j in range(len(STAVE_LEVELS) - 1):
            a = j * 5
            c = (j + 1) * 5
            # outer roof (two facets), two edge walls and the hidden inner wall
            faces.extend([
                (a + 0, a + 1, c + 1, c + 0),
                (a + 1, a + 2, c + 2, c + 1),
                (a + 0, c + 0, c + 3, a + 3),
                (a + 2, c + 2, c + 4, a + 4),
                (a + 3, a + 4, c + 4, c + 3),
            ])
        last = (len(STAVE_LEVELS) - 1) * 5
        faces.append((0, 1, 2, 4, 3))
        faces.append((last + 0, last + 1, last + 2, last + 4, last + 3))
        mesh = bpy.data.meshes.new(f"Barrel_Stave_{k:02d}")
        mesh.from_pydata(verts, [], faces)
        mesh.update()
        _recalc_closed(mesh)
        obj = bpy.data.objects.new(f"Barrel_Stave_{k:02d}", mesh)
        collection.objects.link(obj)
        mesh.materials.append(wood(STAVE_FINISHES[k]))
        assign_stave_uv(obj, centre_angle, 0.51, tile_u=0.92, tile_v=0.58, offset=b.uv_offset())
        b.add(obj, "Staves")

    # Matte shadow drum behind the open joints.
    core = create_lathe_z("Barrel_InnerDrum", [(0.414, 0.052), (0.414, 1.202)], 16, shadow,
                          collection, angle_offset=0.0, cap_top=True, cap_bottom=True,
                          uv_offset=b.uv_offset())
    b.add(core, "Staves")

    # ---- iron and brass hoops ------------------------------------------------
    hoops = [
        # name, finish, group, z0, z1, edge bevel
        ("Foot", "Iron", "Ironwork", 0.000, 0.082, 0.0070),
        ("Lower", "Brass", "Brasswork", 0.165, 0.228, 0.0060),
        ("Middle", "Iron", "Ironwork", 0.455, 0.517, 0.0060),
        ("Upper", "Brass", "Brasswork", 0.882, 0.943, 0.0060),
        ("Crown", "Brass", "Brasswork", 1.088, 1.182, 0.0070),
    ]
    for name, finish, group, z0, z1, bev in hoops:
        edge_drop = bev * 0.85
        rows = [
            (_barrel_radius(z0) + hoop_offset - edge_drop, z0),
            (_barrel_radius(z0 + bev) + hoop_offset, z0 + bev),
            (_barrel_radius(z1 - bev) + hoop_offset, z1 - bev),
            (_barrel_radius(z1) + hoop_offset - edge_drop, z1),
        ]
        mat = iron if finish == "Iron" else brass
        obj = create_lathe_z(f"Barrel_Hoop_{name}", rows, sides, mat, collection,
                             angle_offset=0.0, uv_offset=b.uv_offset())
        b.add(obj, group)

    # ---- hoops studs: warm brass on iron, dark iron on brass ---------------
    facet_mid = step * 0.5
    inradius_factor = math.cos(step * 0.5)

    def stud(tag, group, material, angle, z_mid, radius, height, n_sides):
        arc = (_barrel_radius(z_mid) + hoop_offset) * inradius_factor - 0.0028
        base = (arc * math.cos(angle), arc * math.sin(angle), z_mid)
        normal = (math.cos(angle), math.sin(angle), 0.0)
        obj = create_rivet(f"Barrel_Stud_{tag}", base, normal, radius, height, material,
                           collection, sides=n_sides, shoulder_fraction=0.70, shoulder_radius=0.56)
        b.add(obj, group)

    for i in range(8):
        # foot: chunky brass domes on blue iron
        stud(f"Foot_{i:02d}", "Brasswork", brass, facet_mid + i * step * 2.0,
             (hoops[0][3] + hoops[0][4]) * 0.5, 0.0250, 0.0140, 6)
        # lower brass hoop: small dark faceted nails
        stud(f"Lower_{i:02d}", "Ironwork", iron, facet_mid + i * step * 2.0,
             (hoops[1][3] + hoops[1][4]) * 0.5, 0.0210, 0.0110, 4)
        # middle: stagger the brass domes by half a period
        stud(f"Middle_{i:02d}", "Brasswork", brass, facet_mid + step + i * step * 2.0,
             (hoops[2][3] + hoops[2][4]) * 0.5, 0.0235, 0.0130, 6)
        # upper brass hoop: dark nails staggered
        stud(f"Upper_{i:02d}", "Ironwork", iron, facet_mid + step + i * step * 2.0,
             (hoops[3][3] + hoops[3][4]) * 0.5, 0.0210, 0.0110, 4)
        # crown brass hoop: dark nails aligned with the foot
        stud(f"Crown_{i:02d}", "Ironwork", iron, facet_mid + i * step * 2.0,
             (hoops[4][3] + hoops[4][4]) * 0.5, 0.0220, 0.0120, 4)

    # ---- lid backing and five clipped boards --------------------------------
    backing = create_lathe_z("Barrel_LidBacking", [(0.433, 1.158), (0.433, 1.214)], 16, shadow,
                             collection, angle_offset=0.0, cap_top=True, cap_bottom=True,
                             uv_offset=b.uv_offset())
    b.add(backing, "LidWood")
    lid_radius = 0.431
    lid_bands = [(-0.434, -0.276), (-0.269, -0.085), (-0.078, 0.092),
                 (0.099, 0.281), (0.288, 0.434)]
    lid_finishes = ["Ochre", "Cedar", "Ochre", "Cedar", "Ochre"]
    for i, ((y0, y1), finish) in enumerate(zip(lid_bands, lid_finishes)):
        poly = clipped_circle_band(lid_radius, y0, y1, sides=24)
        obj = create_slab_xy(f"Barrel_LidBoard_{i + 1}", poly, 1.184, 1.2225,
                             wood(finish), collection, chamfer=0.0055,
                             grain=(1.0, 0.0, 0.0), tile_u=0.92, tile_v=0.58,
                             uv_offset=b.uv_offset())
        b.add(obj, "LidWood")

    # ---- octagonal vermilion wine cartouche --------------------------------
    brass_plate = create_slab_xz("Barrel_Plaque_Brass",
                                 _octagon(0.0, label_z, 0.115, 0.161, 0.032),
                                 -0.498, -0.528, brass, collection, chamfer=0.0055,
                                 uv_offset=b.uv_offset())
    b.add(brass_plate, "Brasswork")
    red_plate = create_slab_xz("Barrel_Plaque_Vermilion",
                               _octagon(0.0, label_z, 0.094, 0.140, 0.025),
                               -0.522, -0.541, red, collection, chamfer=0.0055,
                               uv_offset=b.uv_offset())
    b.add(red_plate, "Vermilion")
    glyph = create_glyph("Glyph_Jiu", "酒", gold, collection, target_height=0.174,
                         thickness=0.0052, x=0.0, z=label_z, front_y=-0.541, embed=0.0014)
    b.add(glyph, "Lettering")

    # ---- top seal: brass ring, vermilion lacquer, gold plum blossom ---------
    brass_r, brass_bev, bz0, bz1 = 0.142, 0.0045, 1.213, 1.236
    disc = create_lathe_z(
        "Barrel_TopMedallion_Brass",
        [(brass_r - brass_bev, bz0), (brass_r, bz0 + brass_bev),
         (brass_r, bz1 - brass_bev), (brass_r - brass_bev, bz1)],
        16, brass, collection, cap_top=True, cap_bottom=False, uv_offset=b.uv_offset())
    b.add(disc, "Brasswork")
    red_r, red_bev, rz0, rz1 = 0.118, 0.0045, 1.228, 1.243
    seal = create_lathe_z(
        "Barrel_TopMedallion_Vermilion",
        [(red_r - red_bev, rz0), (red_r, rz0 + red_bev),
         (red_r, rz1 - red_bev), (red_r - red_bev, rz1)],
        16, red, collection, cap_top=True, cap_bottom=False, uv_offset=b.uv_offset())
    b.add(seal, "Vermilion")
    # Five pointed gold petals around a brass boss.
    petal_length, petal_width, petal_radius = 0.066, 0.035, 0.065
    for i in range(5):
        angle = -math.pi * 0.5 + i * 2.0 * math.pi / 5.0
        cx, cy = petal_radius * math.cos(angle), petal_radius * math.sin(angle)
        ca, sa = math.cos(angle), math.sin(angle)
        local = [(petal_length * 0.5, 0.0), (0.0, petal_width * 0.5),
                 (-petal_length * 0.5, 0.0), (0.0, -petal_width * 0.5)]
        poly = [(cx + x * ca - y * sa, cy + x * sa + y * ca) for x, y in local]
        petal = create_slab_xy(f"Barrel_Blossom_Petal_{i + 1}", poly, 1.2380, 1.2485,
                               gold, collection, chamfer=0.0, uv_offset=b.uv_offset())
        b.add(petal, "Lettering")
    boss = create_rivet("Barrel_Blossom_Boss", (0.0, 0.0, 1.2425), (0.0, 0.0, 1.0),
                        0.0280, 0.0080, brass, collection, sides=8,
                        shoulder_fraction=0.68, shoulder_radius=0.57)
    b.add(boss, "Brasswork")
    return b
