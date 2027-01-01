"""Sheru's sunglasses as a thing of their own, for whoever wears them in mission 5.
    blender -b --factory-startup -P sheru_glasses.py -- <Sheru_Phone.blend> <out.fbx>
The middle of the file is the bone "glasses"; x is to the side, z to the front."""
import bpy, sys
from mathutils import Matrix

src, out = sys.argv[-2:]
bpy.ops.wm.open_mainfile(filepath=src)
rig = bpy.data.objects['SheruRig']; o = bpy.data.objects['Sheru_LOD0']
at = rig.data.bones['glasses'].head_local.copy()
g = o.vertex_groups['glasses'].index
mine = {v.index for v in o.data.vertices if any(x.group == g and x.weight > .5 for x in v.groups)}
print('GLASS', len(mine), 'points at', [round(x, 3) for x in at], 'materials', [m.name for m in o.data.materials])
o.shape_key_clear()
for m in list(o.modifiers): o.modifiers.remove(m)
o.parent = None; o.matrix_world = Matrix(); o.vertex_groups.clear()
import bmesh
b = bmesh.new(); b.from_mesh(o.data)
bmesh.ops.delete(b, geom=[v for v in b.verts if v.index not in mine], context='VERTS')
for v in b.verts: v.co -= at
b.to_mesh(o.data); b.free()
used = sorted({p.material_index for p in o.data.polygons})
print('GLASS triangles', sum(len(p.vertices) - 2 for p in o.data.polygons), 'uses', [o.data.materials[i].name for i in used], 'size', [round(max(v.co[k] for v in o.data.vertices) - min(v.co[k] for v in o.data.vertices), 3) for k in range(3)],
      'from', [round(min(v.co[k] for v in o.data.vertices), 3) for k in range(3)])
o.name = o.data.name = 'Glasses'; o.hide_viewport = False; o.hide_set(False)
for x in bpy.data.objects: x.select_set(x is o)
bpy.context.view_layer.objects.active = o
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_tspace=False, path_mode='STRIP')
