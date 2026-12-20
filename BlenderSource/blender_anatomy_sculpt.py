"""
Blender 5.3 Realistic Human Anatomy Sculptor (Male + Female, 36 OBJ meshes each)
Creates seamless, realistically proportioned, sculpted human body shells cleanly
partitioned into 7 zero-seam clickable regions, plus internal skeleton, joints,
and visceral organs (including sex-specific pelvis/reproductive organs) for Unity SmartTriage.

Fixes included:
  - Arms abducted slightly outward so forearms/hands keep a clean anatomical gap from hips/thighs
  - Thighs spaced cleanly across X=0 so left/right inner thighs never bridge during Voxel Remesh
  - Piecewise arm_cut(z) partition curve so arms NEVER steal hip/thigh triangles (Y_min >= 0.78)
  - Separate Male (Assets/Models/Anatomy) and Female (Assets/Models/Anatomy/Female) full 36-mesh sets
"""
import os
import math
import bpy
import bmesh
from mathutils import Vector, Euler, Matrix

MALE_OUT_DIR = r"D:\SmartTriage\Assets\Models\Anatomy"
FEMALE_OUT_DIR = r"D:\SmartTriage\Assets\Models\Anatomy\Female"
BLEND_OUT = r"D:\SmartTriage\BlenderSource\SmartTriage_Anatomy.blend"
FEMALE_BLEND_OUT = r"D:\SmartTriage\BlenderSource\SmartTriage_Anatomy_Female.blend"


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def bm_add_ellipsoid(bm, center, radii, rot_deg=(0.0, 0.0, 0.0), segs=20, rings=12):
    rot_m = Euler([math.radians(a) for a in rot_deg], 'XYZ').to_matrix().to_4x4()
    scale_m = Matrix.Diagonal((radii[0], radii[1], radii[2], 1.0))
    trans_m = Matrix.Translation(Vector(center))
    mat = trans_m @ rot_m @ scale_m
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=1.0, matrix=mat)


def bm_add_tube(bm, pts, radii, n_seg=16, oval_xy=(1.0, 1.0), cap_ends=True):
    v_pts = [Vector(p) for p in pts]
    n = len(v_pts)
    if n < 2:
        return

    rings = []
    prev_n = Vector((1.0, 0.0, 0.0))
    for i in range(n):
        if i == 0:
            t = (v_pts[1] - v_pts[0]).normalized()
        elif i == n - 1:
            t = (v_pts[-1] - v_pts[-2]).normalized()
        else:
            t = (v_pts[i + 1] - v_pts[i - 1]).normalized()
        if t.length < 1e-6:
            t = Vector((0.0, 0.0, 1.0))

        nv = prev_n - t * prev_n.dot(t)
        if nv.length < 1e-5:
            alt = Vector((0.0, 1.0, 0.0)) if abs(t.x) > 0.8 else Vector((1.0, 0.0, 0.0))
            nv = t.cross(alt)
        nv.normalize()
        bv = t.cross(nv).normalized()
        prev_n = nv

        r = radii[i] if isinstance(radii, (list, tuple)) else radii
        ring_verts = []
        for j in range(n_seg):
            ang = 2.0 * math.pi * j / n_seg
            offset = nv * (math.cos(ang) * r * oval_xy[0]) + bv * (math.sin(ang) * r * oval_xy[1])
            ring_verts.append(bm.verts.new(v_pts[i] + offset))
        rings.append(ring_verts)

    for i in range(n - 1):
        r0, r1 = rings[i], rings[i + 1]
        for j in range(n_seg):
            jn = (j + 1) % n_seg
            try:
                bm.faces.new((r0[j], r0[jn], r1[jn], r1[j]))
            except ValueError:
                pass

    if cap_ends:
        r_start = radii[0] if isinstance(radii, (list, tuple)) else radii
        r_end = radii[-1] if isinstance(radii, (list, tuple)) else radii
        bm_add_ellipsoid(bm, v_pts[0], (r_start * oval_xy[0], r_start * oval_xy[1], r_start), segs=12, rings=8)
        bm_add_ellipsoid(bm, v_pts[-1], (r_end * oval_xy[0], r_end * oval_xy[1], r_end), segs=12, rings=8)


def bm_to_sculpted_obj(name, bm, voxel_size=0.006, smooth_iters=8, decimate_ratio=0.45,
                       cut_bm=None, displace_strength=0.0, displace_scale=0.018):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)

    rem = obj.modifiers.new(name="Remesh", type='REMESH')
    rem.mode = 'VOXEL'
    rem.voxel_size = voxel_size
    rem.use_smooth_shade = True
    bpy.ops.object.modifier_apply(modifier=rem.name)

    if cut_bm is not None:
        cut_mesh = bpy.data.meshes.new(name + "_CutMesh")
        cut_bm.to_mesh(cut_mesh)
        cut_bm.free()
        cut_obj = bpy.data.objects.new(name + "_Cut", cut_mesh)
        bpy.context.collection.objects.link(cut_obj)

        bool_mod = obj.modifiers.new(name="Carve", type='BOOLEAN')
        bool_mod.operation = 'DIFFERENCE'
        bool_mod.object = cut_obj
        bpy.ops.object.modifier_apply(modifier=bool_mod.name)

        bpy.data.objects.remove(cut_obj, do_unlink=True)

        rem2 = obj.modifiers.new(name="RemeshPostCarve", type='REMESH')
        rem2.mode = 'VOXEL'
        rem2.voxel_size = voxel_size
        rem2.use_smooth_shade = True
        bpy.ops.object.modifier_apply(modifier=rem2.name)

    if smooth_iters > 0:
        sm = obj.modifiers.new(name="Smooth", type='SMOOTH')
        sm.factor = 0.5
        sm.iterations = smooth_iters
        bpy.ops.object.modifier_apply(modifier=sm.name)

    if displace_strength > 0.0:
        tex = bpy.data.textures.new(name + "_Tex", type='CLOUDS')
        tex.noise_scale = displace_scale
        tex.noise_depth = 3
        disp = obj.modifiers.new(name="Displace", type='DISPLACE')
        disp.texture = tex
        disp.strength = displace_strength
        disp.mid_level = 0.5
        bpy.ops.object.modifier_apply(modifier=disp.name)
        sm2 = obj.modifiers.new(name="PostSmooth", type='SMOOTH')
        sm2.factor = 0.35
        sm2.iterations = 2
        bpy.ops.object.modifier_apply(modifier=sm2.name)

    if decimate_ratio < 0.99:
        dec = obj.modifiers.new(name="Decimate", type='DECIMATE')
        dec.ratio = decimate_ratio
        bpy.ops.object.modifier_apply(modifier=dec.name)

    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')

    for poly in obj.data.polygons:
        poly.use_smooth = True

    return obj


def export_obj(obj, out_dir, filename):
    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, f"{filename}.obj")
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.wm.obj_export(
        filepath=path,
        export_selected_objects=True,
        forward_axis='Z',
        up_axis='Y',
        apply_modifiers=True,
        export_normals=True,
        export_uv=True,
        export_materials=False,
        export_triangulated_mesh=True,
    )
    tri_count = sum(max(1, len(p.vertices) - 2) for p in obj.data.polygons)
    print(f"[Blender] Exported {os.path.basename(out_dir)}/{filename}.obj ({len(obj.data.vertices)} verts, {tri_count} tris)")


