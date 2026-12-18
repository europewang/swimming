import Rhino,System,math,traceback
G=Rhino.Geometry
root='D:/myflie/ALL_CODE/swimming/vehicle_models/'
def note(s):System.IO.File.WriteAllText(root+'radial_collar_status.txt',s)
try:
 d=list(Rhino.RhinoDoc.OpenDocuments())[0]
 old=d.Objects.FindId(System.Guid('2a2c03bb-24bc-47d4-bec1-04e76eba7c7d'))
 class ArchTransition(G.SpaceMorph):
  def __init__(self):self.Tolerance=.003;self.PreserveStructure=False;self.QuickPreview=False
  def ease(self,t):
   t=max(0.,min(1.,t));return t*t*t*(10+t*(-15+6*t))
  def MorphPoint(self,p):
   weights=[]
   for cx in [63.5,216.5]:
    radius=math.sqrt((p.X-cx)**2+max(0.,p.Z-25.5)**2)
    weights.append(1-self.ease((radius-20.2)/6.5))
   w=max(weights)*self.ease((p.Y-92)/4)*self.ease((p.Z-2)/6)
   return G.Point3d(p.X,p.Y,p.Z-3*w)
 body=old.Geometry.DuplicateBrep();note('Rebuilding arch transition only within R20.2..26.7; exterior side untouched')
 if not ArchTransition().Morph(body) or not body.IsValid or not body.IsSolid:raise Exception('Candidate failed; original retained')
 note('Valid closed shell; preparing replacement')
 a=old.Attributes.Duplicate();a.Mode=Rhino.DocObjects.ObjectMode.Normal;a.Name='integral_shell_original_side_local_arch_transition'
 id=d.Objects.AddBrep(body,a)
 if id==System.Guid.Empty:raise Exception('Add failed')
 for o in list(d.Objects):
  if not o.IsHidden and o.Id!=id and (o.Attributes.Name or '').startswith('integral_'):d.Objects.Hide(o.Id,True)
 d.Views.Redraw()
 opts=Rhino.FileIO.FileWriteOptions();opts.UpdateDocumentPath=False;opts.IncludeRenderMeshes=True;opts.SuppressDialogBoxes=True;opts.SuppressAllInput=True;opts.FileVersion=8
 path=root+u'\u5c0f\u8f66_5mm\u5e95\u677f_\u539f\u4fa7\u9762\u4fdd\u7559_\u7535\u673a\u5f00\u53e3\u91cd\u5efa_20261102.3dm'
 note('Saving candidate')
 if not d.WriteFile(path,opts):raise Exception('Save failed')
 note('SUCCESS original side preserved; local aperture transition rebuilt; base5 and lowered brackets retained')
 print('SUCCESS '+path)
except:note(traceback.format_exc());print(traceback.format_exc())
