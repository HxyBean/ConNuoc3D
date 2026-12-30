"""
Con Nuoc 3D: builds the five ground blocks (h0..h4) and their texture atlas, then exports them for Unity.

Run (Unity may stay open):
    "E:/Blender/blender.exe" -b --factory-startup --python Tools/Blender/make_ground_blocks.py -- <project root>

Writes:
    Assets/Art/Models/GroundBlocks.fbx       5 meshes Ground_h0 .. Ground_h4, pivot at the bottom centre
    Assets/Art/Textures/T_GroundAtlas.png    512 x 512 atlas (tops + sides)
    ArtSource/ground_blocks.blend            the scene, to tweak by hand

Numbers follow BoardStyle.metrics (docs/ART_GUIDE_3D.md): top of height h = BASE + h * STEP.
The side texture is mapped by world height, so the dark strata lines sit exactly at every step
(0.20, 0.45, 0.70, 0.95) on every block: a block's height can be counted on its south face.
"""
import os
import sys

import bmesh
import bpy
import numpy as np

BASE, STEP, LEVELS = 0.2, 0.25, 5
SIDE_SPAN = BASE + (LEVELS - 1) * STEP  # 1.20: the tallest block fills a side cell
ATLAS, CELL, PAD = 512, 128, 4           # 4 x 4 cells of 128 px, 4 px padding against mip bleeding

# Base colours = the project materials M_Ground_h0..h4 (mud, wet sand, dry sand, grass, rock).
COLORS = [(0x3B, 0x2E, 0x22), (0x7A, 0x64, 0x45), (0xC9, 0xAE, 0x73), (0xA6, 0xD8, 0x6A), (0xE0, 0xE0, 0xE0)]
SIDE_DARKEN = 0.72                       # sides darker than tops: the top reads first
RNG = np.random.default_rng(20261112)    # fixed seed: the same atlas every run


# ---------- texture ----------

def value_noise(size, cells, octaves=3):
    """Smooth tileable noise in [0, 1]."""
    total = np.zeros((size, size))
    amplitude, weight = 1.0, 0.0
    for o in range(octaves):
        n = cells * (2 ** o)
        grid = RNG.random((n, n))
        coords = np.arange(size) * n / size
        i0 = np.floor(coords).astype(int) % n
        i1 = (i0 + 1) % n
        f = coords - np.floor(coords)
        f = f * f * (3 - 2 * f)
        rows = grid[i0][:, i0] * (1 - f)[None, :] + grid[i0][:, i1] * f[None, :]
        rows2 = grid[i1][:, i0] * (1 - f)[None, :] + grid[i1][:, i1] * f[None, :]
        layer = rows * (1 - f)[:, None] + rows2 * f[:, None]
        total += layer * amplitude
        weight += amplitude
        amplitude *= 0.5
    return total / weight


def tint(level, shade):
    """RGB float image from a base colour and a shade map around 1.0."""
    base = np.array(COLORS[level]) / 255.0
    return np.clip(shade[..., None] * base[None, None, :], 0, 1)


def top_texture(level, size):
    if level == 0:    # mud: big dark blotches
        shade = 0.8 + 0.4 * value_noise(size, 3)
    elif level == 1:  # wet sand: smooth with darker wet patches
        shade = 0.9 + 0.2 * value_noise(size, 4) - 0.12 * (value_noise(size, 2) > 0.62)
    elif level == 2:  # dry sand: fine grain + soft wind ripples
        y = np.arange(size)[:, None] / size
        shade = 0.92 + 0.12 * value_noise(size, 16, 2) + 0.05 * np.sin((y + 0.05 * value_noise(size, 2)) * 2 * np.pi * 6)
    elif level == 3:  # grass: speckles of light / dark blades
        speck = RNG.random((size, size))
        shade = 0.88 + 0.15 * value_noise(size, 6) + 0.12 * (speck > 0.93) - 0.12 * (speck < 0.06)
    else:             # rock: grey with thin dark cracks
        n = value_noise(size, 5)
        cracks = np.abs(n - 0.5) < 0.018
        shade = 0.9 + 0.15 * value_noise(size, 10, 2) - 0.35 * cracks
    img = tint(level, shade)
    edge = 3                              # a thin darker rim: neighbouring tiles read as separate
    img[:edge, :] *= 0.8
    img[-edge:, :] *= 0.8
    img[:, :edge] *= 0.8
    img[:, -edge:] *= 0.8
    return img


def side_texture(level, size):
    """Earth strata; the v axis is world height 0 .. SIDE_SPAN (bottom row = Y 0)."""
    v = (np.arange(size)[:, None] + 0.5) / size * SIDE_SPAN
    shade = SIDE_DARKEN * (0.9 + 0.2 * value_noise(size, 8, 2)) + 0.03 * np.sin(v * 40)
    shade = np.broadcast_to(shade, (size, size)).copy()
    line = 2.0 / size * SIDE_SPAN         # 2 px thick
    for k in range(LEVELS):               # the top of every lower level: BASE + k * STEP
        y = BASE + k * STEP
        shade[np.abs(v[:, 0] - y) < line, :] *= 0.55
    return tint(level, shade)