def get_gender_cfg(gender):
    if gender == "female":
        return {
            "gender": "female",
            "height_scale": 0.954,      # ~1.66m female grounded at Z=0
            "head_sx": 0.93,
            "head_sy": 0.94,
            "neck_r": (0.044, 0.046, 0.056),
            "thorax_rx": 0.134,
            "thorax_ry": 0.094,
            "chest_bust": True,
            "waist_rx": 0.104,
            "waist_ry": 0.084,
            "pelvis_rx": 0.160,
            "pelvis_ry": 0.104,
            "glute_r": (0.084, 0.076, 0.094),
            "shoulder_x": 0.162,
            "arm_elbow_x": 0.244,
            "arm_wrist_x": 0.288,
            "arm_radius_scale": 0.85,
            "leg_top_x": 0.108,
            "leg_mid_x": 0.118,
            "leg_knee_x": 0.112,
            "leg_ankle_x": 0.108,
            "leg_radius_scale": 0.92,
            "rib_sx": 0.86,
            "organ_scale": 0.92,
            # Partition thresholds (in unscaled template Z space before height_scale!)
            "neck_z": 1.430,
            "head_max_x": 0.128,
            "arm_min_z": 0.800,
            "shoulder_cut_x": 0.138,
            "armpit_cut_x": 0.188,
            "hip_guard_cut_x": 0.220,
            "thorax_abdomen_z": 1.135,
            "leg_cut_base_z": 0.800,
        }
    else:
        return {
            "gender": "male",
            "height_scale": 1.0,        # ~1.74m male grounded at Z=0
            "head_sx": 1.0,
            "head_sy": 1.0,
            "neck_r": (0.052, 0.054, 0.068),
            "thorax_rx": 0.156,
            "thorax_ry": 0.104,
            "chest_bust": False,
            "waist_rx": 0.124,
            "waist_ry": 0.096,
            "pelvis_rx": 0.148,
            "pelvis_ry": 0.102,
            "glute_r": (0.076, 0.066, 0.090),
            "shoulder_x": 0.186,
            "arm_elbow_x": 0.262,
            "arm_wrist_x": 0.306,
            "arm_radius_scale": 1.0,
            "leg_top_x": 0.102,
            "leg_mid_x": 0.116,
            "leg_knee_x": 0.114,
            "leg_ankle_x": 0.112,
            "leg_radius_scale": 1.0,
            "rib_sx": 1.0,
            "organ_scale": 1.0,
            "neck_z": 1.438,
            "head_max_x": 0.136,
            "arm_min_z": 0.800,
            "shoulder_cut_x": 0.152,
            "armpit_cut_x": 0.198,
            "hip_guard_cut_x": 0.232,
            "thorax_abdomen_z": 1.155,
            "leg_cut_base_z": 0.805,
        }


def pt(x, y, z, cfg):
    return (x, y, z * cfg["height_scale"])


def rad(rx, ry, rz, cfg):
    return (rx, ry, rz * cfg["height_scale"])


def arm_x_at(t, cfg):
    """Smooth centerline X from shoulder (t=0) -> elbow (t=0.5) -> wrist (t=1.0)."""
    sx = cfg["shoulder_x"]
    ex = cfg["arm_elbow_x"]
    wx = cfg["arm_wrist_x"]
    if t <= 0.5:
        u = t * 2.0
        return sx + (ex - sx) * u
    u = (t - 0.5) * 2.0
    return ex + (wx - ex) * u


