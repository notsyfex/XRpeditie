"""
Generates the placeholder models (FBX) and textures (PNG) for the prehistoric forest prototype.

Run from the project root:
    "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python BlenderBron/build_prehistoric_assets.py

Everything is procedural (seeded), so running it again gives the same result.
Output: Assets/AIPrototype/Models/*.fbx and Assets/AIPrototype/Textures/*.png
"""
import os
import math
import random

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector, noise

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MODELS = os.path.join(ROOT, "Assets", "AIPrototype", "Models")
TEXTURES = os.path.join(ROOT, "Assets", "AIPrototype", "Textures")
os.makedirs(MODELS, exist_ok=True)
os.makedirs(TEXTURES, exist_ok=True)

UP = Vector((0, 0, 1))
PI = math.pi


# ----------------------------------------------------------------------------
# Textures
# ----------------------------------------------------------------------------

def value_noise(size, cells_x, cells_y, rng):
    """Tileable smooth value noise in [0, 1]."""
    grid = rng.random((cells_y, cells_x)).astype(np.float32)
    ys = np.arange(size) * cells_y / size
    xs = np.arange(size) * cells_x / size
    y0 = np.floor(ys).astype(int)
    x0 = np.floor(xs).astype(int)
    fy = ys - y0
    fx = xs - x0
    y1 = (y0 + 1) % cells_y
    x1 = (x0 + 1) % cells_x
    fy = fy * fy * (3 - 2 * fy)
    fx = fx * fx * (3 - 2 * fx)
    a = grid[np.ix_(y0, x0)]
    b = grid[np.ix_(y0, x1)]
    c = grid[np.ix_(y1, x0)]
    d = grid[np.ix_(y1, x1)]
    top = a + (b - a) * fx[None, :]
    bottom = c + (d - c) * fx[None, :]
    return top + (bottom - top) * fy[:, None]


def fbm(size, cells_x, cells_y, octaves, rng, gain=0.5):
    total = np.zeros((size, size), np.float32)
    amplitude = 1.0
    weight = 0.0
    for octave in range(octaves):
        cx = min(cells_x * 2 ** octave, size)
        cy = min(cells_y * 2 ** octave, size)
        total += amplitude * value_noise(size, cx, cy, rng)
        weight += amplitude
        amplitude *= gain
    return total / weight


def smoothstep(edge0, edge1, x):
    t = np.clip((x - edge0) / (edge1 - edge0), 0, 1)
    return t * t * (3 - 2 * t)


def mix(color_a, color_b, t):
    a = np.array(color_a, np.float32)
    b = np.array(color_b, np.float32)
    return a[None, None, :] + (b - a)[None, None, :] * t[..., None]


