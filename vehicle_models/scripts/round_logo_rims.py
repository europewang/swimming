import Rhino,System,json,math,traceback
from System.Collections.Generic import List
G=Rhino.Geometry
try:
 d=list(Rhino.RhinoDoc.OpenDocuments())[0]
 old=[o for o in d.Objects if not o.IsHidden and not o.IsDeleted and (o.Attributes.Name or '').startswith('StrokeLock_exact_')]
 shell=[o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('integral_')][0]
 mp=G.MeshingParameters();mp.MaximumEdgeLength=.4;mp.MinimumEdgeLength=.01;mp.Tolerance=.005;mp.RefineGrid=True
 target=G.Mesh()
 for fi in [376,377]:
  for m in G.Mesh.CreateFromBrep(shell.Geometry.Faces[fi].DuplicateFace(False),mp):target.Append(m)
 data=json.loads(System.IO.File.ReadAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\logo_contours.json'))
 points=[p for a in data for l in a['loops'] for p in l]
 xmin=min(p[0] for p in points);xmax=max(p[0] for p in points)
 yc=(min(p[1] for p in points)+max(p[1] for p in points))/2.0;scale=220.0/(xmax-xmin)
 pending=[];report=[]
 for item in data:
  curves=[]
  for l in item['loops']:
   pp=[G.Point3d(30+(p[0]-xmin)*scale,55+(yc-p[1])*scale,0) for p in l];pp.append(pp[0])
   curves.append(G.Curve.CreateInterpolatedCurve(pp,3,G.CurveKnotStyle.ChordPeriodic))
  for f in G.Brep.CreatePlanarBreps(curves,.001):
   if f.Faces[0].NormalAt(0,0).Z<0:f.Flip()
   solid=G.Brep.CreateFromOffsetFace(f.Faces[0],1.75,.001,False,True)
   if not solid or not solid.IsSolid:raise Exception('Extrusion not closed')
   edges=List[System.Int32]([e.EdgeIndex for e in solid.Edges if e.GetBoundingBox(True).Min.Z>1.74])
   if edges.Count==0:raise Exception('No top edges')
   rounded=None;rad=0
   for radius in [.3,.2,.12,.06]:
    rr=List[System.Double]([radius]*edges.Count)
    results=G.Brep.CreateFilletEdges(solid,edges,rr,rr,G.BlendType.Fillet,G.RailType.RollingBall,.005)
    if results and len(results)==1 and results[0].IsValid and results[0].IsSolid:
     rounded=results[0];rad=radius;break
   if rounded is None:raise Exception('Cannot safely round this contour')
   mesh=G.Mesh()
   for mm in G.Mesh.CreateFromBrep(rounded,mp):mesh.Append(mm)
   for i in range(mesh.Vertices.Count):
    p=mesh.Vertices[i];t=G.Intersect.Intersection.MeshRay(target,G.Ray3d(G.Point3d(p.X,p.Y,150),-G.Vector3d.ZAxis))
    if t<0:raise Exception('Outside top')
    mesh.Vertices.SetVertex(i,p.X,p.Y,150-t+p.Z-.25)
   mesh.Vertices.CombineIdentical(True,True);mesh.UnifyNormals();mesh.Weld(math.pi/3);mesh.Normals.ComputeNormals();mesh.Compact()
   if not mesh.IsValid or not mesh.IsClosed:raise Exception('Rounded mesh not closed')
   pending.append(mesh);report.append(rad)
 ids=[]
 for mesh in pending:
  a=old[0].Attributes.Duplicate();a.Name='StrokeLock_exact_rounded_rim'
  ids.append(d.Objects.AddMesh(mesh,a))
 for o in old:d.Objects.Hide(o.Id,True)
 d.Views.Redraw()
 opts=Rhino.FileIO.FileWriteOptions();opts.UpdateDocumentPath=False;opts.IncludeRenderMeshes=True;opts.SuppressDialogBoxes=True;opts.SuppressAllInput=True;opts.FileVersion=8
 path=u'D:\\myflie\\ALL_CODE\\swimming\\vehicle_models\\\u5c0f\u8f66_PETG\u5b57\u6807\u8fb9\u7f18\u5706\u89d2\u7248_20261101.3dm'
 print('Rounded parts='+str(len(ids))+' radii='+str(report)+' saved='+str(d.WriteFile(path,opts)))
 cap=Rhino.Display.ViewCapture();cap.Width=1600;cap.Height=900
 bitmap=cap.CaptureToBitmap(d.Views.ActiveView);bitmap.Save(r'D:\myflie\ALL_CODE\swimming\vehicle_models\rounded_logo_preview.png');bitmap.Dispose()
 status='SUCCESS '+str(report)
except:
 status=traceback.format_exc()
System.IO.File.WriteAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\rounded_logo_status.txt',status)
print(status)
