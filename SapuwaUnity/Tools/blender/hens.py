"""Hens, a rooster and the bamboo basket they live under (mission 14). All made here.
    blender -b --factory-startup -P hens.py -- <folder Art/Props/Murgi> [preview.png]
Each bird is a body, a head with its neck and one leg (used twice); the game moves them. Places as in Unity (x east, y up, z ahead)."""
import bpy, sys, math, random, os
import numpy as np
args = sys.argv[sys.argv.index('--') + 1:]; out = args[0]
src = open(os.path.dirname(os.path.abspath(__file__)) + '/bazaar.py').read()
N = 512; rng = np.random.default_rng(14); random.seed(14)
col = np.zeros((N, N, 3), np.float32); CELL = {}
def part(a, b): return src[src.index(a):src.index(b)]
exec(part('def noise(', 'def put(')); exec(part('class Shape', 'mats = {'))
C = lambda *a: np.array(a, np.float32)
def put(name, i, c): x, y = i % 4 * 128, i // 4 * 128; CELL[name] = (x, y, 128, 128); col[y:y + 128, x:x + 128] = np.clip(c, 0, 1)
y, x = np.mgrid[0:128, 0:128].astype(np.float32)
def feathers(a, b, n=7):
    """rows of round feathers, each darker at its root, light at its rim"""
    best = np.zeros((128, 128), np.float32); s = 128 / n
    for row in range(-1, 2 * n + 2):
        cx = (np.round((x - row % 2 * s / 2) / s)) * s + row % 2 * s / 2; d = np.hypot(x - cx, (y - row * s / 2) * .8) / (s * .62)
        best = np.where(d < 1, d, best)
    k = (best ** 2)[..., None]; return (a * (1 - k) + b * k) * (.82 + .3 * noise(128, 128, 5)[..., None])
put('white', 0, feathers(C(.72, .66, .56), C(.95, .91, .82)))
put('brown', 1, feathers(C(.30, .12, .04), C(.66, .32, .11)))
sp = (noise(128, 128, 14, 2) > .58)[..., None]; put('black', 2, np.where(sp, C(.80, .76, .68), feathers(C(.05, .05, .05), C(.17, .16, .15))))
put('gold', 3, feathers(C(.62, .24, .03), C(.98, .66, .14), 9))
put('green', 4, (C(.02, .07, .06) * (1 - x[..., None] / 127) + C(.07, .28, .22) * x[..., None] / 127) * (.8 + .4 * noise(128, 128, 6)[..., None]))
put('red', 5, C(.78, .07, .05) * (.8 + .35 * noise(128, 128, 9)[..., None]))
put('yellow', 6, C(.86, .58, .16) * (.78 + .36 * noise(128, 128, 9)[..., None]) * (.9 + .12 * np.sin(y * .7))[..., None])
put('eye', 7, np.where((np.hypot(x - 64, y - 64) < 30)[..., None], C(.02, .02, .02), C(.90, .50, .10)))
put('bamboo', 8, C(.66, .48, .24) * (.66 + .5 * noise(128, 128, 5)[..., None]) * (.94 + .08 * np.sin(x * .9))[..., None]); CELL['wood'] = CELL['bamboo']
i = bpy.data.images.new('murgi_BaseColor', N, N, alpha=False); i.pixels.foreach_set(np.dstack([col, np.ones((N, N), np.float32)]).ravel()); i.file_format = 'JPEG'; i.filepath_raw = out + '/textures/murgi_BaseColor.jpg'; i.save(quality=92)

