"""The small market: one picture for everything (made here, no foreign pictures) and the stalls.
    python3 bazaar_text.py <signs>;  blender -b --factory-startup -P bazaar.py -- <signs> <folder Art/Props/Bazaar>
All places are written as in Unity (x east, y up, z north), seen from the middle of the market."""
import bpy, sys, math, random
import numpy as np
signs, out = sys.argv[-2:]
N = 2048; rng = np.random.default_rng(4); random.seed(4)
col = np.zeros((N, N, 3), np.float32); hgt = np.zeros((N, N), np.float32)          # row 0 = bottom

def noise(h, w, cells, octaves=4):
    a = np.zeros((h, w), np.float32); k = 1.; t = 0.
    for o in range(octaves):
        n = cells * 2 ** o; g = rng.random((n + 1, n + 1)).astype(np.float32); g[-1] = g[0]; g[:, -1] = g[:, 0]
        y = np.linspace(0, n, h, endpoint=False); x = np.linspace(0, n, w, endpoint=False)
        yi = y.astype(int); xi = x.astype(int); fy = (y - yi)[:, None]; fx = (x - xi)[None]; fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
        a += k * ((g[yi][:, xi] * (1 - fx) + g[yi][:, xi + 1] * fx) * (1 - fy) + (g[yi + 1][:, xi] * (1 - fx) + g[yi + 1][:, xi + 1] * fx) * fy); t += k; k *= .5
    return a / t
def put(x, y, c, h=None):
    H, W = c.shape[:2]; col[y:y + H, x:x + W] = np.clip(c, 0, 1)
    if h is not None: hgt[y:y + H, x:x + W] = h
C = lambda *a: np.array(a, np.float32)
CELL = {}
def cell(name, x, y, w, h): CELL[name] = (x, y, w, h); return x, y
Y, X = np.mgrid[0:512, 0:512].astype(np.float32)

