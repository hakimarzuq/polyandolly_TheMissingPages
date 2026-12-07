"""Tearaway Snow Valley Authentic Ice & Winter Obstacle Props (Blender-First Kit).

Zero circus red rubber, zero tropical pearl/coral, zero jungle logs:
1. Ch2_GlacialPendulum       - Wide icy crag portal + swinging faceted crystal scythe (PivotArm at Z=7.6)
2. Ch2_CryoCore_Orb          - Glowing cyan cryo crystal core caged in folded snow paper fins
3. Ch2_FrozenRelic_Pedestal  - Tiered indigo-snow altar cradled by 4 jagged crystal prongs
4. Ch2_IceGeyser_Pad         - Cracked ice-steam crater + accordion bellows + glowing cyan frost cushion
5. Ch2_FrostPineLog          - Snow-crusted winter pine trunk (built along +Z for clean Unity roll mount)
6. Ch2_FrostArchBeam         - Natural low ice-stalactite / fallen pine archway for 0.333x crawl & river raft dodge
7. Ch2_BlizzardWindTurbin    - Carved ice wind-well + separate rotating 6-blade paper snow turbine
"""

import math
import bmesh
from mathutils import Vector, Matrix


def _add_octahedron(bm, center, radius_xy, radius_z, mat_idx=0, rot_z=0.0):
    cx, cy, cz = center
    pts = [
        (cx, cy, cz + radius_z),
        (cx + math.cos(rot_z) * radius_xy, cy + math.sin(rot_z) * radius_xy, cz),
        (cx + math.cos(rot_z + math.pi * 0.5) * radius_xy, cy + math.sin(rot_z + math.pi * 0.5) * radius_xy, cz),
        (cx + math.cos(rot_z + math.pi) * radius_xy, cy + math.sin(rot_z + math.pi) * radius_xy, cz),
        (cx + math.cos(rot_z + math.pi * 1.5) * radius_xy, cy + math.sin(rot_z + math.pi * 1.5) * radius_xy, cz),
        (cx, cy, cz - radius_z),
    ]
    verts = [bm.verts.new(p) for p in pts]
    top, v1, v2, v3, v4, bot = verts
    for a, b in ((v1, v2), (v2, v3), (v3, v4), (v4, v1)):
        bm.faces.new((top, a, b)).material_index = mat_idx
        bm.faces.new((bot, b, a)).material_index = mat_idx


def _add_tapered_prism_local(bm, base_pos, dir_vec, r_base, r_tip, length, segs=5, mat_idx=0, twist=0.0):
    d = Vector(dir_vec).normalized()
    up_ref = Vector((0.0, 1.0, 0.0)) if abs(d.z) > 0.9 else Vector((0.0, 0.0, 1.0))
    u = d.cross(up_ref).normalized()
    v = d.cross(u).normalized()
    base_c = Vector(base_pos)
    tip_c = base_c + d * length
    ring_b, ring_t = [], []
    for s in range(segs):
        ang = twist + (2.0 * math.pi * s) / segs
        rad_b = r_base * (0.85 + 0.22 * math.sin(s * 2.1 + twist))
        ring_b.append(bm.verts.new(base_c + (u * math.cos(ang) + v * math.sin(ang)) * rad_b))
        if r_tip > 0.05:
            ang_t = ang + 0.16
            ring_t.append(bm.verts.new(tip_c + (u * math.cos(ang_t) + v * math.sin(ang_t)) * r_tip))
    bm.faces.new(tuple(reversed(ring_b))).material_index = mat_idx
    if r_tip > 0.05:
        bm.faces.new(tuple(ring_t)).material_index = mat_idx
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((ring_b[s], ring_b[sn], ring_t[sn], ring_t[s])).material_index = mat_idx
    else:
        apex_v = bm.verts.new(tip_c)
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((ring_b[s], ring_b[sn], apex_v)).material_index = mat_idx


