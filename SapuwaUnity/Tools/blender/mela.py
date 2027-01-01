"""Things of missions 9 to 12: loudspeaker on its pole, box of laddoos, money box, page, stage of the fair, tin trunk, marbles.
    mela_text.sh <signs>;  blender -b --factory-startup -P mela.py -- <signs> <folder Art/Props/Mela>
One picture for the small things (made here, no foreign pictures); the stage wears the cloth and wood of the bazaar.
The shapes are those of bazaar.py. Places are written as in Unity (x east, y up, z north)."""
import bpy, sys, math, random, os
import numpy as np
signs, out = sys.argv[-2:]
here = os.path.dirname(os.path.abspath(__file__)); src = open(here + '/bazaar.py').read()
N = 1024; rng = np.random.default_rng(9); random.seed(9)
col = np.zeros((N, N, 3), np.float32); hgt = np.zeros((N, N), np.float32)
CELL = {}
def part(a, b): return src[src.index(a):src.index(b)]
exec(part('def noise(', 'def put('))
def put(x, y, c, h=None):
    H, W = c.shape[:2]; col[y:y + H, x:x + W] = np.clip(c, 0, 1)
    if h is not None: hgt[y:y + H, x:x + W] = h
C = lambda *a: np.array(a, np.float32)
def cell(name, x, y, w, h): CELL[name] = (x, y, w, h); return x, y
def pic(n):
    i = bpy.data.images.load(f'{signs}/{n}.png'); return np.array(i.pixels[:], np.float32).reshape(i.size[1], i.size[0], 4)[..., :3]
def YX(h, w): return np.mgrid[0:h, 0:w].astype(np.float32)

# --- the picture ---
a = pic('mela'); put(*cell('mela', 0, 768, 1024, 256), a * (.82 + .28 * noise(256, 1024, 5)[..., None]), noise(256, 1024, 9, 2) * 5)
# painted tin of the trumpet: grey green, worn to bare metal here and there
w = noise(256, 256, 7); worn = np.clip((w - .60) / .05, 0, 1)[..., None]
put(*cell('tin', 0, 512, 256, 256), C(.50, .58, .52) * (.80 + .3 * noise(256, 256, 4)[..., None]) * (1 - worn) + C(.40, .33, .27) * worn, w * 3)
put(*cell('steel', 256, 512, 256, 256), C(.66, .67, .68) * (.80 + .22 * noise(256, 256, 3)[..., None]) * (.96 + .05 * np.sin(YX(256, 256)[0] * .8))[..., None], noise(256, 256, 20, 2))
# trunk: blue paint, a yellow border, a red flower with leaves in the middle
y, x = YX(256, 256); b = C(.07, .25, .46) * (.80 + .34 * noise(256, 256, 5)[..., None]); e = ((np.minimum(np.minimum(x, 255 - x), np.minimum(y, 255 - y)) > 14) & (np.minimum(np.minimum(x, 255 - x), np.minimum(y, 255 - y)) < 21))[..., None]
r = np.hypot(x - 128, y - 128); t = np.arctan2(y - 128, x - 128); petal = (r < 30 + 15 * np.cos(t * 6))[..., None]; leaf = ((r > 40) & (r < 52 + 22 * np.cos(t * 4 + .8)))[..., None]
b = np.where(leaf, C(.16, .48, .20), b); b = np.where(petal, C(.78, .12, .14), b); b = np.where((r < 11)[..., None], C(.95, .76, .18), b); b = np.where(e, C(.88, .68, .20), b)
put(*cell('trunk', 512, 512, 256, 256), b, noise(256, 256, 12, 2) * 2)
p = noise(256, 256, 5); scr = np.clip((noise(256, 256, 22, 2) - .70) / .05, 0, 1)[..., None]
put(*cell('blue', 768, 512, 256, 256), C(.07, .25, .46) * (.72 + .4 * p[..., None]) * (1 - scr) + C(.42, .36, .30) * scr, p * 3)
# laddoo: many small grains
g = noise(256, 256, 40, 1); put(*cell('laddoo', 0, 256, 256, 256), C(.94, .55, .09) * (.58 + .62 * g[..., None]) * (.86 + .28 * noise(256, 256, 4)[..., None]), g * 8)
g = noise(256, 256, 26, 2); put(*cell('genda', 256, 256, 256, 256), (C(.96, .48, .03) * (1 - g[..., None]) + C(1., .74, .10) * g[..., None]) * (.55 + .7 * noise(256, 256, 40, 1)[..., None]), g * 12)
# a page of the diary: lines, a red margin, writing that nobody can read
c = C(.93, .88, .72) * (.90 + .14 * noise(256, 256, 4)[..., None]); y, x = YX(256, 256)
c = np.where(((y % 20) < 1.4)[..., None], C(.55, .66, .76), c); c = np.where((np.abs(x - 42) < 1.2)[..., None], C(.80, .30, .28), c)
for row in range(1, 11):
    q = 54.
    while q < 200 + rng.random() * 40:
        L = 8 + rng.random() * 26; k = np.arange(int(q), int(min(q + L, 244))); base = row * 20 + 6
        for s in range(3):
            yy = (base + 4.5 * np.sin(k * (.55 + .2 * s) + rng.random() * 6) * rng.random() + s).astype(int); c[yy, k] = C(.14, .16, .34)
        c[base + 7:base + 9, k] = C(.14, .16, .34); q += L + 7                       # the bar over Hindi letters
