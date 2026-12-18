import Rhino,System,math,traceback
G=Rhino.Geometry
root='D:/myflie/ALL_CODE/swimming/vehicle_models/'
log=[]
def note(s):
 log.append(s);System.IO.File.WriteAllText(root+'base5_progress.txt','\n'.join(log))
try:
 d=list(Rhino.RhinoDoc.OpenDocuments())[0]
 objs=[o for o in d.Objects if not o.IsHidden and not o.IsDeleted]
 plate=[o for o in objs if (o.Attributes.Name or '').startswith('base_')][0]
 shell=[o for o in objs if (o.Attributes.Name or '').startswith('integral_')][0]
 brackets=[o for o in objs if o.Geometry.ObjectType==Rhino.DocObjects.ObjectType.Brep and 39<o.Geometry.GetBoundingBox(True).Max.X-o.Geometry.GetBoundingBox(True).Min.X<41 and abs(o.Geometry.GetBoundingBox(True).Min.Z+2)<.01 and abs(o.Geometry.GetBoundingBox(True).Max.Z-45.5)<.01]
 if len(brackets)!=2:raise Exception('Expected exactly two original motor brackets')
 opts=Rhino.FileIO.FileWriteOptions();opts.UpdateDocumentPath=False;opts.IncludeRenderMeshes=True;opts.SuppressDialogBoxes=True;opts.SuppressAllInput=True;opts.FileVersion=8
 backup=root+u'\u5c0f\u8f66_\u5e95\u677f5mm\u4fee\u6539\u524d\u5907\u4efd_20261101.3dm'
 if not System.IO.File.Exists(backup) and not d.WriteFile(backup,opts):raise Exception('Backup failed')
 note('Backup saved; preparing geometry')
 base=plate.Geometry.DuplicateBrep()
 tr=G.Transform.Scale(G.Plane.WorldXY,1,1,2.5)
 base.Transform(tr);base.Transform(G.Transform.Translation(0,0,-3))
 if not base.IsValid or not base.IsSolid:raise Exception('Invalid base')
 bb=base.GetBoundingBox(True)
 if abs(bb.Min.Z+3)>.001 or abs(bb.Max.Z-2)>.001:raise Exception('Wrong base height')
 class LowerMotorCollars(G.SpaceMorph):
  def __init__(self):
   self.Tolerance=.005;self.PreserveStructure=False;self.QuickPreview=False
  def ease(self,t):
   t=max(0.0,min(1.0,t));return t*t*t*(10+t*(-15+6*t))
  def band(self,x,a,b):return self.ease((x-(a-5))/5)*self.ease(((b+5)-x)/5)
  def MorphPoint(self,p):
   wx=max(self.band(p.X,33,94),self.band(p.X,186,247))
   wy=self.ease((p.Y-94)/4)
   wz=self.ease((p.Z-2)/6)*(1-self.ease((p.Z-55)/17))
   return G.Point3d(p.X,p.Y,p.Z-3*wx*wy*wz)
 body=shell.Geometry.DuplicateBrep()
 note('Base is closed and 5mm thick. Morphing wheel-side collars only.')
 morph=LowerMotorCollars()
 if not morph.Morph(body):raise Exception('Shell morph failed')
 if not body.IsValid or not body.IsSolid:raise Exception('Shell validity failed; originals unchanged')
 note('Shell remains valid closed solid')
 candidates=[(plate,base,'base_5mm_topZ2_bottomZminus3'),(shell,body,shell.Attributes.Name)]
 for o in brackets:
  b=o.Geometry.DuplicateBrep();b.Transform(G.Transform.Translation(0,0,-3))
  candidates.append((o,b,o.Attributes.Name+'_down3mm'))
 # Mesh probes check whether the moved collars newly intrude into the plate.
 mesh=G.Mesh()
 mp=G.MeshingParameters();mp.MaximumEdgeLength=1;mp.Tolerance=.01
 for mm in G.Mesh.CreateFromBrep(body,mp):mesh.Append(mm)
 hits=[]
 for v in mesh.Vertices:
  if -2.99<v.Z<1.99 and base.IsPointInside(G.Point3d(v),.01,True):hits.append([v.X,v.Y,v.Z])
 note('Shell vertices strictly inside thickened base: '+str(len(hits)))
 if hits:
  note('Relieving lower shell only against new plate; top/internal seats unchanged')
  diff=G.Brep.CreateBooleanDifference(body,base,.005)
  if not diff or len(diff)!=1 or not diff[0].IsValid or not diff[0].IsSolid:raise Exception('Interface clearance failed; originals unchanged')
  body=diff[0];candidates[1]=(shell,body,shell.Attributes.Name)
 added=[]
 for old,g,name in candidates:
  a=old.Attributes.Duplicate();a.Mode=Rhino.DocObjects.ObjectMode.Normal;a.Name=name
  id=d.Objects.AddBrep(g,a)
  if id==System.Guid.Empty:
   for ii in added:d.Objects.Delete(ii,True)
   raise Exception('Add candidate failed')
  added.append(id)
 for old,g,name in candidates:d.Objects.Hide(old.Id,True)
 d.Views.Redraw()
 path=root+u'\u5c0f\u8f66_\u5e95\u677f5mm\u5411\u4e0b\u52a0\u539a_\u7535\u673a\u652f\u67b6\u4e0b\u79fb3mm_20261101.3dm'
 note('Geometry committed. Saving result.')
 if not d.WriteFile(path,opts):raise Exception('Result save failed')
 note('SUCCESS saved='+path+' base -3..2; brackets -5..42.5; shell valid solid')
 print('\n'.join(log))
except:
 note(traceback.format_exc());print(log[-1])