def cloth(a, b, wide, border=None):
    s = ((X // wide) % 2)[..., None]
    c = a * s + b * (1 - s)
    if border is not None: e = ((Y < 34) | ((Y > 46) & (Y < 54)))[..., None]; c = np.where(e, border, c)
    dirt = noise(512, 512, 4)[..., None]; fold = noise(512, 512, 7, 2)[..., None]
    weave = ((X % 4 < 2) ^ (Y % 4 < 2)).astype(np.float32)
    c = c * (.80 + .26 * dirt) * (.94 + .06 * weave[..., None]) + C(.10, .07, .03) * (dirt > .62) * (dirt - .62) * 1.6
    return c, weave * .25 + fold[..., 0] * 9
for i, (n, a, b, w, e) in enumerate([('red', C(.70, .13, .10), C(.90, .84, .70), 64, None), ('blue', C(.13, .27, .50), C(.88, .85, .74), 64, None),
        ('yellow', C(.93, .60, .13), C(.90, .54, .10), 32, C(.62, .10, .12)), ('green', C(.16, .40, .22), C(.88, .85, .70), 48, None)]):
    put(*cell(n, 512 * i, 1536, 512, 512), *cloth(a, b, w, e))
# planks along u: eight strips
c = np.zeros((512, 512, 3), np.float32); h = np.zeros((512, 512), np.float32)
for k in range(8):
    g = noise(64, 512, 3, 2); y = np.linspace(0, 1, 64)[:, None]; ring = .5 + .5 * np.sin((y * 9 + g * 5 + k) * 6.28)
    fine = rng.random((64, 1)).astype(np.float32) * .5 + noise(64, 512, 16, 2) * .5
    t = C(.40, .27, .17) * (.72 + .10 * (k * 5 % 8) / 2)
    c[k * 64:k * 64 + 64] = t * (.62 + .30 * ring + .34 * fine)[..., None]; h[k * 64:k * 64 + 64] = ring * 2 + fine * 2
    c[k * 64:k * 64 + 3] *= .45
put(*cell('wood', 0, 1024, 512, 512), c, h)
# bamboo along v, four joints
v = Y / 512 * 4; d = np.abs(v - np.round(v)); joint = np.exp(-(d / .025) ** 2); streak = noise(512, 512, 24, 2) * .4 + noise(512, 512, 5, 3) * .6
put(*cell('bamboo', 512, 1024, 512, 512), (C(.66, .53, .28) * (.72 + .5 * streak[..., None])) * (1 - .45 * joint[..., None]), joint * 6 + streak * 2)
# basket: over and under
u8 = (X // 32).astype(int); v8 = (Y // 24).astype(int); over = ((u8 + v8) % 2).astype(np.float32)
lx = np.sin((X % 32) / 32 * math.pi); ly = np.sin((Y % 24) / 24 * math.pi); bh = np.where(over > 0, ly ** .6, lx ** .6 * .7)
put(*cell('basket', 1024, 1024, 512, 512), C(.62, .43, .22) * (.42 + .62 * bh[..., None]) * (.8 + .4 * noise(512, 512, 12, 3)[..., None]), bh * 7)
# jute
w = ((X // 5 + Y // 5) % 2) * .5 + rng.random((512, 512)).astype(np.float32) * .35
put(*cell('jute', 1536, 1024, 512, 512), C(.56, .44, .28) * (.62 + .36 * w[..., None]) * (.78 + .44 * noise(512, 512, 5)[..., None]), w * 3)
# things to eat: 256 pixels each
Y2, X2 = np.mgrid[0:256, 0:256].astype(np.float32) / 256
def skin(a, b, cells, spots=0., spot=C(0, 0, 0), top=None):
    n = noise(256, 256, cells)[..., None]; c = a * (1 - n) + b * n
    if spots: c = np.where((noise(256, 256, 40, 1) > 1 - spots)[..., None], spot, c)
    if top is not None: e = np.clip((Y2 - .84) / .08, 0, 1)[..., None]; c = c * (1 - e) + top * e
    return c
leaf = C(.16, .33, .09)
fruit = [('tomato', skin(C(.78, .10, .04), C(.88, .24, .06), 3, top=leaf)), ('orange', skin(C(.93, .42, .04), C(.96, .55, .08), 4, .16, C(.84, .35, .03), C(.35, .42, .10))),
 ('aloo', skin(C(.58, .42, .24), C(.72, .56, .34), 6, .12, C(.36, .24, .13))), ('baingan', skin(C(.20, .06, .22), C(.30, .10, .32), 3, top=leaf)),
 ('mirchi', skin(C(.66, .04, .03), C(.84, .12, .05), 4, top=leaf)), ('bhindi', skin(C(.24, .44, .12), C(.40, .58, .20), 6)),
 ('lemon', skin(C(.90, .76, .12), C(.94, .84, .26), 5, .10, C(.80, .66, .08))), ('onion', skin(C(.56, .16, .26), C(.74, .34, .40), 5))]
for i, (n, c) in enumerate(fruit): put(*cell(n, 256 * i, 768, 256, 256), c, noise(256, 256, 20, 2) * 1.2)
s = np.sin(X2 * 6.28 * 8 + 2.2 * noise(256, 256, 6)[..., :] * 3)[..., None]
powder = [('haldi', C(.90, .60, .08)), ('laal', C(.68, .11, .05)), ('dhaniya', C(.50, .48, .22)), ('jeera', C(.42, .28, .14))]
for i, (n, a) in enumerate(powder): put(*cell(n, 256 * i, 512, 256, 256), a * (.78 + .36 * noise(256, 256, 24, 3)[..., None]), noise(256, 256, 40, 2) * 4)
put(*cell('melon', 1024, 512, 256, 256), np.where(s > .15, C(.10, .24, .08), C(.38, .54, .22)) * (.8 + .4 * noise(256, 256, 8)[..., None]))
put(*cell('gobhi', 1280, 512, 256, 256), C(.88, .84, .68) * (.62 + .46 * noise(256, 256, 22, 3)[..., None]), noise(256, 256, 22, 3) * 22)
put(*cell('leaf', 1536, 512, 256, 256), skin(C(.14, .30, .08), C(.30, .46, .16), 8), noise(256, 256, 14) * 6)
put(*cell('clay', 1792, 512, 256, 256), C(.58, .27, .15) * (.76 + .4 * noise(256, 256, 7)[..., None]), noise(256, 256, 30, 2) * 2)
def pic(n):
    i = bpy.data.images.load(f'{signs}/{n}.png'); a = np.array(i.pixels[:], np.float32).reshape(i.size[1], i.size[0], 4)[..., :3]; return a
for n, x in (('banner', 0), ('udhaar', 1024), ('gaadi', 1536)):
    a = pic(n); H, W = a.shape[:2]; put(*cell(n, x, 256, W, H), a * (.80 + .3 * noise(H, W, 5)[..., None]), noise(H, W, 9, 2) * 6)
for i, (n, a, b) in enumerate([('dup1', C(.78, .10, .34), C(.98, .82, .40)), ('dup2', C(.08, .42, .44), C(.96, .90, .70)), ('dup3', C(.90, .46, .08), C(.70, .06, .10)), ('dup4', C(.38, .14, .48), C(.98, .76, .30))]):
    y, x = np.mgrid[0:256, 0:512].astype(np.float32); r = np.hypot((x + 16 * ((y // 32) % 2)) % 32 - 16, y % 32 - 16)
    dot = (r < 5) | ((r > 9) & (r < 10.5)); e = (y < 22) | (y > 234)
    put(*cell(n, 512 * i, 0, 512, 256), np.where((dot | e)[..., None], b, a) * (.82 + .3 * noise(256, 512, 5)[..., None]), noise(256, 512, 8, 2) * 7)
gx = np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1); gy = np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)
nrm = np.dstack([-gx * .5, -gy * .5, np.ones_like(gx)]); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
for name, a in (('bazaar_BaseColor', col), ('bazaar_Normal', nrm * .5 + .5)):
    i = bpy.data.images.new(name, N, N, alpha=False); i.colorspace_settings.name = 'Non-Color' if 'Normal' in name else 'sRGB'
    i.pixels.foreach_set(np.dstack([a, np.ones((N, N), np.float32)]).astype(np.float32).ravel())
    png = 'Normal' in name; i.file_format = 'PNG' if png else 'JPEG'; i.filepath_raw = f'{out}/textures/{name}.{"png" if png else "jpg"}'; i.save(quality=92) if not png else i.save()

# --- shapes ---------------------------------------------------------------------------------------
class Shape:
    def out(s, ref, first):
        """the faces added since "first" look away from a point: Unity lights and draws the front of a face"""
        v = np.array(s.v, float)
        for i in range(first, len(s.f)):
            a, b, c, d = v[s.f[i]]; n = np.cross(b - a, c - a) + np.cross(c - a, d - a)
            if np.dot(n, (a + b + c + d) / 4 - np.array(ref, float)) < 0: s.f[i] = s.f[i][::-1]; s.uv[i] = s.uv[i][::-1]
    def __init__(s): s.v = []; s.f = []; s.uv = []; s.smooth = []; s.items = []
    def uvs(s, name, u, v, pad=5):
        x, y, w, h = CELL[name]; return (x + pad + u * (w - 2 * pad)) / N, (y + pad + v * (h - 2 * pad)) / N
    def grid(s, nu, nv, at, name, smooth=True, u=(0, 1), v=(0, 1)):
        a = len(s.v); s.v += [tuple(at(i / nu, j / nv)) for j in range(nv + 1) for i in range(nu + 1)]
        for j in range(nv):
            for i in range(nu):
                q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                s.f.append([a + y * (nu + 1) + x for x, y in q]); s.smooth.append(smooth)
                s.uv.append([s.uvs(name, u[0] + (u[1] - u[0]) * x / nu, v[0] + (v[1] - v[0]) * y / nv) for x, y in q])
    def pole(s, a, b, r, name='bamboo', n=7, r2=None):
        a = np.array(a, float); b = np.array(b, float); d = (b - a) / np.linalg.norm(b - a); x = np.cross(d, (0, 0, 1) if abs(d[2]) < .9 else (1, 0, 0)); x /= np.linalg.norm(x); y = np.cross(d, x)
        k = random.random()
        s.grid(n, 1, lambda u, v: a + (b - a) * v + (x * math.cos(u * 6.2832) + y * math.sin(u * 6.2832)) * (r + ((r2 or r) - r) * v), name, u=(0, .5))
        for e, w in ((a, r), (b, r2 or r)): s.grid(n, 1, lambda u, v: e + (x * math.cos(u * 6.2832) + y * math.sin(u * 6.2832)) * w * v, 'wood', False, (0, .1), (.02, .1))
    def box(s, c, size, name='wood', turn=0., strip=None):
        first = len(s.f); cx, cy, cz = c; hx, hy, hz = (k / 2 for k in size); q = random.randrange(8) / 8 if strip is None else strip
        def P(x, y, z): return cx + x * math.cos(turn) + z * math.sin(turn), cy + y, cz - x * math.sin(turn) + z * math.cos(turn)
        for n, a, b, wa, wb in (((0, hy, 0), (hx, 0, 0), (0, 0, hz), size[0], size[2]), ((0, -hy, 0), (hx, 0, 0), (0, 0, -hz), size[0], size[2]), ((0, 0, hz), (hx, 0, 0), (0, -hy, 0), size[0], size[1]),
                          ((0, 0, -hz), (hx, 0, 0), (0, hy, 0), size[0], size[1]), ((hx, 0, 0), (0, 0, hz), (0, hy, 0), size[2], size[1]), ((-hx, 0, 0), (0, 0, hz), (0, -hy, 0), size[2], size[1])):
            wide = min(max(wb / 2.4, .02), .115) if name == 'wood' else min(wb, 1.)
            s.grid(1, 1, lambda u, v: P(*(n[k] + a[k] * (2 * u - 1) + b[k] * (2 * v - 1) for k in range(3))), name, False, (0, min(wa / 1.6, 1.)), (q + .006, q + .006 + wide) if name == 'wood' else (0, wide))
        s.out(c, first)
    def lathe(s, c, prof, name, n=14, v=(0, 1)):
        first = len(s.f)
        for k in range(len(prof) - 1):
            (r0, y0), (r1, y1) = prof[k], prof[k + 1]; t0 = v[0] + (v[1] - v[0]) * k / (len(prof) - 1); t1 = v[0] + (v[1] - v[0]) * (k + 1) / (len(prof) - 1)
            s.grid(n, 1, lambda u, w: (c[0] + math.cos(u * 6.2832) * (r0 + (r1 - r0) * w), c[1] + y0 + (y1 - y0) * w, c[2] + math.sin(u * 6.2832) * (r0 + (r1 - r0) * w)), name, True, (0, 1), (t0, t1))
        s.f[first:] = [f[::-1] for f in s.f[first:]]; s.uv[first:] = [f[::-1] for f in s.uv[first:]]      # a profile runs upwards on the outside
    def ball(s, c, r, name, nu=8, nv=5, squash=(1, 1, 1), tilt=None, bump=0.):
        """round thing; its top is where v is 1"""
        a = random.random() * 6.28 if tilt is None else tilt[0]; b = (random.random() - .5) * 2.4 if tilt is None else tilt[1]; ph = random.random() * 6
        def P(u, v):
            t = (v - .5) * math.pi; w = 1 + bump * math.sin(u * 6.2832 * 3 + ph) * math.cos(t)
            x, y, z = math.cos(t) * math.cos(u * 6.2832) * squash[0] * w, math.sin(t) * squash[1], math.cos(t) * math.sin(u * 6.2832) * squash[2] * w
            y, z = y * math.cos(b) - z * math.sin(b), y * math.sin(b) + z * math.cos(b)
            return c[0] + r * (x * math.cos(a) + z * math.sin(a)), c[1] + r * y, c[2] + r * (z * math.cos(a) - x * math.sin(a))
        first = len(s.f); s.grid(nu, nv, P, name); s.out(c, first)
    def make(s, name, at, mat):
        me = bpy.data.meshes.new(name); ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob)
        me.from_pydata([(-x, -z, y) for x, y, z in s.v], [], [f[::-1] for f in s.f])
        l = me.uv_layers.new(name='UVMap'); l.data.foreach_set('uv', [k for f in s.uv for p in f[::-1] for k in p])
        me.polygons.foreach_set('use_smooth', s.smooth); me.materials.append(mat); me.validate()
        ob.location = (-at[0], -at[2], at[1]); return ob

mats = {n: bpy.data.materials.new(n) for n in ('bazaar', 'bazaar_fresh')}
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
W, D = 2.7, 1.9; TABLE = .52

def frame(s, canopy, sign=None):
    """four poles, a cloth roof with a ragged edge in front; the front looks to -z"""
    F, B = 2.42, 2.08
    P = {(x, z): (x * W / 2, (F if z < 0 else B) + random.uniform(-.05, .05), z * D / 2) for x in (-1, 1) for z in (-1, 1)}
    for (x, z), t in P.items(): s.pole((t[0] + x * .03, -.05, t[2]), (t[0], t[1] + .10, t[2]), .032, r2=.026)
    for z in (-1, 1): s.pole((-W / 2 - .12, P[-1, z][1], P[-1, z][2]), (W / 2 + .12, P[1, z][1], P[1, z][2]), .022)
    ph = random.random() * 6
    def roof(u, v):
        x = (u - .5) * (W + .30); a = P[-1, -1][1] * (1 - u) + P[1, -1][1] * u; b = P[-1, 1][1] * (1 - u) + P[1, 1][1] * u
        z = -D / 2 - .10 + v * (D + .22); sag = .15 * math.sin(math.pi * min(max((v - .05) / .9, 0), 1)) * (.35 + .65 * math.sin(math.pi * u))
        return x, a + (b - a) * v + .035 - sag + .018 * math.sin(u * 19 + ph) * math.sin(v * 7), z
    s.grid(14, 9, roof, canopy, v=(1, 0))
    def edge(u, v):
        x, y, z = roof(u, 0); teeth = .16 + .06 * abs(math.sin(u * math.pi * 9)); return x, y - teeth * v, z - .02 - .035 * v * math.sin(u * 23 + ph)
    s.grid(36, 2, edge, canopy, v=(.16, 0))
    if sign: s.grid(1, 1, lambda u, v: (1.24 * u - .62, 1.62 + .46 * v, -D / 2 - .06 - .02 * v), sign, False); s.pole((-.5, 2.05, -D / 2 - .05), (-.5, 2.42, -D / 2 - .03), .006, n=4); s.pole((.5, 2.05, -D / 2 - .05), (.5, 2.42, -D / 2 - .03), .006, n=4)
def table(s, high=TABLE, wide=W - .35, deep=1.15, z=-.12):
    n = 5
    for k in range(n): s.box((random.uniform(-.02, .02), high - .02, z - deep / 2 + (k + .5) * deep / n), (wide, .035, deep / n - .012))
    for x in (-1, 1):
        for q in (-1, 1): s.box((x * (wide / 2 - .10), (high - .04) / 2, z + q * (deep / 2 - .08)), (.075, high - .04, .075))
        s.box((x * (wide / 2 - .10), high * .45, z), (.045, .06, deep - .2))
    def drape(u, v):
        t = v * (deep * .5 + .34); y = high + .012 if t < deep * .5 else high + .012 - (t - deep * .5); return (u - .5) * (wide + .02), y, z - (t if t < deep * .5 else deep * .5 + .012 + .02 * math.sin(u * 31) * (t - deep * .5) / .34)
    s.grid(12, 8, drape, 'jute')
def basket(s, x, z, y=TABLE + .012, r=.29, h=.15):
    s.lathe((x, y, z), [(0, .012), (r * .72, .012), (r * .72, 0), (r, h), (r * 1.07, h + .012), (r * 1.05, h + .035), (r * .97, h + .02), (r * .74, .02)], 'basket')
def heap(items, x, y, z, R, r, layers, make):
    """packs round things into a basket, layer on layer; items get (height, function)"""
    for k in range(layers):
        q = R - k * r * 1.05
        if q < r * .4: break
        n = 1 if q < r * 1.2 else max(3, int(q * 6.1 / (2 * r)))
        for rr in ([q] + ([q - 2 * r] if q > 2.6 * r else [])):
            m = 1 if rr < r * .8 else max(3, int(rr * 6.2 / (2.05 * r)))
            for i in range(m):
                a = i / m * 6.2832 + k * .9; c = (x + math.cos(a) * rr * (m > 1), y + k * r * 1.45 + random.uniform(0, .008), z + math.sin(a) * rr * (m > 1)); items.append((c[1], c, make))
def goods(name, at, items):
    s = Shape(); random.shuffle(items); items.sort(key=lambda t: round(t[0], 2))
    for _, c, make in items: make(s, c)
    o = s.make(name, at, mats['bazaar_fresh']); print('BAZAAR', name, len(items), 'things', sum(len(p.vertices) - 2 for p in o.data.polygons)); return o
R4 = lambda f: (lambda s, c: f(s, c))
tomato = R4(lambda s, c: s.ball(c, .058, 'tomato', 8, 5, (1, .84, 1), bump=.05)); aloo = R4(lambda s, c: s.ball(c, .060, 'aloo', 7, 4, (1.25, .85, .95)))
baingan = R4(lambda s, c: s.ball(c, .062, 'baingan', 7, 5, (.9, 1.5, .9), (random.random() * 6.28, 1.45))); onion = R4(lambda s, c: s.ball(c, .056, 'onion', 7, 5, (1, .9, 1)))
orange = R4(lambda s, c: s.ball(c, .062, 'orange', 8, 5, (1, .93, 1))); lemon = R4(lambda s, c: s.ball(c, .042, 'lemon', 6, 4, (1.25, 1, 1)))
melon = R4(lambda s, c: s.ball(c, .165, 'melon', 14, 9, (1, 1.25, 1), (random.random() * 6.28, 1.5))); mango = R4(lambda s, c: s.ball(c, .060, 'bhindi', 7, 5, (1, 1.35, .85), (random.random() * 6.28, 1.4)))
gobhi = R4(lambda s, c: (s.ball((c[0], c[1] + .03, c[2]), .115, 'gobhi', 10, 6, (1, .72, 1), (0, 0), .06), [s.ball((c[0] + math.cos(a) * .09, c[1] - .02, c[2] + math.sin(a) * .09), .075, 'leaf', 6, 4, (1, .8, .45), (-a + 1.57, 0)) for a in (0, 1.05, 2.1, 3.14, 4.2, 5.2)]))
def chilli(s, c):
    a = random.random() * 6.28; b = random.uniform(-.25, .25); L = .085
    s.pole((c[0] - math.cos(a) * L / 2, c[1] - b * L / 2, c[2] - math.sin(a) * L / 2), (c[0] + math.cos(a) * L / 2, c[1] + b * L / 2, c[2] + math.sin(a) * L / 2), .011, 'mirchi', 5, .003)

obs, fresh = [], []
north, south = 3.4, -3.4
def stall(name, x, z, build, canopy, sign=None):
    """the south row is turned round, so that every front looks to the middle"""
    s = Shape(); frame(s, canopy, sign); items = []; build(s, items)
    if z < 0:
        s.v = [(-a, b, -c) for a, b, c in s.v]; old = items; items = [(h, (-c[0], c[1], -c[2]), m) for h, c, m in old]
    obs.append(s.make('Stall_' + name, (x, 0, z), mats['bazaar']))
    if items: fresh.append(goods('Goods_' + name, (x, 0, z), items))
T = TABLE + .012
def sabzi(s, it):
    table(s)
    for x, f, R, r, n in ((-.88, onion, .22, .056, 4), (-.27, tomato, .23, .058, 5), (.34, aloo, .22, .060, 4), (.93, baingan, .20, .066, 3)): basket(s, x, -.40); heap(it, x, T + .075, -.40, R, r, n, f)
    for i in range(5): it.append((T + .08 + i * .001, (-.9 + i * .45, T + .10, .12 + .03 * (i % 2)), gobhi))
def santra(s, it):
    table(s)
    for x, f, R, r, n in ((-.80, orange, .24, .062, 5), (-.10, orange, .24, .062, 5), (.62, lemon, .24, .044, 6)): basket(s, x, -.36, r=.32, h=.17); heap(it, x, T + .08, -.36, R, r, n, f)
    s.box((.75, T + .13, .22), (.62, .26, .40)); s.box((-.7, T + .13, .24), (.62, .26, .40))
def tarbooz(s, it):
    table(s, .34)
    for i in range(5): it.append((.50, (-.88 + i * .43, .34 + .165, -.42), melon))
    for i in range(4): it.append((.75, (-.66 + i * .43, .34 + .40, -.36), melon))
    basket(s, -.55, .20, .352, .30); heap(it, -.55, .43, .20, .22, .064, 4, mango); basket(s, .35, .20, .352, .30); heap(it, .35, .43, .20, .22, .064, 4, mango)
def masala(s, it):
    table(s, .30)
    def sack(x, z, r, h, top, y=.312):
        s.lathe((x, y, z), [(r * .82, 0), (r * 1.06, h * .3), (r * 1.02, h * .75), (r * .93, h * .92), (r * 1.10, h), (r * 1.13, h * .93), (r * 1.02, h * .86)], 'jute', 12)
        s.lathe((x, y, z), [(r * .94, h * .93), (r * .62, h * 1.10), (r * .28, h * 1.32), (0, h * 1.42)], top, 12, (.05, .95))
    for x, top in ((-.95, 'haldi'), (.42, 'dhaniya'), (.98, 'laal')): sack(x, -.38, .22, .30, top)
    for x, top in ((-.66, 'jeera'), (.0, 'laal'), (.66, 'haldi')): sack(x, .20, .22, .36, top)
    basket(s, -.27, -.38, .312, .34, .16)
    for k in range(230):
        a = random.random() * 6.28; q = math.sqrt(random.random()) * .29; y = .312 + .12 + (1 - (q / .30) ** 2) * .20 * random.random(); it.append((y, (-.27 + math.cos(a) * q, y, -.38 + math.sin(a) * q), chilli))
def chunni(s, it):
    table(s, .46)
    for i in range(4):                                       # long scarves over a pole in front of the back edge
        x = -.98 + i * .65; n = 'dup%d' % (i + 1); ph = random.random() * 6; L = random.uniform(1.0, 1.25)
        s.grid(8, 12, lambda u, v: (x + (u - .5) * .52 * (1 - .12 * v), 1.93 - L * v, .62 + .045 * math.sin(u * 14 + ph) * (.3 + v)), n, v=(1, 0), u=(0, .6))
    s.pole((-W / 2, 1.94, .63), (W / 2, 1.94, .63), .016)
    for i, n in enumerate(('dup2', 'dup1', 'yellow', 'dup4', 'dup3')):                        # folded piles
        for k in range(3 + i % 2): s.box((-.92 + i * .46 + random.uniform(-.015, .015), .472 + .03 + k * .055, -.38), (.38, .05, .30), (n, 'red', 'dup3', 'blue')[k % 4], random.uniform(-.08, .08))
def matka(s, it):
    s.box((0, .10, .15), (2.2, .20, .8)); s.box((0, .055, -.50), (2.2, .11, .5))
    cup = [(0, .004), (.030, 0), (.046, .075), (.050, .085), (.045, .08), (.028, .012), (0, .012)]
    for i in range(12): s.lathe((-1.0 + (i % 6) * .115, .11 + (i // 6) * .0, -.58 + (i // 6) * .13), cup, 'clay', 8)
    for i in range(6): s.lathe((-.94 + (i % 6) * .115, .197, -.52), cup, 'clay', 8)
    for i in range(10): s.lathe((-.1 + (i % 5) * .16, .11, -.60 + (i // 5) * .17), [(0, .002), (.03, 0), (.062, .03), (.056, .03), (0, .012)], 'clay', 9)
stall('Sabzi', -4.3, north, sabzi, 'red', 'udhaar'); stall('Chunni', 0, north, chunni, 'blue'); stall('Tarbooz', 4.3, north, tarbooz, 'yellow')
stall('Masala', -4.3, south, masala, 'green'); stall('Santra', 0, south, santra, 'yellow'); stall('Matka', 4.3, south, matka, 'blue')

# the gate, with posts that keep the rickshaw out
s = Shape(); GX = -7.6
for z in (-2.3, 2.3): s.pole((0, -.1, z), (0, 3.35, z), .05, r2=.04, n=9)
s.pole((0, 3.2, -2.55), (0, 3.2, 2.55), .03)
def ban(k): return lambda u, v: (-.05 + k + .03 * math.sin(u * 9 + v * 2), 3.17 - .82 + .82 * v - .05 * math.sin(math.pi * u), 2.15 - 4.3 * u)
s.grid(14, 4, ban(0), 'banner', u=(0, 1)); s.grid(14, 4, ban(.014), 'red')
for z in (-1.15, 0, 1.15): s.pole((0, -.1, z), (0, .82, z), .055, 'wood', 8)
s.grid(1, 1, lambda u, v: (-.075, .42 + .34 * v, 1.15 + .34 - .68 * u), 'gaadi', False)
obs.append(s.make('Gate', (GX, 0, 0), mats['bazaar']))
# low fences close the rest: from post to post
def fence(name, a, b):
    s = Shape(); m = ((a[0] + b[0]) / 2, 0, (a[1] + b[1]) / 2); L = math.hypot(b[0] - a[0], b[1] - a[1]); n = max(1, round(L / 1.1)); P = lambda t, y: (a[0] + (b[0] - a[0]) * t - m[0], y, a[1] + (b[1] - a[1]) * t - m[2])
    for i in range(n + 1): s.pole(P(i / n, -.1), P(i / n, .92 + random.uniform(-.04, .05)), .030)
    for y in (.38, .76): s.pole(P(-.02, y + random.uniform(-.03, .03)), P(1.02, y + random.uniform(-.03, .03)), .020)
    obs.append(s.make('Fence_' + name, m, mats['bazaar']))
for q, z in (('N', 1), ('S', -1)):
    fence(q + '1', (GX, 2.3 * z), (-5.65, 4.3 * z)); fence(q + '2', (-2.95, 4.3 * z), (-1.35, 4.3 * z)); fence(q + '3', (1.35, 4.3 * z), (2.95, 4.3 * z)); fence(q + '4', (5.65, 4.3 * z), (7.7, 1.55 * z))
# little flags from pole to pole
s = Shape(); colours = ['red', 'yellow', 'green', 'blue', 'dup1', 'dup2']; k = 0
def string(a, b, n, sag):
    global k
    P = lambda t: tuple(a[i] + (b[i] - a[i]) * t - (sag * 4 * t * (1 - t) if i == 1 else 0) for i in range(3))
    for i in range(12): s.pole(P(i / 12), P((i + 1) / 12), .005, 'jute', 3)
    d = np.array([b[0] - a[0], 0, b[2] - a[2]]); d /= np.linalg.norm(d)
    for i in range(n):
        p = P((i + .5) / n); w = .11; j = len(s.v); q = random.uniform(-.04, .04); s.v += [tuple(np.array(p) - d * w), tuple(np.array(p) + d * w), (p[0] - d[2] * q, p[1] - .27, p[2] + d[0] * q)]
        s.f.append([j, j + 1, j + 2]); s.smooth.append(False); s.uv.append([s.uvs(colours[k % 6], .1, .9), s.uvs(colours[k % 6], .3, .9), s.uvs(colours[k % 6], .2, .6)]); k += 1
f = 2.45; zf = 2.45
string((GX, 3.3, 2.3), (-2.95, f, -zf), 14, .35); string((GX, 3.3, -2.3), (-2.95, f, zf), 14, .35); string((-2.95, f, -zf), (1.35, f, zf), 14, .45); string((1.35, f, zf), (5.65, f, -zf), 14, .45); string((-2.95, f, zf), (1.35, f, -zf), 14, .5); string((1.35, f, -zf), (5.65, f, zf), 14, .5)
obs.append(s.make('Flags', (0, 0, 0), mats['bazaar']))
for name, group in (('Bazaar', obs), ('Bazaar_Goods', fresh)):
    for o in bpy.data.objects: o.select_set(o in group)
    bpy.context.view_layer.objects.active = group[0]
    print('BAZAAR', name, {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in group})
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_tspace=False, path_mode='STRIP')
