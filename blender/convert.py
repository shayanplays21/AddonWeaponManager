"""Best-effort Blender/Sollumz conversion runner. Run by app.py in background."""
import bpy, sys, os, traceback
from pathlib import Path

args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
if len(args)<4: raise SystemExit('Expected: model output_dir donor_weapon scale')
model, out, donor, scale=args[0],Path(args[1]),args[2],float(args[3]); out.mkdir(parents=True,exist_ok=True)
print('GTAWC: Importing',model)
# Import according to file type.
ext=Path(model).suffix.lower()
if ext=='.blend': bpy.ops.wm.open_mainfile(filepath=model)
elif ext=='.fbx': bpy.ops.import_scene.fbx(filepath=model)
elif ext=='.obj':
    if hasattr(bpy.ops.wm,'obj_import'): bpy.ops.wm.obj_import(filepath=model)
    else: bpy.ops.import_scene.obj(filepath=model)
elif ext in ('.glb','.gltf'): bpy.ops.import_scene.gltf(filepath=model)
elif ext=='.dae': bpy.ops.wm.collada_import(filepath=model)
elif ext=='.stl':
    if hasattr(bpy.ops.wm,'stl_import'): bpy.ops.wm.stl_import(filepath=model)
    else: bpy.ops.import_mesh.stl(filepath=model)
elif ext=='.ply': bpy.ops.wm.ply_import(filepath=model)
else: raise RuntimeError('Unsupported model format '+ext)
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
if not meshes: raise RuntimeError('No mesh objects found in imported model.')
print('GTAWC: Found',len(meshes),'mesh object(s)')
# Normalize object transforms and apply scale only; do not destructively rotate unknown model axes.
for o in meshes:
    o.name='weapon_mesh_'+str(meshes.index(o)+1)
    o.scale=[v*scale for v in o.scale]
    bpy.context.view_layer.objects.active=o; o.select_set(True)
    try: bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    except Exception: pass
# Remove non-mesh imported helpers, cameras, lights; preserve armatures if present.
for o in list(bpy.context.scene.objects):
    if o.type in {'CAMERA','LIGHT'}: bpy.data.objects.remove(o,do_unlink=True)
# Sollumz must be installed/enabled. Use its registered UI operator where available.
ops=[]
try: ops=[n for n in dir(bpy.ops.sollumz) if any(k in n.lower() for k in ('drawable','ydr','export'))]
except Exception: pass
print('GTAWC: Sollumz operators found:',ops)
# Try common operator identifiers across versions; if unavailable, stop instead of creating fake files.
created=False
for opname in ('create_drawable','create_drawable_objects','create_drawable_from_selected'):
    try:
        op=getattr(bpy.ops.sollumz,opname)
        result=op()
        print('GTAWC: Drawable operator',opname,result)
        created=True; break
    except Exception as e: print('GTAWC:',opname,'not usable:',e)
if not created:
    raise RuntimeError('Sollumz drawable creation operator was not found. Install/enable current Sollumz, then use the manual workflow in docs/Manual-Export.md. No placeholder YDR was created.')
# Select drawable hierarchy and try exporter. Current builds commonly expose an export menu/operator;
# dynamic discovery is logged so operator naming changes are diagnosable.
for o in bpy.context.selected_objects: o.select_set(False)
for o in bpy.context.scene.objects:
    if o.type=='EMPTY' or o.type=='MESH': o.select_set(True)
    if o.type=='EMPTY': bpy.context.view_layer.objects.active=o
export_candidates=[]
try: export_candidates=[n for n in dir(bpy.ops.sollumz) if 'export' in n.lower() and ('ydr' in n.lower() or 'drawable' in n.lower())]
except: pass
print('GTAWC: Export candidates:',export_candidates)
exported=False
for opname in export_candidates:
    try:
        op=getattr(bpy.ops.sollumz,opname)
        # Operators that take filepath may require format-specific properties; introspect and supply filepath when accepted.
        props=op.get_rna_type().properties
        kwargs={}
        if 'filepath' in props: kwargs['filepath']=str(out/(Path(model).stem+'.ydr'))
        if 'directory' in props: kwargs['directory']=str(out)
        if 'filter_glob' in props: kwargs['filter_glob']='*.ydr'
        print('GTAWC: Trying export',opname,kwargs)
        op(**kwargs); exported=bool(list(out.glob('*.ydr')))
        if exported: break
    except Exception as e: print('GTAWC: export failed',opname,e)
if not exported:
    raise RuntimeError('Could not invoke a YDR export operator automatically. Use Sollumz File > Export > Drawable (.ydr) as described in docs/Manual-Export.md. No fake YDR was created.')
print('GTAWC: YDR export complete')
# YTD export varies by Sollumz version. Export separate texture dictionary only when addon exposes a supported operator.
ytd_ops=[]
try: ytd_ops=[n for n in dir(bpy.ops.sollumz) if 'export' in n.lower() and 'ytd' in n.lower()]
except: pass
for opname in ytd_ops:
    try:
        op=getattr(bpy.ops.sollumz,opname); props=op.get_rna_type().properties; kw={}
        if 'filepath' in props: kw['filepath']=str(out/(Path(model).stem+'.ytd'))
        if 'directory' in props: kw['directory']=str(out)
        op(**kw)
        if list(out.glob('*.ytd')): break
    except Exception as e: print('GTAWC: YTD export attempt failed:',e)
# Save working file beside output for later edits; final folder retains deliverables and this .blend for troubleshooting.
bpy.ops.wm.save_as_mainfile(filepath=str(out/(Path(model).stem+'_working.blend')))