def build_unified_human_skin_and_partition(cfg, out_dir):
    bm = bmesh.new()
    cut = bmesh.new()
    hs = cfg["height_scale"]
    hx = cfg["head_sx"]
    hy = cfg["head_sy"]
    ar = cfg["arm_radius_scale"]
    lr = cfg["leg_radius_scale"]
    is_f = cfg["chest_bust"]

    # ---------------- HEAD & FACE & NECK (unscaled Z: 1.42 -> 1.74) ----------------
    bm_add_ellipsoid(bm, pt(0.0, -0.012, 1.652, cfg), rad(0.077 * hx, 0.095 * hy, 0.088, cfg))
    bm_add_ellipsoid(bm, pt(0.0, 0.018, 1.622, cfg), rad(0.068 * hx, 0.072 * hy, 0.074, cfg))
    bm_add_ellipsoid(bm, pt(0.0, 0.056, 1.654, cfg), rad(0.060 * hx, 0.034 * hy, 0.035, cfg))
    brow_ry = 0.012 * hy if is_f else 0.018 * hy
    bm_add_ellipsoid(bm, pt(0.0, 0.074, 1.636, cfg), rad(0.048 * hx, brow_ry, 0.012, cfg))
    for s in (-1, 1):
        bm_add_ellipsoid(bm, pt(s * 0.043 * hx, 0.056, 1.594, cfg), rad(0.027 * hx, 0.027 * hy, 0.025, cfg))
        jaw_w = 0.022 * hx if is_f else 0.026 * hx
        bm_add_ellipsoid(bm, pt(s * 0.042 * hx, 0.018, 1.554, cfg), rad(jaw_w, 0.038 * hy, 0.029, cfg), (-14, 0, s * 12))
        bm_add_ellipsoid(cut, pt(s * 0.029 * hx, 0.092, 1.618, cfg), rad(0.018 * hx, 0.018, 0.013, cfg))
        bm_add_ellipsoid(bm, pt(s * 0.077 * hx, -0.008, 1.608, cfg), rad(0.010, 0.017, 0.029, cfg), (6, s * 10, -s * 14))
    bm_add_tube(bm, [pt(0.0, 0.078, 1.628, cfg), pt(0.0, 0.092 * hy, 1.592, cfg)], [0.0085 * hx, 0.010 * hx], oval_xy=(0.8, 1.0))
    bm_add_ellipsoid(bm, pt(0.0, 0.094 * hy, 1.588, cfg), rad(0.010 * hx, 0.011, 0.009, cfg))
    for s in (-1, 1):
        bm_add_ellipsoid(bm, pt(s * 0.010 * hx, 0.085 * hy, 1.586, cfg), rad(0.0075, 0.0085, 0.007, cfg))
    bm_add_ellipsoid(bm, pt(0.0, 0.072 * hy, 1.564, cfg), rad(0.026 * hx, 0.019, 0.015, cfg))
    bm_add_ellipsoid(bm, pt(0.0, 0.082 * hy, 1.566, cfg), rad(0.021 * hx, 0.010, 0.006, cfg))
    bm_add_ellipsoid(bm, pt(0.0, 0.080 * hy, 1.554, cfg), rad(0.019 * hx, 0.010, 0.006, cfg))
    bm_add_ellipsoid(bm, pt(0.0, 0.068 * hy, 1.530, cfg), rad((0.019 if is_f else 0.024) * hx, 0.022, 0.018, cfg))

    nr0, nr1, nr2 = cfg["neck_r"]
    bm_add_tube(bm, [pt(0.0, -0.010, 1.555, cfg), pt(0.0, -0.012, 1.480, cfg), pt(0.0, -0.014, 1.415, cfg)], [nr0, nr1, nr2])
    for s in (-1, 1):
        bm_add_tube(bm, [pt(s * nr0 * 0.85, -0.012, 1.550, cfg), pt(s * nr1 * 0.50, 0.020, 1.475, cfg), pt(s * 0.012, 0.048, 1.422, cfg)],
                    [0.013 if is_f else 0.016, 0.013 if is_f else 0.016, 0.012 if is_f else 0.014])
        bm_add_tube(bm, [pt(s * nr0 * 0.68, -0.032, 1.500, cfg), pt(s * cfg["shoulder_x"] * 0.50, -0.020, 1.448, cfg), pt(s * cfg["shoulder_x"] * 0.84, -0.008, 1.418, cfg)],
                    [0.026 if is_f else 0.032, 0.032 if is_f else 0.038, 0.032 if is_f else 0.038])

    # ---------------- THORAX, SHOULDERS & UPPER BACK ----------------
    trx = cfg["thorax_rx"]
    try_ = cfg["thorax_ry"]
    bm_add_ellipsoid(bm, pt(0.0, -0.006, 1.350, cfg), rad(trx, try_, 0.105, cfg))
    bm_add_ellipsoid(bm, pt(0.0, -0.004, 1.245, cfg), rad(trx * 0.90, try_ * 0.96, 0.105, cfg))
    for s in (-1, 1):
        bm_add_tube(bm, [pt(s * 0.018, 0.072, 1.412, cfg), pt(s * (trx * 0.56), 0.058, 1.416, cfg), pt(s * cfg["shoulder_x"] * 0.90, 0.020, 1.408, cfg)],
                    [0.015 if is_f else 0.018, 0.014 if is_f else 0.017, 0.017 if is_f else 0.020])
        if is_f:
            # Clean anatomical female bust contour (clinical mannequin aesthetic)
            bm_add_ellipsoid(bm, pt(s * 0.064, 0.072, 1.338, cfg), rad(0.056, 0.038, 0.054, cfg), (10, 0, -s * 8))
            bm_add_ellipsoid(bm, pt(s * 0.068, 0.094, 1.292, cfg), rad(0.055, 0.052, 0.054, cfg), (14, 0, -s * 6))
            bm_add_ellipsoid(bm, pt(s * 0.066, 0.108, 1.278, cfg), rad(0.038, 0.036, 0.038, cfg), (12, 0, 0))
        else:
            bm_add_ellipsoid(bm, pt(s * 0.072, 0.074, 1.335, cfg), rad(0.072, 0.042, 0.060, cfg), (0, 0, -s * 10))
            bm_add_ellipsoid(bm, pt(s * 0.068, 0.082, 1.296, cfg), rad(0.062, 0.034, 0.040, cfg), (0, 0, -s * 6))
        # Upper back / lats
        bm_add_ellipsoid(bm, pt(s * trx * 0.56, -0.056, 1.332, cfg), rad(trx * 0.45, 0.042, 0.084, cfg), (0, 0, s * 10))
        bm_add_ellipsoid(bm, pt(s * trx * 0.46, -0.050, 1.205, cfg), rad(trx * 0.40, 0.040, 0.078, cfg))
    bm_add_tube(cut, [pt(0.0, -0.114, 1.390, cfg), pt(0.0, -0.104, 1.220, cfg), pt(0.0, -0.094, 1.040, cfg)], [0.017, 0.017, 0.015])

    # ---------------- ABDOMEN, WAIST & PELVIS ----------------
    wrx = cfg["waist_rx"]
    wry = cfg["waist_ry"]
    prx = cfg["pelvis_rx"]
    pry = cfg["pelvis_ry"]
    bm_add_ellipsoid(bm, pt(0.0, 0.002, 1.125, cfg), rad(wrx * 1.08, wry * 1.04, 0.090, cfg))
    bm_add_ellipsoid(bm, pt(0.0, 0.004, 1.032, cfg), rad(wrx, wry, 0.092, cfg))
    bm_add_ellipsoid(bm, pt(0.0, 0.000, 0.925, cfg), rad(prx, pry, 0.096, cfg))
    bm_add_ellipsoid(bm, pt(0.0, 0.002, 0.858, cfg), rad(prx * 0.82, pry * 0.88, 0.072, cfg))
    for s in (-1, 1):
        # Smooth waist-to-hip curve (hourglass contour for female)
        bm_add_ellipsoid(bm, pt(s * wrx * 0.78, 0.008, 1.032, cfg), rad(0.038, 0.058, 0.082, cfg))
        bm_add_ellipsoid(bm, pt(s * (prx * 0.75), 0.000, 0.935, cfg), rad(0.050 if is_f else 0.044, 0.070, 0.074, cfg))
        if not is_f:
            bm_add_ellipsoid(bm, pt(s * 0.032, 0.080, 1.115, cfg), rad(0.028, 0.023, 0.038, cfg))
            bm_add_ellipsoid(bm, pt(s * 0.030, 0.082, 1.042, cfg), rad(0.026, 0.023, 0.036, cfg))
            bm_add_ellipsoid(bm, pt(s * 0.028, 0.080, 0.968, cfg), rad(0.025, 0.022, 0.040, cfg))
        else:
            # Softer sculpted female abdominal contour
            bm_add_ellipsoid(bm, pt(s * 0.026, 0.068, 1.010, cfg), rad(0.032, 0.024, 0.062, cfg))
        gr = cfg["glute_r"]
        bm_add_ellipsoid(bm, pt(s * (0.080 if is_f else 0.074), -0.072, 0.892, cfg), rad(gr[0], gr[1], gr[2], cfg))
    bm_add_ellipsoid(cut, pt(0.0, -0.142, 0.885, cfg), rad(0.012, 0.022, 0.065, cfg))

    # ---------------- ARMS & 5-FINGER HANDS (CLEANLY ABDUCTED FROM HIPS) ----------------
    sx = cfg["shoulder_x"]
    ex = cfg["arm_elbow_x"]
    wx = cfg["arm_wrist_x"]
    for s in (-1, 1):
        bm_add_ellipsoid(bm, pt(s * sx, -0.004, 1.380, cfg), rad(0.058 * ar, 0.058 * ar, 0.068, cfg), (0, -s * 14, 0))
        x_mid_up = (sx + ex) * 0.5
        bm_add_tube(bm, [
            pt(s * (sx + 0.004), -0.004, 1.375, cfg),
            pt(s * x_mid_up, -0.002, 1.280, cfg),
            pt(s * ex, 0.000, 1.182, cfg),
        ], [0.054 * ar, 0.047 * ar, 0.040 * ar])
        bm_add_ellipsoid(bm, pt(s * x_mid_up, 0.014, 1.280, cfg), rad(0.035 * ar, 0.036 * ar, 0.062, cfg))
        bm_add_ellipsoid(bm, pt(s * x_mid_up, -0.016, 1.290, cfg), rad(0.033 * ar, 0.034 * ar, 0.058, cfg))
        x_f1 = ex + (wx - ex) * 0.30
        x_f2 = ex + (wx - ex) * 0.68
        bm_add_tube(bm, [
            pt(s * ex, 0.000, 1.182, cfg),
            pt(s * x_f1, 0.012, 1.115, cfg),
            pt(s * x_f2, 0.022, 1.032, cfg),
            pt(s * wx, 0.028, 0.955, cfg),
        ], [0.040 * ar, 0.040 * ar, 0.031 * ar, 0.023 * ar], oval_xy=(0.90, 1.08))
        bm_add_ellipsoid(bm, pt(s * (wx + 0.003), 0.030, 0.912, cfg), rad(0.016 * ar, 0.036 * ar, 0.043, cfg), (0, 0, s * 6))
        bm_add_tube(bm, [
            pt(s * (wx - 0.008 * ar), 0.052, 0.922, cfg),
            pt(s * (wx - 0.016 * ar), 0.068, 0.892, cfg),
            pt(s * (wx - 0.019 * ar), 0.072, 0.866, cfg),
        ], [0.0105 * ar, 0.009 * ar, 0.0075 * ar])
        for fy, fz_tip, fr in [(0.050, 0.816, 0.0078), (0.035, 0.806, 0.0082), (0.020, 0.814, 0.0078), (0.005, 0.830, 0.0068)]:
            bm_add_tube(bm, [
                pt(s * (wx + 0.003), fy, 0.880, cfg),
                pt(s * (wx + 0.001), fy, (0.880 + fz_tip) * 0.5, cfg),
                pt(s * (wx - 0.002), fy + 0.002, fz_tip, cfg),
            ], [fr * 1.1 * ar, fr * ar, fr * 0.8 * ar])

    # ---------------- LEGS & SCULPTED FEET (CLEAN SEPARATION AT X=0) ----------------
    lt = cfg["leg_top_x"]
    lm = cfg["leg_mid_x"]
    lk = cfg["leg_knee_x"]
    la = cfg["leg_ankle_x"]
    for s in (-1, 1):
        bm_add_tube(bm, [
            pt(s * lt, -0.004, 0.892, cfg),
            pt(s * lm, 0.006, 0.785, cfg),
            pt(s * lm, 0.010, 0.655, cfg),
            pt(s * lk, 0.006, 0.528, cfg),
        ], [0.082 * lr, 0.074 * lr, 0.062 * lr, 0.050 * lr])
        bm_add_ellipsoid(bm, pt(s * lm, 0.026, 0.715, cfg), rad(0.052 * lr, 0.048 * lr, 0.122, cfg))
        bm_add_ellipsoid(bm, pt(s * lm, -0.020, 0.725, cfg), rad(0.050 * lr, 0.046 * lr, 0.112, cfg))
        bm_add_ellipsoid(bm, pt(s * lk, 0.030, 0.518, cfg), rad(0.028 * lr, 0.023 * lr, 0.030, cfg))
        bm_add_tube(bm, [
            pt(s * lk, 0.004, 0.512, cfg),
            pt(s * la, -0.010, 0.382, cfg),
            pt(s * la, -0.014, 0.245, cfg),
            pt(s * la, -0.008, 0.095, cfg),
        ], [0.048 * lr, 0.052 * lr, 0.040 * lr, 0.030 * lr])
        bm_add_ellipsoid(bm, pt(s * la, -0.028, 0.365, cfg), rad(0.041 * lr, 0.038 * lr, 0.080, cfg))
        bm_add_ellipsoid(bm, pt(s * la, -0.024, 0.040, cfg), rad(0.028 * lr, 0.036, 0.030, cfg))
        bm_add_tube(bm, [
            pt(s * la, -0.018, 0.042, cfg),
            pt(s * (la + 0.002), 0.046, 0.036, cfg),
            pt(s * (la + 0.005), 0.112, 0.024, cfg),
            pt(s * (la + 0.007), 0.146, 0.018, cfg),
        ], [0.030 * lr, 0.034 * lr, 0.033 * lr, 0.025 * lr], oval_xy=(1.12, 0.62))

    # Ground crotch carving slice so inner thighs remain 100% separated cleanly across X=0!
    bm_add_ellipsoid(cut, pt(0.0, 0.0, 0.720, cfg), rad(0.016, 0.140, 0.130, cfg))

    tag = cfg["gender"].capitalize()
    unified = bm_to_sculpted_obj(
        f"UnifiedHumanSkin_{tag}", bm,
        voxel_size=0.0068,
        smooth_iters=10,
        decimate_ratio=0.35,
        cut_bm=cut
    )

    # Piecewise arm cut curve so arms NEVER steal hip/waist/thigh faces!
    def arm_cut_x(zu):
        if zu >= 1.32:
            return cfg["shoulder_cut_x"]
        if zu >= 1.15:
            t = (1.32 - zu) / (1.32 - 1.15)
            return cfg["shoulder_cut_x"] + (cfg["armpit_cut_x"] - cfg["shoulder_cut_x"]) * t
        return cfg["hip_guard_cut_x"]

    def classify_face(c: Vector):
        x = c.x
        zu = c.z / hs  # unscaled template Z
        neck_z = cfg["neck_z"] - 0.055 * min(1.0, abs(x) / 0.10)
        if zu >= neck_z and abs(x) < cfg["head_max_x"]:
            return "Head_SkinShell"
        if zu >= cfg["arm_min_z"]:
            ac = arm_cut_x(zu)
            if x >= ac:
                return "RightArm_SkinShell"
            if x <= -ac:
                return "LeftArm_SkinShell"
        leg_cut_z = cfg["leg_cut_base_z"] + min(1.0, abs(x) / 0.14) * 0.072
        if zu < leg_cut_z:
            return "RightLeg_SkinShell" if x >= 0.0 else "LeftLeg_SkinShell"
        if zu >= cfg["thorax_abdomen_z"]:
            return "Thorax_SkinShell"
        return "Abdomen_SkinShell"

    region_names = [
        "Head_SkinShell",
        "Thorax_SkinShell",
        "Abdomen_SkinShell",
        "LeftArm_SkinShell",
        "RightArm_SkinShell",
        "LeftLeg_SkinShell",
        "RightLeg_SkinShell",
    ]

    bm_src = bmesh.new()
    bm_src.from_mesh(unified.data)
    bm_src.faces.ensure_lookup_table()
    region_faces = {r: [] for r in region_names}
    for f in bm_src.faces:
        region_faces[classify_face(f.calc_center_median())].append(f.index)
    bm_src.free()

    for rname in region_names:
        mesh_copy = unified.data.copy()
        obj_part = bpy.data.objects.new(rname, mesh_copy)
        bpy.context.collection.objects.link(obj_part)

        bm_p = bmesh.new()
        bm_p.from_mesh(mesh_copy)
        bm_p.faces.ensure_lookup_table()
        keep = set(region_faces[rname])
        del_faces = [f for f in bm_p.faces if f.index not in keep]
        bmesh.ops.delete(bm_p, geom=del_faces, context='FACES')
        bm_p.to_mesh(mesh_copy)
        bm_p.free()

        for poly in mesh_copy.polygons:
            poly.use_smooth = True

        export_obj(obj_part, out_dir, rname)

    unified.hide_viewport = True
    unified.hide_render = True


