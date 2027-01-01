"""More free motions (Universal Animation Library 1 and 2, CC0) for a character that already is in the game.
    blender -b --factory-startup -P more_clips.py -- <phone model.blend> <rig> <out.fbx> [pictures folder] Name=1:Motion:loop ...
Writes the skeleton and the motions only; the model in the game is not touched. CastBuilder takes <name>_more.fbx along.
1 and 2 are the two libraries; loop is 1 or 0. Each bone gets the turn of the library's bone, corrected for his own limbs."""
import bpy, math, os, sys, numpy as np
from mathutils import Matrix, Vector

args = sys.argv[sys.argv.index('--') + 1:]
src, rigname, out = args[:3]
pics = args[3] if '=' not in args[3] else None
A = os.path.expanduser('~/.local/opt/gamedev/anim/')
LIB = {'1': A + 'ual1/Universal Animation Library[Standard]/Unreal-Godot/UAL1_Standard.glb',
       '2': A + 'universal-animation-library-2/Universal Animation Library 2[Standard]/Unreal-Godot/UAL2_Standard.glb'}
CLIPS = [(n, *w.split(':')) for n, w in (a.split('=') for a in args[3:] if '=' in a)]

bpy.ops.wm.open_mainfile(filepath=src)
bones = bpy.data.objects[rigname].data.bones
J = {b.name: b.head_local.copy() for b in bones}
R = {b.name: b.matrix_local.to_3x3() for b in bones}
par = {b.name: b.parent.name for b in bones if b.parent and b.parent.name != 'root'}
own = {'root', 'jaw', 'glasses', 'eye_l', 'eye_r'}                    # the face is moved by the game
order = []


def visit(b):
    if b in own: return
    order.append(b)
    for c in bones[b].children: visit(c.name)


visit('pelvis')
LIMB = {}
for s in ('_l', '_r'): LIMB.update({'thigh' + s: 'calf' + s, 'calf' + s: 'foot' + s, 'upperarm' + s: 'lowerarm' + s, 'lowerarm' + s: 'hand' + s})
Q, Loc = {}, {}
for lib, path in LIB.items():
    if all(c[1] != lib for c in CLIPS): continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.render.fps = 30
    bpy.ops.import_scene.gltf(filepath=path)
    a = next(o for o in sc.objects if o.type == 'ARMATURE'); B = a.data.bones
    R0 = {b.name: b.matrix_local.to_3x3() for b in B}; H0 = {b.name: b.head_local.copy() for b in B}
    size = (J['thigh_l'].z - J['foot_l'].z) / (H0['thigh_l'].z - H0['foot_l'].z)
    AL = {k: (J[c] - J[k]).rotation_difference(H0[c] - H0[k]).to_matrix() for k, c in LIMB.items()}
    for name, l, motion, loop in CLIPS:
        if l != lib: continue
        act = bpy.data.actions[motion]; a.animation_data.action = act; a.animation_data.action_slot = act.slots[0]
        f0, f1 = map(round, act.frame_range)
        q = np.zeros((f1 - f0 + 1, len(order), 4)); loc = np.zeros((f1 - f0 + 1, 3)); prev = {}
        for f in range(f0, f1 + 1):
            sc.frame_set(f)
            D = {b.name: b.matrix.to_3x3() @ R0[b.name].inverted() for b in a.pose.bones}; W = {}
            D['neck_02'] = D['neck_01'].to_quaternion().slerp(D['Head'].to_quaternion(), .5).to_matrix()
            for i, b in enumerate(order):
                t = D[b] @ AL.get(b, Matrix.Identity(3)) @ R[b]; W[b] = t; p = par.get(b)
                pr = Matrix.Identity(3) if p is None else W[p] @ R[p].inverted()
                k = ((pr @ R[b]).inverted() @ t).to_quaternion()
                if b in prev and prev[b].dot(k) < 0: k.negate()
                prev[b] = k; q[f - f0, i] = k
            loc[f - f0] = (a.pose.bones['pelvis'].head - H0['pelvis']) * size
        Q[name], Loc[name] = q, loc

