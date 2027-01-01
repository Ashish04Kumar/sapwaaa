"""Sheru_Phone.blend + free motions (Universal Animation Library 1 and 2, CC0) -> sheru.fbx with all his clips.
    blender -b --factory-startup -P sheru_clips.py -- <Sheru_Phone.blend> <out.fbx>
The approved model itself is not changed: each bone gets the turn of the library's bone, corrected for his own limbs."""
import bpy, os, sys, numpy as np
from mathutils import Matrix, Vector

src, out = sys.argv[-2:]
A = os.path.expanduser('~/.local/opt/gamedev/anim/')
ONE = A + 'ual1/Universal Animation Library[Standard]/Unreal-Godot/UAL1_Standard.glb'
TWO = A + 'universal-animation-library-2/Universal Animation Library 2[Standard]/Unreal-Godot/UAL2_Standard.glb'
# name in the game, library, motion, does it loop, first and last frame (None = all)
CLIPS = [('Idle', ONE, 'Idle_Loop', 1, None), ('Walk', ONE, 'Walk_Formal_Loop', 1, None), ('Run', ONE, 'Jog_Fwd_Loop', 1, None), ('Sprint', ONE, 'Sprint_Loop', 1, None),
         ('Talk', ONE, 'Idle_Talking_Loop', 1, None), ('Dance', ONE, 'Dance_Loop', 1, None), ('No', TWO, 'Idle_No_Loop', 1, None), ('Yes', TWO, 'Yes', 1, None),
         ('Fold_Arms', TWO, 'Idle_FoldArms_Loop', 1, None), ('Hair', TWO, 'Idle_TalkingPhone_Loop', 1, None)]

bpy.ops.wm.open_mainfile(filepath=src)
bones = bpy.data.objects['SheruRig'].data.bones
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
for path in (ONE, TWO):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.render.fps = 30
    bpy.ops.import_scene.gltf(filepath=path)
    a = next(o for o in sc.objects if o.type == 'ARMATURE'); B = a.data.bones
    R0 = {b.name: b.matrix_local.to_3x3() for b in B}; H0 = {b.name: b.head_local.copy() for b in B}
    size = (J['thigh_l'].z - J['foot_l'].z) / (H0['thigh_l'].z - H0['foot_l'].z)
    AL = {k: (J[c] - J[k]).rotation_difference(H0[c] - H0[k]).to_matrix() for k, c in LIMB.items()}
    for name, lib, motion, loop, part in CLIPS:
        if lib != path: continue
        act = bpy.data.actions[motion]; a.animation_data.action = act; a.animation_data.action_slot = act.slots[0]
        f0, f1 = part or map(round, act.frame_range)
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
rig = bpy.data.objects['SheruRig']; L = [bpy.data.objects[f'Sheru_LOD{i}'] for i in range(3)]
for o in list(bpy.data.objects):
    if o not in (rig, *L): bpy.data.objects.remove(o)
for o in L: o.hide_render = False; o.hide_viewport = False
for b in rig.pose.bones: b.rotation_mode = 'QUATERNION'; b.matrix_basis = Matrix()
rig.animation_data_create(); Ri = R['pelvis'].inverted()


def pose(q, l):
    for k, b in zip(q, order): rig.pose.bones[b].rotation_quaternion = k
    rig.pose.bones['pelvis'].location = Ri @ Vector(l)


def points(o):
    bpy.context.view_layer.update()
    m = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    c = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', c)
    return c.reshape(-1, 3)


soft = lambda a: np.convolve(np.r_[a[-3:], a, a[:3]], [.25, .5, .25], 'same')[3:-3]
for name, lib, motion, loop, part in CLIPS:
    q, loc = Q[name], Loc[name]; N = len(q) - 1
    rig.animation_data.action = None                                # else an older clip moves him while he is measured
    low = []
    for f in range(N + 1): pose(q[f], loc[f]); low.append(points(L[2])[:, 2].min())
    low = np.array(low)
    if name in ('Run', 'Sprint'):                                  # feet on the ground when they land, a lower flight
        up = low[:-1] - low[:-1].min(); pz = loc[:-1, 2]
        new = soft(soft(pz - low[:-1].min() - np.where(up > .035, (up - .035) * .76, 0)))
        shift = new - pz; shift -= (low[:-1] + shift).min(); shift = np.r_[shift, shift[0]]
    else: shift = soft(-low[:-1]); shift = np.r_[shift, shift[0]]       # one foot is always on the ground
    act = bpy.data.actions.new(name); act.use_fake_user = True; rig.animation_data.action = act; prev = {}; want = []
    for f in range(N + 1):
        i = f % N if loop else f                                   # the last picture is the first one again
        l = loc[i].copy(); l[2] += shift[i]; want.append(low[i] + shift[i]); pose(q[i], l)
        for b in order:
            p = rig.pose.bones[b]
            if b in prev and prev[b].dot(p.rotation_quaternion) < 0: p.rotation_quaternion.negate()
            prev[b] = p.rotation_quaternion.copy(); p.keyframe_insert('rotation_quaternion', frame=f, group=b)
        rig.pose.bones['pelvis'].keyframe_insert('location', frame=f, group='pelvis')
    for fc in act.layers[0].strips[0].channelbags[0].fcurves:
        for k in fc.keyframe_points: k.interpolation = 'LINEAR'
    G = []                                                         # played back and measured
    for f in range(N + 1): sc.frame_set(f); G.append(points(L[2]))
    G = np.array(G); lowest = G[:, :, 2].min(1)
    planted = [(G[k + 1, i, 1] - G[k, i, 1]) * 30 for k in range(N) for i in [int(G[k, :, 2].argmin())] if G[k, i, 2] < .03 and G[k + 1, i, 2] < .04]
    print('CLIP', name, N, 'frames; lowest point', lowest.min().round(3), 'to', lowest.max().round(3), '; off by', round(float(np.abs(lowest - want).max()) * 1000, 2), 'mm; gap at the loop', round(float(np.linalg.norm(G[0] - G[-1], axis=1).max()) * 1000, 2), 'mm; speed of the planted shoe', round(float(np.median(planted)), 3) if planted else None, len(planted))

for b in rig.pose.bones: b.matrix_basis = Matrix()
for o in L:
    for k in o.data.shape_keys.key_blocks: k.value = 0
rig.animation_data.action = bpy.data.actions['Idle']; sc.frame_start, sc.frame_end = 0, 60; sc.frame_set(0)
for x in bpy.data.objects: x.select_set(True)
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         mesh_smooth_type='FACE', use_tspace=True, add_leaf_bones=False, path_mode='STRIP', bake_anim=True, bake_anim_use_all_actions=True,
                         bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.)
print('CLIP exported', os.path.getsize(out))
