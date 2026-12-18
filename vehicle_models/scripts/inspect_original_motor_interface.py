import Rhino,System
G=Rhino.Geometry
d=list(Rhino.RhinoDoc.OpenDocuments())[0]
source=d.Objects.FindId(System.Guid('2a2c03bb-24bc-47d4-bec1-04e76eba7c7d'))
if source is None:raise Exception('Original shell missing')
for o in list(d.Objects):
 if not o.IsHidden and (o.Attributes.Name or '').startswith('integral_') and o.Id!=source.Id:d.Objects.Hide(o.Id,True)
d.Objects.Show(source.Id,True);d.Views.Redraw()
b=source.Geometry
out=[]
for f in b.Faces:
 bb=f.GetBoundingBox(True)
 if bb.Min.X<94 and bb.Max.X>33 and bb.Max.Y>98 and bb.Min.Z<55 and bb.Max.Z>2:
  if bb.Max.X-bb.Min.X<65 and bb.Max.Z-bb.Min.Z<60:
   out.append('FACE '+str(f.FaceIndex)+' '+str(bb)+' '+str(f.UnderlyingSurface().GetType()))
for y in [99,104,108,111]:
 out.append('Y='+str(y))
 for z in [3,6,12,24,36,42,45,48,51]:
  out.append(str(z)+':'+''.join('#' if b.IsPointInside(G.Point3d(x,y,z),.001,True) else '.' for x in range(33,95)))
System.IO.File.WriteAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\original_motor_interface.txt','\n'.join(out))
print('\n'.join(out))
