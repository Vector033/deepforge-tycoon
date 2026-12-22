"""Shared Blender 5.x bmesh, material palette, transform, and FBX export helpers."""

import os
import math
import bpy
import bmesh
from mathutils import Matrix, Vector

# (name, hex_srgb, roughness, metallic, emission_strength)
PALETTE_SPECS = [
    ("Mat_Sandstone", "#C29B6B", 0.88, 0.00, 0.0),
    ("Mat_Grass", "#6E8B5A", 0.85, 0.00, 0.0),
    ("Mat_Timber", "#8B5A2B", 0.80, 0.00, 0.0),
    ("Mat_PineNeedles", "#4A6B3E", 0.82, 0.00, 0.0),
    ("Mat_Steel", "#475569", 0.42, 0.80, 0.0),
    ("Mat_ReinforcedSteel", "#334155", 0.38, 0.85, 0.0),
    ("Mat_DeepSlate", "#1E293B", 0.85, 0.05, 0.0),
    ("Mat_Basalt", "#18181B", 0.88, 0.05, 0.0),
    ("Mat_Titanium", "#3F3F46", 0.32, 0.90, 0.0),
    ("Mat_DarkBelt", "#111827", 0.75, 0.10, 0.0),
    ("Mat_IronOre", "#B45309", 0.45, 0.65, 0.0),
    ("Mat_TinOre", "#CBD5E1", 0.35, 0.85, 0.0),
    ("Mat_AmberTrim", "#F59E0B", 0.40, 0.30, 0.6),
    ("Mat_CobaltEmissive", "#38BDF8", 0.25, 0.20, 2.2),
    ("Mat_CrystalEmissive", "#C084FC", 0.18, 0.10, 2.4),
    ("Mat_MagmaEmissive", "#F97316", 0.30, 0.10, 2.8),
    ("Mat_UraniumEmissive", "#84CC16", 0.25, 0.15, 2.5),
    ("Mat_UnobtainiumEmissive", "#EC4899", 0.18, 0.20, 2.8),
    ("Mat_EmeraldScreen", "#22C55E", 0.20, 0.10, 2.0),
    ("Mat_CrimsonDynamite", "#EF4444", 0.55, 0.05, 0.0),
    ("Mat_PadSlate", "#64748B", 0.50, 0.40, 0.0),
    ("Mat_BronzeGold", "#C99B4B", 0.35, 0.75, 0.0),
    ("Mat_FloorChevronGlow", "#F0C86E", 0.20, 0.10, 2.6),
    # V3.1 PBR Atlas & Rare Ore Materials (Plate 03 & Plate 07)
    ("Mat_SandstoneGrass", "#C29B6B", 0.85, 0.00, 0.0),
    ("Mat_WeatheredTimber", "#8B5A2B", 0.78, 0.00, 0.0),
    ("Mat_HammeredSteel", "#475569", 0.38, 0.85, 0.0),
    ("Mat_GlacialIce", "#7DD3FC", 0.18, 0.05, 0.6),
    ("Mat_VolcanicBasalt", "#18181B", 0.88, 0.05, 2.8),
    ("Mat_BioCrystal", "#38BDF8", 0.15, 0.15, 2.4),
    ("Mat_ArcaneRuneMetal", "#3F3F46", 0.28, 0.90, 2.6),
    ("Mat_CopperOre", "#D97736", 0.42, 0.70, 0.0),
    ("Mat_FrostStar", "#BAE6FD", 0.16, 0.10, 2.2),
    ("Mat_CelestialPrismatic", "#FFF0B0", 0.14, 0.20, 2.8),
]


def srgb_channel_to_linear(c: float) -> float:
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hex_to_linear_rgba(hex_str: str):
    h = hex_str.lstrip("#")
    r, g, b = (int(h[i : i + 2], 16) / 255.0 for i in (0, 2, 4))
    return (
        srgb_channel_to_linear(r),
        srgb_channel_to_linear(g),
        srgb_channel_to_linear(b),
        1.0,
    )


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    # Configure metric 1.0 units
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0