put(*cell('page', 512, 256, 256, 256), c)
put(*cell('pink', 768, 256, 256, 256), C(.82, .16, .40) * (.84 + .24 * noise(256, 256, 6)[..., None]), noise(256, 256, 30, 2))
for i, n in enumerate(('chanda', 'laddoo')): a = pic(n); put(*cell('sign_' + n, 256 * i, 0, 256, 128), a * (.84 + .24 * noise(128, 256, 5)[..., None]))
a = pic('amma'); put(*cell('sign_amma', 0, 128, 512, 128), a * (.84 + .24 * noise(128, 512, 5)[..., None]))
# marbles: a coloured twist in glass
for i, (a, b, d) in enumerate(((C(.10, .55, .30), C(.75, .95, .70), C(.98, .85, .25)), (C(.08, .32, .72), C(.72, .90, .98), C(.95, .95, .95)), (C(.78, .20, .08), C(.99, .80, .50), C(.99, .93, .40)))):
    y, x = YX(128, 128); s = np.sin(x / 128 * 6.2832 * 2 + y / 128 * 7 + 1.5 * noise(128, 128, 4)[...])[..., None]
    put(*cell('kancha%d' % i, 512 + 128 * i, 128, 128, 128), np.where(s > .55, d, np.where(s > -.1, b, a)) * (.85 + .2 * noise(128, 128, 5)[..., None]))
y, x = YX(128, 512); ring = .5 + .5 * np.sin((y / 128 * 7 + noise(128, 512, 3, 2) * 5) * 6.28)
put(*cell('wood', 512, 0, 512, 128), C(.40, .28, .18) * (.62 + .30 * ring + .3 * noise(128, 512, 16, 2))[..., None], ring * 2)
gx = np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1); gy = np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)
nrm = np.dstack([-gx * .5, -gy * .5, np.ones_like(gx)]); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
for name, a in (('mela_BaseColor', col), ('mela_Normal', nrm * .5 + .5)):
    i = bpy.data.images.new(name, N, N, alpha=False); i.colorspace_settings.name = 'Non-Color' if 'Normal' in name else 'sRGB'
    i.pixels.foreach_set(np.dstack([a, np.ones((N, N), np.float32)]).astype(np.float32).ravel())
    png = 'Normal' in name; i.file_format = 'PNG' if png else 'JPEG'; i.filepath_raw = f'{out}/textures/{name}.{"png" if png else "jpg"}'; i.save(quality=92) if not png else i.save()

# --- shapes ---
exec(part('class Shape', 'mats = {'))
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
mats = {n: bpy.data.materials.new(n) for n in ('mela', 'mela_shine', 'bazaar')}
SMALL = (N, CELL); BAZAAR = (2048, {**{n: (512 * i, 1536, 512, 512) for i, n in enumerate(('red', 'blue', 'yellow', 'green'))}, 'wood': (0, 1024, 512, 512), 'bamboo': (512, 1024, 512, 512), 'jute': (1536, 1024, 512, 512), **{'dup%d' % (i + 1): (512 * i, 0, 512, 256) for i in range(4)}})
def atlas(a): globals()['N'], globals()['CELL'] = a
def write(name, group):
    for o in bpy.data.objects: o.select_set(o in group)
    bpy.context.view_layer.objects.active = group[0]
    print('MELA', name, {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in group})
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_tspace=False, path_mode='STRIP')
P0 = (0, 0, 0)

