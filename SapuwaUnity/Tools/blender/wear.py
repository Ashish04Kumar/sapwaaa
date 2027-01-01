"""Sapuwa's clothes: red cap, saffron turban, chequered gamchha, garland of marigolds, necklace of marbles.
    (Unity: CastBuilder.WriteDummy writes the standing body)
    blender -b --factory-startup -P wear.py -- <sapuwa_stands.obj> <folder Art/Props/Wear> [pictures]
Everything is laid on the standing body; Editor/CastWear.cs then ties it to his bones.
Marigolds and marbles wear the picture of the fair (mela.py). Places are written as in Unity (x east, y up, z north)."""
import bpy, sys, math, random, os
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
args = sys.argv[sys.argv.index('--') + 1:]; stands, out = args[:2]
here = os.path.dirname(os.path.abspath(__file__)); src = open(here + '/bazaar.py').read()
def part(a, b): return src[src.index(a):src.index(b)]
N = 1024; rng = np.random.default_rng(12); random.seed(12)
col = np.zeros((N, N, 3), np.float32); hgt = np.zeros((N, N), np.float32); CELL = {}
exec(part('def noise(', 'def put('))
C = lambda *a: np.array(a, np.float32)
def cell(name, x, y, c, h): n = c.shape[0]; CELL[name] = (x, y, n, n); col[y:y + n, x:x + n] = np.clip(c, 0, 1); hgt[y:y + n, x:x + n] = h