def ensure_palette_materials() -> dict:
    mats = {}
    for name, hex_str, rough, metal, emit_str in PALETTE_SPECS:
        mat = bpy.data.materials.get(name)
        if mat is None:
            mat = bpy.data.materials.new(name=name)
        if not mat.node_tree:
            mat.use_nodes = True
        nodes = mat.node_tree.nodes
        bsdf = next((n for n in nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf is None:
            bsdf = nodes.new(type="ShaderNodeBsdfPrincipled")
        rgba = hex_to_linear_rgba(hex_str)
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = rough
        bsdf.inputs["Metallic"].default_value = metal
        if emit_str > 0.0:
            bsdf.inputs["Emission Color"].default_value = rgba
            bsdf.inputs["Emission Strength"].default_value = emit_str
        mats[name] = mat
    return mats


class MeshPartBuilder:
    """Builds multi-material low-poly meshes via bmesh with clean face materials."""

    def __init__(self, obj_name: str, mats: dict):
        self.obj_name = obj_name
        self.mats = mats
        self.bm = bmesh.new()
        self.slot_names = []

    def _slot_index(self, mat_name: str) -> int:
        if mat_name not in self.slot_names:
            self.slot_names.append(mat_name)
        return self.slot_names.index(mat_name)

    def _assign_faces(self, faces, mat_name: str):
        idx = self._slot_index(mat_name)
        for f in faces:
            if f.is_valid:
                f.material_index = idx

    def _bevel_faces(self, faces, bevel: float):
        edges = list({e for f in faces if f.is_valid for e in f.edges})
        b_res = bmesh.ops.bevel(
            self.bm,
            geom=edges,
            offset=bevel,
            segments=1,
            affect="EDGES",
            clamp_overlap=True,
        )
        valid_orig = {f for f in faces if f.is_valid}
        new_faces = {f for f in b_res.get("faces", []) if f.is_valid}
        vert_faces = {f for v in b_res.get("verts", []) if v.is_valid for f in v.link_faces if f.is_valid}
        return list(valid_orig | new_faces | vert_faces)

    def _xform_matrix(self, loc=(0, 0, 0), rot_deg=(0, 0, 0), scale=(1, 1, 1)) -> Matrix:
        m_loc = Matrix.Translation(Vector(loc))
        m_rot = (
            Matrix.Rotation(math.radians(rot_deg[2]), 4, "Z")
            @ Matrix.Rotation(math.radians(rot_deg[1]), 4, "Y")
            @ Matrix.Rotation(math.radians(rot_deg[0]), 4, "X")
        )
        m_scale = Matrix.Diagonal((scale[0], scale[1], scale[2], 1.0))
        return m_loc @ m_rot @ m_scale

    def add_box(self, size=(1, 1, 1), loc=(0, 0, 0), rot_deg=(0, 0, 0), mat="Mat_Steel", bevel=0.0):
        mat_xform = self._xform_matrix(loc, rot_deg, size)
        res = bmesh.ops.create_cube(self.bm, size=1.0, matrix=mat_xform)
        verts = res["verts"]
        faces = list({f for v in verts for f in v.link_faces})
        if bevel > 0.0:
            faces = self._bevel_faces(faces, bevel)
        self._assign_faces(faces, mat)
        return verts

    def add_taper_box(
        self,
        bottom_size=(1, 1),
        top_size=(0.6, 0.6),
        height=1.0,
        loc=(0, 0, 0),
        rot_deg=(0, 0, 0),
        mat="Mat_Steel",
        bevel=0.0,
    ):
        """Creates a prism centered in XY with base at local Z=0 and top at Z=height."""
        bx, by = bottom_size[0] * 0.5, bottom_size[1] * 0.5
        tx, ty = top_size[0] * 0.5, top_size[1] * 0.5
        pts = [
            (-bx, -by, 0.0), (bx, -by, 0.0), (bx, by, 0.0), (-bx, by, 0.0),
            (-tx, -ty, height), (tx, -ty, height), (tx, ty, height), (-tx, ty, height),
        ]
        m = self._xform_matrix(loc, rot_deg)
        verts = [self.bm.verts.new(m @ Vector(p)) for p in pts]
        quads = [
            (0, 3, 2, 1), (4, 5, 6, 7),
            (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7),
        ]
        faces = [self.bm.faces.new([verts[i] for i in q]) for q in quads]
        if bevel > 0.0:
            faces = self._bevel_faces(faces, bevel)
        self._assign_faces(faces, mat)
        return verts

    def add_cone(
        self,
        r1=0.5,
        r2=0.5,
        depth=1.0,
        segments=8,
        loc=(0, 0, 0),
        rot_deg=(0, 0, 0),
        mat="Mat_Steel",
        cap=True,
    ):
        m = self._xform_matrix(loc, rot_deg)
        res = bmesh.ops.create_cone(
            self.bm,
            cap_ends=cap,
            cap_tris=False,
            segments=segments,
            radius1=r1,
            radius2=r2,
            depth=depth,
            matrix=m,
        )
        verts = res["verts"]
        faces = list({f for v in verts for f in v.link_faces})
        self._assign_faces(faces, mat)
        return verts

    def add_icosphere(
        self,
        subdivisions=1,
        radius=0.5,
        loc=(0, 0, 0),
        rot_deg=(0, 0, 0),
        scale=(1, 1, 1),
        mat="Mat_Sandstone",
        flatten_bottom_z=None,
    ):
        m = self._xform_matrix(loc, rot_deg, scale)
        res = bmesh.ops.create_icosphere(
            self.bm,
            subdivisions=subdivisions,
            radius=radius,
            matrix=m,
        )
        verts = res["verts"]
        if flatten_bottom_z is not None:
            for v in verts:
                if v.co.z < flatten_bottom_z:
                    v.co.z = flatten_bottom_z
        faces = list({f for v in verts for f in v.link_faces})
        self._assign_faces(faces, mat)
        return verts

    def add_octahedron(self, radius=0.18, loc=(0, 0, 0), scale=(1, 1, 1), mat="Mat_TinOre"):
        m = self._xform_matrix(loc, (0, 0, 0), scale)
        pts = [
            (0, 0, radius), (0, 0, -radius),
            (radius, 0, 0), (-radius, 0, 0),
            (0, radius, 0), (0, -radius, 0),
        ]
        v = [self.bm.verts.new(m @ Vector(p)) for p in pts]
        tris = [
            (0, 2, 4), (0, 4, 3), (0, 3, 5), (0, 5, 2),
            (1, 4, 2), (1, 3, 4), (1, 5, 3), (1, 2, 5),
        ]
        faces = [self.bm.faces.new([v[i] for i in t]) for t in tris]
        self._assign_faces(faces, mat)
        return v

    def add_hollow_ring(
        self,
        outer_r=1.1,
        inner_r=0.85,
        height=0.14,
        segments=8,
        loc=(0, 0, 0),
        mat="Mat_ReinforcedSteel",
    ):
        """Creates an octagonal or n-gon beveled/flat collar ring sitting from Z=0 to Z=height."""
        m = self._xform_matrix(loc)
        bot_out, bot_in, top_out, top_in = [], [], [], []
        for i in range(segments):
            ang = (2.0 * math.pi * i) / segments + (math.pi / segments)
            ca, sa = math.cos(ang), math.sin(ang)
            bot_out.append(self.bm.verts.new(m @ Vector((outer_r * ca, outer_r * sa, 0.0))))
            bot_in.append(self.bm.verts.new(m @ Vector((inner_r * ca, inner_r * sa, 0.0))))
            top_out.append(self.bm.verts.new(m @ Vector((outer_r * ca, outer_r * sa, height))))
            top_in.append(self.bm.verts.new(m @ Vector((inner_r * ca, inner_r * sa, height))))

        faces = []
        for i in range(segments):
            j = (i + 1) % segments
            faces.append(self.bm.faces.new([bot_out[i], bot_in[i], bot_in[j], bot_out[j]]))
            faces.append(self.bm.faces.new([top_out[i], top_out[j], top_in[j], top_in[i]]))
            faces.append(self.bm.faces.new([bot_out[i], bot_out[j], top_out[j], top_out[i]]))
            faces.append(self.bm.faces.new([bot_in[i], top_in[i], top_in[j], bot_in[j]]))
        self._assign_faces(faces, mat)

    def _unwrap_box_uv(self, uv_scale: float = 0.5):
        """Deterministic tri-planar box UV projection in bmesh (headless-safe, zero stretching)."""
        uv_layer = self.bm.loops.layers.uv.verify()
        for f in self.bm.faces:
            n = f.normal
            ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
            for loop in f.loops:
                co = loop.vert.co
                if ax >= ay and ax >= az:
                    u, v = co.y * uv_scale + 0.5, co.z * uv_scale + 0.5
                elif ay >= ax and ay >= az:
                    u, v = co.x * uv_scale + 0.5, co.z * uv_scale + 0.5
                else:
                    u, v = co.x * uv_scale + 0.5, co.y * uv_scale + 0.5
                loop[uv_layer].uv = (u, v)

    def build_object(self, location=(0, 0, 0), apply_location=True, bevel_final=0.0, snap_z_zero=False, uv_scale=0.5):
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=0.0002)
        if bevel_final > 0.0:
            bmesh.ops.bevel(
                self.bm,
                geom=list(self.bm.edges),
                offset=bevel_final,
                segments=1,
                affect="EDGES",
                clamp_overlap=True,
            )
        if snap_z_zero and self.bm.verts:
            min_z = min(v.co.z for v in self.bm.verts)
            if abs(min_z) > 1e-6:
                bmesh.ops.translate(self.bm, verts=self.bm.verts, vec=(0.0, 0.0, -min_z))
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self._unwrap_box_uv(uv_scale=uv_scale)

        mesh = bpy.data.meshes.new(self.obj_name + "_Mesh")
        self.bm.to_mesh(mesh)
        self.bm.free()

        for mname in self.slot_names:
            mesh.materials.append(self.mats[mname])

        # Flat shading per face for crisp stylized low-poly look
        for poly in mesh.polygons:
            poly.use_smooth = False

        obj = bpy.data.objects.new(self.obj_name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj.location = Vector(location)

        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=apply_location, rotation=True, scale=True)
        return obj


def tri_count_of(obj) -> int:
    """Exact triangle count of a mesh object."""
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def bounds_of(obj):
    pts = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    xs = [p.x for p in pts]
    ys = [p.y for p in pts]
    zs = [p.z for p in pts]
    return (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)), min(zs)