def build_skull(cfg, out_dir):
    bm = bmesh.new()
    cut = bmesh.new()
    hx = cfg["head_sx"]
    hy = cfg["head_sy"]
    bm_add_ellipsoid(bm, pt(0.0, -0.012, 1.652, cfg), rad(0.062 * hx, 0.078 * hy, 0.074, cfg))
    bm_add_ellipsoid(bm, pt(0.0, 0.018, 1.630, cfg), rad(0.052 * hx, 0.054 * hy, 0.056, cfg))
    bm_add_tube(bm, [pt(-0.042 * hx, 0.054, 1.636, cfg), pt(0.0, 0.066 * hy, 1.638, cfg), pt(0.042 * hx, 0.054, 1.636, cfg)], [0.009 * hx, 0.011 * hx, 0.009 * hx])
    for s in (-1, 1):
        bm_add_tube(bm, [pt(s * 0.030 * hx, 0.054, 1.596, cfg), pt(s * 0.054 * hx, 0.024, 1.598, cfg), pt(s * 0.054 * hx, -0.010, 1.604, cfg)],
                    [0.010 * hx, 0.0085 * hx, 0.0085 * hx])
        bm_add_ellipsoid(cut, pt(s * 0.027 * hx, 0.070, 1.616, cfg), rad(0.017 * hx, 0.024, 0.015, cfg))
    bm_add_ellipsoid(cut, pt(0.0, 0.072, 1.592, cfg), rad(0.010 * hx, 0.022, 0.016, cfg))
    bm_add_ellipsoid(bm, pt(0.0, 0.046, 1.570, cfg), rad(0.030 * hx, 0.026 * hy, 0.017, cfg))
    bm_add_tube(bm, [
        pt(-0.046 * hx, 0.004, 1.590, cfg),
        pt(-0.044 * hx, 0.012, 1.546, cfg),
        pt(-0.026 * hx, 0.044, 1.530, cfg),
        pt(0.0, 0.055 * hy, 1.526, cfg),
        pt(0.026 * hx, 0.044, 1.530, cfg),
        pt(0.044 * hx, 0.012, 1.546, cfg),
        pt(0.046 * hx, 0.004, 1.590, cfg),
    ], [0.0085 * hx, 0.011 * hx, 0.012 * hx, 0.013 * hx, 0.012 * hx, 0.011 * hx, 0.0085 * hx])
    for i in range(7):
        z = 1.552 - i * 0.019
        y = -0.020 + 0.004 * math.sin(i * 0.5)
        bm_add_ellipsoid(bm, pt(0.0, y, z, cfg), rad(0.018 * hx, 0.015 * hy, 0.009, cfg))
        bm_add_ellipsoid(bm, pt(0.0, y - 0.019, z - 0.003, cfg), rad(0.005, 0.012, 0.005, cfg))
    export_obj(bm_to_sculpted_obj("Head_Skull", bm, voxel_size=0.0042, smooth_iters=5, decimate_ratio=0.42, cut_bm=cut), out_dir, "Head_Skull")


def build_brain(cfg, out_dir):
    bm = bmesh.new()
    cut = bmesh.new()
    hx = cfg["head_sx"]
    hy = cfg["head_sy"]
    for s in (-1, 1):
        bm_add_ellipsoid(bm, pt(s * 0.026 * hx, 0.018, 1.662, cfg), rad(0.027 * hx, 0.038 * hy, 0.035, cfg))
        bm_add_ellipsoid(bm, pt(s * 0.029 * hx, -0.018, 1.668, cfg), rad(0.030 * hx, 0.042 * hy, 0.037, cfg))
        bm_add_ellipsoid(bm, pt(s * 0.023 * hx, -0.048, 1.648, cfg), rad(0.024 * hx, 0.031 * hy, 0.028, cfg))
        bm_add_ellipsoid(bm, pt(s * 0.040 * hx, -0.004, 1.630, cfg), rad(0.016 * hx, 0.032 * hy, 0.018, cfg))
        bm_add_ellipsoid(bm, pt(s * 0.021 * hx, -0.042, 1.602, cfg), rad(0.023 * hx, 0.021 * hy, 0.017, cfg))
    bm_add_ellipsoid(cut, pt(0.0, -0.010, 1.702, cfg), rad(0.006, 0.095, 0.038, cfg))
    bm_add_tube(bm, [pt(0.0, -0.014, 1.622, cfg), pt(0.0, -0.018, 1.590, cfg), pt(0.0, -0.022, 1.555, cfg)], [0.014 * hx, 0.011 * hx, 0.0085 * hx])
    obj = bm_to_sculpted_obj("Organ_Brain", bm, voxel_size=0.0038, smooth_iters=4, decimate_ratio=0.45,
                             cut_bm=cut, displace_strength=0.0038, displace_scale=0.015)
    export_obj(obj, out_dir, "Organ_Brain")