def build_glacial_pendulum(col, mats, helpers, name="Ch2_GlacialPendulum", location=(0, 0, 0), rotation=(0, 0, 0), span_half_w=5.1):
    """Snow/Ice Glacial Crystal Scythe Pendulum: PivotArm sits at crossbar Z=7.6 so Unity SwingingPendulumObstacle swings cleanly across narrow bridges."""
    create_empty, finalize_mesh, add_box, add_cylinder = helpers
    root = create_empty(name, col, location=location, rotation=rotation)

    # 1. Grounded twin indigo-stone crag towers + frosted timber beam + icicles
    bm_frame = bmesh.new()
    for sx in (-span_half_w, span_half_w):
        add_box(bm_frame, (sx, 0.0, 3.85), (1.75, 1.85, 7.7), mat_idx=0, taper_top=0.72)
        add_box(bm_frame, (sx, 0.0, 7.88), (1.85, 1.95, 0.45), mat_idx=2, taper_top=0.85)
        add_box(bm_frame, (sx * 1.15, 0.0, 1.25), (1.6, 2.1, 2.5), mat_idx=4, taper_top=0.65)
        # Inward ice crystal jutting from pillar upper hip
        _add_tapered_prism_local(bm_frame, (sx * 0.85, 0.0, 6.2), (-math.copysign(1.0, sx), 0.15, -0.45), 0.42, 0.03, 1.45, segs=5, mat_idx=3)

    add_box(bm_frame, (0.0, 0.0, 7.6), (span_half_w * 2.0 + 1.2, 1.15, 0.92), mat_idx=1)
    add_box(bm_frame, (0.0, 0.0, 8.20), (span_half_w * 2.0 + 1.0, 1.35, 0.34), mat_idx=2)
    # Center timber axle collar
    add_cylinder(bm_frame, (0.0, 0.0, 7.6), 0.58, 0.58, 1.35, segs=8, mat_idx=4, rot_euler=(math.pi * 0.5, 0, 0))
    finalize_mesh(
        bm_frame, f"{name}_Frame",
        [mats["indigo_cliff"], mats["winter_wood"], mats["snow_white"], mats["ice_cyan"], mats["deep_indigo"]],
        col, parent=root
    )

    # 2. PivotArm at Z = 7.6m — swings crystal axe/scythe blade sweeping -5.8m below
    pivot = create_empty("PivotArm", col, parent=root, location=(0.0, 0.0, 7.6))
    bm_blade = bmesh.new()
    # Twin kraft-rope suspension shafts + upper frost knot
    for rx in (-0.34, 0.34):
        add_cylinder(bm_blade, (rx, 0.0, -2.55), 0.12, 0.12, 5.1, segs=6, mat_idx=0)
    add_box(bm_blade, (0.0, 0.0, -4.65), (1.35, 0.65, 0.55), mat_idx=1)
    # Wide sweeping faceted glacial crystal blade (X span ~4.4m so no squeezing past!)
    add_box(bm_blade, (0.0, 0.0, -5.45), (4.35, 0.72, 1.45), mat_idx=2, taper_top=0.82)
    # Glowing cyan inner vein + 5 sharp downward icicle teeth along sweeping edge
    add_box(bm_blade, (0.0, 0.0, -5.42), (3.40, 0.80, 0.34), mat_idx=3)
    for lx in (-1.75, 1.75):
        _add_tapered_prism_local(bm_blade, (lx, 0.0, -5.45), (math.copysign(1.0, lx), 0.0, -0.18), 0.48, 0.04, 1.15, segs=4, mat_idx=2)
    for tx in (-1.3, -0.65, 0.0, 0.65, 1.3):
        _add_tapered_prism_local(bm_blade, (tx, 0.0, -6.05), (0.0, 0.0, -1.0), 0.28, 0.02, 0.72, segs=4, mat_idx=4)

    finalize_mesh(
        bm_blade, f"{name}_CrystalBlade",
        [mats["rope"], mats["indigo_cliff"], mats["ice_cyan"], mats["cyan_glow"], mats["snow_white"]],
        col, parent=pivot
    )
    return root


