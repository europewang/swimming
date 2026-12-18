import Rhino,System
out=[]
for d in Rhino.RhinoDoc.OpenDocuments():
 for o in d.Objects:
  if o.IsHidden or o.IsDeleted:continue
  n=o.Attributes.Name or ''
  if 'StrokeLock' in n or 'integral_' in n:
   g=o.Geometry
   out.append(str(o.Id)+' '+n+' '+str(g.GetBoundingBox(True))+' '+('faces='+str(g.Faces.Count) if hasattr(g,'Faces') else ''))
System.IO.File.WriteAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\logo_mesh_audit.txt','\n'.join(out))
print('\n'.join(out))
