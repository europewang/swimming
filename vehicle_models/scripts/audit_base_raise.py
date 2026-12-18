import Rhino,System
d=list(Rhino.RhinoDoc.OpenDocuments())[0]
out=[]
for o in d.Objects:
 if o.IsHidden or o.IsDeleted:continue
 b=o.Geometry.GetBoundingBox(True)
 out.append(str(o.Id)+' '+str(o.Attributes.Name)+' '+str(b))
System.IO.File.WriteAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\base_raise_audit.txt','\n'.join(out))
print('\n'.join(out))