def export_fbx_unity(objects: list, out_path: str, max_tris: int, pivot_rule: str):
    """Exports selected MESH objects with Unity FBX contract and returns audit metrics."""
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")

    total_tris = 0
    scales_ok = True
    uvs_ok = True
    min_z_vals = []
    for obj in objects:
        obj.select_set(True)
        total_tris += tri_count_of(obj)
        if any(abs(s - 1.0) > 1e-4 for s in obj.scale):
            scales_ok = False
        if len(obj.data.uv_layers) == 0:
            uvs_ok = False
        _, min_z = bounds_of(obj)
        min_z_vals.append(min_z)

    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        global_scale=1.0,
        apply_scale_options="FBX_SCALE_ALL",
        use_space_transform=True,
        bake_space_transform=True,
        object_types={"MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        axis_forward="-Z",
        axis_up="Y",
        bake_anim=False,
    )

    if total_tris > max_tris:
        raise RuntimeError(
            f"Budget exceeded for {os.path.basename(out_path)}: {total_tris} tris (limit {max_tris})"
        )
    if not scales_ok:
        raise RuntimeError(f"Unapplied scale on {os.path.basename(out_path)}")
    if not uvs_ok:
        raise RuntimeError(f"Missing UV layer on {os.path.basename(out_path)}")
    if not os.path.exists(out_path) or os.path.getsize(out_path) == 0:
        raise RuntimeError(f"Missing or empty FBX: {out_path}")

    return {
        "file": os.path.basename(out_path),
        "tris": total_tris,
        "budget": max_tris,
        "size_kb": round(os.path.getsize(out_path) / 1024.0, 1),
        "scale_ok": scales_ok,
        "uv_ok": uvs_ok,
        "min_z": round(min(min_z_vals), 3),
        "pivot_rule": pivot_rule,
    }
