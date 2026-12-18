import Rhino,System,traceback
G=Rhino.Geometry
root='D:/myflie/ALL_CODE/swimming/vehicle_models/'
def note(s):System.IO.File.WriteAllText(root+'arch_rebuild_status.txt',s)
try:
 d=list(Rhino.RhinoDoc.OpenDocuments())[0]
 old=d.Objects.FindId(System.Guid('2a2c03bb-24bc-47d4-bec1-04e76eba7c7d'))
 if old is None:raise Exception('Original shell missing')
 body=old.Geometry.DuplicateBrep();patches=[]
 print('BODY orientation='+str(body.SolidOrientation))
 if body.SolidOrientation==G.BrepSolidOrientation.Inward:body.Flip()
 for center in [63.5,216.5]:
  matches=[]
  for f in body.Faces:
   bb=f.GetBoundingBox(True)
   if abs(bb.Min.X-(center-20.2))<.01 and abs(bb.Max.X-(center+20.2))<.01 and abs(bb.Min.Z-25.5)<.01 and abs(bb.Max.Z-45.7)<.01:matches.append(f)
  if len(matches)!=1:raise Exception('Expected unique original arch face '+str(center)+' found '+str(len(matches)))
  roof=matches[0].DuplicateFace(False)
  plane=G.Plane.WorldXY;plane.Origin=G.Point3d(center,0,0)
  roof.Transform(G.Transform.Scale(plane,1.01,1,1))
  top=roof.DuplicateBrep();top.Transform(G.Transform.Translation(0,0,.08))
  bottom=roof.DuplicateBrep();bottom.Transform(G.Transform.Translation(0,0,-3))
  parts=[top,bottom]
  for c in top.DuplicateNakedEdgeCurves(True,True):
   s=G.Surface.CreateExtrusion(c,G.Vector3d(0,0,-3.08))
   parts.append(s.ToBrep())
  joined=G.Brep.JoinBreps(parts,.002)
  if not joined or len(joined)!=1 or not joined[0].IsValid or not joined[0].IsSolid:raise Exception('Invalid arch filler')
  patch=joined[0]
  if patch.SolidOrientation==G.BrepSolidOrientation.Inward:patch.Flip()
  patches.append(patch)
  print('PATCH '+str(center)+' solid='+str(patch.IsSolid)+' box='+str(patch.GetBoundingBox(True))+' vol='+str(G.VolumeMassProperties.Compute(patch).Volume))
  for yy in [100,105,110,113]:
   p=G.Point3d(center,yy,45.74)
   print('PROBE '+str(yy)+' body='+str(body.IsPointInside(p,.001,True))+' patch='+str(patch.IsPointInside(p,.001,True)))
 note('Original side restored. Two closed arch inserts built; union running.')
 result=[body]
 for patch in patches:
  result=G.Brep.CreateBooleanUnion([result[0],patch],.003)
  if result and len(result)>1:
   for rb in result:print('UNION component faces='+str(rb.Faces.Count)+' bbox='+str(rb.GetBoundingBox(True))+' volume='+str(G.VolumeMassProperties.Compute(rb).Volume if rb.IsSolid else -1))
  if not result or len(result)!=1:raise Exception('Sequential union failed count='+str(len(result) if result else -1))
 if not result or len(result)!=1 or not result[0].IsValid or not result[0].IsSolid:raise Exception('Arch union failed; original shell retained')
 final=result[0]
 # The insert must not intersect the lowered metal brackets.
 for o in d.Objects:
  if o.IsHidden or not (o.Attributes.Name or '').endswith('_down3mm'):continue
  intersections=G.Brep.CreateBooleanIntersection(final,o.Geometry,.003)
  if intersections:
   volumes=[G.VolumeMassProperties.Compute(x).Volume for x in intersections if x.IsSolid]
   if sum(volumes)>.02:raise Exception('Motor bracket interference '+str(sum(volumes)))
 a=old.Attributes.Duplicate();a.Mode=Rhino.DocObjects.ObjectMode.Normal;a.Name='integral_shell_original_side_rebuilt_lowered_motor_arches'
 id=d.Objects.AddBrep(final,a)
 if id==System.Guid.Empty:raise Exception('Add failed')
 for o in list(d.Objects):
  if not o.IsHidden and o.Id!=id and (o.Attributes.Name or '').startswith('integral_'):d.Objects.Hide(o.Id,True)
 d.Views.Redraw();note('Rebuilt closed integral shell committed; saving')
 opts=Rhino.FileIO.FileWriteOptions();opts.UpdateDocumentPath=False;opts.IncludeRenderMeshes=True;opts.SuppressDialogBoxes=True;opts.SuppressAllInput=True;opts.FileVersion=8
 path=root+u'\u5c0f\u8f66_5mm\u5e95\u677f_\u539f\u4fa7\u9762\u4fdd\u7559_\u7535\u673a\u5f00\u53e3\u91cd\u5efa_20261102.3dm'
 if not d.WriteFile(path,opts):raise Exception('Save failed')
 note('SUCCESS valid closed shell; original exterior retained; arch crowns lowered 3mm; base and brackets unchanged')
 print('SUCCESS '+path)
except:note(traceback.format_exc());print(traceback.format_exc())