def build_cryo_core_orb(col, mats, helpers, name="Ch2_CryoCore_Orb", location=(0, 0, 0)):
    """Snow-authentic faceted glowing Cryo Crystal Core caged in folded snow-white & cyan rings."""
    create_empty, finalize_mesh, add_box, add_cylinder = helpers
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    # Center radiant cyan crystal core
    _add_octahedron(bm, (0.0, 0.0, 0.86), 0.64, 0.84, mat_idx=0, rot_z=0.35)
    # Faceted outer ice crystal shell (crisp low-poly belt + vertical ribs)
    _add_octahedron(bm, (0.0, 0.0, 0.86), 0.86, 0.42, mat_idx=1, rot_z=0.0)
    for k in range(4):
        ang = k * math.pi * 0.5
        _add_tapered_prism_local(
            bm,
            (math.cos(ang) * 0.56, math.sin(ang) * 0.56, 0.86),
            (math.cos(ang) * 0.7, math.sin(ang) * 0.7, 0.55),
            0.20, 0.03, 0.55, segs=4, mat_idx=2
        )
    finalize_mesh(bm, f"{name}_Mesh", [mats["cyan_glow"], mats["ice_cyan"], mats["snow_white"]], col, parent=root)
    return root


def build_frozen_relic_pedestal(col, mats, helpers, name="Ch2_FrozenRelic_Pedestal", location=(0, 0, 0)):
    """Tiered indigo stone snow pedestal with 4 jagged crystal prongs cradling a luminous cryo socket."""
    create_empty, finalize_mesh, add_box, add_cylinder = helpers
    root = create_empty(name, col, location=location)
    bm = bmesh.new()
    add_cylinder(bm, (0.0, 0.0, 0.28), 2.15, 1.85, 0.56, segs=8, mat_idx=0)
    add_cylinder(bm, (0.0, 0.0, 0.62), 1.55, 1.30, 0.34, segs=8, mat_idx=1)
    add_cylinder(bm, (0.0, 0.0, 0.80), 0.92, 0.92, 0.14, segs=8, mat_idx=2)
    for k in range(4):
        ang = k * math.pi * 0.5 + math.pi * 0.25
        bx, by = math.cos(ang) * 1.28, math.sin(ang) * 1.28
        _add_tapered_prism_local(bm, (bx, by, 0.55), (-math.cos(ang) * 0.22, -math.sin(ang) * 0.22, 1.0), 0.36, 0.04, 1.45, segs=5, mat_idx=3)
    finalize_mesh(
        bm, f"{name}_Mesh",
        [mats["indigo_cliff"], mats["snow_white"], mats["cyan_glow"], mats["ice_cyan"]],
        col, parent=root
    )
    return root


def build_ice_geyser_pad(col, mats, helpers, name="Ch2_IceGeyser_Pad", location=(0, 0, 0)):
    """Natural Ice Steam Geyser Pad (replaces red circus trampoline): GeyserCrater_Base + GeyserSpring_Accord + GeyserPad_Cap."""
    create_empty, finalize_mesh, add_box, add_cylinder = helpers
    root = create_empty(name, col, location=location)

    # 1. Crater base with surrounding snow rim & crystal vents
    bm_base = bmesh.new()
    add_cylinder(bm_base, (0.0, 0.0, 0.18), 2.20, 1.85, 0.36, segs=10, mat_idx=0)
    add_cylinder(bm_base, (0.0, 0.0, 0.38), 1.95, 1.75, 0.14, segs=10, mat_idx=1)
    for k in range(6):
        ang = (2.0 * math.pi * k) / 6.0
        _add_tapered_prism_local(bm_base, (math.cos(ang) * 1.68, math.sin(ang) * 1.68, 0.22), (math.cos(ang) * 0.45, math.sin(ang) * 0.45, 0.85), 0.30, 0.03, 0.72, segs=4, mat_idx=2)
    finalize_mesh(bm_base, "GeyserCrater_Base", [mats["indigo_cliff"], mats["snow_white"], mats["ice_cyan"]], col, parent=root)

    # 2. Inner folded ice accordion vent
    bm_acc = bmesh.new()
    add_cylinder(bm_acc, (0.0, 0.0, 0.48), 1.25, 1.35, 0.32, segs=8, mat_idx=0)
    finalize_mesh(bm_acc, "GeyserSpring_Accord", [mats["ice_cyan"]], col, parent=root)

    # 3. Top pressurized glowing cyan frost cushion
    bm_cap = bmesh.new()
    add_cylinder(bm_cap, (0.0, 0.0, 0.72), 1.48, 1.38, 0.24, segs=10, mat_idx=0)
    add_cylinder(bm_cap, (0.0, 0.0, 0.86), 1.05, 1.05, 0.08, segs=10, mat_idx=1)
    finalize_mesh(bm_cap, "GeyserPad_Cap", [mats["snow_white"], mats["cyan_glow"]], col, parent=root)
    return root