def cell_rect(column, row):
    """Pixel box of a cell (row 0 at the bottom of the image, like UVs), padding removed."""
    x0, y0 = column * CELL + PAD, row * CELL + PAD
    return x0, y0, CELL - 2 * PAD


def build_atlas(path):
    atlas = np.zeros((ATLAS, ATLAS, 4))
    atlas[..., 3] = 1.0
    inner = CELL - 2 * PAD
    for level in range(LEVELS):
        for kind, (column, row) in (("top", top_cell(level)), ("side", side_cell(level))):
            img = top_texture(level, inner) if kind == "top" else side_texture(level, inner)
            x0, y0, s = cell_rect(column, row)
            # edge-extend into the padding so mipmaps never pull in a neighbour cell
            padded = np.pad(img, ((PAD, PAD), (PAD, PAD), (0, 0)), mode="edge")
            atlas[y0 - PAD:y0 + s + PAD, x0 - PAD:x0 + s + PAD, :3] = padded
    image = bpy.data.images.new("T_GroundAtlas", ATLAS, ATLAS, alpha=False)
    image.pixels[:] = atlas.reshape(-1)
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    return image


def top_cell(level):   # tops: rows 3 and 2 (upper half of the image)
    return (level % 4, 3 - level // 4)


def side_cell(level):  # sides: rows 1 and 0 (lower half)
    return (level % 4, 1 - level // 4)


def uv_box(column, row):
    x0, y0, s = cell_rect(column, row)
    return x0 / ATLAS, y0 / ATLAS, s / ATLAS


# ---------- meshes ----------

def make_block(level, material):
    top = BASE + level * STEP
    mesh = bpy.data.meshes.new(f"Ground_h{level}")
    bm = bmesh.new()
    corners = [(-0.5, -0.5), (0.5, -0.5), (0.5, 0.5), (-0.5, 0.5)]
    bottom_verts = [bm.verts.new((x, y, 0.0)) for x, y in corners]
    top_verts = [bm.verts.new((x, y, top)) for x, y in corners]
    faces = [bm.faces.new(top_verts)]                                   # top (+Z in Blender = +Y in Unity)
    for i in range(4):                                                  # four sides
        j = (i + 1) % 4
        faces.append(bm.faces.new((bottom_verts[i], bottom_verts[j], top_verts[j], top_verts[i])))
    bm.faces.new(list(reversed(bottom_verts)))                          # bottom (never seen, kept closed)
    bm.normal_update()
    uv = bm.loops.layers.uv.new("UVMap")
    tu, tv, ts = uv_box(*top_cell(level))
    su, sv, ss = uv_box(*side_cell(level))
    for face in bm.faces:
        for loop in face.loops:
            x, y, z = loop.vert.co
            if face is faces[0] or face.normal.z < -0.5:                # top / bottom: plan view
                loop[uv].uv = (tu + (x + 0.5) * ts, tv + (y + 0.5) * ts)
            else:                                                       # side: along the edge × world height
                along = (x + 0.5) if abs(face.normal.y) > 0.5 else (y + 0.5)
                loop[uv].uv = (su + along * ss, sv + (z / SIDE_SPAN) * ss)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(material)
    obj = bpy.data.objects.new(f"Ground_h{level}", mesh)
    obj.location = (level * 1.5, 0, 0)                                  # side by side in the .blend
    bpy.context.collection.objects.link(obj)
    return obj


def make_material(image):
    material = bpy.data.materials.new("M_GroundAtlas")
    material.use_nodes = True
    nodes = material.node_tree.nodes
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = image
    texture.interpolation = "Linear"
    bsdf = nodes.get("Principled BSDF")
    material.node_tree.links.new(texture.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.9
    return material


def export(objects, path):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
        saved = obj.location.copy()
        obj.location = (0, 0, 0)                                        # every block exports at the origin
        obj["saved_x"] = saved.x
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="RELATIVE")
    for obj in objects:
        obj.location.x = obj["saved_x"]


def main():
    root = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.getcwd()
    models = os.path.join(root, "Assets", "Art", "Models")
    textures = os.path.join(root, "Assets", "Art", "Textures")
    source = os.path.join(root, "ArtSource")
    for folder in (models, textures, source):
        os.makedirs(folder, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    image = build_atlas(os.path.join(textures, "T_GroundAtlas.png"))
    material = make_material(image)
    blocks = [make_block(level, material) for level in range(LEVELS)]
    export(blocks, os.path.join(models, "GroundBlocks.fbx"))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(source, "ground_blocks.blend"))
    for obj in blocks:
        top = max(v.co.z for v in obj.data.vertices)
        print(f"[ConNuoc] {obj.name}: top {top:.3f}, {len(obj.data.polygons)} faces")


main()
