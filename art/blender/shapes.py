"""
Mesh helpers: every face takes a tile of the atlas, every vertex can take bone weights.

Vertex colours carry data for the shaders of the game: red is how much the wind moves a vertex,
green how much light reaches it (1 in the open) and blue how much it trembles, as leaves do.
"""
import contextlib
import math
import random
import bpy
from mathutils import Matrix, Vector
from atlas import PROPS, tile_rect


# Pieces smaller than this are not seen from where the simple version is used.
TINY, THIN = .07, .045


class Builder:
    def __init__(self, low=False, sheet=PROPS):
        self.sheet = sheet      # the atlas that its faces are painted with
        self.swap = {}          # tiles that are painted as another, such as the leaves of a pine under the snow
        self.low = low          # the version for far away: rounder things have fewer sides and details are left out
        self.verts, self.faces, self.uvs, self.weights = [], [], [], []
        self.wind, self.light, self.tremble = [], [], []
        self.normals = {}       # vertex: direction it is lit from
        self.clump = {}         # vertex: centre of the clump of leaves it belongs to
        self.rounded = []       # one flag per face: smooth surfaces share the normal of their vertices
        self.smooth = False
        self.solids, self.lamps, self.marks = [], [], {}
        self.frame, self.heading = Matrix(), 0      # where the next pieces are placed

    # -- low level ---------------------------------------------------------------------
    def vert(self, co, weight=None):
        self.verts.append(self.frame @ Vector(co))
        self.weights.append(weight or {})
        self.wind.append(0.0)
        self.light.append(1.0)
        self.tremble.append(0.0)
        return len(self.verts) - 1

    @contextlib.contextmanager
    def at(self, position, turn=0, lean=(0, 0)):
        """Everything added inside is moved and turned (degrees) as a group."""
        frame, heading = self.frame, self.heading
        self.frame = frame @ Matrix.Translation(position) @ euler((lean[0], lean[1], turn))
        self.heading = heading + turn
        yield self
        self.frame, self.heading = frame, heading

    # -- what the game needs to know besides the shape ------------------------------------
    def solid(self, center, size, turn=0):
        """Box that stops people, zombies and the camera."""
        self.solids.append((tuple(self.frame @ Vector(center)), tuple(size), self.heading + turn))

    def lamp(self, position, tone="warm", radius=8, power=2.0):
        self.lamps.append((tuple(self.frame @ Vector(position)), tone, radius, power))

    def mark(self, name, position, turn=0):
        """Named place: a spot to search, a chimney that smokes, a perch for a bird."""
        self.marks.setdefault(name, []).append((tuple(self.frame @ Vector(position)), self.heading + turn))

    # -- painting: every method works on the vertices added since `start` ------------------
    def here(self):
        return len(self.verts)

    def breeze(self, start, amount, low, high, power=1.6, tremble=0.0):
        """Wind that grows from nothing at `low` to `amount` (metres) at `high`."""
        for i in range(start, len(self.verts)):
            t = min(1, max(0, (self.verts[i].z - low) / max(high - low, 1e-6)))
            self.wind[i] = min(1, amount * t ** power)
            self.tremble[i] = min(1, tremble * t)

    def shade(self, start, how):
        for i in range(start, len(self.verts)):
            self.light[i] = min(1, max(0, self.light[i] * how(self.verts[i])))

    def ground_shade(self, start, height=.5, dark=.55):
        """Soft contact shadow near the ground."""
        self.shade(start, lambda p: dark + (1 - dark) * min(1, max(0, p.z) / height))

    def face_up(self, start=0):
        """Thin leaves take the light of the sky from both sides."""
        for i in range(start, len(self.verts)):
            self.normals.setdefault(i, Vector((0, 0, 1)))

    def puff(self, start, center, up=.35):
        """Lights a crown as one soft volume and not as hundreds of flat pieces."""
        for i in range(start, len(self.verts)):
            away = self.verts[i] - Vector(center)
            self.normals[i] = (away.normalized() + Vector((0, 0, up))).normalized() if away.length > 1e-4 else Vector((0, 0, 1))

    def face(self, indices, tile, uv=None):
        """Adds a face. Without explicit coordinates it is fitted to the tile along its longest side."""
        u0, v0, wide, tall = tile_rect(self.swap.get(tile, tile), self.sheet)
        points = [self.verts[i] for i in indices]
        if uv is None:
            edge = max((points[(i + 1) % len(points)] - points[i] for i in range(len(points))), key=lambda e: e.length)
            normal = (points[1] - points[0]).cross(points[2] - points[0])
            if edge.length < 1e-6 or normal.length < 1e-9:
                uv = [(0, 0)] * len(points)
            else:
                u_axis = edge.normalized()
                v_axis = normal.normalized().cross(u_axis)
                flat = [(p.dot(u_axis), p.dot(v_axis)) for p in points]
                low = (min(f[0] for f in flat), min(f[1] for f in flat))
                span = max(max(f[0] for f in flat) - low[0], 1e-6), max(max(f[1] for f in flat) - low[1], 1e-6)
                # Keep the grain in proportion: thin faces use a thin strip of the tile.
                height = min(1, max(.22, span[1] / span[0] * 1.4))
                shift = (hash((round(low[0], 2), round(low[1], 2))) % 100) / 100 * (1 - height)
                uv = [((a - low[0]) / span[0], shift + (b - low[1]) / span[1] * height) for a, b in flat]
        self.faces.append(list(indices))
        self.rounded.append(self.smooth)
        self.uvs.append([(u0 + min(max(u, 0), 1) * wide, v0 + min(max(v, 0), 1) * tall) for u, v in uv])

    # -- shapes ------------------------------------------------------------------------
    def box(self, center, size, tile, rotation=(0, 0, 0), taper=1, weight=None, ends=None):
        """Axis-aligned box, then rotated (degrees). `taper` scales the top; `ends` changes the tile of the X ends."""
        if self.low and max(size) < TINY:
            return
        matrix = Matrix.Translation(center) @ euler(rotation)
        hx, hy, hz = (s / 2 for s in size)
        corners = [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz)]
        corners += [(x * taper, y * taper, hz) for x, y, _ in corners]
        ids = [self.vert(matrix @ Vector(c), weight) for c in corners]
        for quad, side in (((3, 2, 1, 0), 0), ((4, 5, 6, 7), 0), ((0, 1, 5, 4), 0), ((2, 3, 7, 6), 0), ((1, 2, 6, 5), 1), ((3, 0, 4, 7), 1)):
            self.face([ids[i] for i in quad], ends if ends and side else tile)

    def loft(self, rings, tiles, sides=8, caps=True, twist=0, cap_tile=None):
        """
        Skin over a list of rings: (centre, radius x, radius y, weight). A frame that follows the
        path keeps the sections perpendicular to it.
        """
        ids = []
        centers = [Vector(r[0]) for r in rings]
        if self.low:
            thick = max(max(r[1], r[2]) for r in rings)
            if (centers[-1] - centers[0]).length + 2 * thick < TINY:
                return
            sides, caps = (3, False) if thick < THIN else (max(4, (sides + 1) // 2), caps)
        for i, (center, rx, ry, weight) in enumerate(rings):
            along = centers[min(i + 1, len(rings) - 1)] - centers[max(i - 1, 0)]
            along = along.normalized() if along.length > 1e-6 else Vector((0, 0, 1))
            side = Vector((1, 0, 0)) if abs(along.x) < .9 else Vector((0, 1, 0))
            depth = along.cross(side).normalized()
            side = depth.cross(along).normalized()
            ring = []
            for s in range(sides):
                a = 2 * math.pi * (s + .5) / sides + twist * i
                ring.append(self.vert(Vector(center) + side * math.cos(a) * rx + depth * math.sin(a) * ry, weight))
            ids.append(ring)
        for i in range(len(ids) - 1):
            tile = tiles[min(i, len(tiles) - 1)] if isinstance(tiles, (list, tuple)) else tiles
            for s in range(sides):
                n = (s + 1) % sides
                u = [s / sides, (s + 1) / sides]
                v = [i / (len(ids) - 1), (i + 1) / (len(ids) - 1)]
                self.face((ids[i][s], ids[i][n], ids[i + 1][n], ids[i + 1][s]), tile, [(u[0], v[0]), (u[1], v[0]), (u[1], v[1]), (u[0], v[1])])
        if caps:
            first = tiles[0] if isinstance(tiles, (list, tuple)) else tiles
            last = tiles[-1] if isinstance(tiles, (list, tuple)) else tiles
            circle = [(.5 + .5 * math.cos(2 * math.pi * s / sides), .5 + .5 * math.sin(2 * math.pi * s / sides)) for s in range(sides)]
            self.face(list(reversed(ids[0])), cap_tile or first, list(reversed(circle)))
            self.face(ids[-1], cap_tile or last, circle)

    def tube(self, start, end, r0, r1, tile, sides=7, weight=None, cap_tile=None):
        self.loft([(start, r0, r0, weight), (end, r1, r1, weight)], tile, sides, cap_tile=cap_tile)

    def blob(self, center, radius, tiles, rng, rough=.18, detail=1, weight=None, floor=None):
        """Rounded lump with facets. `tiles` goes from the underside to the top."""
        mesh = bpy.data.meshes.new("blob")
        import bmesh
        bm = bmesh.new()
        if self.low:
            # The same luck as in the detailed version, so that everything after it stays where it was.
            luck, faces = random.Random(rng.random()), 20 * 4 ** detail
            for _ in range(faces // 2 + 2 + faces * 2 - 1):
                rng.random()
            rng, detail = luck, detail - 1
        bmesh.ops.create_icosphere(bm, subdivisions=max(1, detail + 1), radius=1)
        bm.to_mesh(mesh)
        bm.free()
        radius = Vector(radius) if hasattr(radius, "__len__") else Vector((radius,) * 3)
        ids = []
        for v in mesh.vertices:
            scale = 1 + rng.uniform(-rough, rough)
            p = Vector(center) + Vector((v.co.x * radius.x, v.co.y * radius.y, v.co.z * radius.z)) * scale
            if floor is not None:
                p.z = max(p.z, floor)
            ids.append(self.vert(p, weight))
        for polygon in mesh.polygons:
            height = (sum(mesh.vertices[i].co.z for i in polygon.vertices) / 3 + 1) / 2
            tile = tiles[min(int(height * len(tiles)), len(tiles) - 1)] if isinstance(tiles, (list, tuple)) else tiles
            corner = rng.random() * .4, rng.random() * .4
            self.face([ids[i] for i in polygon.vertices], tile, [corner, (corner[0] + .55, corner[1]), (corner[0] + .28, corner[1] + .55)])
        bpy.data.meshes.remove(mesh)

    def boughs(self, z, radius, height, tiles, rng, points=9, droop=.22, offset=(0, 0)):
        """One layer of a conifer: a star-shaped skirt whose tips hang down."""
        top = self.vert((offset[0], offset[1], z + height))
        middle = self.vert((offset[0], offset[1], z + height * .16))
        turn = rng.random() * math.pi
        rim = []
        for i in range(points * 2):
            a = turn + math.pi * i / points
            tip = i % 2 == 0
            r = radius * (rng.uniform(.9, 1.1) if tip else rng.uniform(.6, .7))
            lift = z - (droop * radius * rng.uniform(.8, 1.2) if tip else -height * .1)
            rim.append(self.vert((offset[0] + math.cos(a) * r, offset[1] + math.sin(a) * r, lift)))
        for i in range(points * 2):
            n = (i + 1) % (points * 2)
            shade = tiles[1 + (i // 2) % 2]
            self.face((rim[i], rim[n], top), shade, [(0, 0), (.3, 0), (.15, 1)] if i % 2 else [(.5, 0), (.8, 0), (.65, 1)])
            self.face((rim[n], rim[i], middle), tiles[0], [(0, 0), (.3, 0), (.15, 1)])

    # -- result ------------------------------------------------------------------------
    def merge(self, other, position, turn=0, scale=1.0):
        """Adds another builder where it is wanted. What grows is drawn apart, because it shades and bends itself whole."""
        first, spin = len(self.verts), euler((0, 0, turn))
        for i, p in enumerate(other.verts):
            self.vert(Vector(position) + spin @ (p * scale))
            self.wind[-1], self.light[-1], self.tremble[-1] = other.wind[i], other.light[i], other.tremble[i]
            if i in other.normals:
                self.normals[first + i] = (self.frame.to_3x3() @ (spin.to_3x3() @ other.normals[i])).normalized()
        self.faces += [[first + i for i in face] for face in other.faces]
        self.uvs += other.uvs
        self.rounded += other.rounded

    def cut(self, bones, centre):
        """A copy of the faces that follow some bones, moved so that `centre` becomes its origin."""
        share = [sum(value for bone, value in weights.items() if bone in bones) / max(sum(weights.values()), 1e-6) for weights in self.weights]
        piece, known = Builder(), {}
        for face, uv, rounded in zip(self.faces, self.uvs, self.rounded):
            if sum(share[i] for i in face) / len(face) < .5:
                continue
            for i in face:
                if i in known:
                    continue
                known[i] = len(piece.verts)
                piece.verts.append(self.verts[i] - Vector(centre))
                piece.weights.append({})
                piece.wind.append(self.wind[i])
                piece.light.append(self.light[i])
                piece.tremble.append(self.tremble[i])
                if i in self.normals:
                    piece.normals[known[i]] = self.normals[i]
            piece.faces.append([known[i] for i in face])
            piece.uvs.append(uv)
            piece.rounded.append(rounded)
        return piece

    def build(self, name, material, smooth=False):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata([tuple(v) for v in self.verts], [], self.faces)
        layer = mesh.uv_layers.new(name="UVMap")
        loop = 0
        for uv in self.uvs:
            for pair in uv:
                layer.data[loop].uv = pair
                loop += 1
        mesh.materials.append(material)
        data = mesh.color_attributes.new(name="Data", type="FLOAT_COLOR", domain="CORNER")
        faces = [(p[1] - p[0]).cross(p[2] - p[0]) for p in ([self.verts[i] for i in face] for face in self.faces)]
        shared = {}
        for face, normal, rounded in zip(self.faces, faces, self.rounded):
            if rounded or smooth:
                for i in face:
                    # Seams have two vertices in the same place, so the place is what counts.
                    key = tuple(round(c, 4) for c in self.verts[i])
                    shared[key] = shared.get(key, Vector()) + normal
        normals, loop = [], 0
        for face, normal, rounded in zip(self.faces, faces, self.rounded):
            for i in face:
                data.data[loop].color = (self.wind[i], self.light[i], self.tremble[i], 1)
                loop += 1
                soft = self.normals.get(i) or ((rounded or smooth) and shared[tuple(round(c, 4) for c in self.verts[i])]) or normal
                normals.append(soft.normalized() if soft.length > 1e-9 else Vector((0, 0, 1)))
        mesh.normals_split_custom_set(normals)
        item = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(item)
        groups = {}
        for index, weights in enumerate(self.weights):
            for bone, value in weights.items():
                if bone not in groups:
                    groups[bone] = item.vertex_groups.new(name=bone)
                groups[bone].add([index], value, "REPLACE")
        return item


def euler(degrees):
    return Matrix.Rotation(math.radians(degrees[2]), 4, "Z") @ Matrix.Rotation(math.radians(degrees[1]), 4, "Y") @ Matrix.Rotation(math.radians(degrees[0]), 4, "X")


def seeded(name):
    return random.Random("berneox " + name)
