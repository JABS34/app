"""
Renders the 3D part of the exported frames with Blender, as an approximation of the game camera.

    python tools/playtest/view.py <folder> [frame ...]      needs the `bpy` module (Blender 5.x)

Lights, haze, sky and ground repeat the formulas of Assets/Shaders with the values that the scripts
write, but the picture is not made by Unity: shadows, edges and anti-aliasing will look different.
"""
import glob
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(HERE, "../../BERNEOXGame/Assets/Resources/BERNEOX/Materials")
sys.path.insert(0, os.path.join(HERE, "../../art/blender"))

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
import animals  # noqa: E402
import build  # noqa: E402
import characters  # noqa: E402
import chess  # noqa: E402
import city  # noqa: E402
import hands  # noqa: E402
import props  # noqa: E402
import hub  # noqa: E402
import road  # noqa: E402
import settlement  # noqa: E402
import structures  # noqa: E402

SCALE = float(os.environ.get("VIEW_SCALE", "0.5"))
SAMPLES = int(os.environ.get("VIEW_SAMPLES", "24"))
STOPS = 1
# Camera set by hand: "x,y,z,yaw,pitch[,field of view]" in the coordinates of the game.
EYE = [float(v) for v in os.environ["VIEW_FROM"].split(",")] if "VIEW_FROM" in os.environ else None
TO_BLENDER = np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0]], dtype=float)      # Unity world to Blender world
TO_UNITY = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], dtype=float)      # Blender model to Unity model
SEEN = 75       # Metres after which small and simple things are left out.


def linear(color):
    return [c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in color[:3]] + [1]


def place(values, model=False):
    """3x4 Unity matrix (row major) as a Blender matrix; may contain a mirror, which is harmless here."""
    m = np.array(values, dtype=float).reshape(3, 4)
    turn = TO_BLENDER @ m[:, :3] @ (TO_UNITY if model else TO_BLENDER)
    return Matrix([list(turn[i]) + [(TO_BLENDER @ m[:, 3])[i]] for i in range(3)] + [[0, 0, 0, 1]])


class Paint:
    """Short way to write formulas with the nodes of a material."""

    def __init__(self, material):
        self.nodes, self.links = material.node_tree.nodes, material.node_tree.links

    def set(self, socket, value):
        if isinstance(value, bpy.types.NodeSocket):
            self.links.new(value, socket)
        elif isinstance(value, (list, tuple)) and socket.type == "RGBA":
            socket.default_value = list(value[:3]) + [1]
        else:
            socket.default_value = value

    def math(self, operation, *values, clamp=False):
        node = self.nodes.new("ShaderNodeMath")
        node.operation, node.use_clamp = operation, clamp
        for socket, value in zip(node.inputs, values):
            self.set(socket, value)
        return node.outputs[0]

    def smooth(self, low, high, value):
        node = self.nodes.new("ShaderNodeMapRange")
        node.interpolation_type = "SMOOTHSTEP"
        self.set(node.inputs["Value"], value)
        node.inputs["From Min"].default_value, node.inputs["From Max"].default_value = low, high
        return node.outputs["Result"]

    def mix(self, amount, a, b):
        node = self.nodes.new("ShaderNodeMix")
        node.data_type = "RGBA"
        self.set(node.inputs[0], amount)
        self.set(node.inputs[6], a)
        self.set(node.inputs[7], b)
        return node.outputs[2]

    def scaled(self, color, amount):
        node = self.nodes.new("ShaderNodeVectorMath")
        node.operation = "SCALE"
        self.set(node.inputs[0], color)
        self.set(node.inputs["Scale"], amount)
        return node.outputs[0]

    def split(self, color):
        node = self.nodes.new("ShaderNodeSeparateColor")
        self.links.new(color, node.inputs[0])
        return node.outputs[0], node.outputs[1], node.outputs[2]

    def texture(self, path, where, repeat=True, data=True):
        node = self.nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(path, check_existing=True)
        node.image.colorspace_settings.name = "Non-Color" if data else "sRGB"
        node.extension = "REPEAT" if repeat else "EXTEND"
        self.links.new(where, node.inputs[0])
        return node

    def position(self, scale, offset=0, swap=False):
        """Position in the forest, which is the same as in Unity apart from the vertical axis."""
        where, node = self.nodes.new("ShaderNodeNewGeometry"), self.nodes.new("ShaderNodeVectorMath")
        node.operation = "MULTIPLY_ADD"
        node.inputs[1].default_value, node.inputs[2].default_value = (scale,) * 3, (offset,) * 3
        source = where.outputs["Position"]
        if swap:
            apart, join = self.nodes.new("ShaderNodeSeparateXYZ"), self.nodes.new("ShaderNodeCombineXYZ")
            self.links.new(source, apart.inputs[0])
            self.links.new(apart.outputs[0], join.inputs[1])
            self.links.new(apart.outputs[1], join.inputs[0])
            source = join.outputs[0]
        self.links.new(source, node.inputs[0])
        return node.outputs[0]


