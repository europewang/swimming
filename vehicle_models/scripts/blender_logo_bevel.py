import bpy,bmesh,json,math
root='D:/myflie/ALL_CODE/swimming/vehicle_models/'
data=json.load(open(root+'logo_bevel_input.json'))
out=[]
for a in data:
 me=bpy.data.meshes.new('logo');me.from_pydata(a['v'],[],a['f']);me.update()
 bm=bmesh.new();bm.from_mesh(me)
 bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.0001)
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
 bm.normal_update()
 edges=[e for e in bm.edges if e.is_manifold and e.calc_face_angle(0)>math.radians(45)]
 bmesh.ops.bevel(bm,geom=edges,offset=.15,segments=4,affect='EDGES',clamp_overlap=True)
 bmesh.ops.triangulate(bm,faces=list(bm.faces))
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
 bm.verts.ensure_lookup_table();bm.verts.index_update()
 if any(not e.is_manifold for e in bm.edges):raise Exception('Nonmanifold bevel')
 out.append({'id':a['id'],'v':[list(v.co) for v in bm.verts],'f':[[v.index for v in f.verts] for f in bm.faces]})
 bm.free()
json.dump(out,open(root+'logo_bevel_output.json','w'))
print('BEVEL_OK',len(out))
