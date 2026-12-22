"""
Renders the 3D part of the exported frames with Blender, as an approximation of the game camera.

    python tools/playtest/view.py <folder> [frame ...]      needs the `bpy` module (Blender 5.x)

Lights, fog and materials follow the Unity values, but the picture is not made by URP.
"""
import glob
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "../../art/blender"))

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
import build  # noqa: E402
import characters  # noqa: E402
import props  # noqa: E402

SCALE = float(os.environ.get("VIEW_SCALE", "0.5"))
SAMPLES = int(os.environ.get("VIEW_SAMPLES", "24"))
TO_BLENDER = np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0]], dtype=float)      # Unity world to Blender world
TO_UNITY = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], dtype=float)      # Blender model to Unity model


def linear(color):
    return [c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in color[:3]] + [1]


def place(values, model=False):
    """3x4 Unity matrix (row major) as a Blender matrix; may contain a mirror, which is harmless here."""
    m = np.array(values, dtype=float).reshape(3, 4)
    turn = TO_BLENDER @ m[:, :3] @ (TO_UNITY if model else TO_BLENDER)
    return Matrix([list(turn[i]) + [(TO_BLENDER @ m[:, 3])[i]] for i in range(3)] + [[0, 0, 0, 1]])


class Stage:
    def __init__(self, data):
        self.data, self.materials, self.meshes, self.models = data, {}, {}, {}
        self.atlas = build.reset()

    # -- materials: a plain diffuse surface mixed with the linear fog of the scene ------------
    def finish(self, material, shader):
        nodes, links, fog = material.node_tree.nodes, material.node_tree.links, self.data["fog"]
        output = next(n for n in nodes if n.type == "OUTPUT_MATERIAL")
        if not fog["on"]:
            links.new(shader.outputs[0], output.inputs["Surface"])
            return
        distance, ramp = nodes.new("ShaderNodeCameraData"), nodes.new("ShaderNodeMapRange")
        ramp.inputs["From Min"].default_value, ramp.inputs["From Max"].default_value = fog["start"], fog["end"]
        ray, only = nodes.new("ShaderNodeLightPath"), nodes.new("ShaderNodeMath")
        only.operation = "MULTIPLY"
        glow, mix = nodes.new("ShaderNodeEmission"), nodes.new("ShaderNodeMixShader")
        glow.inputs["Color"].default_value = linear(fog["color"])
        links.new(distance.outputs["View Z Depth"], ramp.inputs["Value"])
        links.new(ramp.outputs["Result"], only.inputs[0])
        links.new(ray.outputs["Is Camera Ray"], only.inputs[1])
        links.new(only.outputs[0], mix.inputs[0])
        links.new(shader.outputs[0], mix.inputs[1])
        links.new(glow.outputs[0], mix.inputs[2])
        links.new(mix.outputs[0], output.inputs["Surface"])

    def material(self, info):
        key = json.dumps(info, sort_keys=True)
        if key in self.materials:
            return self.materials[key]
        material = bpy.data.materials.new(info["name"] if info else "None")
        material.use_nodes = True
        nodes, links = material.node_tree.nodes, material.node_tree.links
        shader = nodes["Principled BSDF"]
        shader.inputs["Roughness"].default_value = 1
        shader.inputs["Specular IOR Level"].default_value = 0
        color = linear(info["color"]) if info else [1, 0, 1, 1]
        shader.inputs["Base Color"].default_value = color
        if info and info["texture"]:
            image, tint, mapping, where = nodes.new("ShaderNodeTexImage"), nodes.new("ShaderNodeMix"), nodes.new("ShaderNodeMapping"), nodes.new("ShaderNodeTexCoord")
            image.image = bpy.data.images.load(info["texture"], check_existing=True)
            tint.data_type, tint.blend_type = "RGBA", "MULTIPLY"
            tint.inputs[0].default_value = 1
            mapping.inputs["Scale"].default_value = (info["tiling"],) * 3
            links.new(where.outputs["UV"], mapping.inputs["Vector"])
            links.new(mapping.outputs["Vector"], image.inputs["Vector"])
            links.new(image.outputs["Color"], tint.inputs[6])
            tint.inputs[7].default_value = color
            links.new(tint.outputs[2], shader.inputs["Base Color"])
        if info and any(info["emission"][:3]):
            shader.inputs["Emission Color"].default_value = linear([min(1, c) for c in info["emission"]])
            shader.inputs["Emission Strength"].default_value = max(1, max(info["emission"][:3]))
        if info and info["color"][3] < .99:
            shader.inputs["Alpha"].default_value = info["color"][3]
        self.finish(material, shader)
        self.materials[key] = material
        return material

    # -- geometry -----------------------------------------------------------------------------
    def primitive(self, shape):
        add = bpy.ops.mesh
        if shape == "Cube":
            add.primitive_cube_add(size=1)
        elif shape == "Sphere":
            add.primitive_uv_sphere_add(segments=24, ring_count=16, radius=.5)
        elif shape == "Cylinder":
            add.primitive_cylinder_add(vertices=20, radius=.5, depth=2)
        elif shape == "Capsule":
            add.primitive_uv_sphere_add(segments=20, ring_count=16, radius=.5)
            for v in bpy.context.object.data.vertices:
                v.co.z += .5 if v.co.z > .001 else -.5 if v.co.z < -.001 else 0
        else:
            add.primitive_plane_add(size=10 if shape == "Plane" else 1)
        item = bpy.context.object
        if shape == "Quad":
            for v in item.data.vertices:
                v.co = (v.co.x, 0, v.co.y)
        mesh = item.data
        bpy.data.objects.remove(item)
        return mesh

    def mesh(self, shape):
        if shape not in self.meshes:
            if shape in self.data["shapes"]:
                saved = self.data["shapes"][shape]
                mesh = bpy.data.meshes.new(shape)
                points = np.array(saved["vertices"]) @ TO_BLENDER.T if saved["vertices"] else []
                triangles = saved["triangles"]
                mesh.from_pydata([tuple(p) for p in points], [], [triangles[i:i + 3] for i in range(0, len(triangles), 3)])
                layer = mesh.uv_layers.new()
                for loop in mesh.loops:
                    p = mesh.vertices[loop.vertex_index].co
                    layer.data[loop.index].uv = (p.x * .5, p.y * .5 + p.z * .3)
            else:
                mesh = self.primitive(shape)
            self.meshes[shape] = mesh
        return self.meshes[shape]

    def model(self, name, distance):
        if name.startswith("Item_"):
            function, extra = props.ITEMS[name[5:]], ()
        elif name.startswith("Shelter_"):
            function, extra = props.SHELTER[name[8:]], ()
        else:
            function = props.SCENERY[name][0]
            extra = (distance > 27 and props.SCENERY[name][1],)
        key = (name,) + extra
        if key not in self.models:
            item = props.make(name, function, self.atlas, *extra)
            self.models[key] = item.data
            bpy.data.objects.remove(item)
        return self.models[key]

    def add(self, mesh, matrix, material):
        # The mesh is shared between objects, so the material belongs to the object.
        item = bpy.data.objects.new(mesh.name, mesh)
        bpy.context.collection.objects.link(item)
        if not mesh.materials:
            mesh.materials.append(None)
        item.material_slots[0].link = "OBJECT"
        item.material_slots[0].material = material
        item.matrix_world = matrix
        return item

    def build(self):
        data = self.data
        eye = Vector(data["camera"]["position"])
        nodes = self.atlas.node_tree.nodes
        self.finish(self.atlas, nodes["Principled BSDF"])
        nodes["Principled BSDF"].inputs["Specular IOR Level"].default_value = 0
        for info in data["meshes"]:
            item = self.add(self.mesh(info["shape"]), place(info["matrix"]), self.material(info["material"]))
            item.visible_camera = not (info["material"] and info["material"]["onlyShadow"])
        rigs = {}
        for info in data["models"]:
            if info["heldBy"] is not None:
                continue
            matrix = place(info["matrix"], True)
            if info["model"] in characters.CHARACTERS:
                before = set(bpy.data.actions)
                rig, mesh = characters.make(info["model"], self.atlas)
                clips = {a.name.split(".")[0]: a for a in bpy.data.actions if a not in before}
                clip = clips[info["clip"] or "Idle"]
                rig.animation_data.action = clip
                length = clip.frame_end - clip.frame_start
                at = info["time"] * characters.FPS
                pose_at(rig, clip, clip.frame_start + (min(at, length) if info["clip"] in ("Die", "Attack", "Shoot", "Interact", "Hit") else at % length))
                rig.matrix_world = matrix
                rigs[tuple(round(v, 3) for v in info["matrix"])] = rig
            else:
                distance = (Vector((info["matrix"][3], info["matrix"][7], info["matrix"][11])) - eye).length
                special = info["material"] and info["material"]["name"] not in ("Props",)
                item = self.add(self.model(info["model"], distance), matrix, self.material(info["material"]) if special else self.atlas)
                item.visible_camera = not (info["material"] and info["material"]["onlyShadow"])
        bpy.context.view_layer.update()
        for info in data["models"]:
            rig = rigs.get(tuple(round(v, 3) for v in info["heldBy"])) if info["heldBy"] is not None else None
            if rig is None:
                continue
            bone = rig.matrix_world @ rig.pose.bones["Grip"].matrix
            x, y, z = bone.to_3x3().transposed()
            turn = Matrix((x, -z, y)).transposed().to_4x4()
            turn.translation = bone.translation
            self.add(self.model(info["model"], 0), turn, self.atlas)

    def render(self, path):
        data = self.data
        scene, camera = build.setup_render(int(data["width"] * SCALE), int(data["height"] * SCALE), SAMPLES, False)
        eye, look, up = (Vector(TO_BLENDER @ np.array(data["camera"][k])) for k in ("position", "forward", "up"))
        side = look.cross(up)
        camera.matrix_world = Matrix((side, up, -look)).transposed().to_4x4()
        camera.location = eye
        camera.data.sensor_fit = "VERTICAL"
        camera.data.angle = math.radians(data["camera"]["fieldOfView"])
        for info in data["lights"]:
            lamp = bpy.data.lights.new("Light", "SUN" if info["type"] == "Directional" else "POINT")
            lamp.color = linear(info["color"])[:3]
            lamp.energy = info["intensity"] * (math.pi if info["type"] == "Directional" else 4 * math.pi ** 2)
            if info["type"] == "Directional":
                lamp.angle = .03
            else:
                lamp.shadow_soft_size = .15
            item = bpy.data.objects.new("Light", lamp)
            bpy.context.collection.objects.link(item)
            forward = Vector(TO_BLENDER @ np.array(info["forward"]))
            item.matrix_world = forward.to_track_quat("-Z", "Y").to_matrix().to_4x4()
            item.location = TO_BLENDER @ np.array(info["position"])
        nodes, links = scene.world.node_tree.nodes, scene.world.node_tree.links
        # The camera sees the background colour; surfaces receive the three ambient colours.
        where, split, ramp = nodes.new("ShaderNodeTexCoord"), nodes.new("ShaderNodeSeparateXYZ"), nodes.new("ShaderNodeValToRGB")
        half = nodes.new("ShaderNodeMapRange")
        half.inputs["From Min"].default_value = -1
        sky, middle, ground = (linear(c) for c in data["ambient"])
        ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = ground, sky
        ramp.color_ramp.elements.new(.5).color = middle
        links.new(where.outputs["Generated"], split.inputs[0])
        links.new(split.outputs["Z"], half.inputs["Value"])
        links.new(half.outputs["Result"], ramp.inputs[0])
        ambient, seen, ray, mix = nodes["Background"], nodes.new("ShaderNodeBackground"), nodes.new("ShaderNodeLightPath"), nodes.new("ShaderNodeMixShader")
        links.new(ramp.outputs[0], ambient.inputs[0])
        ambient.inputs[1].default_value = 1
        seen.inputs[0].default_value = linear(data["camera"]["background"])
        links.new(ray.outputs["Is Camera Ray"], mix.inputs[0])
        links.new(ambient.outputs[0], mix.inputs[1])
        links.new(seen.outputs[0], mix.inputs[2])
        links.new(mix.outputs[0], next(n for n in nodes if n.type == "OUTPUT_WORLD").inputs["Surface"])
        scene.cycles.max_bounces = 0          # URP has no indirect light
        scene.cycles.use_denoising = True
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)


def pose_at(rig, clip, frame):
    """Evaluates a clip on one rig without moving the time of the others."""
    curves = [c for layer in clip.layers for strip in layer.strips for bag in strip.channelbags for c in bag.fcurves]
    rig.animation_data_clear()
    for curve in curves:
        target, _, name = curve.data_path.rpartition(".")
        values = getattr(rig.path_resolve(target), name)
        values[curve.array_index] = curve.evaluate(frame)


if __name__ == "__main__":
    folder = os.path.abspath(sys.argv[1])
    names = sys.argv[2:] or [os.path.basename(p)[:-5] for p in sorted(glob.glob(os.path.join(folder, "*.json")))]
    for frame in names:
        with open(os.path.join(folder, frame + ".json")) as source:
            stage = Stage(json.load(source))
        stage.build()
        stage.render(os.path.join(folder, frame + ".view.png"))
