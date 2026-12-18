import Rhino,System
d=list(Rhino.RhinoDoc.OpenDocuments())[0]
G=Rhino.Geometry
v=d.Views.ActiveView
v.ActiveViewport.SetCameraLocations(G.Point3d(140,55,70),G.Point3d(170,-130,340))
v.ActiveViewport.ZoomBoundingBox(G.BoundingBox(G.Point3d(10,20,60),G.Point3d(270,90,100)))
v.Redraw()
cap=Rhino.Display.ViewCapture();cap.Width=1600;cap.Height=900
bitmap=cap.CaptureToBitmap(v);bitmap.Save(r'D:\myflie\ALL_CODE\swimming\vehicle_models\smooth_logo_detail.png');bitmap.Dispose()
print('Captured logo detail')