class Stage:
    def __init__(self, data):
        self.data, self.materials, self.meshes, self.models = data, {}, {}, {}
        self.globals = data["globals"]
        # What the phone of the session draws: relief, light through the leaves, mirrors and light under the water.
        self.fine = self.globals.get("_BerneoxFine", (0, 0, 0, 0))
        build.reset()
        self.atlas = build.paint("Sheet", build.ATLAS, build.GLOW, build.SURFACE, self.fine[0])
        self.road = build.paint("Road", build.ROAD_ATLAS, build.ROAD_GLOW, build.ROAD_SURFACE, self.fine[0]) if any(m["model"].startswith("Road_") for m in data["models"]) else None
        self.sun = Vector(TO_BLENDER @ np.array(self.globals["_BerneoxSunWay"][:3])) if "_BerneoxSunWay" in self.globals else None

    # -- materials ----------------------------------------------------------------------------
    def withered(self, p, color):
        """BerneoxWithered: the greens lose their life first."""
        wither = self.globals.get("_BerneoxWither", (0, 0, 0, 0))
        if not wither[3]:
            return color
        r, g, b = p.split(color)
        plain = p.math("ADD", p.math("ADD", p.math("MULTIPLY", r, .3), p.math("MULTIPLY", g, .59)), p.math("MULTIPLY", b, .11))
        green = p.math("DIVIDE", p.math("MULTIPLY", p.math("SUBTRACT", g, p.math("MAXIMUM", r, b)), 4), p.math("MAXIMUM", g, .04), clamp=True)
        grey = p.nodes.new("ShaderNodeCombineColor")
        for socket, tint in zip(grey.inputs[:3], wither):
            p.links.new(p.math("MULTIPLY", plain, tint), socket)
        return p.mix(p.math("MULTIPLY", p.math("ADD", .32, p.math("MULTIPLY", green, .68)), wither[3]), color, grey.outputs[0])

    def finish(self, material, surface, shine=None, strength=0):
        """BerneoxHaze over what a material already does. What shines goes through part of the haze."""
        output = next(n for n in material.node_tree.nodes if n.type == "OUTPUT_MATERIAL")
        if "_BerneoxFog" not in self.globals:
            material.node_tree.links.new(surface, output.inputs["Surface"])
            return
        p = Paint(material)
        start, slope, most, _ = self.globals["_BerneoxFog"]
        camera, ray, where = p.nodes.new("ShaderNodeCameraData"), p.nodes.new("ShaderNodeLightPath"), p.nodes.new("ShaderNodeNewGeometry")
        amount = p.math("MINIMUM", p.math("MULTIPLY", p.math("SUBTRACT", camera.outputs["View Distance"], start), slope, clamp=True), most)
        amount = p.math("MULTIPLY", p.math("MULTIPLY", amount, amount), p.math("SUBTRACT", 3, p.math("MULTIPLY", amount, 2)))
        high, thick, begin, _ = self.globals.get("_BerneoxMist", (0, 0, 0, 0))
        if thick:
            phase, spot = self.globals["_BerneoxWind"][2], p.nodes.new("ShaderNodeSeparateXYZ")
            p.links.new(where.outputs["Position"], spot.inputs[0])
            x, z, y = spot.outputs
            waves = [p.math("SINE", p.math("ADD", p.math("ADD", p.math("MULTIPLY", a, j), p.math("MULTIPLY", c, k)), phase * m)) for a, j, c, k, m in ((x, .27, z, .11, .23), (z, .31, x, -.13, -.17))]
            low = p.math("SUBTRACT", 1, p.math("DIVIDE", y, high), clamp=True)
            mist = p.math("MULTIPLY", p.math("MULTIPLY", low, low), p.math("MULTIPLY", p.math("SUBTRACT", camera.outputs["View Distance"], begin), .09, clamp=True))
            mist = p.math("MULTIPLY", mist, p.math("MULTIPLY", thick, p.math("ADD", .72, p.math("MULTIPLY", .14, p.math("ADD", *waves)))))
            amount = p.math("SUBTRACT", 1, p.math("MULTIPLY", p.math("SUBTRACT", 1, amount), p.math("SUBTRACT", 1, mist)))
        dot = p.nodes.new("ShaderNodeVectorMath")
        dot.operation = "DOT_PRODUCT"
        p.links.new(where.outputs["Incoming"], dot.inputs[0])
        dot.inputs[1].default_value = -self.sun
        sun_fog = self.globals["_BerneoxSunFog"]
        towards = p.math("MULTIPLY", p.math("POWER", p.math("MAXIMUM", dot.outputs["Value"], 0), 3), sun_fog[3])
        glow, mix = p.nodes.new("ShaderNodeEmission"), p.nodes.new("ShaderNodeMixShader")
        p.set(glow.inputs["Color"], p.mix(towards, self.globals["_BerneoxFogColor"][:3], sun_fog[:3]))
        p.links.new(p.math("MULTIPLY", amount, ray.outputs["Is Camera Ray"]), mix.inputs[0])
        p.links.new(surface, mix.inputs[1])
        p.links.new(glow.outputs[0], mix.inputs[2])
        result = mix.outputs[0]
        if shine is not None:
            light, both = p.nodes.new("ShaderNodeEmission"), p.nodes.new("ShaderNodeAddShader")
            p.links.new(shine, light.inputs["Color"])
            p.set(light.inputs["Strength"], p.math("MULTIPLY", p.math("MULTIPLY", amount, ray.outputs["Is Camera Ray"]), strength))
            p.links.new(result, both.inputs[0])
            p.links.new(light.outputs[0], both.inputs[1])
            result = both.outputs[0]
        p.links.new(result, output.inputs["Surface"])

    def material(self, info):
        key = json.dumps(info, sort_keys=True)
        if key in self.materials:
            return self.materials[key]
        name = info["name"] if info else "None"
        material = bpy.data.materials.new(name)
        material.use_nodes = True
        self.materials[key] = material
        shader = material.node_tree.nodes["Principled BSDF"]
        shader.inputs["Roughness"].default_value = 1
        shader.inputs["Specular IOR Level"].default_value = 0
        p = Paint(material)
        if name == "Ground":
            p.links.new(self.withered(p, self.ground(p)), shader.inputs["Base Color"])
        elif name == "Land":
            self.land(p, shader)
        elif name == "Water":
            self.finish(material, self.water(p, shader, info))
            return material
        elif name == "Spark":
            self.spark(p, material)
            return material
        else:
            color = linear(info["color"]) if info else [1, 0, 1, 1]
            shader.inputs["Base Color"].default_value = color
            if info and info["texture"]:
                where = p.nodes.new("ShaderNodeTexCoord")
                image = p.texture(info["texture"], p.scaled(where.outputs["UV"], info["tiling"]), data=False)
                tint = p.nodes.new("ShaderNodeMix")
                tint.data_type, tint.blend_type = "RGBA", "MULTIPLY"
                tint.inputs[0].default_value = 1
                p.links.new(image.outputs[0], tint.inputs[6])
                tint.inputs[7].default_value = color
                p.links.new(tint.outputs[2], shader.inputs["Base Color"])
            if info and any(info["emission"][:3]):
                shader.inputs["Emission Color"].default_value = linear([min(1, c) for c in info["emission"]])
                shader.inputs["Emission Strength"].default_value = max(1, max(info["emission"][:3]))
            if info and info["color"][3] < .99:
                shader.inputs["Alpha"].default_value = info["color"][3]
        self.finish(material, shader.outputs[0])
        return material

    def dyed(self, dye):
        """The atlas with another colour for the jacket, or for a whole flame, as Stylized.shader does with _DYED."""
        key = "dye %.3f %.3f %.3f %.0f" % tuple(dye)
        if key not in self.materials:
            material = self.materials[key] = self.atlas.copy()
            p, tint, whole = Paint(material), linear(dye), dye[3] > .5
            shader = p.nodes["Principled BSDF"]

            def recolour(before):
                r, g, b = p.split(before)
                shade = p.math("ADD", p.math("ADD", p.math("MULTIPLY", r, .3), p.math("MULTIPLY", g, .59)), p.math("MULTIPLY", b, .11))
                cloth = p.nodes.new("ShaderNodeCombineColor")
                for socket, part in zip(cloth.inputs[:3], tint):
                    p.links.new(p.math("MULTIPLY", shade, part * (1.6 if whole else 5.2)), socket)
                if whole:
                    return p.mix(p.math("SUBTRACT", p.math("MULTIPLY", shade, 1.5), .75, clamp=True), cloth.outputs[0], (1, 1, 1))
                most = p.math("MAXIMUM", b, .02)
                blue = p.math("DIVIDE", p.math("MULTIPLY", p.math("SUBTRACT", b, p.math("MAXIMUM", r, g)), 3), most, clamp=True)
                red = p.math("DIVIDE", p.math("MULTIPLY", p.math("SUBTRACT", r, g), 16), most, clamp=True)
                return p.mix(p.math("MULTIPLY", blue, red), before, cloth.outputs[0])

            for name in ("Base Color", "Emission Color") if whole else ("Base Color",):
                if shader.inputs[name].links:
                    p.links.new(recolour(shader.inputs[name].links[0].from_socket), shader.inputs[name])
        return self.materials[key]

    def painted(self, info):
        """The material of a model that is painted with the atlas."""
        return self.dyed(info["dye"]) if info and info.get("dye") else self.atlas

    def flashed(self, color, info=None):
        """The atlas while a body flashes because of a blow, or swells before it bursts."""
        amount = color[3]
        if amount < .02:
            return self.atlas
        key = "flash %.2f %.2f %.2f %.2f " % tuple(color) + str(info and info.get("dye"))
        if key not in self.materials:
            material = self.materials[key] = self.painted(info).copy()
            p = Paint(material)
            output = next(n for n in p.nodes if n.type == "OUTPUT_MATERIAL")
            white, mix = p.nodes.new("ShaderNodeEmission"), p.nodes.new("ShaderNodeMixShader")
            mix.inputs[0].default_value = amount
            white.inputs[0].default_value = (*linear(color)[:3], 1)
            before = output.inputs["Surface"].links[0].from_socket
            p.links.new(before, mix.inputs[1])
            p.links.new(white.outputs[0], mix.inputs[2])
            p.links.new(mix.outputs[0], output.inputs["Surface"])
        return self.materials[key]

    def ground(self, p):
        """The same recipe as Ground.shader."""
        info = self.data["ground"]
        c = {k: linear(v) for k, v in info["values"].items() if isinstance(v, list)}
        size, grain_size = info["values"]["_MapSize"], info["values"]["_GrainSize"]
        path = info["map"] if os.path.isabs(info["map"]) else os.path.join(self.data["folder"], info["map"])
        cover = p.texture(path, p.position(1 / size, .5), repeat=False)
        earth_map, litter_map, shade_map = p.split(cover.outputs[0])
        grain_path = os.path.join(ASSETS, "Ground_Grain.png")
        grass, soil, leaf = p.split(p.texture(grain_path, p.position(1 / grain_size)).outputs[0])
        wide_grass, wide_soil, _ = p.split(p.texture(grain_path, p.position(1 / (grain_size * 3.7), swap=True)).outputs[0])

        def sum_of(a, ka, b, kb):
            return p.math("ADD", p.math("MULTIPLY", a, ka), p.math("MULTIPLY", b, kb), clamp=True)

        fresh = p.mix(sum_of(grass, .75, wide_grass, .35), c["_GrassDark"], c["_GrassLight"])
        dry = p.mix(grass, c["_GrassDark"], c["_GrassDry"])
        color = p.mix(p.math("ADD", cover.outputs[1], p.math("MULTIPLY", p.math("SUBTRACT", wide_soil, .5), .5), clamp=True), dry, fresh)
        litter = p.smooth(.35, .75, p.math("ADD", litter_map, p.math("MULTIPLY", p.math("SUBTRACT", leaf, .5), .7)))
        color = p.mix(litter, color, p.mix(leaf, c["_LeafDark"], c["_LeafLight"]))
        trodden = p.smooth(.38, .62, p.math("ADD", earth_map, p.math("MULTIPLY", p.math("SUBTRACT", grass, .5), .45)))
        color = p.mix(trodden, color, p.mix(sum_of(soil, .8, wide_soil, .25), c["_EarthDark"], c["_EarthLight"]))
        light = p.math("SUBTRACT", 1, p.math("MULTIPLY", shade_map, .62))
        strength = info["values"].get("_Relief", 0)
        if strength and self.sun is not None:
            # The relief: the same picture read a little nearer to the light.
            way = np.array(self.globals["_BerneoxSunWay"][:3])
            moved = p.nodes.new("ShaderNodeVectorMath")
            moved.operation = "ADD"
            p.links.new(p.position(1 / grain_size), moved.inputs[0])
            moved.inputs[1].default_value = tuple(float(v) * .045 / grain_size for v in Vector(TO_BLENDER @ np.array((way[0], 0, way[2]))))
            ahead = p.split(p.texture(grain_path, moved.outputs[0]).outputs[0])
            bare, dry_leaf = p.math("SUBTRACT", 1, trodden), litter
            parts = [p.math("MULTIPLY", p.math("SUBTRACT", a, b), k) for a, b, k in zip((grass, soil, leaf), ahead, (p.math("MULTIPLY", p.math("SUBTRACT", 1, dry_leaf), bare), trodden, p.math("MULTIPLY", dry_leaf, bare)))]
            relief = p.math("MULTIPLY", p.math("ADD", p.math("ADD", parts[0], parts[1]), parts[2]), strength)
            light = p.math("MULTIPLY", light, p.math("ADD", 1, p.math("MINIMUM", p.math("MAXIMUM", relief, -.35), .45)))
        return p.scaled(color, light)

    def land(self, p, shader):
        """The same recipe as Land.shader."""
        size, grain_path = 5, os.path.join(ASSETS, "Ground_Grain.png")
        colors, kind = p.nodes.new("ShaderNodeVertexColor"), p.nodes.new("ShaderNodeAttribute")
        colors.layer_name, kind.attribute_name = "Color", "Kind"
        apart = p.nodes.new("ShaderNodeSeparateXYZ")
        p.links.new(kind.outputs["Vector"], apart.inputs[0])
        ripple, tuft = apart.outputs[0], apart.outputs[1]
        grass, soil, _ = p.split(p.texture(grain_path, p.position(1 / size)).outputs[0])
        _, wide, _ = p.split(p.texture(grain_path, p.position(1 / (size * 4.3), swap=True)).outputs[0])
        less = p.math("SUBTRACT", 1, tuft)

        def of_kind(a, b):
            return p.math("ADD", p.math("MULTIPLY", a, less), p.math("MULTIPLY", b, tuft))

        fine = of_kind(soil, grass)
        level = p.math("ADD", .7, p.math("MULTIPLY", p.math("ADD", p.math("MULTIPLY", fine, .65), p.math("MULTIPLY", wide, .45), clamp=True), .52))
        wet = colors.outputs[1]
        if self.fine[0] and self.sun is not None:
            way = np.array(self.globals["_BerneoxSunWay"][:3])
            moved = p.nodes.new("ShaderNodeVectorMath")
            moved.operation = "ADD"
            p.links.new(p.position(1 / size), moved.inputs[0])
            moved.inputs[1].default_value = tuple(float(v) * .045 / size for v in Vector(TO_BLENDER @ np.array((way[0], 0, way[2]))))
            grass2, soil2, _ = p.split(p.texture(grain_path, moved.outputs[0]).outputs[0])
            relief = p.math("MULTIPLY", p.math("SUBTRACT", fine, of_kind(soil2, grass2)), .9)
            level = p.math("MULTIPLY", level, p.math("ADD", 1, p.math("MINIMUM", p.math("MAXIMUM", relief, -.35), .45)))
            # The waves of the wind lean the ground to one side and to the other.
            where, spot, camera = p.nodes.new("ShaderNodeNewGeometry"), p.nodes.new("ShaderNodeSeparateXYZ"), p.nodes.new("ShaderNodeCameraData")
            p.links.new(where.outputs["Position"], spot.inputs[0])
            x, z = spot.outputs[0], spot.outputs[1]
            crooked = p.math("MULTIPLY", p.math("SINE", p.math("ADD", p.math("MULTIPLY", x, .9), p.math("MULTIPLY", z, .3))), 1.4)
            wave = p.math("ADD", p.math("ADD", p.math("MULTIPLY", z, 5.4), p.math("MULTIPLY", x, 1.3)), p.math("ADD", p.math("MULTIPLY", wide, 8), crooked))
            near = p.math("MULTIPLY", p.math("SUBTRACT", 1, p.math("DIVIDE", camera.outputs["View Distance"], 44), clamp=True), ripple)
            level = p.math("MULTIPLY", level, p.math("ADD", 1, p.math("MULTIPLY", p.math("MULTIPLY", p.math("SINE", wave), near), .07)))
            lean, push, turned = p.nodes.new("ShaderNodeCombineXYZ"), p.nodes.new("ShaderNodeVectorMath"), p.nodes.new("ShaderNodeVectorMath")
            slope = p.math("MULTIPLY", p.math("COSINE", wave), near)
            p.links.new(p.math("MULTIPLY", slope, .1), lean.inputs[0])
            p.links.new(p.math("MULTIPLY", slope, .42), lean.inputs[1])
            push.operation, turned.operation = "ADD", "NORMALIZE"
            p.links.new(where.outputs["Normal"], push.inputs[0])
            p.links.new(lean.outputs[0], push.inputs[1])
            p.links.new(push.outputs[0], turned.inputs[0])
            p.links.new(turned.outputs[0], shader.inputs["Normal"])
        color = p.scaled(colors.outputs[0], p.math("MULTIPLY", level, p.math("SUBTRACT", 1, p.math("MULTIPLY", wet, .3))))
        if self.fine[3]:
            color = p.scaled(color, p.math("ADD", 1, p.math("MULTIPLY", self.net(p, 1), .9 * self.fine[3])))
        p.links.new(color, shader.inputs["Base Color"])
        if self.fine[0]:
            # What is wet shines, and with a mirror its puddles are smooth.
            puddle = p.math("MULTIPLY", p.smooth(.42, .6, wide), wet) if self.fine[2] else 0
            p.links.new(p.math("MULTIPLY", wet, .5), shader.inputs["Specular IOR Level"])
            p.set(shader.inputs["Roughness"], p.math("SUBTRACT", 1, p.math("ADD", p.math("MULTIPLY", wet, .45), p.math("MULTIPLY", puddle, .5) if self.fine[2] else 0)))

    def net(self, p, scale):
        """BerneoxCaustics: the net of light under the waves."""
        phase, where, spot = self.globals.get("_BerneoxWind", (0, 0, 0, 0))[2], p.nodes.new("ShaderNodeNewGeometry"), p.nodes.new("ShaderNodeSeparateXYZ")
        p.links.new(where.outputs["Position"], spot.inputs[0])
        x, y = p.math("MULTIPLY", spot.outputs[0], scale), p.math("MULTIPLY", spot.outputs[1], scale)

        def wave(a, k, shift):
            return p.math("SINE", p.math("ADD", p.math("MULTIPLY", a, k), shift))

        px = p.math("ADD", p.math("MULTIPLY", x, 1.5), p.math("MULTIPLY", wave(y, .83, phase * .31), .9))
        py = p.math("ADD", p.math("MULTIPLY", y, 1.5), p.math("MULTIPLY", wave(x, .71, -phase * .27), .9))
        one = p.math("SUBTRACT", 1, p.math("ABSOLUTE", p.math("SINE", p.math("ADD", p.math("ADD", p.math("MULTIPLY", px, 1.7), phase * .62), p.math("MULTIPLY", wave(py, 1.9, -phase * .41), 1.3)))))
        two = p.math("SUBTRACT", 1, p.math("ABSOLUTE", p.math("SINE", p.math("ADD", p.math("SUBTRACT", p.math("MULTIPLY", py, 1.5), phase * .53), p.math("MULTIPLY", wave(px, 2.1, phase * .37), 1.2)))))
        one, two = p.math("MULTIPLY", one, one), p.math("MULTIPLY", two, two)
        both = p.math("ADD", p.math("MULTIPLY", p.math("MULTIPLY", one, one), .55), p.math("MULTIPLY", p.math("MULTIPLY", two, two), .55))
        return p.math("ADD", both, p.math("MULTIPLY", p.math("MULTIPLY", one, two), 1.6), clamp=True)

    def mirrored(self, p, haze):
        """The picture of PlanarMirror. Here a ray looks for what the second camera of the game would see."""
        clear, mix = p.nodes.new("ShaderNodeBsdfGlossy"), p.nodes.new("ShaderNodeMixShader")
        clear.inputs["Roughness"].default_value = .03
        clear.inputs["Color"].default_value = (1, 1, 1, 1)
        mix.inputs[0].default_value = self.fine[2]
        p.links.new(haze, mix.inputs[1])
        p.links.new(clear.outputs[0], mix.inputs[2])
        return mix.outputs[0]

    def water(self, p, shader, info):
        colors = p.nodes.new("ShaderNodeVertexColor")
        colors.layer_name = "Color"
        shore, through, _ = p.split(colors.outputs[0])
        facing = p.nodes.new("ShaderNodeLayerWeight")
        facing.inputs[0].default_value = .5
        own = {k: linear(v)[:3] for k, v in (info.get("values") or {}).items() if k in ("_Deep", "_Shallow")}
        shallow = own.get("_Shallow", (.10, .32, .28))
        color = p.mix(p.math("MULTIPLY", shore, shore), own.get("_Deep", (.02, .10, .16)), shallow)
        foam = p.math("MULTIPLY", p.smooth(.80, .95, shore), .6)
        p.links.new(p.mix(foam, color, (.75, .9, .86)), shader.inputs["Base Color"])
        mirror, mix = p.nodes.new("ShaderNodeEmission"), p.nodes.new("ShaderNodeMixShader")
        p.set(mirror.inputs[0], self.globals["_BerneoxFogColor"][:3])
        share, seen = p.math("MULTIPLY", p.math("POWER", facing.outputs["Facing"], 2), .55), mirror.outputs[0]
        if self.fine[2]:
            seen = self.mirrored(p, seen)
            share = p.math("ADD", .06, p.math("MULTIPLY", p.math("POWER", facing.outputs["Facing"], 3), .86))
        p.links.new(share, mix.inputs[0])
        p.links.new(shader.outputs[0], mix.inputs[1])
        p.links.new(seen, mix.inputs[2])
        # From below, a ceiling of light.
        ceiling, whole = p.nodes.new("ShaderNodeEmission"), p.nodes.new("ShaderNodeMixShader")
        light = [(a * .55 + b * .45) for a, b in zip(shallow, self.globals.get("_BerneoxSunFog", (1, 1, 1, 0))[:3])]
        p.links.new(p.scaled(tuple(light), p.math("ADD", .75, p.math("MULTIPLY", self.net(p, .45), .9))), ceiling.inputs[0])
        # Also a wall of water. The change of axes turns the faces round.
        under = p.math("SUBTRACT", 1, p.nodes.new("ShaderNodeNewGeometry").outputs["Backfacing"])
        p.links.new(p.math("MAXIMUM", under, through), whole.inputs[0])
        p.links.new(mix.outputs[0], whole.inputs[1])
        p.links.new(ceiling.outputs[0], whole.inputs[2])
        return whole.outputs[0]

    def spark(self, p, material):
        """Spark.shader: colours already multiplied by how much they cover."""
        colors, form = p.nodes.new("ShaderNodeVertexColor"), p.nodes.new("ShaderNodeAttribute")
        colors.layer_name, form.attribute_name = "Color", "Form"
        apart = p.nodes.new("ShaderNodeSeparateXYZ")
        p.links.new(form.outputs["Vector"], apart.inputs[0])
        x, y, kind = apart.outputs
        away = p.math("SQRT", p.math("ADD", p.math("MULTIPLY", x, x), p.math("MULTIPLY", y, y)))
        soft = p.math("POWER", p.math("SUBTRACT", 1, away, clamp=True), 1.5)
        blade = p.math("SQRT", p.math("ADD", p.math("MULTIPLY", x, x), p.math("MULTIPLY", p.math("MULTIPLY", y, y), 5)))
        leaf = p.math("SUBTRACT", 1, p.smooth(.8, 1, blade))
        ring = p.math("SUBTRACT", 1, p.math("MULTIPLY", p.math("ABSOLUTE", p.math("SUBTRACT", away, .86)), 9), clamp=True)
        is_leaf = p.math("COMPARE", kind, 1, .4)
        is_ring = p.math("COMPARE", kind, 2, .4)
        is_soft = p.math("COMPARE", kind, 0, .4)
        level = p.math("ADD", p.math("ADD", p.math("MULTIPLY", soft, is_soft), p.math("MULTIPLY", leaf, is_leaf)), p.math("MULTIPLY", ring, is_ring))
        light, clear, both = p.nodes.new("ShaderNodeEmission"), p.nodes.new("ShaderNodeBsdfTransparent"), p.nodes.new("ShaderNodeAddShader")
        p.links.new(p.scaled(colors.outputs[0], level), light.inputs[0])
        rest = p.nodes.new("ShaderNodeCombineColor")
        covered = p.math("SUBTRACT", 1, p.math("MULTIPLY", colors.outputs[1], level), clamp=True)
        for socket in rest.inputs[:3]:
            p.links.new(covered, socket)
        p.links.new(rest.outputs[0], clear.inputs[0])
        p.links.new(light.outputs[0], both.inputs[0])
        p.links.new(clear.outputs[0], both.inputs[1])
        p.links.new(both.outputs[0], next(n for n in p.nodes if n.type == "OUTPUT_MATERIAL").inputs["Surface"])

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
                # Whoever says where it takes its colour from is believed; the ground and the ribbons say other things there.
                kinds = saved.get("kinds")
                told = kinds and len({tuple(k) for k in kinds}) == 1 and any(kinds[0])
                for loop in mesh.loops:
                    p = mesh.vertices[loop.vertex_index].co
                    layer.data[loop.index].uv = tuple(kinds[0]) if told else (p.x * .5, p.y * .5 + p.z * .3)
                if saved["colors"]:
                    mesh.color_attributes.new("Color", "FLOAT_COLOR", "POINT").data.foreach_set("color", np.array(saved["colors"], dtype=np.float32).ravel())
                if saved["forms"]:
                    mesh.attributes.new("Form", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", np.array(saved["forms"], dtype=np.float32).ravel())
                if saved.get("kinds"):
                    mesh.attributes.new("Kind", "FLOAT2", "POINT").data.foreach_set("vector", np.array(saved["kinds"], dtype=np.float32).ravel())
                if shape_is_ground(points) or saved.get("kinds"):
                    mesh.shade_smooth()
            else:
                mesh = self.primitive(shape)
            self.meshes[shape] = mesh
        return self.meshes[shape]

    def model(self, name, distance):
        extra = ()
        if name.startswith("Item_"):
            function = props.ITEMS[name[5:]]
        elif name in hands.HANDS:
            function = hands.HANDS[name]
        elif name.startswith("Shelter_"):
            function = props.SHELTER[name[8:]]
        elif any(name in kit.PLACES for kit in (structures, settlement, city, hub, chess)):
            function = next(kit.PLACES[name] for kit in (structures, settlement, city, hub, chess) if name in kit.PLACES)
        elif name in road.PLACES:
            if (name,) not in self.models:
                item = road.make(name, self.road)
                self.models[(name,)] = item.data
                bpy.data.objects.remove(item)
            return self.models[(name,)]
        elif name.startswith("Parts_"):
            whole = name[6:name.rindex("_")]
            if (name,) not in self.models:
                for item in characters.parts(whole, self.atlas):
                    self.models[(item.name.split(".")[0],)] = item.data
                    bpy.data.objects.remove(item)
            return self.models[(name,)]
        else:
            plain = name[:-5] if name.endswith("_LOD1") else name
            function, levels = props.SCENERY[plain]
            extra = (levels and (distance > 27 or plain != name),)
            name = plain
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

    def is_seen(self, matrix, margin=8):
        gap = matrix.translation - self.eye
        return gap.length < SEEN and (gap.length < 25 or gap.dot(self.look) > -margin)

    def light_up(self, material, strength):
        """What Stylized.shader adds to a sheet of colours: what has withered, the lights that wake up at night and the haze."""
        nodes = material.node_tree.nodes
        # What shines gives back the light of the sun and the lamps; the haze around it is not a light of the scene.
        nodes["Principled BSDF"].inputs["Specular IOR Level"].default_value = .5 if self.fine[0] else 0
        night = self.globals.get("_BerneoxFog", (0, 0, 0, 1))[3]
        nodes["Principled BSDF"].inputs["Emission Strength"].default_value = strength * (.45 + .55 * night)
        glowing = nodes["Principled BSDF"].inputs["Emission Color"].links
        base = nodes["Principled BSDF"].inputs["Base Color"]
        p = Paint(material)
        p.links.new(self.withered(p, base.links[0].from_socket), base)
        self.finish(material, nodes["Principled BSDF"].outputs[0], glowing[0].from_socket if glowing else None, 2.6 * .55 * night * night)

    def build(self):
        data = self.data
        self.eye, self.look = (Vector(TO_BLENDER @ np.array(data["camera"][k])) for k in ("position", "forward"))
        self.light_up(self.atlas, 2.2)
        if self.road:
            self.light_up(self.road, next(m["material"]["glow"] for m in data["models"] if m["model"].startswith("Road_")))
        for info in data["meshes"]:
            parts = data["shapes"].get(info["shape"], {}).get("parts")
            if parts:
                for part in parts:
                    matrix = place(part["matrix"], True)
                    if self.is_seen(matrix) and (part["model"].endswith("_LOD1") or (matrix.translation - self.eye).length < 42):
                        self.add(self.model(part["model"], 0), matrix, self.atlas).visible_shadow = False
                continue
            item = self.add(self.mesh(info["shape"]), place(info["matrix"]), self.material(info["material"]))
            item.visible_camera = not (info["material"] and info["material"]["onlyShadow"])
            item.visible_shadow = info["material"] is None or info["material"]["name"] != "Spark"
        rigs, self.sunlit = {}, []
        for info in data["models"]:
            if info["heldBy"] is not None:
                continue
            matrix = place(info["matrix"], True)
            along_the_road = info["model"].startswith("Road_")
            if not along_the_road and not self.is_seen(matrix, 14):
                continue
            flash = info["material"]["flash"] if info["material"] else (0, 0, 0, 0)
            if info["model"] in characters.CHARACTERS or info["model"] in animals.ANIMALS:
                before = set(bpy.data.actions)
                rig, mesh = characters.make(info["model"], self.atlas) if info["model"] in characters.CHARACTERS else animals.ANIMALS[info["model"]](self.atlas)
                if flash[3] > .02:
                    mesh.data.materials[0] = self.flashed(flash, info["material"])
                elif info["material"] and info["material"].get("dye"):
                    mesh.data.materials[0] = self.dyed(info["material"]["dye"])
                clips = {a.name.split(".")[0]: a for a in bpy.data.actions if a not in before}
                for move in info["moves"] or [{"clip": "Idle", "time": 0, "loops": True, "upper": False}]:
                    clip = clips[move["clip"]]
                    length, at = clip.frame_end - clip.frame_start, max(0, move["time"]) * characters.FPS
                    pose_at(rig, clip, clip.frame_start + (at % length if move["loops"] else min(at, length)), "Spine" if move["upper"] else None)
                for bone in info.get("missing") or ():
                    rig.pose.bones[bone].scale = (.001,) * 3
                rig.matrix_world = matrix
                # In first person the body is only its shadow.
                mesh.visible_camera = not (info["material"] and info["material"]["onlyShadow"])
                # The ambient light of Unity does not know what is in its way.
                mesh.visible_diffuse = mesh.visible_camera
                rigs[tuple(round(v, 3) for v in info["matrix"])] = rig
            elif along_the_road:
                self.add(self.model(info["model"], 0), matrix, self.road)
            else:
                distance = (matrix.translation - self.eye).length
                special = info["material"] and info["material"]["name"] not in ("Props", "Leaves", "Body", "Dyed")
                item = self.add(self.model(info["model"], distance), matrix, self.material(info["material"]) if special else self.painted(info["material"]))
                item.visible_camera = not (info["material"] and info["material"]["onlyShadow"])
                if info["material"] and info["material"].get("sunlit"):
                    self.sunlit.append(item)
        bpy.context.view_layer.update()
        for info in data["models"]:
            rig = rigs.get(tuple(round(v, 3) for v in info["heldBy"])) if info["heldBy"] is not None else None
            if rig is None:
                continue
            bone = rig.matrix_world @ rig.pose.bones[info["hand"]].matrix
            x, y, z = bone.to_3x3().transposed()
            turn = Matrix((x, -z, y)).transposed().to_4x4()
            turn.translation = bone.translation
            item = self.add(self.model(info["model"], 0), turn, self.atlas)
            item.visible_camera = item.visible_diffuse = not (info["material"] and info["material"]["onlyShadow"])

    # -- the picture --------------------------------------------------------------------------
    def sky(self, nodes, links):
        """What Sky.shader paints, as a panorama that only the camera sees."""
        info = self.data["sky"]
        c = {k: np.array(linear(v)[:3]) for k, v in info.items() if isinstance(v, list)}
        wide, tall = 4096, 1024
        u, v = np.meshgrid((np.arange(wide) + .5) / wide, (np.arange(tall) + .5) / tall)
        around, up = -(u - .5) * 2 * math.pi, (v - .5) * math.pi
        x, z, height = np.cos(up) * np.cos(around), np.cos(up) * np.sin(around), np.sin(up)      # Unity axes.

        def smooth(a, b, value):
            t = np.clip((value - a) / (b - a), 0, 1)
            return t * t * (3 - 2 * t)

        def lerp(a, b, t):
            return a + (b - a) * t[..., None]

        def random(i, j):
            value = np.sin(i * 12.9898 + j * 78.233) * 43758.5453
            return value - np.floor(value)

        def noise(a, b):
            i, j = np.floor(a), np.floor(b)
            p, q = a - i, b - j
            p, q = p * p * (3 - 2 * p), q * q * (3 - 2 * q)
            low, high = random(i, j) * (1 - p) + random(i + 1, j) * p, random(i, j + 1) * (1 - p) + random(i + 1, j + 1) * p
            return low * (1 - q) + high * q

        color = lerp(np.broadcast_to(c["_Horizon"], (tall, wide, 3)), c["_Middle"], smooth(0, .22, height))
        color = lerp(color, c["_Top"], smooth(.14, .75, height))
        dome_x, dome_z = x / (1 + np.maximum(height, 0)) * 42, z / (1 + np.maximum(height, 0)) * 42
        i, j = np.floor(dome_x), np.floor(dome_z)
        chance = random(i, j)
        heart_x, heart_z = .2 + .6 * random(i + 7.1, j + 7.1), .2 + .6 * random(i + 3.7, j + 3.7)
        star = np.clip(1 - np.hypot(dome_x - i - heart_x, dome_z - j - heart_z) * 9, 0, 1) * (chance > .72)
        color = color + (star * chance * smooth(.05, .35, height) * info["_Stars"])[..., None]
        way = self.globals["_BerneoxSunWay"]
        facing = np.clip(x * way[0] + height * way[1] + z * way[2], 0, 1)
        disc = smooth(1 - info["_SunSize"] * .055, 1 - info["_SunSize"] * .045, facing)
        halo = (facing ** 24 * .45 + facing ** 5 * .16) * info["_Halo"]
        color = color + c["_Sun"] * halo[..., None]
        seas = smooth(.42, .68, noise(x * 34 + height * 21, z * 34 + height * 21)) * self.globals.get("_BerneoxFog", (0, 0, 0, 0))[3]
        color = lerp(color, c["_Sun"] * (1.5 - .62 * seas)[..., None], disc)
        under, drift = np.maximum(height + .12, .05), self.globals["_BerneoxWind"][2] * .006
        a, b = x / under * 1.1 + drift, z / under * 1.1 + drift
        puff = noise(a, b) * .62 + noise(a * 2.3 + 5, b * 2.3 + 5) * .38
        cloud = smooth(.52, .80, puff) * smooth(.03, .20, height) * info["_Clouds"]
        color = lerp(color, c["_CloudColor"] + c["_Sun"] * halo[..., None] * .6, cloud * .8)
        if info.get("_Aurora"):
            sway = self.globals["_BerneoxWind"][2]
            way_x = x / np.maximum(z, .2)
            fold = way_x * 5 + np.sin(way_x * 7 + sway * .35) * .5
            low = .075 + .03 * np.sin(way_x * 4 + sway * .21) + .012 * np.sin(way_x * 11 - sway * .4)
            curtain = smooth(low, low + .03, height) * (1 - smooth(low + .04, low + .30, height)) * (.45 + .55 * noise(fold * 3 + sway * .12, height * 3))
            tint = lerp(np.array([.10, .95, .52]), np.array([.55, .22, .95]), smooth(0, .17, height - low))
            color = color + tint * (curtain * info["_Aurora"] * .75 * (z > 0))[..., None]
        angle = np.arctan2(x, z)
        far = .055 + np.sin(angle * 3 + .6) * .022 + np.sin(angle * 7 + 2.1) * .012 + np.sin(angle * 17) * .004
        color = lerp(color, c["_Horizon"] * .25 + c["_FarHills"] * .75, 1 - smooth(far - .003, far + .003, height))
        saw = np.abs(angle * 27 - np.floor(angle * 27) - .5) * 2
        tip = np.abs(angle * 43 + .3 - np.floor(angle * 43 + .3) - .5) * 2
        near = .012 + np.sin(angle * 5 + 1) * .010 + (1 - saw) * .012 + (1 - tip) * .008
        color = lerp(color, c["_NearHills"], 1 - smooth(near - .002, near + .002, height))
        color = lerp(color, np.array(self.globals["_BerneoxFogColor"][:3]), 1 - smooth(-.03, .03, height))
        image = bpy.data.images.new("Sky", wide, tall, float_buffer=True, is_data=True)
        image.pixels.foreach_set(np.dstack([color, np.ones((tall, wide))]).astype(np.float32).ravel())
        node = nodes.new("ShaderNodeTexEnvironment")
        node.image = image
        return node.outputs[0]

    def light_without_shadow(self, sun):
        """_Shadowed = 0 in Stylized.shader: a second sun, only for the hands of the first person, that nothing covers."""
        apart = bpy.data.collections.new("Without shadow")
        for item in self.sunlit:
            apart.objects.link(item)
        other = sun.copy()
        other.data = sun.data.copy()
        other.data.use_shadow = False
        bpy.context.collection.objects.link(other)
        other.light_linking.receiver_collection = apart
        rest = bpy.data.collections.new("With shadow")
        for item in self.sunlit:
            rest.objects.link(item)
        for link in rest.collection_objects:
            link.light_linking.link_state = "EXCLUDE"
        sun.light_linking.receiver_collection = rest

    def render(self, path):
        data = self.data
        scene, camera = build.setup_render(int(data["width"] * SCALE), int(data["height"] * SCALE), SAMPLES, False)
        eye, look, up = (Vector(TO_BLENDER @ np.array(data["camera"][k])) for k in ("position", "forward", "up"))
        side = look.cross(up)
        camera.matrix_world = Matrix((side, up, -look)).transposed().to_4x4()
        camera.location = eye
        camera.data.sensor_fit = "VERTICAL"
        camera.data.angle = math.radians(data["camera"]["fieldOfView"])
        camera.data.clip_start = data["camera"].get("near", .3)
        for info in data["lights"]:
            lamp = bpy.data.lights.new("Light", "SUN" if info["type"] == "Directional" else "POINT")
            lamp.color = linear(info["color"])[:3]
            lamp.energy = info["intensity"] * (math.pi if info["type"] == "Directional" else 4 * math.pi ** 2)
            if info["type"] == "Directional":
                lamp.angle = .03
            else:
                lamp.shadow_soft_size = .15
                lamp.use_shadow = False
            item = bpy.data.objects.new("Light", lamp)
            bpy.context.collection.objects.link(item)
            forward = Vector(TO_BLENDER @ np.array(info["forward"]))
            item.matrix_world = forward.to_track_quat("-Z", "Y").to_matrix().to_4x4()
            item.location = TO_BLENDER @ np.array(info["position"])
            if info["type"] == "Directional" and self.sunlit:
                self.light_without_shadow(item)
        nodes, links = scene.world.node_tree.nodes, scene.world.node_tree.links
        # The camera sees the sky; surfaces receive the three ambient colours.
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
        if data["sky"]:
            links.new(self.sky(nodes, links), seen.inputs[0])
        else:
            seen.inputs[0].default_value = linear(data["camera"]["background"])
        links.new(ray.outputs["Is Camera Ray"], mix.inputs[0])
        links.new(ambient.outputs[0], mix.inputs[1])
        links.new(seen.outputs[0], mix.inputs[2])
        links.new(mix.outputs[0], next(n for n in nodes if n.type == "OUTPUT_WORLD").inputs["Surface"])
        # URP has no indirect light, and a mirror is seen only once.
        scene.cycles.max_bounces = scene.cycles.glossy_bounces = 1 if self.fine[2] else 0
        scene.cycles.diffuse_bounces = 0
        scene.cycles.transparent_max_bounces = 12
        scene.cycles.use_denoising = True
        scene.render.filepath = path
        # A stop darker and with more steps, so that what is brighter than white is still there for BerneoxFilm.
        scene.view_settings.exposure = -STOPS
        scene.render.image_settings.color_depth = "16"
        bpy.ops.render.render(write_still=True)
        self.edges(path)

    def edges(self, path):
        """BerneoxEdges, over the finished picture. It works on light, and the file keeps its root."""
        dark = self.globals.get("_BerneoxMist", (0, 0, 0, 0))[3]
        image = bpy.data.images.load(path)
        image.colorspace_settings.name = "Non-Color"
        wide, tall = image.size
        pixels = np.empty(wide * tall * 4, dtype=np.float32)
        image.pixels.foreach_get(pixels)
        pixels = pixels.reshape(tall, wide, 4)
        v, u = np.mgrid[0:tall, 0:wide]
        from_middle = ((u + .5) / wide - .5) ** 2 + ((v + .5) / tall - .5) ** 2
        root = pixels[..., :3]
        light = np.where(root <= .04045, root / 12.92, ((root + .055) / 1.055) ** 2.4) * 2 ** STOPS
        if self.data.get("glow"):
            light = light + halo(np.maximum(light - .86, 0)) * .45
        light *= (1 - dark * np.clip(from_middle * 2.6 - .3, 0, 1))[..., None]
        u = np.minimum(light, 24) * .8
        film = u * (2.51 * u + .03) / (u * (2.43 * u + .59) + .14)
        light = film + (light - film) / (1 + light * light * 60)
        pixels[..., :3] = np.where(light <= .0031308, light * 12.92, 1.055 * np.maximum(light, 1e-6) ** (1 / 2.4) - .055)
        image.pixels.foreach_set(pixels.ravel())
        image.filepath_raw = path
        image.file_format = "PNG"
        image.save()


def halo(light):
    """The glow around what shines, as the bloom of the high level of quality: the same light, wider and wider."""
    total = np.zeros_like(light)
    for wide in (.004, .012, .035):
        kernel = np.arange(-3, 3.01, 6 / max(4, int(light.shape[0] * wide * 6)))
        kernel = np.exp(-kernel * kernel / 2)
        soft = light
        for axis in (0, 1):
            soft = np.apply_along_axis(lambda line: np.convolve(line, kernel / kernel.sum(), "same"), axis, soft)
        total += soft
    return total / 3


def shape_is_ground(points):
    return len(points) > 30 and np.ptp(points[:, 0]) > 15


def pose_at(rig, clip, frame, above=None):
    """Evaluates a clip on one rig without moving the time of the others, or only from one bone up."""
    curves = [c for layer in clip.layers for strip in layer.strips for bag in strip.channelbags for c in bag.fcurves]
    rig.animation_data_clear()
    for curve in curves:
        target, _, name = curve.data_path.rpartition(".")
        if above:
            bone = rig.path_resolve(target).bone
            if bone.name != above and above not in [b.name for b in bone.parent_recursive]:
                continue
        values = getattr(rig.path_resolve(target), name)
        values[curve.array_index] = curve.evaluate(frame)


def look_from(data, x, y, z, yaw, pitch, angle=60):
    yaw, pitch = math.radians(yaw), math.radians(pitch)
    data["camera"].update(position=[x, y, z], fieldOfView=angle, forward=[math.sin(yaw) * math.cos(pitch), -math.sin(pitch), math.cos(yaw) * math.cos(pitch)],
                          up=[math.sin(yaw) * math.sin(pitch), math.cos(pitch), math.cos(yaw) * math.sin(pitch)])


if __name__ == "__main__":
    folder = os.path.abspath(sys.argv[1])
    names = sys.argv[2:] or [os.path.basename(p)[:-5] for p in sorted(glob.glob(os.path.join(folder, "*.json")))]
    for frame in names:
        with open(os.path.join(folder, frame + ".json")) as source:
            content = json.load(source)
        content["folder"] = folder
        if EYE:
            look_from(content, *EYE)
        stage = Stage(content)
        stage.build()
        stage.render(os.path.join(folder, os.environ.get("VIEW_NAME", frame) + ".view.png"))