def trumpet(s, c, yaw, pitch=-6., k=1.):
    """a horn loudspeaker: a flared bell, the bell inside it and the driver behind"""
    ca, sa, cp, sp = math.cos(math.radians(yaw)), math.sin(math.radians(yaw)), math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
    def T(r, a, z):
        x, y = r * math.cos(a), r * math.sin(a); y, z = y * cp + z * sp, z * cp - y * sp; return c[0] + k * (x * ca + z * sa), c[1] + k * y, c[2] + k * (z * ca - x * sa)
    prof = [(.055, -.20), (.06, -.02), (.075, .06), (.105, .14), (.155, .21), (.225, .265), (.235, .275), (.215, .262), (.14, .19), (.07, .10), (.03, .04)]
    for (r0, z0), (r1, z1) in zip(prof, prof[1:]): s.grid(18, 1, lambda u, v: T(r0 + (r1 - r0) * v, u * 6.2832, z0 + (z1 - z0) * v), 'tin', True, (0, 1), (max(0, z0 + .2) / .5, max(0, z1 + .2) / .5))
    for prof, n in (([(0, -.34), (.085, -.34), (.095, -.32), (.095, -.20), (.055, -.19)], 'steel'), ([(.052, .02), (.045, .13), (0, .15)], 'steel')):
        for (r0, z0), (r1, z1) in zip(prof, prof[1:]): s.grid(12, 1, lambda u, v: T(r0 + (r1 - r0) * v, u * 6.2832, z0 + (z1 - z0) * v), n)
s = Shape(); TOP = 3.55
s.pole((0, -.1, 0), (0, TOP + .25, 0), .062, 'wood', 9, .045)
for y in (.9, 2.3): s.pole((0, y, 0), (0, y + .05, 0), .066, 'steel', 9)
s.pole((-.30, TOP - .1, 0), (.30, TOP - .1, 0), .026, 'wood', 6)
trumpet(s, (-.24, TOP + .08, -.20), 205); trumpet(s, (.24, TOP + .08, -.20), 155); trumpet(s, (0, TOP - .28, .24), 10, k=.85)
def wire(pts, r=.008):
    for a, b in zip(pts, pts[1:]): s.pole(a, b, r, 'steel', 4)
wire([(.06, TOP + .05, -.05), (.08, 2.9, .0), (.072, 2., .02), (.075, 1.35, -.03)])
s.box((0, 1.16, -.10), (.24, .34, .12), 'blue'); s.box((0, 1.24, -.165), (.13, .10, .012), 'steel')
for x in (-.05, .05): s.pole((x, 1.08, -.155), (x, 1.08, -.18), .018, 'steel', 8)
s.grid(1, 1, lambda u, v: (.44 * (u - .5) * 2, 1.58 + .22 * v, -.075), 'sign_amma', False); s.grid(1, 1, lambda u, v: (.44 * (.5 - u) * 2, 1.58 + .22 * v, -.055), 'wood', False)
write('Bhompu', [s.make('Bhompu', P0, mats['mela'])])

# fifty laddoos in an open box
s = Shape(); B, H = .21, .11
for x, z, a, b in ((0, -B, B, 0), (0, B, B, 0), (-B, 0, 0, B), (B, 0, 0, B)):
    sx, sz = (1 if z < 0 else -1), (1 if x > 0 else -1)
    name = 'sign_laddoo' if x == 0 else 'pink'
    s.grid(1, 1, lambda u, v: (x + a * (2 * u - 1) * sx, H * v, z + b * (2 * u - 1) * sz), name, False)
    s.grid(1, 1, lambda u, v: ((x + a * (1 - 2 * u) * sx) * .965, H * v, (z + b * (1 - 2 * u) * sz) * .965), 'pink', False)
s.box((0, .006, 0), (2 * B, .012, 2 * B), 'pink')
box = s.make('Box', P0, mats['mela'])
items = []
for k, n in enumerate((5, 4, 3)):
    gap = .076
    for i in range(n):
        for j in range(n): items.append((.045 + k * .052 + random.uniform(0, .004), ((i - (n - 1) / 2) * gap, (j - (n - 1) / 2) * gap)))
s = Shape(); items.sort(key=lambda t: round(t[0], 2))
for y, (x, z) in items: s.ball((x, y, z), .037, 'laddoo', 8, 5, (1, .94, 1), bump=.03)
print('MELA laddoos', len(items)); write('Laddoo_Box', [box, s.make('Laddoos', P0, mats['mela'])])

