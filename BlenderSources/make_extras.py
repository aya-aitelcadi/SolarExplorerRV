# ============================================================
#  Solar Explorer VR - objets Blender en plus : satellite, station spatiale, astéroïde
#  Utilisation : Blender > onglet "Scripting" > Open > ce fichier > Run Script.
#  Résultat : Satellite.fbx, Station.fbx, Asteroide.fbx (+ images de contrôle) dans OUT_DIR.
#  Copie les .fbx dans Assets/Models du projet Unity, puis lance
#  Solar Explorer > 1 - Construire la scène.
#  Les noms des matériaux (Corps, Panneau, Or, Metal, Blanc, Roche) sont reconnus par Unity
#  qui leur applique la bonne couleur : ne les renomme pas.
# ============================================================
import bpy, bmesh, math, os, random
from mathutils import Matrix, Vector

OUT_DIR = os.path.join(os.path.expanduser("~"), "Desktop", "SolarExplorer_Models")
os.makedirs(OUT_DIR, exist_ok=True)

COLORS = {
    "Corps":   (0.75, 0.76, 0.80, 1.0),
    "Panneau": (0.08, 0.16, 0.45, 1.0),
    "Or":      (0.85, 0.65, 0.15, 1.0),
    "Metal":   (0.65, 0.67, 0.72, 1.0),
    "Blanc":   (0.92, 0.92, 0.94, 1.0),
    "Roche":   (0.38, 0.34, 0.30, 1.0),
}


def clear_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)


def get_mat(name):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = COLORS[name]
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = COLORS[name]
    return mat


def add_box(bm, center, size):
    m = Matrix.Translation(Vector(center)) @ Matrix.Diagonal(Vector((size[0], size[1], size[2], 1.0)))
    bmesh.ops.create_cube(bm, size=1.0, matrix=m)


def add_cylinder(bm, center, radius, depth, axis="Z", r2=None, segments=24):
    rot = {"Z": Matrix.Identity(4),
           "X": Matrix.Rotation(math.radians(90), 4, "Y"),
           "Y": Matrix.Rotation(math.radians(90), 4, "X")}[axis]
    m = Matrix.Translation(Vector(center)) @ rot
    r2 = radius if r2 is None else r2
    try:
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segments,
                              radius1=radius, radius2=r2, depth=depth, matrix=m)
    except TypeError:   # anciennes versions de Blender
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segments,
                              diameter1=radius * 2, diameter2=r2 * 2, depth=depth, matrix=m)


def to_object(name, bm, mat_name):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(get_mat(mat_name))
    return obj


def build_satellite():
    objs = []
    bm = bmesh.new(); add_box(bm, (0, 0, 0), (1.0, 1.0, 1.4)); objs.append(to_object("Sat_Corps", bm, "Corps"))
    bm = bmesh.new(); add_box(bm, (0, 0, -0.75), (1.04, 1.04, 0.25)); objs.append(to_object("Sat_Or", bm, "Or"))
    bm = bmesh.new()
    add_box(bm, (-2.1, 0, 0), (2.6, 0.05, 1.1)); add_box(bm, (2.1, 0, 0), (2.6, 0.05, 1.1))
    objs.append(to_object("Sat_Panneaux", bm, "Panneau"))
    bm = bmesh.new()
    add_cylinder(bm, (-0.65, 0, 0), 0.05, 0.3, "X"); add_cylinder(bm, (0.65, 0, 0), 0.05, 0.3, "X")
    add_cylinder(bm, (0, 0.3, 0.9), 0.03, 0.5, "Y")
    objs.append(to_object("Sat_Metal", bm, "Metal"))
    bm = bmesh.new(); add_cylinder(bm, (0, 0, 0.95), 0.45, 0.3, "Z", r2=0.05)
    objs.append(to_object("Sat_Antenne", bm, "Blanc"))
    return objs


def build_station():
    objs = []
    bm = bmesh.new(); add_cylinder(bm, (0, 0, 0), 0.12, 8.0, "X"); objs.append(to_object("Sta_Poutre", bm, "Metal"))
    bm = bmesh.new()
    add_cylinder(bm, (0, 0, 0), 0.4, 3.0, "Y"); add_cylinder(bm, (0, 0, 0), 0.35, 2.4, "Z")
    add_cylinder(bm, (1.2, 0.0, 0.0), 0.3, 1.6, "Y")
    objs.append(to_object("Sta_Modules", bm, "Blanc"))
    bm = bmesh.new()
    for x in (-3.6, 3.6):
        for z in (-1.0, 1.0):
            add_box(bm, (x, 0, z), (0.05, 3.2, 1.4))
    objs.append(to_object("Sta_Panneaux", bm, "Panneau"))
    return objs


def build_asteroid():
    bm = bmesh.new()
    try:
        bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
    except TypeError:
        bmesh.ops.create_icosphere(bm, subdivisions=2, diameter=1.0)
    random.seed(7)
    for v in bm.verts:
        v.co *= random.uniform(0.75, 1.2)
        v.co.x *= 1.25
    return [to_object("Asteroide", bm, "Roche")]


def export(objs, filename):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, bake_space_transform=True, object_types={"MESH"})
    print("Exporté :", path)


def capture(objs, filename):
    """Image de contrôle (utile pour le rapport). Ignorée si le rendu échoue."""
    try:
        scn = bpy.context.scene
        scn.render.engine = "BLENDER_WORKBENCH"
        scn.render.resolution_x, scn.render.resolution_y = 900, 700
        scn.render.filepath = os.path.join(OUT_DIR, filename)
        target = bpy.data.objects.new("Cible", None)
        bpy.context.collection.objects.link(target)
        cam_data = bpy.data.cameras.new("Cam")
        cam = bpy.data.objects.new("Cam", cam_data)
        bpy.context.collection.objects.link(cam)
        cam.location = (7, -7, 4.5)
        tc = cam.constraints.new("TRACK_TO")
        tc.target = target
        tc.track_axis = "TRACK_NEGATIVE_Z"
        tc.up_axis = "UP_Y"
        scn.camera = cam
        bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(cam, do_unlink=True)
        bpy.data.objects.remove(target, do_unlink=True)
    except Exception as e:
        print("Capture ignorée :", e)


for name, builder, fbx in (("Satellite", build_satellite, "Satellite.fbx"),
                           ("Station", build_station, "Station.fbx"),
                           ("Asteroide", build_asteroid, "Asteroide.fbx")):
    clear_scene()
    objects = builder()
    export(objects, fbx)
    capture(objects, name + ".png")

print("Terminé ! Fichiers dans :", OUT_DIR)
