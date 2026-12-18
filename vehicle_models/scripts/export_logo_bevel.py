import Rhino,System,json
d=list(Rhino.RhinoDoc.OpenDocuments())[0]
out=[]
for o in d.Objects:
 if o.IsHidden or o.IsDeleted or not (o.Attributes.Name or '').startswith('StrokeLock_exact_'):continue
 m=o.Geometry
 out.append({'id':str(o.Id),'v':[[float(v.X),float(v.Y),float(v.Z)] for v in m.Vertices],'f':[[f.A,f.B,f.C] if f.IsTriangle else [f.A,f.B,f.C,f.D] for f in m.Faces]})
System.IO.File.WriteAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\logo_bevel_input.json',json.dumps(out))
print('exported '+str(len(out)))