bpy.ops.wm.open_mainfile(filepath=src)
sc = bpy.context.scene; sc.render.fps = 30
rig = bpy.data.objects[rigname]
L = [o for o in bpy.data.objects if o.type == 'MESH' and '_LOD' in o.name]
low_ = max((o for o in L if not o.name.startswith('Eyes')), key=lambda o: o.name)
for o in list(bpy.data.objects):
    if o is not rig and o not in L: bpy.data.objects.remove(o)
rig.animation_data_clear(); rig.location = (0, 0, 0)
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
for b in rig.pose.bones: b.rotation_mode = 'QUATERNION'; b.matrix_basis = Matrix()
rig.animation_data_create(); Ri = R['pelvis'].inverted()


def points(o):
    bpy.context.view_layer.update()
    m = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    c = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', c)
    return c.reshape(-1, 3)


def pose(q, l):
    for k, b in zip(q, order): rig.pose.bones[b].rotation_quaternion = k
    rig.pose.bones['pelvis'].location = Ri @ Vector(l)


soft = lambda a: np.convolve(np.r_[a[:1], a[:1], a[:1], a, a[-1:], a[-1:], a[-1:]], [.25, .5, .25], 'same')[3:-3]
for name, lib, motion, loop in CLIPS:
    q, loc = Q[name], Loc[name]; N = len(q) - 1; loop = loop == '1'
    rig.animation_data.action = None
    low = []
    for f in range(N + 1): pose(q[f], loc[f]); low.append(points(low_)[:, 2].min())
    shift = soft(-np.array(low))                                    # the lowest point is always on the ground
    if loop: shift[-1] = shift[0]
    act = bpy.data.actions.new(name); act.use_fake_user = True; rig.animation_data.action = act; prev = {}; hand = []
    for f in range(N + 1):
        i = f % N if loop else f
        l = loc[i].copy(); l[2] += shift[i]; pose(q[i], l)
        for b in order:
            p = rig.pose.bones[b]
            if b in prev and prev[b].dot(p.rotation_quaternion) < 0: p.rotation_quaternion.negate()
            prev[b] = p.rotation_quaternion.copy(); p.keyframe_insert('rotation_quaternion', frame=f, group=b)
        rig.pose.bones['pelvis'].keyframe_insert('location', frame=f, group='pelvis')
        bpy.context.view_layer.update()
        hand.append([[*(rig.matrix_world @ rig.pose.bones['hand' + s].head)] for s in ('_l', '_r')])
    for fc in act.layers[0].strips[0].channelbags[0].fcurves:
        for k in fc.keyframe_points: k.interpolation = 'LINEAR'
    hand = np.array(hand); v = np.linalg.norm(np.diff(hand, axis=0), axis=2) * 30
    pel = np.array([Loc[name][f] for f in range(N + 1)])
    print('CLIP', name, N, 'frames; fastest hand left', v[:, 0].max().round(1), 'at', int(v[:, 0].argmax()), 'right', v[:, 1].max().round(1), 'at', int(v[:, 1].argmax()), '; body moves', np.ptp(pel, axis=0).round(2),
          '; pelvis', round(float(J['pelvis'].z + Loc[name][0][2] + shift[0]), 3), 'm high')
    if pics:
        os.makedirs(pics, exist_ok=True)
        for o in L: o.hide_render = o is not low_; o.hide_viewport = False
        if not sc.camera:
            c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera = c
            c.data.type = 'ORTHO'; c.data.ortho_scale = 2.6
            sc.render.engine = 'BLENDER_WORKBENCH'; sc.render.resolution_x = sc.render.resolution_y = 300; sc.display.shading.light = 'STUDIO'
        c = sc.camera; c.location = (-5, -3.2, 1.1); c.rotation_euler = (math.radians(90), 0, -math.atan2(5, 3.2))
        for f in range(0, N + 1, max(N // 11, 1)):
            sc.frame_set(f); sc.render.filepath = f'{pics}/{name}_{f:03}.png'; bpy.ops.render.render(write_still=True)
    rig.animation_data.action = None

for b in rig.pose.bones: b.matrix_basis = Matrix()
rig.animation_data.action = bpy.data.actions[CLIPS[0][0]]; sc.frame_set(0)
for x in bpy.data.objects: x.select_set(x is rig)
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'ARMATURE'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         add_leaf_bones=False, path_mode='STRIP', bake_anim=True, bake_anim_use_all_actions=True,
                         bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.)
print('CLIP exported', os.path.getsize(out))