def build_frost_pine_log(col, mats, helpers, name="Ch2_FrostPineLog", location=(0, 0, 0), rotation=(0, 0, 0), length=6.0):
    """Snow-crusted spinning pine log oriented lengthwise along Z so Unity RotatingLogObstacle spins cleanly around length axis."""
    create_empty, finalize_mesh, add_box, add_cylinder = helpers
    root = create_empty(name, col, location=location, rotation=rotation)
    bm = bmesh.new()
    # Core winter pine cylinder along Z (-length/2 .. +length/2)
    add_cylinder(bm, (0.0, 0.0, 0.0), 0.68, 0.64, length, segs=8, mat_idx=0)
    # 4 protruding frost-snow grip ridges & ice crystal nubs so players clearly see rotation speed!
    for z_off in (-2.0, -0.65, 0.65, 2.0):
        add_cylinder(bm, (0.0, 0.0, z_off), 0.75, 0.75, 0.42, segs=8, mat_idx=1)
        for k in range(3):
            ang = (2.0 * math.pi * k) / 3.0 + (z_off * 0.7)
            _add_tapered_prism_local(
                bm,
                (math.cos(ang) * 0.64, math.sin(ang) * 0.64, z_off),
                (math.cos(ang), math.sin(ang), 0.0),
                0.20, 0.03, 0.45, segs=4, mat_idx=2
            )
    finalize_mesh(bm, "LogCylinder", [mats["winter_wood"], mats["snow_white"], mats["ice_cyan"]], col, parent=root)
    return root


def build_frost_arch_beam(col, mats, helpers, name="Ch2_FrostArchBeam", location=(0, 0, 0), rotation=(0, 0, 0), span_w=10.6, clearance_h=1.22):
    """Natural snow-capped frost log & stalactite archway leaving low clearance for 0.333x Poly crawl or Raft dodge."""
    create_empty, finalize_mesh, add_box, add_cylinder = helpers
    root = create_empty(name, col, location=location, rotation=rotation)
    bm = bmesh.new()
    half_s = span_w * 0.5
    beam_bot_z = clearance_h
    beam_h = 1.65
    beam_cz = beam_bot_z + beam_h * 0.5

    # Grounded crag abutments blocking sides so Poly MUST shrink underneath (or hop carefully on river!)
    for sx in (-half_s, half_s):
        add_box(bm, (sx, 0.0, 1.85), (2.2, 2.5, 3.9), mat_idx=0, taper_top=0.72)
        add_box(bm, (sx, 0.0, 3.85), (2.0, 2.2, 0.36), mat_idx=2)

    # Thick snow-covered horizontal fallen frost timber + overhanging snow mantle
    add_box(bm, (0.0, 0.0, beam_cz), (span_w + 0.6, 2.1, beam_h), mat_idx=1, taper_top=0.92)
    add_box(bm, (0.0, 0.0, beam_cz + beam_h * 0.5 + 0.16), (span_w + 0.8, 2.3, 0.36), mat_idx=2)
    # Jagged downward icicle fringe along beam underside (clear visual cue to shrink/duck!)
    n_teeth = max(5, int(span_w / 1.5))
    for i in range(n_teeth):
        tx = -half_s + 1.2 + (i + 0.5) * ((span_w - 2.4) / n_teeth)
        for ty in (-0.75, 0.75):
            _add_tapered_prism_local(bm, (tx, ty, beam_bot_z + 0.12), (0.0, 0.0, -1.0), 0.22, 0.02, 0.38, segs=4, mat_idx=3)

    finalize_mesh(
        bm, f"{name}_Mesh",
        [mats["indigo_cliff"], mats["winter_wood"], mats["snow_white"], mats["ice_cyan"]],
        col, parent=root
    )
    return root