def build_eyes(cfg, out_dir):
    bm = bmesh.new()
    hx = cfg["head_sx"]
    hy = cfg["head_sy"]
    for s in (-1, 1):
        bm_add_ellipsoid(bm, pt(s * 0.027 * hx, 0.062 * hy, 1.616, cfg), rad(0.0115 * hx, 0.0115 * hy, 0.0115, cfg))
        bm_add_ellipsoid(bm, pt(s * 0.027 * hx, 0.070 * hy, 1.616, cfg), rad(0.0065 * hx, 0.0065 * hy, 0.0065, cfg))
        bm_add_tube(bm, [pt(s * 0.026 * hx, 0.050 * hy, 1.615, cfg), pt(s * 0.012 * hx, 0.024 * hy, 1.618, cfg), pt(0.0, 0.014 * hy, 1.620, cfg)], [0.003, 0.0028, 0.0033])
    export_obj(bm_to_sculpted_obj("Organ_Eyes", bm, voxel_size=0.0026, smooth_iters=4, decimate_ratio=0.5), out_dir, "Organ_Eyes")


def build_ent(cfg, out_dir):
    bm = bmesh.new()
    hx = cfg["head_sx"]
    os_ = cfg["organ_scale"]
    bm_add_ellipsoid(bm, pt(0.0, 0.042, 1.594, cfg), rad(0.015 * os_, 0.023 * os_, 0.015, cfg))
    bm_add_tube(bm, [
        pt(0.0, 0.020, 1.588, cfg),
        pt(0.0, 0.015, 1.550, cfg),
        pt(0.0, 0.016, 1.515, cfg),
        pt(0.0, 0.014, 1.440, cfg),
        pt(0.0, 0.010, 1.385, cfg),
    ], [0.012 * os_, 0.012 * os_, 0.015 * os_, 0.0105 * os_, 0.0105 * os_])
    for s in (-1, 1):
        bm_add_ellipsoid(bm, pt(s * 0.016 * os_, 0.024, 1.472, cfg), rad(0.009 * os_, 0.008 * os_, 0.019, cfg))
        bm_add_ellipsoid(bm, pt(s * 0.066 * hx, -0.008, 1.608, cfg), rad(0.0075, 0.0105, 0.013, cfg))
    export_obj(bm_to_sculpted_obj("Organ_ENT", bm, voxel_size=0.0034, smooth_iters=5, decimate_ratio=0.5), out_dir, "Organ_ENT")


def build_ribcage(cfg, out_dir):
    bm = bmesh.new()
    rsx = cfg["rib_sx"]
    ry_s = 0.90 if cfg["gender"] == "female" else 1.0
    bm_add_ellipsoid(bm, pt(0.0, 0.068 * ry_s, 1.392, cfg), rad(0.024 * rsx, 0.009, 0.019, cfg))
    bm_add_tube(bm, [pt(0.0, 0.078 * ry_s, 1.368, cfg), pt(0.0, 0.086 * ry_s, 1.310, cfg), pt(0.0, 0.082 * ry_s, 1.255, cfg), pt(0.0, 0.072 * ry_s, 1.224, cfg)],
                [0.015 * rsx, 0.014 * rsx, 0.012 * rsx, 0.008], oval_xy=(1.1, 0.45))

    for idx in range(10):
        t = idx / 9.0
        z_back = 1.406 - t * 0.232
        z_front = z_back - 0.032 if idx < 7 else (1.235 - (idx - 6) * 0.012)
        width = (0.090 + 0.044 * math.sin(min(1.0, t * 1.15) * math.pi * 0.85)) * rsx
        y_back = (-0.056 - 0.010 * math.sin(t * math.pi)) * ry_s
        y_front = (0.074 + 0.012 * math.sin(t * math.pi) if idx < 7 else (0.072 - (idx - 6) * 0.012)) * ry_s
        end_x = (0.014 if idx < 7 else (0.026 + (idx - 6) * 0.024)) * rsx

        for s in (-1, 1):
            pts = []
            for k in range(14):
                u = k / 13.0
                ang = u * math.pi
                px = s * (end_x * (u ** 2) + width * math.sin(ang) * (1.0 - 0.10 * u))
                py = y_back * (1.0 - u) + y_front * u + 0.014 * ry_s * math.sin(ang)
                pz = z_back * (1.0 - u) + z_front * u - 0.014 * math.sin(ang)
                pts.append(pt(px, py, pz, cfg))
            bm_add_tube(bm, pts, [0.0058 * (0.92 if cfg["gender"] == "female" else 1.0)] * 14, n_seg=10, oval_xy=(0.75, 1.15))

    sh_x = cfg["shoulder_x"] - 0.014
    for s in (-1, 1):
        bm_add_tube(bm, [
            pt(s * 0.016, 0.070 * ry_s, 1.404, cfg),
            pt(s * 0.058 * rsx, 0.072 * ry_s, 1.412, cfg),
            pt(s * 0.108 * rsx, 0.044 * ry_s, 1.410, cfg),
            pt(s * sh_x, 0.010, 1.404, cfg),
        ], [0.008, 0.007, 0.007, 0.009])
        bm_add_ellipsoid(bm, pt(s * 0.088 * rsx, -0.070 * ry_s, 1.345, cfg), rad(0.036 * rsx, 0.010, 0.058, cfg), (10, -s * 12, s * 16))
        bm_add_tube(bm, [pt(s * 0.058 * rsx, -0.076 * ry_s, 1.378, cfg), pt(s * 0.116 * rsx, -0.056 * ry_s, 1.394, cfg), pt(s * sh_x, -0.010, 1.402, cfg)],
                    [0.0075, 0.009, 0.011])

    export_obj(bm_to_sculpted_obj("Thorax_Ribcage", bm, voxel_size=0.0052, smooth_iters=5, decimate_ratio=0.45), out_dir, "Thorax_Ribcage")


def build_heart(cfg, out_dir):
    bm = bmesh.new()
    os_ = cfg["organ_scale"]
    bm_add_ellipsoid(bm, pt(-0.025 * os_, 0.022 * os_, 1.298, cfg), rad(0.035 * os_, 0.035 * os_, 0.050, cfg), (18, -22, 18))
    bm_add_ellipsoid(bm, pt(-0.008 * os_, 0.034 * os_, 1.296, cfg), rad(0.029 * os_, 0.025 * os_, 0.037, cfg), (14, -15, 10))
    bm_add_ellipsoid(bm, pt(-0.040 * os_, 0.040 * os_, 1.262, cfg), rad(0.018 * os_, 0.018 * os_, 0.023, cfg))
    bm_add_ellipsoid(bm, pt(0.013 * os_, 0.017 * os_, 1.326, cfg), rad(0.022 * os_, 0.022 * os_, 0.024, cfg))
    bm_add_ellipsoid(bm, pt(-0.021 * os_, 0.002, 1.334, cfg), rad(0.021 * os_, 0.019 * os_, 0.020, cfg))
    bm_add_tube(bm, [
        pt(-0.012 * os_, 0.022 * os_, 1.335, cfg),
        pt(-0.004 * os_, 0.026 * os_, 1.368, cfg),
        pt(-0.014 * os_, 0.011 * os_, 1.388, cfg),
        pt(-0.023 * os_, -0.013 * os_, 1.372, cfg),
        pt(-0.016 * os_, -0.024 * os_, 1.315, cfg),
        pt(-0.010 * os_, -0.026 * os_, 1.245, cfg),
    ], [0.012 * os_, 0.012 * os_, 0.011 * os_, 0.010 * os_, 0.009 * os_, 0.009 * os_])
    bm_add_tube(bm, [pt(-0.003 * os_, 0.020 * os_, 1.384, cfg), pt(0.006 * os_, 0.020 * os_, 1.416, cfg)], [0.0048, 0.0043])
    bm_add_tube(bm, [pt(-0.013 * os_, 0.013 * os_, 1.389, cfg), pt(-0.013 * os_, 0.011 * os_, 1.422, cfg)], [0.0043, 0.0038])
    bm_add_tube(bm, [pt(-0.021 * os_, 0.002, 1.385, cfg), pt(-0.027 * os_, -0.002, 1.418, cfg)], [0.0044, 0.0040])
    bm_add_tube(bm, [pt(0.021 * os_, 0.015 * os_, 1.335, cfg), pt(0.023 * os_, 0.013 * os_, 1.395, cfg)], [0.009 * os_, 0.008 * os_])
    bm_add_tube(bm, [pt(-0.010 * os_, 0.040 * os_, 1.334, cfg), pt(-0.025 * os_, 0.028 * os_, 1.356, cfg), pt(-0.042 * os_, 0.015 * os_, 1.356, cfg)], [0.009 * os_, 0.008 * os_, 0.007 * os_])
    export_obj(bm_to_sculpted_obj("Organ_Heart", bm, voxel_size=0.0035, smooth_iters=6, decimate_ratio=0.5), out_dir, "Organ_Heart")


