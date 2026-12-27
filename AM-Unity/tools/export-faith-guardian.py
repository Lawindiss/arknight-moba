"""Build shared real-time tower geometry. Run Blender -b --factory-startup --disable-autoexec model.blend -P this.py -- Guardian.bytes"""
import sys, struct, math, json, collections, hashlib
from pathlib import Path
import bpy
from mathutils import Vector

dest=Path(sys.argv[sys.argv.index('--')+1])
assert dest.suffix=='.bytes' and not dest.exists() or (dest.suffix=='.bytes' and not dest.samefile(bpy.data.filepath))
obs=[o for o in bpy.context.scene.objects if o.parent_bone and not o.hide_render and o.type in ('MESH','CURVE')]
assert len(obs)>300 and any(o.parent_bone=='PROP.R' for o in obs)
def col(o):return o.users_collection[0].name
def center(o):return sum((o.matrix_world @ Vector(p) for p in o.bound_box), Vector())/8
# Neutralize the asymmetric carry angles around the actual grips. The player
# raises both forearms and spins each four-tube cluster about its own axis.
def xyz(v):return (v.x,v.z,v.y)
grips=[Vector((sign*1.53,-.308,4.25)) for sign in (-1,1)]
axes=[]
align=[]
for j,side in enumerate(['PROP.R','PROP.L']):
 def centre_of(key):
  parts=[center(o) for o in obs if col(o)==side and o.name.startswith(key)]
  assert len(parts)==4
  return sum(parts,Vector())/4
 tip=centre_of('Obsidian enamel')
 direction=(tip-centre_of('Ebony fluting')).normalized()
 # Forward is -Y in Blender, -Z in Unity.
 q=direction.rotation_difference(Vector((0,0,-1)))
 align.append(q)
 axes.append(xyz(grips[j]+q@(tip-grips[j])))
# Display-scale colours; regions in the same group share a shader finish.
palette={
 'Black':0x161d2b,'Brass':0xb37234,'Carbon':0x243148,'Crimson':0xe52139,
 'Electrum':0xffedab,'Flax':0xf1d195,'Glacier':0x7896b7,'Glass':0xff283b,
 'Gold':0xffc15a,'Ivory':0xfff9e8,'argent':0xc8d5e9,'bevel':0x7e91ae,
 'braid':0xffedbc,'ceramic':0xf8f7ee,'garnet':0xb72034,'gilt':0xf5bc60,
 'mantle':0xb51127,'Lapis':0x1d6ca2,'Light':0xffebad,'Onyx':0x252637,
 'Oxblood':0x941931,'Ray':0xffefbb,'Rim':0xff5549,'Silver':0xdae5fa,
 'Steel':0x344362,'Vermilion':0xe82647,'Void':0x070a16,'Wine':0x82142a}
team={'Crimson','Glass','garnet','mantle','Oxblood','Rim','Vermilion','Wine'}
luminous={'Light','Ray'}
gilded={'Gold','Electrum','Brass','gilt'}
def group(o):
 c=col(o)
 if c[:-2] in ['PROP','FORE','HAND']:
  spin=o.name.startswith(('Ebony fluting','Terminal ferrule','Obsidian enamel','Binding •'))
  return (3 if spin else 1)+int(c.endswith('.L'))
 return 0
kept=[]
for o in obs:
 size=max(o.dimensions)
 if not o.name.startswith(("Obsidian enamel","Terminal ferrule")) and size<(.09 if col(o)=="HELMET" else .34 if col(o)=="HONOURS" or col(o).startswith("HAND") else .195):continue
 if 'Halo / satellites' in o.name or 'Halo / corona.' in o.name:continue
 if o.name.startswith(('Glove | finger','Ebon keys.')) and size<.23:continue
 # Skip the studio bevels and subdivision passes. Reduce only dense panels.
 o.modifiers.clear()
 if o.type=='CURVE':
  o.data.resolution_u=1
  o.data.bevel_resolution=0
  o.data.bevel_depth*=1.28
  o.modifiers.new("Reduce curves","DECIMATE").ratio=.33
 elif len(o.data.polygons)>13:
  dec=o.modifiers.new('Battlefield silhouette','DECIMATE')
  dec.ratio=min(.48,(170 if 'velvet train' in o.name else 144 if 'damask' in o.name or 'corona' in o.name else 22)/len(o.data.polygons))
 kept.append(o)