# the money box: a round tin with a slot and a handle
s = Shape(); R, H = .125, .24
s.lathe(P0, [(0, .0), (R, .0), (R, H)], 'steel', 20); s.lathe(P0, [(R + .006, H - .05), (R + .008, H), (R * .9, H + .022), (0, H + .028)], 'tin', 20)
s.box((0, H + .029, 0), (.075, .004, .012), 'blue')
for a, b in (((-.05, H + .02, .06), (-.05, H + .065, .06)), ((-.05, H + .065, .06), (.05, H + .065, .06)), ((.05, H + .065, .06), (.05, H + .02, .06))): s.pole(a, b, .006, 'steel', 5)
def label(u, v): a = (u - .5) * 1.9 - math.pi / 2; return (R + .003) * math.cos(a), .05 + .115 * v, (R + .003) * math.sin(a)
s.grid(10, 1, label, 'sign_chanda'); write('Chanda_Box', [s.make('Chanda', P0, mats['mela_shine'])])

# one page, bent by the wind; drawn from both sides
s = Shape()
def sheet(u, v): x, z = (u - .5) * .26, (v - .5) * .36; return x, .035 * math.sin(u * 3.1) + .03 * math.sin(v * 4.4 + .5), z
s.grid(5, 6, sheet, 'page'); write('Page', [s.make('Page', P0, mats['mela'])])

# trunk, and its lid that turns round the back edge
W, D, H = .86, .48, .36
s = Shape()
def plate(c, a, b, name, mid=(0, H / 2, 0)):
    """painted plates look away from the middle of the trunk, the bare ones inside look at it"""
    first = len(s.f); s.grid(1, 1, lambda u, v: tuple(c[i] + a[i] * (2 * u - 1) + b[i] * (2 * v - 1) for i in range(3)), name, False); s.out(mid, first)
    if name in ('tin', 'wood'): s.f[first:] = [q[::-1] for q in s.f[first:]]; s.uv[first:] = [q[::-1] for q in s.uv[first:]]
plate((0, H / 2, -D / 2), (W / 2, 0, 0), (0, H / 2, 0), 'trunk'); plate((0, H / 2, D / 2), (-W / 2, 0, 0), (0, H / 2, 0), 'blue')
plate((W / 2, H / 2, 0), (0, 0, D / 2), (0, H / 2, 0), 'blue'); plate((-W / 2, H / 2, 0), (0, 0, -D / 2), (0, H / 2, 0), 'blue'); plate((0, .03, 0), (W / 2, 0, 0), (0, 0, D / 2), 'wood')
q = .985
plate((0, H / 2, -D / 2 * q), (-W / 2, 0, 0), (0, H / 2, 0), 'tin'); plate((0, H / 2, D / 2 * q), (W / 2, 0, 0), (0, H / 2, 0), 'tin'); plate((W / 2 * q, H / 2, 0), (0, 0, -D / 2), (0, H / 2, 0), 'tin'); plate((-W / 2 * q, H / 2, 0), (0, 0, D / 2), (0, H / 2, 0), 'tin')
for x in (-1, 1):
    for z in (-1, 1): s.box((x * W / 2, H / 2, z * D / 2), (.03, H, .03), 'steel')
    s.pole((x * (W / 2 + .03), .2, -.07), (x * (W / 2 + .03), .2, .07), .009, 'steel', 6)
s.box((0, H - .06, -D / 2 - .012), (.07, .09, .02), 'steel')
base = s.make('Trunk', P0, mats['mela_shine'])
s = Shape(); s.box((0, .035, -D / 2), (W + .03, .07, D + .03), 'blue'); plate((0, .0712, -D / 2), (W / 2 * .96, 0, 0), (0, 0, D / 2 * .96), 'trunk', (0, 0, -D / 2)); s.box((0, .0, -D - .018), (.06, .07, .012), 'steel')
write('Trunk', [base, s.make('Lid', (0, H, D / 2), mats['mela_shine'])])

group = []
for i in range(3):
    s = Shape(); s.ball(P0, 1., 'kancha%d' % i, 12, 8, tilt=(0, .4)); group.append(s.make('Kancha_%d' % i, P0, mats['mela_shine']))
write('Kancha', group)