def build_lungs(cfg, out_dir):
    bm = bmesh.new()
    cut = bmesh.new()
    rsx = cfg["rib_sx"]
    os_ = cfg["organ_scale"]
    bm_add_ellipsoid(bm, pt(0.060 * rsx, 0.004, 1.368, cfg), rad(0.036 * rsx, 0.046 * os_, 0.052, cfg))
    bm_add_ellipsoid(bm, pt(0.068 * rsx, 0.010, 1.298, cfg), rad(0.048 * rsx, 0.056 * os_, 0.062, cfg))
    bm_add_ellipsoid(bm, pt(0.070 * rsx, -0.014, 1.242, cfg), rad(0.052 * rsx, 0.062 * os_, 0.046, cfg))
    bm_add_ellipsoid(bm, pt(-0.062 * rsx, 0.004, 1.370, cfg), rad(0.034 * rsx, 0.044 * os_, 0.050, cfg))
    bm_add_ellipsoid(bm, pt(-0.072 * rsx, 0.004, 1.298, cfg), rad(0.044 * rsx, 0.052 * os_, 0.060, cfg))
    bm_add_ellipsoid(bm, pt(-0.072 * rsx, -0.016, 1.244, cfg), rad(0.048 * rsx, 0.058 * os_, 0.044, cfg))
    bm_add_ellipsoid(cut, pt(-0.026 * rsx, 0.030 * os_, 1.288, cfg), rad(0.046 * rsx, 0.048 * os_, 0.054, cfg))
    bm_add_tube(bm, [pt(0.0, 0.008, 1.390, cfg), pt(0.0, 0.006, 1.356, cfg), pt(0.044 * rsx, 0.004, 1.332, cfg)], [0.0085, 0.008, 0.007])
    bm_add_tube(bm, [pt(0.0, 0.006, 1.356, cfg), pt(-0.046 * rsx, 0.004, 1.334, cfg)], [0.008, 0.007])
    export_obj(bm_to_sculpted_obj("Organ_Lungs", bm, voxel_size=0.0048, smooth_iters=7, decimate_ratio=0.45, cut_bm=cut), out_dir, "Organ_Lungs")


def build_liver(cfg, out_dir):
    bm = bmesh.new()
    os_ = cfg["organ_scale"]
    bm_add_ellipsoid(bm, pt(0.056 * os_, 0.012 * os_, 1.150, cfg), rad(0.052 * os_, 0.048 * os_, 0.044, cfg), (0, -12, -10))
    bm_add_ellipsoid(bm, pt(0.036 * os_, 0.030 * os_, 1.138, cfg), rad(0.050 * os_, 0.039 * os_, 0.033, cfg), (0, -16, -6))
    bm_add_ellipsoid(bm, pt(-0.012 * os_, 0.038 * os_, 1.148, cfg), rad(0.041 * os_, 0.025 * os_, 0.018, cfg), (0, -18, 8))
    bm_add_ellipsoid(bm, pt(0.070 * os_, -0.011 * os_, 1.115, cfg), rad(0.030 * os_, 0.033 * os_, 0.033, cfg))
    bm_add_ellipsoid(bm, pt(0.040 * os_, 0.048 * os_, 1.096, cfg), rad(0.010 * os_, 0.011 * os_, 0.017, cfg), (25, 0, 0))
    export_obj(bm_to_sculpted_obj("Organ_Liver", bm, voxel_size=0.0042, smooth_iters=7, decimate_ratio=0.48), out_dir, "Organ_Liver")


def build_stomach(cfg, out_dir):
    bm = bmesh.new()
    os_ = cfg["organ_scale"]
    bm_add_tube(bm, [
        pt(-0.013 * os_, 0.006, 1.182, cfg),
        pt(-0.045 * os_, 0.013 * os_, 1.164, cfg),
        pt(-0.062 * os_, 0.024 * os_, 1.132, cfg),
        pt(-0.052 * os_, 0.034 * os_, 1.094, cfg),
        pt(-0.022 * os_, 0.036 * os_, 1.080, cfg),
        pt(0.008 * os_, 0.028 * os_, 1.092, cfg),
        pt(0.020 * os_, 0.015 * os_, 1.074, cfg),
    ], [0.0105 * os_, 0.026 * os_, 0.031 * os_, 0.026 * os_, 0.020 * os_, 0.0125 * os_, 0.0105 * os_])
    export_obj(bm_to_sculpted_obj("Organ_Stomach", bm, voxel_size=0.004, smooth_iters=7, decimate_ratio=0.5), out_dir, "Organ_Stomach")


def build_intestines(cfg, out_dir):
    bm = bmesh.new()
    os_ = cfg["organ_scale"]
    colon_pts = [
        pt(0.066 * os_, 0.020 * os_, 0.962, cfg),
        pt(0.070 * os_, 0.024 * os_, 1.015, cfg),
        pt(0.068 * os_, 0.030 * os_, 1.066, cfg),
        pt(0.028 * os_, 0.042 * os_, 1.056, cfg),
        pt(-0.024 * os_, 0.044 * os_, 1.058, cfg),
        pt(-0.068 * os_, 0.028 * os_, 1.072, cfg),
        pt(-0.070 * os_, 0.020 * os_, 1.012, cfg),
        pt(-0.062 * os_, 0.016 * os_, 0.954, cfg),
        pt(-0.026 * os_, 0.011 * os_, 0.932, cfg),
        pt(0.0, -0.008, 0.902, cfg),
    ]
    bm_add_tube(bm, colon_pts, [0.018 * os_] * len(colon_pts), n_seg=14)
    for i in range(len(colon_pts) - 1):
        p0, p1 = Vector(colon_pts[i]), Vector(colon_pts[i + 1])
        segs = max(2, int((p1 - p0).length / 0.018))
        for k in range(segs):
            p = p0.lerp(p1, (k + 0.5) / segs)
            bm_add_ellipsoid(bm, p, (0.020 * os_, 0.020 * os_, 0.015 * os_), segs=12, rings=8)
    bm_add_tube(bm, [pt(0.066 * os_, 0.022 * os_, 0.946, cfg), pt(0.056 * os_, 0.028 * os_, 0.928, cfg), pt(0.046 * os_, 0.026 * os_, 0.922, cfg)], [0.005, 0.0044, 0.0038])

    small_pts = []
    for k in range(44):
        t = k / 43.0
        ang = t * 6.0 * math.pi
        sx_ = 0.044 * os_ * math.sin(ang)
        sz_ = 1.036 - 0.100 * t
        sy_ = (0.030 + 0.013 * math.cos(ang * 2.0)) * os_
        small_pts.append(pt(sx_, sy_, sz_, cfg))
    bm_add_tube(bm, small_pts, [0.012 * os_] * len(small_pts), n_seg=12)
    export_obj(bm_to_sculpted_obj("Organ_Intestines", bm, voxel_size=0.0045, smooth_iters=5, decimate_ratio=0.45), out_dir, "Organ_Intestines")


