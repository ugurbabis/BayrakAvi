"""Builds the game's 3D props in Blender and renders their animation frames.

Run with Blender 5.2 or later in the background (it does not touch any open file):

    blender -b --factory-startup --python Tools/render_sprites.py -- <raw output folder>

It writes small PNG frames (one pixel per art pixel) into <raw output folder>/<sprite>/.
Tools/pixelate_sprites.py then turns them into the pixel-art strips in Resources/Images.

Sprites:
  hole    44 x HOLE_HEIGHT  the iron lid on its stone hole: 1 rest frame, 6 rattle frames, 12 opening frames
  dust    44 x HOLE_HEIGHT  a puff of dust out of an empty hole: 10 frames
  trophy  40 x 40  a gold cup turning once: 16 frames
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Euler, Vector

OUT = Path(sys.argv[sys.argv.index("--") + 1])

# The hole frames were first laid out 52 px high; the open lid then stood out of the top of the
# picture. HOLE_HEIGHT adds room above while every art pixel keeps its size and the hole stays put.
BASE_HEIGHT, HOLE_HEIGHT = 52, 58   # 58: the fully open lid reaches row 1, the outline row 0
BASE_SCALE = 2.95   # ortho scale for BASE_HEIGHT pixels


# ---------- scene ----------

def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.film_transparent = True
    scene.render.filter_size = 0.0              # hard pixel edges, no anti-aliasing blur
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.world = bpy.data.worlds.new("World")
    scene.world.color = (0.02, 0.02, 0.02)
    return scene


def material(name, color, metallic=0.0, roughness=0.7, emission=None):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Specular IOR Level"].default_value = 0.5 if metallic else 0.15
    if emission:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1)
        bsdf.inputs["Emission Strength"].default_value = 1.0
    return mat


def assign(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    return obj


def smooth(obj, bevel=0.0):
    if bevel:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 2
    bpy.ops.object.shade_smooth()
    return obj


def cylinder(name, radius, depth, location, vertices=48):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location)
    obj = bpy.context.active_object
    obj.name = name
    return obj


def torus(name, major, minor, location, scale_z=1.0):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, location=location,
                                     major_segments=48, minor_segments=12)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale.z = scale_z
    return obj


def lights(scene):
    key = bpy.data.lights.new("Key", "SUN")
    key.energy = 4.0
    key_obj = bpy.data.objects.new("Key", key)
    key_obj.rotation_euler = Euler((math.radians(40), math.radians(-35), math.radians(-30)))
    fill = bpy.data.lights.new("Fill", "SUN")
    fill.energy = 0.8
    fill_obj = bpy.data.objects.new("Fill", fill)
    fill_obj.rotation_euler = Euler((math.radians(60), math.radians(40), math.radians(150)))
    for obj in (key_obj, fill_obj):
        scene.collection.objects.link(obj)


def camera(scene, width, height, ortho_scale, target, elevation_deg=30):
    """An orthographic camera looking down at the given elevation, like the 2D art."""
    cam = bpy.data.cameras.new("Camera")
    cam.type = "ORTHO"
    cam.ortho_scale = ortho_scale
    obj = bpy.data.objects.new("Camera", cam)
    scene.collection.objects.link(obj)
    pitch = math.radians(90 - elevation_deg)
    distance = 20
    obj.location = Vector(target) + Vector((0, -distance * math.sin(pitch), distance * math.cos(pitch)))
    obj.rotation_euler = Euler((pitch, 0, 0))
    scene.camera = obj
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100


def hole_camera(scene):
    """The hole camera, HOLE_HEIGHT px high: the extra rows are added above, the bottom stays where it was."""
    unit = BASE_SCALE / BASE_HEIGHT                       # scene units per art pixel
    elevation = math.radians(30)
    up = Vector((0, math.sin(elevation), math.cos(elevation)))   # the camera's up direction
    shift = (HOLE_HEIGHT - BASE_HEIGHT) / 2 * unit
    camera(scene, 44, HOLE_HEIGHT, unit * HOLE_HEIGHT, Vector((0, 0.55, 0.55)) + shift * up)


def render_frames(scene, folder, frames):
    """frames: list of callables that pose the scene; one PNG each."""
    folder.mkdir(parents=True, exist_ok=True)
    for i, pose in enumerate(frames):
        pose()
        bpy.context.view_layer.update()
        scene.render.filepath = str(folder / f"{i:02d}.png")
        bpy.ops.render.render(write_still=True)


# ---------- hole and lid ----------

def build_hole():
    iron = material("Iron", (0.22, 0.22, 0.23), metallic=0.6, roughness=0.45)
    iron_dark = material("IronDark", (0.10, 0.10, 0.11), metallic=0.6, roughness=0.5)
    stone = material("Stone", (0.11, 0.11, 0.105), roughness=0.95)
    pit = material("Pit", (0.0, 0.0, 0.0), roughness=1.0)

    assign(smooth(torus("Rim", 1.08, 0.2, (0, 0, 0), scale_z=0.55)), stone)
    assign(cylinder("PitFloor", 0.92, 0.6, (0, 0, -0.32)), pit)

    # The lid hangs from a hinge on its back edge, so opening is one rotation.
    hinge = bpy.data.objects.new("Hinge", None)
    bpy.context.scene.collection.objects.link(hinge)
    hinge.location = (0, 0.95, 0.08)
    parts = [
        assign(smooth(cylinder("LidBase", 0.98, 0.14, (0, 0, 0.07)), bevel=0.03), iron_dark),
        assign(smooth(cylinder("LidTop", 0.92, 0.1, (0, 0, 0.17)), bevel=0.03), iron),
        assign(smooth(torus("LidGroove", 0.62, 0.035, (0, 0, 0.22))), iron_dark),
        assign(smooth(torus("Handle", 0.18, 0.045, (0, 0.62, 0.23))), iron_dark),
    ]
    for part in parts:
        part.parent = hinge
        part.matrix_parent_inverse = hinge.matrix_world.inverted()
    return hinge


def hole_frames(hinge):
    rest = Euler((0, 0, 0))

    def pose(rx=0.0, ry=0.0, lift=0.0):
        def apply():
            hinge.rotation_euler = Euler((math.radians(rx), math.radians(ry), 0))
            hinge.location.z = 0.08 + lift
        return apply

    frames = [pose()]
    # rattle: the lid jumps and knocks against the rim, ending at rest
    for rx, ry, lift in ((4, -5, 0.06), (-3, 6, 0.03), (5, 4, 0.07), (-4, -6, 0.02), (2, 3, 0.03), (0, 0, 0)):
        frames.append(pose(rx, ry, lift))
    # open: swing up on the hinge with a little overshoot, then settle leaning back
    for t in range(1, 13):
        u = t / 12
        angle = 112 * (1 - (1 - u) ** 3) + 8 * math.sin(math.pi * u) * (u > 0.6)
        frames.append(pose(-min(angle, 118), 0, 0.04 * math.sin(math.pi * u)))
    hinge.rotation_euler = rest
    return frames


# ---------- dust ----------

def build_dust():
    dust = material("Dust", (0.2, 0.19, 0.17), roughness=1.0)
    puffs = []
    for i in range(9):
        a = i / 9 * 2 * math.pi
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.3,
                                              location=(0.35 * math.cos(a), 0.2 * math.sin(a), 0.1))
        obj = bpy.context.active_object
        assign(smooth(obj), dust)
        puffs.append((obj, a, 0.6 + 0.4 * ((i * 37) % 10) / 10))
    return puffs


def dust_frames(puffs):
    def pose(t):
        def apply():
            for obj, a, speed in puffs:
                spread = 0.35 + 0.9 * t * speed
                obj.location = (spread * math.cos(a), 0.6 * spread * math.sin(a), 0.1 + 1.6 * t * speed)
                obj.scale = [max(0.01, (0.6 + 1.2 * t) * (1 - t ** 2))] * 3
        return apply
    return [pose(i / 9) for i in range(10)]


# ---------- trophy ----------

def build_trophy():
    gold = material("Gold", (1.0, 0.7, 0.12), metallic=0.55, roughness=0.35)   # less metal: the black sky has nothing to reflect
    base = material("Base", (0.12, 0.12, 0.12), roughness=0.6)
    pivot = bpy.data.objects.new("Pivot", None)
    bpy.context.scene.collection.objects.link(pivot)
    parts = [assign(smooth(cylinder("Plinth", 0.55, 0.3, (0, 0, 0.15)), bevel=0.03), base),
             assign(smooth(cylinder("Stem", 0.12, 0.5, (0, 0, 0.55))), gold),
             assign(smooth(cylinder("Foot", 0.35, 0.1, (0, 0, 0.35))), gold)]
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.6, location=(0, 0, 1.25), segments=32, ring_count=16)
    cup = bpy.context.active_object
    cup.name = "Cup"
    cup.scale = (1, 1, 0.9)
    bpy.ops.object.mode_set(mode="EDIT")               # cut the top off the sphere to make a bowl
    bpy.ops.mesh.select_all(action="DESELECT")
    bpy.ops.object.mode_set(mode="OBJECT")
    for v in cup.data.vertices:
        v.select = v.co.z > 0.25
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.delete(type="VERT")
    bpy.ops.object.mode_set(mode="OBJECT")
    cup.modifiers.new("Solid", "SOLIDIFY").thickness = 0.05
    parts.append(assign(smooth(cup), gold))
    for side in (-1, 1):                                # handles
        handle = torus(f"Handle{side}", 0.25, 0.05, (side * 0.62, 0, 1.3))
        handle.rotation_euler = Euler((math.radians(90), 0, 0))
        parts.append(assign(smooth(handle), gold))
    for part in parts:
        part.parent = pivot
    return pivot


def trophy_frames(pivot):
    def pose(i):
        def apply():
            pivot.rotation_euler = Euler((0, 0, 2 * math.pi * i / 16))
        return apply
    return [pose(i) for i in range(16)]


# ---------- main ----------

if __name__ == "__main__":
    scene = reset_scene()
    lights(scene)
    hole_camera(scene)
    render_frames(scene, OUT / "hole", hole_frames(build_hole()))

    scene = reset_scene()
    lights(scene)
    hole_camera(scene)
    render_frames(scene, OUT / "dust", dust_frames(build_dust()))

    scene = reset_scene()
    lights(scene)
    camera(scene, 40, 40, 2.4, (0, 0, 0.95), elevation_deg=15)
    render_frames(scene, OUT / "trophy", trophy_frames(build_trophy()))
    print("SPRITES DONE")