# the stage: boards on posts, a red cloth round it, scarves behind, strings of marigolds, steps on its left
atlas(BAZAAR); s = Shape(); W, D, H = 5.2, 2.7, .46; n = 9
for k in range(n): s.box((0, H - .02, -D / 2 + (k + .5) * D / n), (W, .04, D / n - .01))
def skirt(a, b, m):
    L = math.hypot(b[0] - a[0], b[1] - a[1]); nx, nz = (b[1] - a[1]) / L, -(b[0] - a[0]) / L
    def f(u, v): w = .028 * math.sin(u * L * 15) * (.25 + .75 * v) + .012; return a[0] + (b[0] - a[0]) * u + nx * w, H - .01 - (H - .03) * v, a[1] + (b[1] - a[1]) * u + nz * w
    s.grid(m, 1, f, 'red', True, (0, min(1, L / 4)), (1, .55))
skirt((-W / 2, -D / 2), (W / 2, -D / 2), 60); skirt((W / 2, -D / 2), (W / 2, D / 2), 30); skirt((-W / 2, D / 2), (-W / 2, -D / 2), 30)
BACK = 3.05
for x in (-W / 2 + .05, 0, W / 2 - .05): s.pole((x, -.05, D / 2 - .06), (x, BACK, D / 2 - .06), .038, r2=.03)
for y in (BACK - .06, 2.05): s.pole((-W / 2 - .1, y, D / 2 - .08), (W / 2 + .1, y, D / 2 - .08), .024)
for i in range(8):
    wide = W / 8; x = -W / 2 + (i + .5) * wide; ph = random.random() * 6
    s.grid(8, 5, lambda u, v: (x + (u - .5) * wide * 1.03, 2.08 - 1.6 * v, D / 2 - .13 + .035 * math.sin(u * 12.6 + ph) * (.4 + .6 * v)), ('yellow', 'dup1', 'yellow', 'dup3')[i % 4], v=(1, .1), u=(0, .5))
for i in range(2): s.box((-W / 2 - .22 - .26 * i, (H - .15 * (i + 1)) / 2, .2), (.28, H - .15 * (i + 1), 1.1))
stage = s.make('Stage', P0, mats['bazaar'])
# a table with a cloth down to the ground
s = Shape(); w, d, h = 1.7, .62, .86
s.box((0, h - .02, 0), (w, .04, d))
def over(u, v):
    a = u * 4; k = int(min(a, 3.999)); f = a - k; c = [(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2), (-w / 2, -d / 2)]; x = c[k][0] + (c[k + 1][0] - c[k][0]) * f; z = c[k][1] + (c[k + 1][1] - c[k][1]) * f
    o = 1.015 + .035 * v * (1 + .6 * math.sin(u * 75)); return x * o, h + .004 - (h - .02) * v, z * (o + .03 * v)
s.grid(64, 3, over, 'yellow', v=(1, .1), u=(0, 1)); s.grid(1, 1, lambda u, v: ((u - .5) * w * 1.01, h + .006, (v - .5) * d * 1.01), 'yellow', False, (0, .9), (.3, .9))
table = s.make('Table', (3.75, 0, -.55), mats['bazaar'])
atlas(SMALL); s = Shape()
s.grid(1, 1, lambda u, v: (3.3 * (u - .5), 2.16 + .82 * v, D / 2 - .15), 'mela', False)
def garland(a, b, sag, r=.045, m=16):
    def f(u, v):
        t = v; w = r * (1 + .22 * math.sin(v * 110)); an = u * 6.2832
        d = np.array(b, float) - np.array(a, float); e = d / np.linalg.norm(d); q = np.cross(e, (0, 0, 1) if abs(e[2]) < .9 else (0, 1, 0)); q /= np.linalg.norm(q); p = np.cross(e, q)
        c = np.array(a, float) + d * t; c[1] -= sag * 4 * t * (1 - t); return c + (q * math.cos(an) + p * math.sin(an)) * w
    s.grid(6, m, f, 'genda', True, (0, .5), (0, 1))
z = -D / 2 - .05
for i in range(4): x = -W / 2 + i * W / 4; garland((x, H + .0, z), (x + W / 4, H + .0, z), .20)
for i in range(4): x = -W / 2 + i * W / 4; garland((x, BACK - .03, D / 2 - .17), (x + W / 4, BACK - .03, D / 2 - .17), .16)
for x in (-W / 2, W / 2): garland((x, BACK, D / 2 - .15), (x, .55, D / 2 - .15), 0, m=26)
for i in range(3): garland((3.75 - .85 + i * .567, .85, -.55 - .36), (3.75 - .85 + (i + 1) * .567, .85, -.55 - .36), .13, .035, 10)
write('Stage', [stage, table, s.make('Flowers', P0, mats['mela'])])