def build_kidneys(cfg, out_dir):
    bm = bmesh.new()
    cut = bmesh.new()
    os_ = cfg["organ_scale"]
    specs = [(1, 0.046 * os_, 1.084), (-1, -0.046 * os_, 1.098)]
    for s, kx, kz in specs:
        bm_add_ellipsoid(bm, pt(kx, -0.034, kz + 0.014, cfg), rad(0.018 * os_, 0.014 * os_, 0.021, cfg))
        bm_add_ellipsoid(bm, pt(kx, -0.034, kz - 0.014, cfg), rad(0.018 * os_, 0.014 * os_, 0.021, cfg))
        bm_add_ellipsoid(bm, pt(kx + s * 0.005, -0.034, kz, cfg), rad(0.018 * os_, 0.015 * os_, 0.027, cfg))
        bm_add_ellipsoid(cut, pt(kx - s * 0.016, -0.032, kz, cfg), rad(0.013, 0.017, 0.012, cfg))
        bm_add_ellipsoid(bm, pt(kx - s * 0.004, -0.032, kz + 0.038, cfg), rad(0.011, 0.008, 0.008, cfg))
        bm_add_tube(bm, [
            pt(kx - s * 0.010, -0.028, kz - 0.004, cfg),
            pt(kx - s * 0.016, -0.015, 1.000, cfg),
            pt(s * 0.016, 0.022, 0.912, cfg),
        ], [0.0036, 0.0033, 0.0033], n_seg=10)
    export_obj(bm_to_sculpted_obj("Organ_Kidneys", bm, voxel_size=0.0035, smooth_iters=5, decimate_ratio=0.5, cut_bm=cut), out_dir, "Organ_Kidneys")


def build_pelvis(cfg, out_dir):
    bm = bmesh.new()
    is_f = cfg["gender"] == "female"
    psx = 1.12 if is_f else 0.96
    bm_add_ellipsoid(bm, pt(0.0, -0.048, 0.916, cfg), rad(0.040 * psx, 0.019, 0.048, cfg), (14, 0, 0))
    for s in (-1, 1):
        bm_add_ellipsoid(bm, pt(s * 0.088 * psx, -0.012, 0.950, cfg), rad(0.046 * psx, 0.035, 0.050, cfg), (12, s * 22, -s * 24))
        bm_add_tube(bm, [
            pt(s * 0.044 * psx, -0.046, 0.955, cfg),
            pt(s * 0.112 * psx, -0.014, 0.978, cfg),
            pt(s * 0.116 * psx, 0.036, 0.956, cfg),
        ], [0.0125, 0.0135, 0.0125])
        bm_add_tube(bm, [pt(s * 0.092 * psx, 0.010, 0.896, cfg), pt(s * 0.048 * psx, 0.044, 0.878, cfg), pt(0.0, 0.050, 0.872, cfg)],
                    [0.014, 0.011, 0.012])
        bm_add_tube(bm, [pt(s * 0.092 * psx, -0.006, 0.892, cfg), pt(s * 0.072 * psx, -0.018, 0.844, cfg), pt(s * 0.034 * psx, 0.022, 0.854, cfg), pt(0.0, 0.046, 0.866, cfg)],
                    [0.013, 0.013, 0.010, 0.010])
    # Anterior bladder
    bm_add_ellipsoid(bm, pt(0.0, 0.030, 0.905, cfg), rad(0.026, 0.024, 0.022, cfg))
    if is_f:
        # Sex-specific female pelvic organs: uterus + fallopian tubes + bilateral ovaries
        bm_add_ellipsoid(bm, pt(0.0, 0.006, 0.922, cfg), rad(0.022, 0.018, 0.028, cfg), (-20, 0, 0))
        for s in (-1, 1):
            bm_add_tube(bm, [pt(s * 0.014, 0.006, 0.936, cfg), pt(s * 0.036, 0.004, 0.938, cfg), pt(s * 0.048, 0.000, 0.928, cfg)], [0.0045, 0.004, 0.004])
            bm_add_ellipsoid(bm, pt(s * 0.048, -0.002, 0.924, cfg), rad(0.011, 0.009, 0.009, cfg))
    else:
        # Sex-specific male pelvic organ: prostate gland beneath bladder
        bm_add_ellipsoid(bm, pt(0.0, 0.024, 0.880, cfg), rad(0.017, 0.015, 0.014, cfg))
    export_obj(bm_to_sculpted_obj("Organ_Pelvis", bm, voxel_size=0.0048, smooth_iters=6, decimate_ratio=0.45), out_dir, "Organ_Pelvis")


def build_spine(cfg, out_dir):
    bm = bmesh.new()
    os_ = cfg["organ_scale"]
    for i in range(17):
        t = i / 16.0
        z = 0.945 + t * 0.468
        y = -0.044 + 0.015 * math.sin(t * 2.0 * math.pi)
        r = (0.022 - 0.005 * t) * os_
        bm_add_ellipsoid(bm, pt(0.0, y, z, cfg), rad(r * 1.15, r * 0.95, r * 0.56, cfg))
        bm_add_ellipsoid(bm, pt(0.0, y - r - 0.012, z - 0.005, cfg), rad(0.0042, 0.012, 0.0052, cfg))
        for s in (-1, 1):
            bm_add_ellipsoid(bm, pt(s * (r + 0.009), y - 0.008, z, cfg), rad(0.010, 0.0052, 0.0042, cfg))
    export_obj(bm_to_sculpted_obj("Spine_Vertebrae", bm, voxel_size=0.0042, smooth_iters=4, decimate_ratio=0.45), out_dir, "Spine_Vertebrae")


def build_arm_bones(side, prefix, cfg, out_dir):
    bm = bmesh.new()
    sx = cfg["shoulder_x"]
    ex = cfg["arm_elbow_x"]
    wx = cfg["arm_wrist_x"]
    ar = cfg["arm_radius_scale"]
    bm_add_ellipsoid(bm, pt(side * (sx - 0.008), -0.004, 1.375, cfg), rad(0.020 * ar, 0.020 * ar, 0.020, cfg))
    bm_add_tube(bm, [
        pt(side * sx, -0.004, 1.365, cfg),
        pt(side * (sx + ex) * 0.5, -0.002, 1.275, cfg),
        pt(side * ex, 0.000, 1.186, cfg),
    ], [0.013 * ar, 0.0105 * ar, 0.012 * ar])
    bm_add_ellipsoid(bm, pt(side * ex, 0.000, 1.182, cfg), rad(0.020 * ar, 0.012 * ar, 0.012, cfg))
    xm = (ex + wx) * 0.5
    bm_add_tube(bm, [
        pt(side * (ex + 0.005 * ar), 0.006, 1.174, cfg),
        pt(side * (xm + 0.004 * ar), 0.018, 1.075, cfg),
        pt(side * (wx - 0.002), 0.034, 0.962, cfg),
    ], [0.008 * ar, 0.0068 * ar, 0.009 * ar], n_seg=10)
    bm_add_tube(bm, [
        pt(side * (ex - 0.006 * ar), -0.008, 1.184, cfg),
        pt(side * (xm - 0.006 * ar), 0.005, 1.075, cfg),
        pt(side * (wx - 0.002), 0.019, 0.962, cfg),
    ], [0.009 * ar, 0.0068 * ar, 0.007 * ar], n_seg=10)
    for fy, fz_tip in [(0.050, 0.828), (0.035, 0.818), (0.020, 0.826), (0.005, 0.842)]:
        bm_add_tube(bm, [pt(side * (wx + 0.001), fy, 0.940, cfg), pt(side * (wx + 0.002), fy, 0.880, cfg), pt(side * (wx - 0.001), fy, fz_tip, cfg)],
                    [0.0045 * ar, 0.004 * ar, 0.0034 * ar], n_seg=8)
    export_obj(bm_to_sculpted_obj(f"{prefix}_Bones", bm, voxel_size=0.0038, smooth_iters=5, decimate_ratio=0.5), out_dir, f"{prefix}_Bones")