def build_blizzard_wind_turbin(col, mats, helpers, name="Ch2_BlizzardWindTurbin", location=(0, 0, 0)):
    """Upgraded Tearaway Blizzard Wind Turbin well with glowing cyan vortex core & 6 angled snow-paper blades."""
    create_empty, finalize_mesh, add_box, add_cylinder = helpers
    root = create_empty(name, col, location=location)

    bm_well = bmesh.new()
    add_cylinder(bm_well, (0.0, 0.0, 0.72), 3.85, 3.15, 1.44, segs=12, mat_idx=0)
    add_cylinder(bm_well, (0.0, 0.0, 1.48), 2.55, 2.35, 0.24, segs=12, mat_idx=1)
    for k in range(6):
        ang = (2.0 * math.pi * k) / 6.0
        px, py = math.cos(ang) * 2.85, math.sin(ang) * 2.85
        add_box(bm_well, (px, py, 1.25), (0.65, 0.65, 2.15), mat_idx=2, taper_top=0.8)
        add_box(bm_well, (px, py, 2.38), (0.72, 0.72, 0.24), mat_idx=3)
    finalize_mesh(
        bm_well, f"{name}_Well",
        [mats["indigo_cliff"], mats["cyan_glow"], mats["winter_wood"], mats["snow_white"]],
        col, parent=root
    )

    bm_blades = bmesh.new()
    add_cylinder(bm_blades, (0.0, 0.0, 1.55), 0.55, 0.42, 0.85, segs=6, mat_idx=1)
    for k in range(6):
        ang = (2.0 * math.pi * k) / 6.0 + 0.25
        add_box(
            bm_blades,
            (math.cos(ang) * 1.45, math.sin(ang) * 1.45, 1.65),
            (2.05, 0.62, 0.14),
            mat_idx=0, taper_top=0.85, rot_euler=(0.42, 0.0, ang)
        )
    finalize_mesh(bm_blades, f"{name}_Blades", [mats["snow_white"], mats["ice_cyan"]], col, parent=root)
    return root


def build_snow_wind_emitter(col, mats, helpers, name="Ch2_SnowWindEmitter", location=(0, 0, 0), rotation=(0, 0, 0)):
    """Arctic stone-and-ice wind blower post (replaces Ch1 jungle palm CanyonFan towers) with spinning CanyonFan_VerticalRotor."""
    create_empty, finalize_mesh, add_box, add_cylinder = helpers
    root = create_empty(name, col, location=location, rotation=rotation)

    bm_post = bmesh.new()
    # Grounded faceted indigo crag pedestal + frosted timber cradle + snow cap
    add_box(bm_post, (0.0, 0.0, 1.35), (1.75, 1.85, 2.7), mat_idx=0, taper_top=0.78)
    add_box(bm_post, (0.0, 0.0, 2.78), (1.85, 1.95, 0.36), mat_idx=1)
    add_box(bm_post, (0.0, 0.0, 2.05), (1.25, 2.10, 1.05), mat_idx=2)
    add_cylinder(bm_post, (0.0, 0.0, 2.05), 0.72, 0.72, 0.36, segs=8, mat_idx=3, rot_euler=(math.pi * 0.5, 0.0, 0.0))
    for sx in (-0.82, 0.82):
        _add_tapered_prism_local(bm_post, (sx, 0.0, 0.55), (math.copysign(0.35, sx), 0.0, 0.9), 0.28, 0.03, 1.1, segs=4, mat_idx=3)
    finalize_mesh(
        bm_post, f"{name}_TowerFrame",
        [mats["indigo_cliff"], mats["snow_white"], mats["winter_wood"], mats["ice_cyan"]],
        col, parent=root
    )

    # Named CanyonFan_VerticalRotor so Unity PeriodicWindZoneObstacle spins it automatically!
    rotor = create_empty("CanyonFan_VerticalRotor", col, parent=root, location=(0.0, -0.45, 2.05))
    bm_rot = bmesh.new()
    add_cylinder(bm_rot, (0.0, 0.0, 0.0), 0.34, 0.24, 0.42, segs=6, mat_idx=1, rot_euler=(math.pi * 0.5, 0.0, 0.0))
    for k in range(6):
        ang = (2.0 * math.pi * k) / 6.0
        bx, bz = math.cos(ang) * 0.82, math.sin(ang) * 0.82
        add_box(bm_rot, (bx, -0.05, bz), (1.15, 0.12, 0.36), mat_idx=0 if k % 2 == 0 else 2, taper_top=0.78, rot_euler=(0.35, ang, 0.0))
    finalize_mesh(
        bm_rot, "CanyonFan_VerticalRotor_Blades",
        [mats["snow_white"], mats["ice_cyan"], mats["cyan_glow"]],
        col, parent=rotor
    )
    return root