def normal_from_height(height, strength):
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.dstack([-dx, -dy, np.ones_like(height)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5


def save_png(name, rgb, non_color=False):
    h, w, _ = rgb.shape
    image = bpy.data.images.new(name, w, h, alpha=False)
    if non_color:
        image.colorspace_settings.name = "Non-Color"
    pixels = np.dstack([np.clip(rgb, 0, 1), np.ones((h, w), np.float32)]).astype(np.float32)
    image.pixels.foreach_set(pixels.ravel())
    image.filepath_raw = os.path.join(TEXTURES, name + ".png")
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def build_textures():
    rng = np.random.default_rng(7)

    # Bark (araucaria trunks, logs): vertical fibres + lichen
    s = 512
    fibres = 0.65 * fbm(s, 40, 3, 4, rng) + 0.35 * fbm(s, 8, 8, 4, rng)
    color = mix((0.09, 0.065, 0.045), (0.36, 0.28, 0.20), fibres ** 1.3)
    lichen = smoothstep(0.58, 0.68, fbm(s, 5, 5, 4, rng))
    color = color * (1 - 0.55 * lichen[..., None]) + mix((0.36, 0.40, 0.27), (0.48, 0.52, 0.38), fbm(s, 64, 64, 2, rng)) * 0.55 * lichen[..., None]
    save_png("T_Bark", color)
    save_png("T_Bark_N", normal_from_height(fibres, 7.0), True)

    # Tree fern trunk: dark, hairy, diamond leaf scars
    hair = fbm(s, 64, 64, 3, rng)
    u, v = np.meshgrid(np.linspace(0, 1, s, endpoint=False), np.linspace(0, 1, s, endpoint=False))
    d = np.abs(((u * 6 + v * 3) % 1) - 0.5) + np.abs(((u * 6 - v * 3) % 1) - 0.5)
    scars = smoothstep(0.32, 0.18, d)
    color = mix((0.07, 0.05, 0.035), (0.25, 0.17, 0.10), hair) * (1 - 0.45 * scars[..., None])
    save_png("T_FernTrunk", color)
    save_png("T_FernTrunk_N", normal_from_height(hair * 0.6 - scars * 0.5, 6.0), True)

    # Leaflets: u = across the leaflet, v = along it
    def leaflet(name, dark, light, rib, seed):
        r = np.random.default_rng(seed)
        size = 256
        uu, vv = np.meshgrid(np.linspace(0, 1, size), np.linspace(0, 1, size))
        base = mix(dark, light, fbm(size, 4, 8, 4, r))
        midrib = np.exp(-((uu - 0.5) / 0.035) ** 2)
        base = base * (1 - 0.6 * midrib[..., None]) + np.array(rib)[None, None, :] * 0.6 * midrib[..., None]
        veins = 0.5 + 0.5 * np.sin((vv * 26 - np.abs(uu - 0.5) * 18) * 2 * PI)
        base *= (0.94 + 0.06 * veins)[..., None]
        edge = np.abs(uu - 0.5) * 2
        base *= (1 - 0.3 * edge ** 3)[..., None]
        base = base * (1 - 0.25 * vv[..., None]) + np.array((0.5, 0.5, 0.15))[None, None, :] * 0.25 * vv[..., None] * 0.6
        save_png(name, base)

    leaflet("T_Frond", (0.10, 0.26, 0.05), (0.22, 0.42, 0.09), (0.45, 0.52, 0.20), 11)
    leaflet("T_FrondDead", (0.26, 0.15, 0.06), (0.46, 0.31, 0.13), (0.55, 0.42, 0.22), 12)
    leaflet("T_CycadLeaf", (0.05, 0.17, 0.05), (0.12, 0.28, 0.08), (0.30, 0.38, 0.14), 13)
    leaflet("T_Leaf", (0.08, 0.24, 0.06), (0.18, 0.40, 0.10), (0.35, 0.48, 0.18), 14)

    # Horsetail: one UV unit in v = one segment between nodes
    size = 256
    uu, vv = np.meshgrid(np.linspace(0, 1, size, endpoint=False), np.linspace(0, 1, size, endpoint=False))
    ridges = 0.82 + 0.18 * np.sin(uu * 2 * PI * 10) ** 2
    color = mix((0.24, 0.34, 0.11), (0.38, 0.47, 0.18), fbm(size, 4, 16, 3, rng)) * ridges[..., None]
    node = vv < 0.05
    pale = (vv >= 0.05) & (vv < 0.09)
    color[node] = (0.07, 0.06, 0.04)
    color[pale] = (0.62, 0.62, 0.48)
    save_png("T_Horsetail", color)

    # Needles (araucaria foliage)
    s = 512
    n = 0.5 * fbm(s, 64, 64, 3, rng) + 0.5 * fbm(s, 16, 16, 3, rng)
    save_png("T_Needles", mix((0.03, 0.10, 0.05), (0.14, 0.26, 0.10), n))
    save_png("T_Needles_N", normal_from_height(n, 4.0), True)

    # Rock
    base = fbm(s, 6, 6, 5, rng)
    ridge = 1 - np.abs(2 * fbm(s, 10, 10, 4, rng) - 1)
    cracks = smoothstep(0.90, 0.97, ridge)
    color = mix((0.20, 0.19, 0.17), (0.50, 0.47, 0.42), base) * (1 - 0.6 * cracks[..., None])
    color *= (0.9 + 0.1 * fbm(s, 128, 128, 1, rng))[..., None]
    save_png("T_Rock", color)
    save_png("T_Rock_N", normal_from_height(base - cracks * 0.3, 6.0), True)

    # Moss
    clumps = fbm(s, 24, 24, 4, rng)
    color = mix((0.08, 0.17, 0.03), (0.30, 0.42, 0.10), clumps)
    save_png("T_Moss", color)
    save_png("T_Moss_N", normal_from_height(clumps, 5.0), True)

    # Ground: mossy forest floor with leaf litter
    s = 1024
    litter_mask = smoothstep(0.45, 0.62, fbm(s, 6, 6, 4, rng))
    moss = mix((0.09, 0.16, 0.04), (0.25, 0.34, 0.09), fbm(s, 48, 48, 4, rng))
    litter_n = fbm(s, 96, 96, 3, rng)
    litter = mix((0.18, 0.11, 0.05), (0.42, 0.30, 0.15), litter_n)
    color = moss * (1 - litter_mask[..., None]) + litter * litter_mask[..., None]
    save_png("T_GroundMoss", color)
    save_png("T_GroundMoss_N", normal_from_height(litter_n * 0.5 + litter_mask * 0.3, 5.0), True)

    # Ground: dirt with pebbles
    soil = fbm(s, 12, 12, 5, rng)
    pebbles = smoothstep(0.80, 0.86, fbm(s, 160, 160, 1, rng))
    color = mix((0.17, 0.12, 0.08), (0.34, 0.26, 0.17), soil)
    color = color * (1 - pebbles[..., None]) + mix((0.35, 0.33, 0.30), (0.52, 0.50, 0.46), soil) * pebbles[..., None]
    save_png("T_GroundDirt", color)
    save_png("T_GroundDirt_N", normal_from_height(soil * 0.6 + pebbles * 0.5, 5.0), True)

    # Meat with fat marbling
    s = 256
    marble = np.abs(fbm(s, 6, 6, 4, rng) - 0.5)
    fat = smoothstep(0.035, 0.0, marble)
    color = mix((0.38, 0.04, 0.04), (0.62, 0.13, 0.10), fbm(s, 16, 16, 3, rng))
    color = color * (1 - fat[..., None]) + np.array((0.88, 0.74, 0.66))[None, None, :] * fat[..., None]
    save_png("T_Meat", color)

    # Bone
    save_png("T_Bone", mix((0.70, 0.64, 0.52), (0.90, 0.86, 0.74), fbm(s, 8, 8, 3, rng)))

    # Distant mountains
    s = 512
    m = fbm(s, 8, 8, 5, rng)
    save_png("T_Mountain", mix((0.13, 0.12, 0.12), (0.32, 0.29, 0.26), m))


def save_png_rgba(name, rgb, alpha):
    h, w, _ = rgb.shape
    image = bpy.data.images.new(name, w, h, alpha=True)
    pixels = np.dstack([np.clip(rgb, 0, 1), np.clip(alpha, 0, 1)]).astype(np.float32)
    image.pixels.foreach_set(pixels.ravel())
    image.filepath_raw = os.path.join(TEXTURES, name + ".png")
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def leaf_cutout(name, size, base, tip, width, dark, light, rng, slits=0, holes=0, cordate=0.0, stalk=0.0):
    """Leaf with alpha, drawn in leaf space: s runs from base (0) to tip (1), t across."""
    uu, vv = np.meshgrid((np.arange(size) + 0.5) / size, (np.arange(size) + 0.5) / size)
    base = np.array(base)
    axis = np.array(tip) - base
    length = np.linalg.norm(axis)
    axis = axis / length
    normal = np.array((-axis[1], axis[0]))
    rel_u = uu - base[0]
    rel_v = vv - base[1]
    s = (rel_u * axis[0] + rel_v * axis[1]) / length
    t = (rel_u * normal[0] + rel_v * normal[1]) / width
    sc = np.clip(s, 0, 1)
    half = np.sin(PI * np.clip(sc * 0.93 + 0.07, 0, 1)) ** 0.7 * (1 - 0.4 * sc ** 1.5)
    # Heart-shaped base: lobes reach back past the stalk
    lobe = cordate * np.clip(1 - np.abs(np.abs(t) - 0.55) / 0.45, 0, 1)
    inside = (s > -lobe * 0.25) & (s < 1) & (np.abs(t) < np.maximum(half, 0.0) + lobe * 0.35)
    alpha = inside.astype(np.float32)
    at = np.abs(t)
    if slits:
        phase = (s * slits + at * 0.9) % 1.0
        cut = (np.abs(phase - 0.5) < 0.06) & (at > 0.42 * np.maximum(half, 0.05)) & (s > 0.08) & (s < 0.92)
        alpha[cut] = 0
    if holes:
        phase = (s * holes + 0.5) % 1.0
        hole = (((phase - 0.5) / 0.11) ** 2 + ((at - 0.24 * np.maximum(half, 0.05)) / 0.06) ** 2 < 1) & (s > 0.12) & (s < 0.85)
        alpha[hole] = 0
    if stalk:
        stalk_mask = (s < 0) & (s > -stalk) & (np.abs(t) < 0.04)
        alpha[stalk_mask] = 1
    color = mix(dark, light, fbm(size, 8, 8, 4, rng))
    midrib = np.exp(-(t / 0.035) ** 2)
    color = color * (1 - 0.5 * midrib[..., None]) + np.array((0.55, 0.62, 0.3))[None, None, :] * 0.5 * midrib[..., None]
    veins = 0.5 + 0.5 * np.cos((s * 14 - at * 3) * 2 * PI)
    color *= (0.9 + 0.1 * veins)[..., None]
    color *= (1 - 0.25 * np.clip(at / np.maximum(half, 0.05), 0, 1) ** 4)[..., None]
    save_png_rgba(name, color, alpha)


def build_team_leaf_textures():
    """Stand-ins for the artist's leaf textures (blaadje, monstera, hydra), matching their UV layout."""
    rng = np.random.default_rng(21)
    size = 512
    # blaadje: the leaves are already leaf-shaped meshes, so this only needs colour and midribs
    uu, vv = np.meshgrid((np.arange(size) + 0.5) / size, (np.arange(size) + 0.5) / size)
    color = mix((0.08, 0.26, 0.05), (0.2, 0.42, 0.09), fbm(size, 8, 8, 4, rng))
    for center in (0.112, 0.31, 0.512):
        rib = np.exp(-((uu - center) / 0.006) ** 2) * (vv > 0.45)
        color = color * (1 - 0.5 * rib[..., None]) + np.array((0.5, 0.58, 0.25))[None, None, :] * 0.5 * rib[..., None]
        side = 0.5 + 0.5 * np.cos(((vv * 30) - np.abs(uu - center) * 40) * 2 * PI)
        color *= np.where((np.abs(uu - center) < 0.09)[..., None], (0.92 + 0.08 * side)[..., None], 1)
    stem = (np.abs(uu - 0.655) < 0.03) & (vv < 0.65)
    color[stem] = (0.22, 0.3, 0.1)
    save_png("T_Blaadje", color)
    leaf_cutout("T_MonsteraHoles", size, (0.53, 0.89), (0.53, 0.14), 0.36, (0.03, 0.16, 0.04), (0.1, 0.3, 0.08), rng,
                slits=7, holes=6, cordate=0.0)
    leaf_cutout("T_MonsteraRegular", size, (0.5, 0.98), (0.5, 0.03), 0.46, (0.04, 0.18, 0.05), (0.12, 0.33, 0.09), rng,
                cordate=0.0)
    leaf_cutout("T_Hydra", size, (0.5, 0.28), (0.5, 0.97), 0.42, (0.06, 0.22, 0.05), (0.16, 0.38, 0.08), rng, stalk=0.2)
    leaf_cutout("T_HydraBright", size, (0.5, 0.28), (0.5, 0.97), 0.42, (0.16, 0.36, 0.07), (0.32, 0.52, 0.12), rng, stalk=0.2)


# ----------------------------------------------------------------------------
# Mesh building
# ----------------------------------------------------------------------------

def get_material(name):
    material = bpy.data.materials.get(name)
    if material is None:
        material = bpy.data.materials.new(name)
    return material


class MeshBuilder:
    def __init__(self):
        self.verts = []
        self.faces = []
        self.materials = []

    def material(self, name):
        if name not in self.materials:
            self.materials.append(name)
        return self.materials.index(name)

    def vert(self, co):
        self.verts.append(Vector(co))
        return len(self.verts) - 1

    def face(self, indices, uvs, material, smooth=True):
        self.faces.append((indices, uvs, self.material(material), smooth))

    def build(self, name, origin=(0, 0, 0)):
        origin = Vector(origin)
        mesh = bpy.data.meshes.new(name)
        bm = bmesh.new()
        bverts = [bm.verts.new(co - origin) for co in self.verts]
        uv_layer = bm.loops.layers.uv.new("UVMap")
        for indices, uvs, material_index, smooth in self.faces:
            try:
                f = bm.faces.new([bverts[i] for i in indices])
            except ValueError:
                continue
            f.material_index = material_index
            f.smooth = smooth
            for loop, uv in zip(f.loops, uvs):
                loop[uv_layer].uv = uv
        bm.normal_update()
        bm.to_mesh(mesh)
        bm.free()
        for material_name in self.materials:
            mesh.materials.append(get_material(material_name))
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj.location = origin
        return obj


def triplanar_uv(points, scale):
    n = (points[1] - points[0]).cross(points[2] - points[0])
    ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
    if az >= ax and az >= ay:
        return [(p.x * scale, p.y * scale) for p in points]
    if ax >= ay:
        return [(p.y * scale, p.z * scale) for p in points]
    return [(p.x * scale, p.z * scale) for p in points]


def tube(mb, pts, radii, sides, material, u_repeat=1.0, v_scale=1.0, cap_end=True,
         noise_amp=0.0, seed=0.0, material_select=None, v_offset=0.0):
    """Tube along a polyline, with parallel-transport frames."""
    count = len(pts)
    tangents = []
    for i in range(count):
        a = pts[max(i - 1, 0)]
        b = pts[min(i + 1, count - 1)]
        tangents.append((b - a).normalized())
    reference = UP if abs(tangents[0].z) < 0.9 else Vector((1, 0, 0))
    normal = tangents[0].cross(reference).normalized()
    rings = []
    distance = v_offset
    for i, p in enumerate(pts):
        t = tangents[i]
        normal = (normal - t * normal.dot(t)).normalized()
        binormal = t.cross(normal)
        if i > 0:
            distance += (pts[i] - pts[i - 1]).length
        ring = []
        for k in range(sides + 1):
            angle = 2 * PI * (k % sides) / sides
            direction = normal * math.cos(angle) + binormal * math.sin(angle)
            r = radii[i]
            if noise_amp:
                r *= 1 + noise_amp * noise.noise(p * 1.7 + direction * 0.9 + Vector((seed, seed * 0.37, 0)))
            ring.append((mb.vert(p + direction * r), (k / sides * u_repeat, distance * v_scale)))
        rings.append(ring)
    for i in range(count - 1):
        for k in range(sides):
            a, b = rings[i][k], rings[i][k + 1]
            c, d = rings[i + 1][k + 1], rings[i + 1][k]
            mat = material
            if material_select:
                corners = [mb.verts[x[0]] for x in (a, b, c, d)]
                center = sum(corners, Vector()) / 4
                face_normal = (corners[1] - corners[0]).cross(corners[3] - corners[0]).normalized()
                mat = material_select(center, face_normal)
            mb.face([a[0], b[0], c[0], d[0]], [a[1], b[1], c[1], d[1]], mat)
    if cap_end:
        tip = mb.vert(pts[-1] + tangents[-1] * radii[-1] * 0.4)
        last = rings[-1]
        for k in range(sides):
            mb.face([last[k][0], last[k + 1][0], tip], [last[k][1], last[k + 1][1], (0.5, last[k][1][1] + 0.1)], material)


def leaf(mb, base, direction, width_dir, length, width, material, bend=None,
         stations=(0.0, 0.3, 0.65, 1.0), profile=(0.25, 1.0, 0.8, 0.0)):
    """Flat leaflet; UV u runs across, v runs along."""
    if (-width_dir).cross(direction).z < 0:
        width_dir = -width_dir
    previous = None
    for t, w in zip(stations, profile):
        p = base + direction * (length * t)
        if bend is not None:
            p = p + bend * (length * t * t)
        half = width * w * 0.5
        if half <= 1e-5:
            current = ("tip", mb.vert(p), t)
        else:
            current = ("pair", mb.vert(p + width_dir * half), mb.vert(p - width_dir * half), t)
        if previous:
            left, right, t0 = previous[1], previous[2], previous[3]
            if current[0] == "tip":
                mb.face([left, right, current[1]], [(0, t0), (1, t0), (0.5, t)], material)
            else:
                mb.face([left, right, current[2], current[1]], [(0, t0), (1, t0), (1, t), (0, t)], material)
        previous = current


def frond(mb, origin, azimuth, pitch0, droop, length, pairs, pinna_length, pinna_width,
          material, rachis_radius=0.018, sweep=0.55, pinna_droop=0.25, segments=20):
    horizontal = Vector((math.cos(azimuth), math.sin(azimuth), 0))
    side = Vector((-math.sin(azimuth), math.cos(azimuth), 0))
    pts = [origin.copy()]
    p = origin.copy()
    for i in range(1, segments + 1):
        t = i / segments
        pitch = pitch0 - (pitch0 + droop) * t ** 1.3
        p = p + (horizontal * math.cos(pitch) + UP * math.sin(pitch)) * (length / segments)
        pts.append(p.copy())
    tube(mb, pts, [rachis_radius * (1 - 0.8 * i / segments) for i in range(segments + 1)], 4, material, cap_end=False)
    for j in range(pairs):
        t = 0.1 + 0.88 * j / max(pairs - 1, 1)
        x = t * segments
        i0 = min(int(x), segments - 1)
        f = x - i0
        p = pts[i0].lerp(pts[i0 + 1], f)
        tangent = (pts[i0 + 1] - pts[i0]).normalized()
        envelope = max(math.sin(PI * t) ** 0.8 * (1 - 0.3 * t), 0.18)
        plane_normal = tangent.cross(side).normalized()
        if plane_normal.z < 0:
            plane_normal = -plane_normal
        for sign in (1, -1):
            d = (side * sign * math.cos(sweep) + tangent * math.sin(sweep)).normalized()
            d = (d - plane_normal * pinna_droop).normalized()
            w = d.cross(plane_normal).normalized()
            leaf(mb, p, d, w, pinna_length * envelope, pinna_width * (0.6 + 0.4 * envelope), material,
                 bend=-plane_normal * 0.12)


def ellipsoid(mb, center, radii, material, rotation=None, segments=16, rings=10,
              noise_amp=0.0, seed=0.0, uv_scale=2.0):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segments, v_segments=rings, radius=1.0)
    bm.verts.ensure_lookup_table()
    bm.verts.index_update()
    rot = rotation or Matrix.Identity(3)
    index = {}
    for v in bm.verts:
        p = Vector((v.co.x * radii[0], v.co.y * radii[1], v.co.z * radii[2]))
        if noise_amp:
            p *= 1 + noise_amp * noise.noise(v.co * 2.0 + Vector((seed, seed * 0.3, 0)))
        index[v.index] = mb.vert(Vector(center) + rot @ p)
    for f in bm.faces:
        ids = [index[v.index] for v in f.verts]
        mb.face(ids, triplanar_uv([mb.verts[i] for i in ids], uv_scale), material)
    bm.free()


def rotation_euler(x=0.0, y=0.0, z=0.0):
    return (Matrix.Rotation(z, 3, "Z") @ Matrix.Rotation(y, 3, "Y") @ Matrix.Rotation(x, 3, "X"))


# ----------------------------------------------------------------------------
# Assets
# ----------------------------------------------------------------------------

def tree_fern(seed):
    rng = random.Random(seed)
    mb = MeshBuilder()
    height = rng.uniform(3.0, 4.6)
    lean = Vector((rng.uniform(-0.25, 0.25), rng.uniform(-0.25, 0.25), 0))
    pts = [Vector((0, 0, -0.2))]
    for i in range(1, 13):
        t = i / 12
        pts.append(lean * (t * t) + UP * (height * t - 0.2 * (1 - t)))
    radii = [0.22 - 0.08 * (i / 12) for i in range(13)]
    tube(mb, pts, radii, 10, "M_FernTrunk", u_repeat=1, v_scale=0.6, noise_amp=0.12, seed=seed)
    top = pts[-1]
    ellipsoid(mb, top + UP * 0.08, (0.2, 0.2, 0.16), "M_FernTrunk", noise_amp=0.2, seed=seed)
    count = rng.randint(12, 16)
    for k in range(count):
        azimuth = 2 * PI * k / count + rng.uniform(-0.15, 0.15)
        frond(mb, top + UP * 0.1, azimuth, math.radians(rng.uniform(45, 70)), math.radians(rng.uniform(55, 85)),
              rng.uniform(2.2, 3.0), 26, 0.42, 0.07, "M_Frond")
    return [mb.build(f"TreeFern_{seed}")]


def cycad(seed):
    rng = random.Random(seed)
    mb = MeshBuilder()
    height = rng.uniform(0.6, 1.3)
    pts = [Vector((0, 0, -0.1 + height * i / 6)) for i in range(7)]
    radii = [0.34 - 0.08 * (i / 6) for i in range(7)]
    tube(mb, pts, radii, 12, "M_FernTrunk", v_scale=1.2, noise_amp=0.08, seed=seed)
    top = pts[-1]
    ellipsoid(mb, top + UP * 0.12, (0.12, 0.12, 0.22), "M_Cone", noise_amp=0.1, seed=seed)
    count = rng.randint(14, 18)
    for ring in range(2):
        for k in range(count):
            azimuth = 2 * PI * (k + 0.5 * ring) / count + rng.uniform(-0.1, 0.1)
            frond(mb, top, azimuth, math.radians(rng.uniform(50, 65) - ring * 20), math.radians(rng.uniform(10, 30)),
                  rng.uniform(1.2, 1.7) * (1 - 0.15 * ring), 22, 0.26, 0.025, "M_CycadLeaf",
                  rachis_radius=0.02, sweep=0.75, pinna_droop=0.1)
    return [mb.build(f"Cycad_{seed}")]


def ground_fern(seed):
    rng = random.Random(seed)
    mb = MeshBuilder()
    count = rng.randint(7, 11)
    for k in range(count):
        azimuth = 2 * PI * k / count + rng.uniform(-0.25, 0.25)
        frond(mb, Vector((0, 0, 0)), azimuth, math.radians(rng.uniform(55, 75)), math.radians(rng.uniform(50, 80)),
              rng.uniform(0.8, 1.3), 18, 0.2, 0.045, "M_Frond", rachis_radius=0.01, segments=14)
    return [mb.build(f"GroundFern_{seed}")]


def horsetail(seed):
    rng = random.Random(seed)
    mb = MeshBuilder()
    segment = 0.22
    for s in range(rng.randint(7, 12)):
        base = Vector((rng.uniform(-0.6, 0.6), rng.uniform(-0.6, 0.6), -0.05))
        height = rng.uniform(1.4, 3.2)
        lean = Vector((rng.uniform(-0.15, 0.15), rng.uniform(-0.15, 0.15), 0))
        nodes = int(height / segment)
        pts = [base + lean * ((i / nodes) ** 2) * height + UP * (i * segment) for i in range(nodes + 1)]
        radius = rng.uniform(0.025, 0.045)
        tube(mb, pts, [radius * (1 - 0.4 * i / nodes) for i in range(nodes + 1)], 6, "M_Horsetail",
             v_scale=1 / segment, cap_end=False)
        ellipsoid(mb, pts[-1] + UP * 0.05, (radius * 1.2, radius * 1.2, 0.07), "M_Cone", segments=8, rings=6)
        for i in range(2, nodes - 1):
            p = pts[i]
            length = 0.28 * (1 - 0.7 * i / nodes)
            for k in range(9):
                azimuth = 2 * PI * k / 9 + i * 0.3
                d = Vector((math.cos(azimuth), math.sin(azimuth), -0.35)).normalized()
                w = d.cross(UP).normalized()
                leaf(mb, p, d, w, length, 0.012, "M_Horsetail", bend=Vector((0, 0, -0.3)),
                     stations=(0.0, 1.0), profile=(1.0, 0.0))
    return [mb.build(f"Horsetail_{seed}")]


def araucaria(seed, background=False):
    rng = random.Random(seed)
    mb = MeshBuilder()
    height = rng.uniform(14, 18) if background else rng.uniform(19, 25)
    sides = 6 if background else 12
    pts = [Vector((rng.uniform(-0.2, 0.2) * (i / 10) ** 2, rng.uniform(-0.2, 0.2) * (i / 10) ** 2, -0.3 + height * i / 10))
           for i in range(11)]
    radii = [0.5 - 0.38 * (i / 10) for i in range(11)]
    if background:
        radii = [r * 0.8 for r in radii]
    tube(mb, pts, radii, sides, "M_Bark", v_scale=0.25, noise_amp=0.06, seed=seed)

    def needles(center, normal):
        return "M_Needles"

    whorls = 5 if background else 8
    per_whorl = 4 if background else 5
    for w in range(whorls):
        t = w / max(whorls - 1, 1)
        h = height * (0.62 + 0.34 * t)
        trunk_point = Vector((0, 0, h))
        branch_length = (4.2 - 3.0 * t) * rng.uniform(0.85, 1.1)
        for b in range(per_whorl):
            azimuth = 2 * PI * b / per_whorl + w * 0.7 + rng.uniform(-0.2, 0.2)
            out = Vector((math.cos(azimuth), math.sin(azimuth), 0))
            branch = []
            for i in range(8):
                s = i / 7
                branch.append(trunk_point + out * (branch_length * s) + UP * (-0.3 * s + 1.1 * s ** 3))
            tube(mb, branch, [0.09 * (1 - 0.6 * i / 7) for i in range(8)], 5, "M_Bark", cap_end=False)
            foliage = branch[2:]
            tube(mb, foliage, [0.3 * (1 - 0.35 * i / len(foliage)) for i in range(len(foliage))],
                 5 if background else 7, "M_Needles", v_scale=0.8, noise_amp=0.3, seed=seed + w * 7 + b,
                 material_select=needles)
    ellipsoid(mb, Vector((0, 0, height)), (0.55, 0.55, 0.9), "M_Needles", noise_amp=0.3, seed=seed,
              segments=8 if background else 12, rings=6 if background else 8)
    name = f"BgTree_{seed}" if background else f"Araucaria_{seed}"
    return [mb.build(name)]


def rock(seed):
    rng = random.Random(seed)
    mb = MeshBuilder()
    bm = bmesh.new()
    try:
        bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1.0)
    except TypeError:
        bmesh.ops.create_icosphere(bm, subdivisions=4, diameter=1.0)
    bm.verts.ensure_lookup_table()
    bm.verts.index_update()
    scale = Vector((rng.uniform(0.8, 1.6), rng.uniform(0.7, 1.3), rng.uniform(0.5, 0.9)))
    offset = Vector((seed * 3.1, seed * 1.7, seed * 0.9))
    index = {}
    for v in bm.verts:
        p = v.co.copy()
        p *= 1 + 0.32 * noise.fractal(p * 1.2 + offset, 0.8, 2.0, 4)
        p = Vector((p.x * scale.x, p.y * scale.y, p.z * scale.z))
        floor = -0.15 * scale.z
        if p.z < floor:
            p.z = floor + (p.z - floor) * 0.2
        p.z += 0.08 * scale.z
        index[v.index] = mb.vert(p)
    for f in bm.faces:
        ids = [index[v.index] for v in f.verts]
        pts = [mb.verts[i] for i in ids]
        n = (pts[1] - pts[0]).cross(pts[2] - pts[0]).normalized()
        center = sum(pts, Vector()) / len(pts)
        moss = n.z > 0.5 and center.z > 0.2 * scale.z + 0.15 * noise.noise(center * 2 + offset)
        mb.face(ids, triplanar_uv(pts, 0.6), "M_Moss" if moss else "M_Rock")
    bm.free()
    return [mb.build(f"Rock_{seed}")]