for o in list(bpy.data.objects): bpy.data.objects.remove(o)
mat = bpy.data.materials.new('murgi'); made = []
def loft(s, rings, name, n=10):
    first = len(s.f)
    def P(u, v):
        k = min(int(v * (len(rings) - 1) + 1e-6), len(rings) - 1); z, y_, rx, ry, *back = rings[k]; a = u * 6.2832
        return rx * math.cos(a), y_ + ry * math.sin(a), z + (back[0] if back else 0) * math.sin(a)
    s.grid(n, len(rings) - 1, P, name); mid = rings[len(rings) // 2]; s.out((0, mid[1], mid[0]), first)
def strip(s, pts, wide, name, side=(1, 0, 0)):
    """a feather along some points"""
    def P(u, v): k = min(int(v * (len(pts) - 1) + 1e-6), len(pts) - 1); w = wide * math.sin((.12 + .80 * v) * math.pi) * (2 * u - 1); return tuple(pts[k][j] + side[j] * w for j in range(3))
    s.grid(1, len(pts) - 1, P, name)

def bird(kind, feather, neck, cock=False):
    s = Shape()
    loft(s, [(.207, .245, 0, 0), (.203, .245, .028, .032), (.18, .24, .062, .07), (.11, .22, .096, .10), (.02, .212, .107, .108), (-.07, .225, .094, .095), (-.14, .262, .062, .068), (-.195, .305, .018, .03)], feather)
    for q in (-1, 1):
        first = len(s.f); s.ball((q * .088, .235, -.005), .1, feather, 8, 4, (.32, .62, 1.18), (0, 0)); s.out((0, .22, 0), first)
        strip(s, [(q * .105, .245, -.07), (q * .100, .25, -.14), (q * .085, .262, -.19)], .03, feather, (0, 1, 0))
    if cock:
        for k in range(7):
            a = (k - 3) / 3; L = .30 - .05 * abs(a)
            strip(s, [(a * .03, .27, -.14), (a * .05, .27 + L * .75, -.20), (a * .075, .27 + L * 1.02, -.29), (a * .09, .27 + L * .78, -.40), (a * .10, .27 + L * .38, -.45)], .034, 'green', (.55, .25 * (1 if k % 2 else -1), 0) if k % 2 else (.15, .3, .5))
    else:
        for k in range(5):
            a = (k - 2) / 2; strip(s, [(a * .02, .26, -.13), (a * .05, .345, -.20), (a * .075, .41 - .02 * abs(a), -.245)], .042, feather, (.3, .25, .6))
    made.append(s.make(kind + '_Body', (0, 0, 0), mat))
    # neck and head; they turn where the neck leaves the body
    k = 1.15 if cock else 1.; s = Shape(); Y = lambda v: .25 + (v - .25) * k
    loft(s, [(.10, .235, .07, .05), (.135, .285, .062, .046, .01), (.165, .335, .042, .036, .008), (.182, .385, .032, .032), (.19, Y(.42), .033, .032)], neck)
    s.ball((0, Y(.425), .198), .041, neck, 9, 6, (.88, .95, 1.1), (0, 0))
    first = len(s.f); s.grid(6, 1, lambda u, v: (.014 * math.cos(u * 6.2832) * (1 - v), Y(.418) + .013 * math.sin(u * 6.2832) * (1 - v) - .006 * v, .236 + .036 * v), 'yellow'); s.out((0, Y(.418), .24), first)
    big = 1.7 if cock else 1.
    for q in (-.004, .004):
        s.grid(6, 1, lambda u, v: (q, Y(.452) + big * v * (.030 * abs(math.sin(u * 9.42)) + .012), .165 + .068 * u), 'red', False)
    for q in (-1, 1):
        s.ball((q * .011, Y(.385) - .012 * (big - 1), .228), .015 * big, 'red', 5, 4, (.5, 1.25, .8), (0, 0))
        s.ball((q * .033, Y(.432), .212), .0095, 'eye', 6, 4, (.5, 1, 1), (0, 0))
    made.append(s.make(kind + '_Head', (0, 0, 0), mat))

bird('White', 'white', 'white'); bird('Brown', 'brown', 'gold'); bird('Black', 'black', 'black'); bird('Cock', 'brown', 'gold', True)
s = Shape()
s.pole((0, .02, 0), (0, -.065, -.012), .024, 'brown', 6, .014); s.pole((0, -.06, -.012), (0, -.148, .006), .0085, 'yellow', 5)
for a in (-32, 0, 32): s.pole((0, -.148, .004), (.05 * math.sin(math.radians(a)), -.155, .004 + .055 * math.cos(math.radians(a))), .0065, 'yellow', 4, .003)
s.pole((0, -.148, .004), (0, -.155, -.03), .006, 'yellow', 4, .003)
made.append(s.make('Leg', (0, 0, 0), mat))
# the basket: a dome of split bamboo
s = Shape(); R, H = .62, .66; prof = lambda v: (R * math.cos(v * 1.38) ** .8, H * math.sin(v * 1.5708))
for k in range(14):
    a = k / 14 * 6.2832; p = [(prof(v / 6)[0] * math.cos(a), prof(v / 6)[1], prof(v / 6)[0] * math.sin(a)) for v in range(7)]
    for q, w in zip(p, p[1:]): s.grid(3, 1, lambda u, v: tuple(q[j] + (w[j] - q[j]) * v + ((math.cos(a) * math.cos(u * 6.2832), 0, math.sin(a) * math.cos(u * 6.2832))[j] + (-math.sin(a) * math.sin(u * 6.2832), 0, math.cos(a) * math.sin(u * 6.2832))[j]) * .011 for j in range(3)), 'bamboo')
for v in (.02, .22, .42, .62, .80):
    r, h = prof(v); first = len(s.f)
    s.grid(28, 3, lambda u, w: ((r + .012 * math.cos(w * 6.2832)) * math.cos(u * 6.2832), h + .016 * math.sin(w * 6.2832), (r + .012 * math.cos(w * 6.2832)) * math.sin(u * 6.2832)), 'bamboo', True, (0, 1), (0, .2))
s.lathe((0, H - .03, 0), [(.16, 0), (.10, .035), (0, .05)], 'bamboo', 12)
made.append(s.make('Basket', (0, 0, 0), mat))
for o in bpy.data.objects: o.select_set(o in made)
bpy.context.view_layer.objects.active = made[0]
print('HENS', {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in made})
bpy.ops.export_scene.fbx(filepath=out + '/Murgi.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_tspace=False, path_mode='STRIP')

if len(args) > 1:
    mat.use_nodes = True; t = mat.node_tree; im = t.nodes.new('ShaderNodeTexImage'); im.image = i; b = t.nodes['Principled BSDF']; t.links.new(im.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .85
    leg = bpy.data.objects['Leg']
    for k, n in enumerate(('White', 'Brown', 'Black', 'Cock')):
        for p in ('_Body', '_Head'): bpy.data.objects[n + p].location = (-(k * .55 - .85), 0, 0)
        for q in (-.045, .045): l = leg.copy(); bpy.context.collection.objects.link(l); l.location = (-(k * .55 - .85) + q, 0, .155)
        for o in bpy.data.objects:
            if o.name in (n + '_Body', n + '_Head'): o.rotation_euler = (0, 0, 0)
    leg.hide_render = True; bpy.data.objects['Basket'].location = (-1.75, .2, 0)
    bpy.ops.mesh.primitive_plane_add(size=12); g = bpy.data.materials.new('g'); g.use_nodes = True; g.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.30, .17, .09, 1); bpy.context.object.data.materials.append(g)
    sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sun.data.energy = 3.5; sun.data.angle = .05; sun.rotation_euler = (.9, .25, .7); bpy.context.collection.objects.link(sun)
    sc = bpy.context.scene; sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.55, .68, .85, 1)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); bpy.context.collection.objects.link(cam); cam.location = (1.1, -3.0, 1.15); cam.data.lens = 42
    from mathutils import Vector
    cam.rotation_euler = (Vector((-.35, 0, .28)) - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.camera = cam
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.device = 'CPU'; sc.render.resolution_x = 1200; sc.render.resolution_y = 560; sc.render.filepath = args[1]; bpy.ops.render.render(write_still=True)