def build_frost_drawbridge_deck(col, mats, helpers, name="Ch2_FrostDrawbridge_Deck", location=(0, 0, 0), width=8.4, length=12.0, thickness=0.46):
    """Double-sided Tearaway wooden-and-ice drawbridge leaf (8.4x12.0x0.46) with ribs & golden rune crest on both faces."""
    create_empty, finalize_mesh, add_box, add_cylinder = helpers
    root = create_empty(name, col, location=location)
    bm = bmesh.new()

    # Main frost-plank deck + indigo stone longitudinal stringers
    add_box(bm, (0.0, 0.0, 0.0), (width, length, thickness), mat_idx=0)
    for sx in (-width * 0.45, width * 0.45):
        add_box(bm, (sx, 0.0, 0.0), (0.62, length + 0.12, thickness * 1.48), mat_idx=1)
        for sz_s in (-thickness * 0.80, thickness * 0.80):
            add_box(bm, (sx, 0.0, sz_s), (0.52, length, 0.12), mat_idx=2)

    # Transverse wooden ribs & golden/cyan diamond rune on BOTH faces (+Z and -Z) so upright gates show clear detail!
    n_ribs = 6
    for side_z in (-1.0, 1.0):
        for i in range(n_ribs):
            ry = -length * 0.42 + i * (length * 0.84 / max(1, n_ribs - 1))
            add_box(bm, (0.0, ry, side_z * thickness * 0.56), (width - 1.1, 0.55, 0.10), mat_idx=3)
        add_box(bm, (0.0, 0.0, side_z * thickness * 0.54), (2.2, 2.2, 0.08), mat_idx=4, rot_euler=(0.0, 0.0, math.radians(45.0)))
        add_box(bm, (0.0, 0.0, side_z * thickness * 0.58), (1.35, 1.35, 0.06), mat_idx=5, rot_euler=(0.0, 0.0, math.radians(45.0)))

    finalize_mesh(
        bm, f"{name}_Mesh",
        [mats["indigo_cliff"], mats["dark_branch"], mats["snow_white"], mats["winter_wood"], mats["ice_cyan"], mats["chevron_gold"]],
        col, parent=root
    )
    return root


def build_cracked_ice_boulder(col, mats, helpers, name="Ch2_CrackedIceBoulder", location=(0, 0, 0), width=9.2, height=3.6, depth=1.8):
    """Faceted crystalline ice barrier with glowing golden fracture seam for Poly 1.5x Smash."""
    create_empty, finalize_mesh, add_box, add_cylinder = helpers
    root = create_empty(name, col, location=location)
    bm = bmesh.new()

    # Main fractured glacial slab + shoulder crags + gold fracture veins
    add_box(bm, (0.0, 0.0, height * 0.48), (width, depth, height * 0.96), mat_idx=0, taper_top=0.84)
    add_box(bm, (0.0, 0.0, height * 0.98), (width * 0.94, depth * 0.96, 0.24), mat_idx=1)
    for lx, lh, lr in ((-width * 0.28, height * 0.82, 0.22), (width * 0.26, height * 0.78, -0.18)):
        add_box(bm, (lx, 0.0, lh * 0.45), (width * 0.34, depth * 1.15, lh), mat_idx=2, taper_top=0.72, rot_euler=(0.0, lr, 0.0))
    # Glowing amber/gold fracture rune (visual cue for Grow 1.5x Break!)
    add_box(bm, (0.0, 0.0, height * 0.50), (0.68, depth * 1.12, height * 0.85), mat_idx=3, rot_euler=(0.0, 0.48, 0.0))
    add_box(bm, (0.0, 0.0, height * 0.50), (0.58, depth * 1.12, height * 0.72), mat_idx=3, rot_euler=(0.0, -0.52, 0.0))
    for k in range(5):
        tx = -width * 0.36 + k * (width * 0.18)
        _add_tapered_prism_local(bm, (tx, 0.0, height * 0.85), (0.0, 0.0, 1.0), 0.35, 0.03, 0.85, segs=4, mat_idx=0)

    finalize_mesh(
        bm, f"{name}_Mesh",
        [mats["ice_cyan"], mats["snow_white"], mats["indigo_cliff"], mats["chevron_gold"]],
        col, parent=root
    )
    return root