def fallen_log(seed):
    rng = random.Random(seed)
    mb = MeshBuilder()
    length = rng.uniform(6, 8)
    pts = [Vector((-length / 2 + length * i / 24, 0.25 * math.sin(i * 0.4 + seed), 0.32)) for i in range(25)]
    radii = [0.42 * (1 - 0.25 * i / 24) for i in range(25)]

    def moss(center, normal):
        return "M_Moss" if normal.z > 0.55 + 0.2 * noise.noise(center * 1.5) else "M_Bark"

    tube(mb, pts, radii, 14, "M_Bark", u_repeat=2, v_scale=0.4, noise_amp=0.12, seed=seed, material_select=moss)
    for k in range(3):
        start = pts[rng.randint(5, 19)]
        d = Vector((rng.uniform(-0.3, 0.3), rng.choice((-1, 1)), rng.uniform(0.2, 0.8))).normalized()
        tube(mb, [start, start + d * 0.6, start + d * 1.0], [0.1, 0.07, 0.04], 6, "M_Bark")
    return [mb.build(f"Log_{seed}")]


def volcano():
    mb = MeshBuilder()
    radius, height, rings, segments = 520.0, 300.0, 48, 96
    grid = []
    for r_i in range(rings + 1):
        r = r_i / rings
        row = []
        for s in range(segments + 1):
            a = 2 * PI * (s % segments) / segments
            x, y = math.cos(a) * r * radius, math.sin(a) * r * radius
            crater = 0.1
            if r < crater:
                h = height * (1 - crater) ** 1.7 - (crater - r) * 400
            else:
                h = height * (1 - r) ** 1.7
            gully = noise.noise(Vector((math.cos(a) * 6, math.sin(a) * 6, r * 3)))
            h += gully * 30 * r * (1 - r) * 4 + noise.fractal(Vector((x, y, 0)) * 0.01, 0.8, 2.0, 4) * 18 * r
            row.append(mb.vert((x, y, h - 20)))
        grid.append(row)
    for r_i in range(rings):
        for s in range(segments):
            ids = [grid[r_i][s], grid[r_i + 1][s], grid[r_i + 1][s + 1], grid[r_i][s + 1]]
            pts = [mb.verts[i] for i in ids]
            mb.face(ids, [(p.x / 60, p.y / 60) for p in pts], "M_Mountain")
    return [mb.build("Volcano")]