bpy.context.view_layer.update()
dg=bpy.context.evaluated_depsgraph_get()
vertices={}
indices=[]
budget=collections.Counter()
def append(p,n,rgb,group,finish):
 key=struct.pack('<3f3b3BBB',*p,*(max(-127,min(127,round(x*127))) for x in n),rgb>>16,(rgb>>8)&255,rgb&255,group,finish)
 indices.append(vertices.setdefault(key,len(vertices)))
for o in kept:
 node=o.evaluated_get(dg)
 mesh=node.to_mesh()
 if not mesh:continue
 mesh.calc_loop_triangles()
 frame=node.matrix_world
 rot=frame.to_3x3().inverted_safe().transposed()
 c=col(o);g=group(o);j=int(c.endswith('.L'))
 def point(v):
  p=frame@v
  if c.startswith('PROP.'):
   p=grips[j]+align[j]@(p-grips[j])
  if c=='HELMET':
   if 'Halo /' in o.name:
    p=Vector((p.x*1.87,p.y*1.87,9.04+(p.z-8.22)*1.6))
    if 'corona' in o.name:
     ring=Vector((p.x,p.y,0)).normalized()
     p=ring*(1.01+(Vector((p.x,p.y,0)).length-1.01)*2.85)+Vector((0,0,p.z))
    p.y*=.66
   else:
    # Present the visor to the elevated battlefield camera.
    from mathutils import Matrix
    p=Vector((0,0,7.36))+Matrix.Rotation(-.4,3,'X')@Vector((p.x*1.36,p.y*1.31,(p.z-7.3)*1.2))
  return xyz(p)
 ps=[point(v.co) for v in mesh.vertices]
 for t in mesh.loop_triangles:
  material=mesh.materials[t.material_index] if mesh.materials else None
  name=material.name.split(' • ')[-1] if material else 'Steel'
  finish=1 if name in team else 2 if name in luminous or 'Halo /' in o.name else 3 if name in gilded else 4 if g>=3 and o.name.startswith('Terminal') else 0
  n=(rot@t.normal).normalized()
  if c.startswith('PROP.'):n=align[j]@n
  normal=xyz(n)
  for i in t.vertices:append(ps[i],normal,palette[name],g,finish)
  budget[c]+=1
 node.to_mesh_clear()
# Bake short contact shadows once, separately for the moving weapon groups
# and the fixed armour. No dynamic shadow maps or per-frame CPU deformation.
from mathutils.bvhtree import BVHTree
points=[]
normals=[]
groups=[]
for data in vertices:
 raw=struct.unpack('<3f3b3BBB',data)
 points.append(Vector(raw[:3]))
 normals.append(Vector(raw[3:6]).normalized())
 groups.append(raw[9])
faces=[[],[],[]]
for start in range(0,len(indices),3):
 tri=indices[start:start+3]
 part=groups[tri[0]]
 faces[0 if not part else 1-(part%2)+1].append(tri)
trees=[BVHTree.FromPolygons(points,faces[i],all_triangles=True) for i in range(3)]
dirs=[Vector((math.cos(i*2.4)*math.sqrt(1-d*d),d,math.sin(i*2.4)*math.sqrt(1-d*d)))for i in range(24) for d in [(i-11.5)/12]]
shaded=[]
for data,p,n,part in zip(vertices,points,normals,groups):
 tree=trees[0 if not part else 1-(part%2)+1]
 occ=0
 for direction in dirs:
  weight=direction.dot(n)
  if weight<.04:continue
  hit=tree.ray_cast(p+n*.014,direction,1.02)[3]
  if hit is not None:occ+=weight*(1-hit/1.02)
 value=1-min(.48,.097*occ) if data[-1]!=2 else 1
 shaded.append(data[:15]+bytes(round(v*value) for v in data[15:18])+data[18:])
with dest.open('wb') as f:
 f.write(struct.pack('<4sII6f',b'FM11',len(vertices),len(indices),*axes[0],*axes[1]))
 for k in shaded:f.write(k)
 f.write(struct.pack('<%dI'%len(indices),*indices))
print(json.dumps(dict(triangles=len(indices)//3,vertices=len(vertices),axes=axes,budget=budget,objects=len(kept),source=hashlib.sha256(Path(bpy.data.filepath).read_bytes()).hexdigest(),output=hashlib.sha256(dest.read_bytes()).hexdigest())))