# --- the picture: woven cloth ---
y, x = np.mgrid[0:512, 0:512].astype(np.float32); weave = .5 + .25 * np.sin(x * 1.57) * np.sign(np.sin(y * .785)) + .25 * np.sin(y * 1.57)
def worn(n): return (.84 + .26 * noise(512, 512, n)[..., None]) * (.93 + .10 * weave[..., None])
cell('red', 0, 512, C(.70, .055, .05) * worn(5), weave * 1.5)
gold = (y > 440) & (y < 492) | (y > 412) & (y < 424); zig = np.abs(((x / 32) % 1) - .5) * 2 * 30 + 450
c = np.where(gold[..., None], C(.93, .70, .22), C(.95, .42, .045)); c = np.where(((np.abs(y - zig) < 5) & (y > 440))[..., None], C(.62, .07, .08), c)
cell('saffron', 512, 512, c * worn(6), weave * 1.5 + gold * 2)
# the gamchha: red and white check, a broad border at both ends (left and right)
a = ((x // 32) % 2).astype(int); b = ((y // 32) % 2).astype(int); c = np.where((a + b == 2)[..., None], C(.70, .06, .07), np.where((a + b == 1)[..., None], C(.88, .46, .42), C(.95, .92, .86)))
c = np.where((((x // 32) % 4 == 1) & (np.abs(x % 32 - 16) < 2))[..., None], C(.22, .10, .10), c); end = (x < 40) | (x > 471); c = np.where(end[..., None], C(.70, .06, .07), c); c = np.where(((np.abs(x - 20) < 4) | (np.abs(x - 491) < 4))[..., None], C(.95, .92, .86), c)
cell('check', 0, 0, c * worn(5), weave * 1.5)
cell('gold', 512, 0, (C(.92, .66, .20) * (.85 + .25 * noise(512, 512, 6)[..., None])), noise(512, 512, 30, 2))
gx = np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1); gy = np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)
nrm = np.dstack([-gx * .4, -gy * .4, np.ones_like(gx)]); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
for name, a in (('wear_BaseColor', col), ('wear_Normal', nrm * .5 + .5)):
    i = bpy.data.images.new(name, N, N, alpha=False); i.colorspace_settings.name = 'Non-Color' if 'Normal' in name else 'sRGB'
    i.pixels.foreach_set(np.dstack([a, np.ones((N, N), np.float32)]).astype(np.float32).ravel())
    png = 'Normal' in name; i.file_format = 'PNG' if png else 'JPEG'; i.filepath_raw = f'{out}/textures/{name}.{"png" if png else "jpg"}'; i.save(quality=92) if not png else i.save()

# --- the body ---
pts, faces, mat = [], {'arm': [], 'rest': []}, ''
for l in open(stands):
    p = l.split()
    if p[0] == 'v': pts.append(tuple(float(k) for k in p[1:4]))
    elif p[0] == 'usemtl': mat = p[1]
    elif p[0] == 'f': faces['arm' if mat == 'arm' else 'rest'].append(tuple(int(k) - 1 for k in p[1:4]))
body = BVHTree.FromPolygons(pts, faces['rest'])
def V(*a): return Vector(a)

# --- shapes ---
def outward(s, ref, first=0, sign=1):
    """the faces added since "first" shall look away from a point (Unity draws only the front of a face)"""
    v = np.array(s.v, float); t = 0.
    for q in s.f[first:]: a, b, c = v[q[0]], v[q[1]], v[q[2]]; n = np.cross(b - a, c - a); d = np.cross(c - a, v[q[3]] - a); t += np.dot(n + d, v[q].mean(0) - np.array(ref[:]))
    if t * sign < 0: s.f[first:] = [q[::-1] for q in s.f[first:]]; s.uv[first:] = [q[::-1] for q in s.uv[first:]]
def ball(s, c, *a, **k): i = len(s.f); s.ball(c, *a, **k); outward(s, c, i)
exec(part('class Shape', 'mats = {'))
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
mats = {n: bpy.data.materials.new(n) for n in ('wear', 'mela', 'mela_shine')}
WEAR = CELL; MELA = {'genda': (256, 256, 256, 256), **{'kancha%d' % i: (512 + 128 * i, 128, 128, 128) for i in range(3)}}
P0 = (0, 0, 0); made = []
def write(name, s, mat):
    o = s.make(name, P0, mats[mat]); made.append(o)
    for q in bpy.data.objects: q.select_set(q == o)
    bpy.context.view_layer.objects.active = o
    print('WEAR', name, sum(len(p.vertices) - 2 for p in o.data.polygons), 'triangles')
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_tspace=False, path_mode='STRIP')

# the head: a tilted plane behind the brows; "round" gives the skull's outline in it
yaw = math.atan2(.2032 - .1971, .0963 + .0387)          # his face looks a little to one side
F = V(-math.sin(-yaw), 0, math.cos(yaw)); R = V(math.cos(yaw), 0, math.sin(-yaw)); U = V(0, 1, 0)
TILT = math.radians(24); f = F * math.cos(TILT) + U * math.sin(TILT); up = U * math.cos(TILT) - F * math.sin(TILT); M0 = V(.022, 1.612, .070)
def round_(h, more, steps=48):
    """the outline of the skull h above the plane; where nothing is hit, what the neighbours say"""
    c = M0 + up * h; r = []
    for i in range(steps):
        a = i / steps * 6.2832; d = R * math.cos(a) + f * math.sin(a); hit = body.ray_cast(c + d * .4, -d, .4); r.append((hit[0] - c).dot(d) if hit[0] else .03)
    r = np.array(r)
    for _ in range(3): r = np.maximum(r, (np.roll(r, 1) + np.roll(r, -1)) / 2)
    r = sum(np.roll(r, k) for k in range(-2, 3)) / 5
    return r + more
def at(h, r, a): return M0 + up * h + (R * math.cos(a) + f * math.sin(a)) * r
def ring(r, u): k = (u % 1) * len(r); i = int(k) % len(r); q = k - int(k); return r[i] * (1 - q) + r[(i + 1) % len(r)] * q

# red cap with a peak
CELL = WEAR; s = Shape(); r0 = round_(.0, .010); r1 = round_(.03, .012); r0 = np.maximum(r0, r1 * .98); TOPH = .112
print('WEAR skull', r0.min(), r0.max())
def dome(u, v, k=1.):
    w = v * math.pi / 2; q = ring(r0, u); seam = 1 - .012 * max(0, 1 - abs(((u * 6) % 1) - .5) * 14)
    return at(TOPH * k * math.sin(w) ** .95, q * k * (max(math.cos(w), 0) ** .62) * seam, u * 6.2832)
s.grid(42, 9, dome, 'red', True, (0, 1), (0, 1)); outward(s, M0); i = len(s.f); s.grid(42, 2, lambda u, v: dome(1 - u, v * .3, .965), 'red', True, (0, 1), (0, .3)); outward(s, M0, i, -1)
def band(u, v): p = at(-.004 + .020 * v, ring(r0, u) + .0035, u * 6.2832); return p
i = len(s.f); s.grid(42, 1, band, 'red', True, (0, 1), (0, .08)); outward(s, M0, i)
def peak(u, v, low=0.):
    a = math.pi / 2 + (u - .5) * 2.0; q = ring(r0, a / 6.2832); reach = .088 * math.sin(math.pi * (.06 + .88 * u)) ** .55
    side = (u - .5) * 2; return at(.006 - low - reach * v * (.34 + .10 * v) * (1 - .8 * side * side), q + reach * v, a)
i = len(s.f); s.grid(14, 4, peak, 'red', True, (0, 1), (0, .35)); outward(s, M0 - U * 9, i); i = len(s.f); s.grid(14, 4, lambda u, v: peak(1 - u, v, .005), 'red', True, (0, 1), (.4, .7)); outward(s, M0 + U * 9, i); i = len(s.f); s.grid(14, 1, lambda u, v: peak(u, 1, .005 * (1 - v)), 'red', True, (0, 1), (0, .03)); outward(s, M0, i)
ball(s, at(TOPH, 0, 0), .010, 'red', 8, 4, (1, .6, 1), tilt=(0, 0)); write('Topi', s, 'wear')

# saffron turban: bands laid over each other, a fan at the side, a tail behind
s = Shape(); base = np.maximum(round_(.0, .008), round_(.03, .008) * .98)
def wrap(h, grow, thick, lean, ph, v0):
    def P(u, v):
        a = u * 6.2832; w = v * 6.2832; fold = 1 + .10 * math.sin(w * 5 + a * 2 + ph)
        q = ring(base, u) + grow + thick * .62 * math.cos(w) * fold; return at(h + lean * math.sin(a + ph) + thick * math.sin(w) * fold, q, a)
    i = len(s.f); s.grid(36, 12, lambda u, v: P(u, 1 - v), 'saffron', True, (0, 1), v0); k = len(s.f)
    # seen from the middle of the roll: one slice tells for all
    for j in range(i, k):
        v = np.array([s.v[q] for q in s.f[j]], float); u = ((j - i) % 36 + .5) / 36; c = at(h + lean * math.sin(u * 6.2832 + ph), ring(base, u) + grow, u * 6.2832)
        if np.dot(np.cross(v[1] - v[0], v[2] - v[0]) + np.cross(v[2] - v[0], v[3] - v[0]), v.mean(0) - np.array(c[:])) < 0: s.f[j] = s.f[j][::-1]; s.uv[j] = s.uv[j][::-1]
wrap(.006, .012, .024, .006, .4, (.05, .55)); wrap(.034, .020, .026, .012, 2.2, (.1, .7)); wrap(.060, .014, .027, .014, 4.1, (0, .5)); wrap(.084, -.004, .027, .010, 5.6, (.1, .6)); wrap(.103, -.034, .024, .006, 1.3, (0, .5))
s.grid(24, 4, lambda u, v: at(.098 + .034 * math.sin(v * 1.5708), (ring(base, u) - .03) * math.cos(v * 1.5708), u * 6.2832), 'saffron', True, (0, 1), (0, .6)); outward(s, M0, len(s.f) - 96)
def fan(u, v, back=0):
    a = 1.0; b = (u - .5) * 1.35; base_ = at(.082, ring(base, a / 6.2832) * .80, a); pleat = .007 * math.sin(u * 6.2832 * 5)
    d = R * math.cos(a) + f * math.sin(a); side = d.cross(up); L = .012 + .125 * v; return base_ + up * (L * math.cos(b)) + side * (L * math.sin(b)) + d * (pleat * v + .018 * v - back)
s.grid(20, 4, fan, 'saffron', True, (0, .6), (.35, 1)); s.grid(20, 4, lambda u, v: fan(1 - u, v, .002), 'saffron', True, (0, .6), (.35, 1))
def lay(p, off, tries=3):
    """pushes a point out of the body until it is "off" away from it"""
    p = Vector(p)
    for _ in range(tries):
        q, n, i, d = body.find_nearest(p)
        if (p - q).dot(n) < off: p = q + n * off
    return p
def tail(u, v, back=0):
    a = -math.pi / 2 + .25; top = at(.012, ring(base, a / 6.2832) + .018, a); w = (u - .5) * (.05 + .035 * v)
    p = top + R * w - U * (.098 * v) - F * (.040 * v) + F * (.008 * math.sin(u * 14 + v * 3)); return lay(p, .010 - back)
s.grid(10, 9, tail, 'saffron', True, (0, .25), (1, 0)); s.grid(10, 9, lambda u, v: tail(1 - u, v, .003), 'saffron', True, (0, .25), (1, 0)); write('Pagdi', s, 'wear')

# round the neck: the line on which scarf and garlands lie. The chest looks a little to one side, too
TURN = math.radians(-9.); MID = V(.0, 0, -.062)
def chest(x, y, z): return MID + V(x * math.cos(TURN) - z * math.sin(TURN), y, x * math.sin(TURN) + z * math.cos(TURN))
def curve(keys, n):
    k = np.array([chest(*p)[:] for p in keys]); k = np.vstack([2 * k[0] - k[1], k, 2 * k[-1] - k[-2]]); pts_ = []
    for i in range(1, len(k) - 2):
        for t in np.linspace(0, 1, 24, endpoint=False): pts_.append(.5 * (2 * k[i] + (k[i + 1] - k[i - 1]) * t + (2 * k[i - 1] - 5 * k[i] + 4 * k[i + 1] - k[i + 2]) * t * t + (3 * k[i] - k[i - 1] - 3 * k[i + 1] + k[i + 2]) * t ** 3))
    pts_.append(k[-2]); return even(np.array(pts_), n)
def even(p, n):
    d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); t = np.linspace(0, d[-1], n); return np.stack([np.interp(t, d, p[:, i]) for i in range(3)], 1)
def settle(p, off, rounds=12, closed=False):
    """onto the body, smoothed between"""
    for _ in range(rounds):
        q = p.copy(); q[1:-1] = (p[:-2] + p[1:-1] * 2 + p[2:]) / 4
        p = np.array([lay(k, off)[:] for k in q])
    return p
def strip(pts_, wide, off, name, folds, thick):
    """a folded cloth along a line: its width lies flat on the body"""
    n = len(pts_); rows = []
    for i in range(n):
        p = Vector(pts_[i]); t = (Vector(pts_[min(i + 1, n - 1)]) - Vector(pts_[max(i - 1, 0)])).normalized(); q, nn, _, _ = body.find_nearest(p); side = t.cross(nn).normalized(); rows.append((p, side, nn))
    for _ in range(4): rows = [rows[0]] + [(rows[i][0], (rows[i - 1][1] + rows[i][1] * 2 + rows[i + 1][1]).normalized(), (rows[i - 1][2] + rows[i][2] * 2 + rows[i + 1][2]).normalized()) for i in range(1, n - 1)] + [rows[-1]]
    m = 12
    def P(i, j, back):
        p, side, nn = rows[i]; u = j / m; w = wide(i / (n - 1)); free = abs(i / (n - 1) - .5) * 2
        q = p + side * ((u - .5) * w); q = lay(q, off, 2); return q + nn * (thick * (.5 + .5 * math.sin(u * 6.2832 * folds + 2.2 * math.sin(i * .16))) * (1.25 - .45 * free) + (0 if back else .004))
    s.grid(n - 1, m, lambda u, v: P(round(u * (n - 1)), round(v * m), False), name, True, (0, 1), (0, .9))
    s.grid(n - 1, m, lambda u, v: P(round((1 - u) * (n - 1)), round(v * m), True), name, True, (1, 0), (0, .9))
s = Shape()
g = curve([(-.115, 1.03, .090), (-.112, 1.18, .108), (-.114, 1.31, .112), (-.118, 1.42, .03), (-.085, 1.455, -.075), (0, 1.455, -.115), (.085, 1.455, -.075), (.118, 1.42, .03), (.114, 1.31, .112), (.110, 1.20, .108), (.106, 1.11, .095)], 54)
g = settle(g, .008, 5); strip(g, lambda k: .074 + .030 * abs(k - .5) * 2, .006, 'check', 3, .013); write('Gamchha', s, 'wear')

def beads(keys, r, gap, off, name, squash, bump, nu, nv):
    p = settle(curve(keys, 60), off, 8); L = np.linalg.norm(np.diff(p, axis=0), axis=1).sum(); n = int(L / gap)
    for _ in range(6): p = even(np.array([lay(k, off)[:] for k in p]), n)        # no gap where the line jumps over the corner of the collar
    for i, k in enumerate(p[:-1]): ball(s, k, r * (1 + .07 * math.sin(i * 2.4)), name(i), nu, nv, squash, bump=bump)
    return p
def loop(low, wide): return [(.0, low, .100), (-wide * .62, low + .075, .100), (-wide * .98, low + .20, .096), (-wide, 1.34, .100), (-.112, 1.42, .02), (-.08, 1.45, -.075), (0, 1.452, -.112), (.08, 1.45, -.075), (.112, 1.42, .02), (wide, 1.34, .100), (wide * .98, low + .20, .096), (wide * .62, low + .075, .100), (.0, low, .100)]
CELL = MELA; s = Shape(); p = beads(loop(1.05, .115), .0235, .034, .020, lambda i: 'genda', (1, .86, 1), .10, 8, 5)
low = min(p, key=lambda k: k[1]); [ball(s, (low[0], low[1] - .030 - i * .030, low[2] + .004), .026 - i * .004, 'genda', 8, 5, (1, .8, 1), bump=.1) for i in range(3)]; write('Maala', s, 'mela')
s = Shape(); beads(loop(1.17, .108), .0155, .0305, .014, lambda i: 'kancha%d' % (i % 3), (1, 1, 1), 0, 10, 6); write('Sona', s, 'mela_shine')

if len(args) > 2:
    sys.path.insert(0, os.path.dirname(stands)); import view
    d = view.dummy(stands); pics = {'wear': f'{out}/textures/wear_BaseColor.jpg', 'mela': f'{out}/../Mela/textures/mela_BaseColor.jpg', 'mela_shine': f'{out}/../Mela/textures/mela_BaseColor.jpg'}
    view.TEX = True
    for n, m in mats.items():
        m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(pics[n])); m.node_tree.nodes.active = t
    for o in made:
        for q in made: q.hide_render = q != o
        neck = o.name in ('Gamchha', 'Maala', 'Sona'); view.shots(f'{args[2]}/wear_{o.name}', (.02, 1.28 if neck else 1.6, .0), .7 if neck else .56, ((0, -1, 0), (1, 0, 0), (-.7, -.7, .3), (-.5, .8, .35)))