def mountain_range():
    mb = MeshBuilder()
    width, columns, rows = 5000.0, 160, 6
    grid = []
    for r in range(rows + 1):
        depth = r / rows
        row = []
        for c in range(columns + 1):
            x = -width / 2 + width * c / columns
            peak = noise.fractal(Vector((x * 0.0012, depth * 0.6, 3.3)), 0.7, 2.0, 5)
            h = (180 + 220 * peak) * math.sin(PI * depth) ** 0.7 - 30
            row.append(mb.vert((x, depth * 900, h)))
        grid.append(row)
    for r in range(rows):
        for c in range(columns):
            ids = [grid[r][c], grid[r][c + 1], grid[r + 1][c + 1], grid[r + 1][c]]
            pts = [mb.verts[i] for i in ids]
            mb.face(ids, [(p.x / 80, p.z / 80) for p in pts], "M_Mountain")
    return [mb.build("MountainRange")]


def meat():
    mb = MeshBuilder()
    ellipsoid(mb, (0, 0, 0.09), (0.12, 0.15, 0.085), "M_Meat", noise_amp=0.18, seed=4, uv_scale=4)
    tube(mb, [Vector((0, 0.1, 0.09)), Vector((0, 0.22, 0.095)), Vector((0, 0.31, 0.1))], [0.026, 0.022, 0.024], 8,
         "M_Bone", cap_end=False)
    ellipsoid(mb, (0.018, 0.33, 0.1), (0.032, 0.032, 0.032), "M_Bone", segments=8, rings=6)
    ellipsoid(mb, (-0.018, 0.33, 0.1), (0.032, 0.032, 0.032), "M_Bone", segments=8, rings=6)
    return [mb.build("Meat", origin=(0, 0.06, 0.09))]


