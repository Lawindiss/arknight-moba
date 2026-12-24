"""Build an editable source scene and one vertex-coloured, metre-scale Unity FBX."""
import importlib
from pathlib import Path
import sys
import bpy
from mathutils import Vector

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
KINDS=('SunStele','RiverExedra','RoseChapel','VotivePavilion','GelatoCart','CakeKiosk','ReedBed')
if str(HERE) not in sys.path:
    sys.path.insert(0,str(HERE))

def make_game_mesh(kind, parts):
    deps=bpy.context.evaluated_depsgraph_get()
    points=[]; faces=[]; colors=[]; smooth=[]
    for part in parts:
        ev=part.evaluated_get(deps)
        data=ev.to_mesh()
        world=ev.matrix_world
        offset=len(points)
        points.extend(tuple(world@v.co) for v in data.vertices)
        tints=[]
        for material in data.materials:
            if not material: raise ValueError("Empty material slot: "+part.name)
            rgb=tuple(material.diffuse_color)[:3]
            tints.append((*rgb,1 if material.name in ('stone','marble','ivory') else 0))
        for poly in data.polygons:
            faces.append(tuple(offset+j for j in poly.vertices))
            colors.extend(tints[poly.material_index]*len(poly.vertices))
            smooth.append(poly.use_smooth)
        ev.to_mesh_clear()
    mesh=bpy.data.meshes.new(kind)
    mesh.from_pydata(points,[],faces)
    mesh.polygons.foreach_set("use_smooth",smooth)
    paint=mesh.color_attributes.new(name="CityPalette",type="BYTE_COLOR",domain="CORNER")
    paint.data.foreach_set("color",colors)
    mesh.update()
    obj=bpy.data.objects.new(kind,mesh)
    bpy.context.collection.objects.link(obj)
    return obj

def export_game(kind, parts):
    target=ROOT/"unity/Assets/CityLandmarks/BlenderModels"
    target.mkdir(exist_ok=True)
    model=make_game_mesh(kind,parts)
    data=model.data
    try:
        bpy.ops.object.select_all(action="DESELECT")
        model.select_set(True)
        bpy.context.view_layer.objects.active=model
        data.calc_loop_triangles()
        tri=len(data.loop_triangles)
        if tri>24000:
            mod=model.modifiers.new("Battle camera simplification","DECIMATE")
            mod.ratio=24000/tri
            mod.use_collapse_triangulate=True
        bpy.ops.export_scene.fbx(filepath=str(target/(kind+".fbx")),use_selection=True,
            object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_space_transform=True,
            apply_scale_options='FBX_SCALE_UNITS',colors_type='SRGB',use_triangles=True,
            use_custom_props=False,add_leaf_bones=False,bake_anim=False)
        print("LANDMARK_BUILT",kind,"editable parts",len(parts),"source triangles",tri)
    finally:
        bpy.data.objects.remove(model,do_unlink=True)
        bpy.data.meshes.remove(data)

def author(kind):
    if kind not in KINDS: raise ValueError(kind)
    dst=HERE/"models"
    dst.mkdir(exist_ok=True)
    scene=bpy.data.scenes.new(kind+" atelier")
    window=bpy.context.window
    old=window.scene
    window.scene=scene
    try:
        importlib.import_module(kind).build()
        bpy.context.view_layer.update()
        parts=[o for o in scene.objects if o.type=='MESH']
        if not parts: raise ValueError("Empty model "+kind)
        scene.unit_settings.system='METRIC'
        scene["landmark"]=kind
        scene["front"]="-Y"
        bpy.data.libraries.write(str(dst/(kind+".blend")),{scene},fake_user=True,compress=True)
        export_game(kind,parts)
    finally:
        window.scene=old
        for obj in list(scene.objects):
            data=obj.data
            bpy.data.objects.remove(obj,do_unlink=True)
            if isinstance(data,bpy.types.Mesh) and not data.users: bpy.data.meshes.remove(data)
        bpy.data.scenes.remove(scene)

if __name__=='__main__':
    arguments=sys.argv[sys.argv.index('--')+1:]
    if arguments==['--frame-source']:
        scene=next(s for s in bpy.data.scenes if s.get('landmark') in KINDS)
        bpy.context.window.scene=scene
        corners=[o.matrix_world@Vector(p) for o in scene.objects if o.type=='MESH' for p in o.bound_box]
        lo=Vector(tuple(min(p[i] for p in corners) for i in range(3)))
        hi=Vector(tuple(max(p[i] for p in corners) for i in range(3)))
        for area in bpy.context.screen.areas:
            if area.type=='VIEW_3D':
                space=area.spaces.active
                space.region_3d.view_rotation=Vector((.60,1,-.65)).to_track_quat('-Z','Y')
                space.region_3d.view_location=(lo+hi)*.5
                space.region_3d.view_distance=(hi-lo).length*1.20
                space.region_3d.view_perspective='ORTHO'
                space.overlay.show_overlays=False
                space.shading.color_type='MATERIAL'
                space.shading.show_cavity=True
                space.shading.cavity_type='WORLD'
        bpy.context.preferences.filepaths.save_version=0
        bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath,compress=True)
    elif arguments==['--export-open']:
        scene=bpy.context.scene
        kind=scene.get("landmark")
        if kind not in KINDS: raise ValueError("Open a sanctuary landmark .blend first")
        export_game(kind,[o for o in scene.objects if o.type=='MESH'])
    else:
        for k in arguments: author(k)

