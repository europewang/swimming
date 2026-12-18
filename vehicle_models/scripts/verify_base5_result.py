import Rhino,System
G=Rhino.Geometry
d=list(Rhino.RhinoDoc.OpenDocuments())[0]
objs=[o for o in d.Objects if not o.IsHidden and not o.IsDeleted]
out=[]
for o in objs:
 n=o.Attributes.Name or ''
 if n.startswith('base_') or n.startswith('integral_') or n.endswith('_down3mm'):
  out.append(n+' '+str(o.Geometry.GetBoundingBox(True))+' valid='+str(o.Geometry.IsValid)+' solid='+str(o.Geometry.IsSolid))
v=d.Views.ActiveView
v.ActiveViewport.SetCameraLocations(G.Point3d(140,55,35),G.Point3d(175,320,180))
v.ActiveViewport.ZoomBoundingBox(G.BoundingBox(G.Point3d(-25,-45,-10),G.Point3d(305,120,100)))
v.Redraw()
cap=Rhino.Display.ViewCapture();cap.Width=1400;cap.Height=850
bitmap=cap.CaptureToBitmap(v);bitmap.Save(r'D:\myflie\ALL_CODE\swimming\vehicle_models\base5_downward_preview.png');bitmap.Dispose()
System.IO.File.WriteAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\base5_verified.txt','\n'.join(out))
print('\n'.join(out))