def creature():
    """The night animal. Faces -Y in Blender. Built from parts so Unity can animate them."""
    # All parts are exported unparented at their joint position (the FBX axis conversion does not
    # handle nested children well); Unity puts them back under Body.
    objects = []

    body_origin = Vector((0, 0, 0.8))
    mb = MeshBuilder()
    ellipsoid(mb, (0, 0.0, 0.80), (0.21, 0.58, 0.24), "M_Silhouette", noise_amp=0.05)
    ellipsoid(mb, (0, -0.36, 0.84), (0.2, 0.3, 0.28), "M_Silhouette", noise_amp=0.05, seed=2)
    ellipsoid(mb, (0, 0.38, 0.83), (0.19, 0.27, 0.24), "M_Silhouette", noise_amp=0.05, seed=3)
    # Crest of fur along the back makes the outline less like a plain dog
    for i in range(9):
        y = -0.45 + i * 0.11
        ellipsoid(mb, (0, y, 1.04 + 0.03 * math.sin(i)), (0.03, 0.06, 0.08), "M_Silhouette",
                  rotation=rotation_euler(x=0.5), segments=6, rings=4)
    body = mb.build("Body", origin=body_origin)
    objects.append(body)

    def child(name, builder, joint):
        obj = builder.build(name, origin=joint)
        objects.append(obj)
        return obj

    # Head with neck, long snout, big ears (pivot at the neck)
    neck_joint = Vector((0, -0.55, 0.9))
    mb = MeshBuilder()
    tube(mb, [neck_joint, Vector((0, -0.7, 0.99)), Vector((0, -0.84, 1.05))], [0.15, 0.12, 0.11], 10, "M_Silhouette",
         cap_end=False)
    ellipsoid(mb, (0, -0.88, 1.07), (0.12, 0.16, 0.12), "M_Silhouette")
    ellipsoid(mb, (0, -1.07, 1.01), (0.065, 0.15, 0.06), "M_Silhouette", rotation=rotation_euler(x=0.25))
    for side in (1, -1):
        ellipsoid(mb, (side * 0.085, -0.84, 1.22), (0.025, 0.065, 0.12), "M_Silhouette",
                  rotation=rotation_euler(y=side * 0.35, x=-0.2), segments=10, rings=6)
    child("Head", mb, neck_joint)
    for side, name in ((1, "EyeL"), (-1, "EyeR")):
        eye_pos = Vector((side * 0.075, -0.985, 1.1))
        mb = MeshBuilder()
        ellipsoid(mb, eye_pos, (0.022, 0.018, 0.02), "M_Eyeshine", segments=8, rings=6)
        objects.append(mb.build(name, origin=eye_pos))
    mouth = bpy.data.objects.new("Mouth", None)
    bpy.context.scene.collection.objects.link(mouth)
    mouth.location = Vector((0, -1.2, 0.96))
    objects.append(mouth)

    # Long bushy tail
    tail_joint = Vector((0, 0.6, 0.86))
    mb = MeshBuilder()
    tail_pts = [tail_joint + Vector(o) for o in ((0, 0, 0), (0, 0.22, -0.02), (0, 0.45, -0.12), (0, 0.66, -0.28),
                                                 (0, 0.82, -0.45), (0, 0.92, -0.58))]
    tube(mb, tail_pts, [0.08, 0.11, 0.11, 0.09, 0.06, 0.03], 9, "M_Silhouette", noise_amp=0.25, seed=5)
    child("Tail", mb, tail_joint)

    # Legs (pivot at the hip / shoulder)
    legs = {
        "LegFL": (Vector((0.13, -0.42, 0.72)), [(0, 0, 0), (0, -0.02, -0.34), (0, 0.01, -0.62), (0, -0.03, -0.70)]),
        "LegFR": (Vector((-0.13, -0.42, 0.72)), [(0, 0, 0), (0, -0.02, -0.34), (0, 0.01, -0.62), (0, -0.03, -0.70)]),
        "LegBL": (Vector((0.13, 0.42, 0.74)), [(0, 0, 0), (0, -0.12, -0.27), (0, 0.08, -0.52), (0, 0.02, -0.72)]),
        "LegBR": (Vector((-0.13, 0.42, 0.74)), [(0, 0, 0), (0, -0.12, -0.27), (0, 0.08, -0.52), (0, 0.02, -0.72)]),
    }
    for name, (joint, offsets) in legs.items():
        mb = MeshBuilder()
        pts = [joint + Vector(o) for o in offsets]
        tube(mb, pts, [0.085, 0.055, 0.04, 0.035], 8, "M_Silhouette")
        if name.startswith("LegB"):
            ellipsoid(mb, joint + Vector((0, 0.0, -0.08)), (0.1, 0.16, 0.18), "M_Silhouette")
        ellipsoid(mb, pts[-1] + Vector((0, -0.04, 0.0)), (0.045, 0.075, 0.03), "M_Silhouette", segments=8, rings=6)
        child(name, mb, joint)
    return objects


