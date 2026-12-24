"""Shared modeling primitives, in metres. +Z is up and facades face -Y."""
import math
import bpy
import bmesh
from mathutils import Vector

PALETTE = {
    "stone": "d7c9b2", "ivory": "f5efdf", "shadow": "666967", "marble": "eee5d2",
    "gold": "d9ac53", "bronze": "936f45", "teal": "356561", "glass": "67aba6",
    "olive": "52623c", "leaf": "809952", "rose": "cb7479", "cream": "ffe2b0",
}

def mat_data(key):
    if isinstance(key, bpy.types.Material):
        return key
    existing = bpy.data.materials.get(key)
    if existing:
        return existing
    color = bytes.fromhex(PALETTE[key])
    lin = tuple(((v / 255 + .055) / 1.055) ** 2.4 for v in color)
    mat = bpy.data.materials.new(key)
    mat.diffuse_color = (*lin, 1)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = mat.diffuse_color
    shader.inputs["Roughness"].default_value = .29 if key in ("gold", "glass", "bronze") else .58
    shader.inputs["Metallic"].default_value = .62 if key in ("gold", "bronze") else .03
    return mat

def object_for(name, data, loc, mat):
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = loc
    data.materials.append(mat_data(mat))
    return obj

def mesh(name, verts, faces, mat):
    data = bpy.data.meshes.new(name)
    data.from_pydata(verts, [], faces)
    data.update()
    return object_for(name, data, (0, 0, 0), mat)

def primitive(name, loc, mat, create, smooth=False):
    bm = bmesh.new()
    create(bm)
    if smooth:
        for f in bm.faces:
            f.smooth = True
    data = bpy.data.meshes.new(name)
    bm.to_mesh(data)
    bm.free()
    return object_for(name, data, loc, mat)

def box(name, loc, size, mat, bevel=.04):
    x,y,z = (v / 2 for v in size)
    pts = [(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),(-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)]
    obj = mesh(name,pts,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],mat)
    obj.location = loc
    if bevel:
        mod = obj.modifiers.new("Carved edge","BEVEL")
        mod.width=min(bevel,min(size)*.23)
        mod.segments=2
        mod.harden_normals=True
    return obj

def cylinder(name, loc, radius, depth, mat, verts=40):
    obj=primitive(name,loc,mat,lambda bm:bmesh.ops.create_cone(bm,cap_ends=True,segments=verts,radius1=radius,radius2=radius,depth=depth))
    for poly in obj.data.polygons:
        poly.use_smooth = len(poly.vertices)==4
    return obj

def sphere(name, loc, scale, mat):
    obj=primitive(name,loc,mat,lambda bm:bmesh.ops.create_uvsphere(bm,u_segments=16,v_segments=8,radius=1),True)
    obj.scale=scale
    return obj

def rod(name, a, b, radius, mat):
    direction = Vector(b)-Vector(a)
    obj=cylinder(name,(Vector(a)+Vector(b))*.5,radius,direction.length,mat,12)
    obj.rotation_euler=direction.to_track_quat('Z','Y').to_euler()
    return obj

def torus(name, loc, major, minor, mat, rotation=(0,0,0)):
    verts=[]; faces=[]
    for i in range(64):
        a=math.tau*i/64
        for j in range(8):
            b=math.tau*j/8
            r=major+minor*math.cos(b)
            verts.append((r*math.cos(a),r*math.sin(a),minor*math.sin(b)))
            n=i*8+j; nextj=(j+1)%8
            faces.append((n,((i+1)%64)*8+j,((i+1)%64)*8+nextj,i*8+nextj))
    obj=mesh(name,verts,faces,mat)
    obj.location=loc
    obj.rotation_euler=rotation
    for p in obj.data.polygons: p.use_smooth=True
    return obj

