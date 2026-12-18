import Rhino,System,json,math
from System.Drawing import Color
G=Rhino.Geometry
d=list(Rhino.RhinoDoc.OpenDocuments())[0]
old=[o for o in d.Objects if not o.IsHidden and not o.IsDeleted and (o.Attributes.Name or '').startswith('StrokeLock_exact_')]
shell=[o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('integral_')][0]
mp=G.MeshingParameters()
mp.MaximumEdgeLength=.4
mp.MinimumEdgeLength=.01
mp.Tolerance=.001
mp.RefineGrid=True
target=G.Mesh()
for fi in [376,377]:
 for m in G.Mesh.CreateFromBrep(shell.Geometry.Faces[fi].DuplicateFace(False),mp):target.Append(m)
data=json.loads(System.IO.File.ReadAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\logo_contours.json'))
points=[p for a in data for l in a['loops'] for p in l]
xmin=min(p[0] for p in points);xmax=max(p[0] for p in points)
ycenter=(min(p[1] for p in points)+max(p[1] for p in points))/2.0
scale=220.0/(xmax-xmin)
def height(x,y):
 t=G.Intersect.Intersection.MeshRay(target,G.Ray3d(G.Point3d(x,y,150),-G.Vector3d.ZAxis))
 if t<0:raise Exception('Outside top '+str(x)+','+str(y))
 return 150-t
made=[]
try:
 for item in data:
  curves=[]
  for l in item['loops']:
   pp=[G.Point3d(30+(p[0]-xmin)*scale,55+(ycenter-p[1])*scale,0) for p in l]
   pp.append(pp[0])
   c=G.Curve.CreateInterpolatedCurve(pp,3,G.CurveKnotStyle.ChordPeriodic)
   if not c or not c.IsClosed:raise Exception('Invalid smooth contour')
   curves.append(c)
  flats=G.Brep.CreatePlanarBreps(curves,.001)
  if not flats:raise Exception('Smooth planar outline failed')
  for f in flats:
   mesh=G.Mesh()
   for mm in G.Mesh.CreateFromBrep(f,mp):mesh.Append(mm)
   mesh.Faces.ConvertQuadsToTriangles()
   mesh.Vertices.CombineIdentical(True,True)
   bounds=mesh.GetNakedEdges()
   solid=G.Mesh();n=mesh.Vertices.Count
   for zoff in [-.25,1.5]:
    for v in mesh.Vertices:solid.Vertices.Add(v.X,v.Y,height(v.X,v.Y)+zoff)
   for face in mesh.Faces:
    solid.Faces.AddFace(face.C,face.B,face.A)
    solid.Faces.AddFace(face.A+n,face.B+n,face.C+n)
   for line in bounds:
    for k in range(line.Count-1):
     p=line[k];q=line[k+1];i=solid.Vertices.Count
     zp=height(p.X,p.Y);zq=height(q.X,q.Y)
     for v in [G.Point3d(p.X,p.Y,zp-.25),G.Point3d(q.X,q.Y,zq-.25),G.Point3d(q.X,q.Y,zq+1.5),G.Point3d(p.X,p.Y,zp+1.5)]:solid.Vertices.Add(v)
     solid.Faces.AddFace(i,i+1,i+2,i+3)
   solid.Vertices.CombineIdentical(True,True)
   solid.UnifyNormals()
   solid.Unweld(math.pi/4,False)
   solid.Normals.ComputeNormals()
   solid.Compact()
   if not solid.IsValid or not solid.IsClosed:raise Exception('Invalid closed mesh')
   a=old[0].Attributes.Duplicate();a.Name='StrokeLock_exact_smooth_'+item['color']
   made.append(d.Objects.AddMesh(solid,a))
 for o in old:d.Objects.Hide(o.Id,True)
except:
 for id in made:d.Objects.Delete(id,True)
 raise
d.Views.Redraw()
opts=Rhino.FileIO.FileWriteOptions();opts.UpdateDocumentPath=False;opts.IncludeRenderMeshes=True;opts.SuppressDialogBoxes=True;opts.SuppressAllInput=True;opts.FileVersion=8
path=u'D:\\myflie\\ALL_CODE\\swimming\\vehicle_models\\\u5c0f\u8f66_PETG\u539f\u5b57\u5f62\u4fdd\u771f\u6d6e\u96d5\u7248_20261101.3dm'
print('smooth closed parts='+str(len(made))+' saved='+str(d.WriteFile(path,opts)))
cap=Rhino.Display.ViewCapture();cap.Width=1600;cap.Height=1000
bitmap=cap.CaptureToBitmap(d.Views.ActiveView);bitmap.Save(r'D:\myflie\ALL_CODE\swimming\vehicle_models\smooth_logo_preview.png');bitmap.Dispose()