def build_arm_joints(side, prefix, cfg, out_dir):
    sx = cfg["shoulder_x"]
    ex = cfg["arm_elbow_x"]
    wx = cfg["arm_wrist_x"]
    ar = cfg["arm_radius_scale"]

    bm = bmesh.new()
    bm_add_ellipsoid(bm, pt(side * (sx - 0.010), -0.004, 1.378, cfg), rad(0.026 * ar, 0.026 * ar, 0.028, cfg))
    bm_add_ellipsoid(bm, pt(side * (sx - 0.022), -0.008, 1.384, cfg), rad(0.014 * ar, 0.022 * ar, 0.023, cfg))
    export_obj(bm_to_sculpted_obj(f"{prefix}_Shoulder", bm, voxel_size=0.0038, smooth_iters=5, decimate_ratio=0.5), out_dir, f"{prefix}_Shoulder")

    bm = bmesh.new()
    bm_add_ellipsoid(bm, pt(side * ex, 0.000, 1.182, cfg), rad(0.024 * ar, 0.019 * ar, 0.023, cfg))
    export_obj(bm_to_sculpted_obj(f"{prefix}_Elbow", bm, voxel_size=0.0036, smooth_iters=5, decimate_ratio=0.5), out_dir, f"{prefix}_Elbow")

    bm = bmesh.new()
    bm_add_ellipsoid(bm, pt(side * wx, 0.029, 0.950, cfg), rad(0.012 * ar, 0.023 * ar, 0.015, cfg))
    bm_add_ellipsoid(bm, pt(side * (wx + 0.002), 0.032, 0.916, cfg), rad(0.0105 * ar, 0.024 * ar, 0.023, cfg))
    export_obj(bm_to_sculpted_obj(f"{prefix}_Hand", bm, voxel_size=0.0036, smooth_iters=5, decimate_ratio=0.5), out_dir, f"{prefix}_Hand")


def build_leg_bones(side, prefix, cfg, out_dir):
    bm = bmesh.new()
    lt = cfg["leg_top_x"]
    lm = cfg["leg_mid_x"]
    lk = cfg["leg_knee_x"]
    la = cfg["leg_ankle_x"]
    lr = cfg["leg_radius_scale"]

    bm_add_ellipsoid(bm, pt(side * (lt - 0.006), 0.000, 0.886, cfg), rad(0.020 * lr, 0.020 * lr, 0.020, cfg))
    bm_add_tube(bm, [pt(side * (lt - 0.006), 0.000, 0.886, cfg), pt(side * (lm + 0.012), -0.004, 0.862, cfg)], [0.012 * lr, 0.014 * lr])
    bm_add_ellipsoid(bm, pt(side * (lm + 0.018), -0.006, 0.868, cfg), rad(0.015 * lr, 0.015 * lr, 0.019, cfg))
    bm_add_tube(bm, [
        pt(side * (lm + 0.010), -0.002, 0.860, cfg),
        pt(side * lm, 0.008, 0.695, cfg),
        pt(side * lk, 0.006, 0.530, cfg),
    ], [0.016 * lr, 0.014 * lr, 0.017 * lr])
    bm_add_ellipsoid(bm, pt(side * lk, 0.002, 0.522, cfg), rad(0.028 * lr, 0.021 * lr, 0.016, cfg))
    bm_add_ellipsoid(bm, pt(side * lk, 0.030, 0.520, cfg), rad(0.014 * lr, 0.008, 0.015, cfg))
    bm_add_tube(bm, [
        pt(side * (lk - 0.002), 0.004, 0.502, cfg),
        pt(side * (la - 0.002), 0.000, 0.305, cfg),
        pt(side * (la - 0.002), -0.004, 0.096, cfg),
    ], [0.018 * lr, 0.0125 * lr, 0.0135 * lr])
    bm_add_tube(bm, [
        pt(side * (lk + 0.018), -0.008, 0.488, cfg),
        pt(side * (la + 0.014), -0.010, 0.295, cfg),
        pt(side * (la + 0.012), -0.008, 0.090, cfg),
    ], [0.007 * lr, 0.0058 * lr, 0.007 * lr], n_seg=10)
    bm_add_tube(bm, [
        pt(side * la, -0.018, 0.042, cfg),
        pt(side * (la + 0.002), 0.046, 0.038, cfg),
        pt(side * (la + 0.005), 0.114, 0.022, cfg),
    ], [0.016 * lr, 0.014 * lr, 0.012 * lr], oval_xy=(1.1, 0.65))
    export_obj(bm_to_sculpted_obj(f"{prefix}_Bones", bm, voxel_size=0.0042, smooth_iters=5, decimate_ratio=0.45), out_dir, f"{prefix}_Bones")


def build_leg_joints(side, prefix, cfg, out_dir):
    lt = cfg["leg_top_x"]
    lk = cfg["leg_knee_x"]
    la = cfg["leg_ankle_x"]
    lr = cfg["leg_radius_scale"]

    bm = bmesh.new()
    bm_add_ellipsoid(bm, pt(side * (lt - 0.004), 0.000, 0.886, cfg), rad(0.024 * lr, 0.024 * lr, 0.024, cfg))
    export_obj(bm_to_sculpted_obj(f"{prefix}_Hip", bm, voxel_size=0.0038, smooth_iters=5, decimate_ratio=0.5), out_dir, f"{prefix}_Hip")

    bm = bmesh.new()
    bm_add_ellipsoid(bm, pt(side * lk, 0.006, 0.512, cfg), rad(0.030 * lr, 0.024 * lr, 0.018, cfg))
    bm_add_ellipsoid(bm, pt(side * lk, 0.026, 0.520, cfg), rad(0.016 * lr, 0.009, 0.017, cfg))
    export_obj(bm_to_sculpted_obj(f"{prefix}_Knee", bm, voxel_size=0.0038, smooth_iters=5, decimate_ratio=0.5), out_dir, f"{prefix}_Knee")

    bm = bmesh.new()
    bm_add_ellipsoid(bm, pt(side * la, -0.004, 0.082, cfg), rad(0.020 * lr, 0.021 * lr, 0.017, cfg))
    bm_add_ellipsoid(bm, pt(side * (la + 0.003), 0.050, 0.036, cfg), rad(0.024 * lr, 0.042, 0.013, cfg))
    export_obj(bm_to_sculpted_obj(f"{prefix}_Foot", bm, voxel_size=0.0038, smooth_iters=5, decimate_ratio=0.5), out_dir, f"{prefix}_Foot")


def build_gender_set(gender, out_dir, blend_out):
    clear_scene()
    cfg = get_gender_cfg(gender)
    print(f"=== Sculpting {gender.upper()} Human Anatomy -> {out_dir} ===")

    build_unified_human_skin_and_partition(cfg, out_dir)
    build_skull(cfg, out_dir)
    build_brain(cfg, out_dir)
    build_eyes(cfg, out_dir)
    build_ent(cfg, out_dir)
    build_ribcage(cfg, out_dir)
    build_heart(cfg, out_dir)
    build_lungs(cfg, out_dir)
    build_liver(cfg, out_dir)
    build_stomach(cfg, out_dir)
    build_intestines(cfg, out_dir)
    build_kidneys(cfg, out_dir)
    build_pelvis(cfg, out_dir)
    build_spine(cfg, out_dir)

    build_arm_bones(-1.0, "LeftArm", cfg, out_dir)
    build_arm_joints(-1.0, "LeftArm", cfg, out_dir)
    build_arm_bones(1.0, "RightArm", cfg, out_dir)
    build_arm_joints(1.0, "RightArm", cfg, out_dir)

    build_leg_bones(-1.0, "LeftLeg", cfg, out_dir)
    build_leg_joints(-1.0, "LeftLeg", cfg, out_dir)
    build_leg_bones(1.0, "RightLeg", cfg, out_dir)
    build_leg_joints(1.0, "RightLeg", cfg, out_dir)

    os.makedirs(os.path.dirname(blend_out), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=blend_out)
    print(f"=== Saved {gender.upper()} Blender file: {blend_out} ===")


def main():
    build_gender_set("male", MALE_OUT_DIR, BLEND_OUT)
    build_gender_set("female", FEMALE_OUT_DIR, FEMALE_BLEND_OUT)
    print("=== DONE: Male + Female (72 OBJ meshes total) ===")


if __name__ == "__main__":
    main()