# ----------------------------------------------------------------------------
# Export
# ----------------------------------------------------------------------------

def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for mesh in list(bpy.data.meshes):
        bpy.data.meshes.remove(mesh)


def export(objects, filename):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(MODELS, filename + ".fbx"),
        use_selection=True,
        object_types={"MESH", "EMPTY"},
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        use_mesh_modifiers=True,
    )
    print("exported", filename, sum(len(o.data.vertices) for o in objects if o.type == "MESH"), "verts")
    clear_scene()


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build_textures()
    build_team_leaf_textures()

    jobs = [
        ("TreeFern_A", lambda: tree_fern(1)),
        ("TreeFern_B", lambda: tree_fern(2)),
        ("TreeFern_C", lambda: tree_fern(3)),
        ("Cycad_A", lambda: cycad(4)),
        ("Cycad_B", lambda: cycad(5)),
        ("GroundFern_A", lambda: ground_fern(6)),
        ("GroundFern_B", lambda: ground_fern(7)),
        ("Horsetail_A", lambda: horsetail(8)),
        ("Horsetail_B", lambda: horsetail(9)),
        ("Araucaria_A", lambda: araucaria(10)),
        ("Araucaria_B", lambda: araucaria(11)),
        ("BgTree_A", lambda: araucaria(12, background=True)),
        ("BgTree_B", lambda: araucaria(13, background=True)),
        ("Rock_A", lambda: rock(14)),
        ("Rock_B", lambda: rock(15)),
        ("Rock_C", lambda: rock(16)),
        ("Rock_D", lambda: rock(17)),
        ("Log_A", lambda: fallen_log(18)),
        ("Volcano", volcano),
        ("MountainRange", mountain_range),
        ("Meat", meat),
        ("Creature", creature),
    ]
    for filename, make in jobs:
        export(make(), filename)


main()
