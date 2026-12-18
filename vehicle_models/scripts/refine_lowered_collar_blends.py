import Rhino,System,traceback
G=Rhino.Geometry
root='D:/myflie/ALL_CODE/swimming/vehicle_models/'
def log(s):System.IO.File.WriteAllText(root+'collar_refine_status.txt',s)
try:
 d=list(Rhino.RhinoDoc.OpenDocuments())[0]
 source=d.Objects.FindId(System.Guid('2a2c03bb-24bc-47d4-bec1-04e76eba7c7d'))
 current=[o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('integral_')][0]
 if source is None or source.Id==current.Id:raise Exception('Original shell reference missing')
 class Deform(G.SpaceMorph):
  def __init__(self):self.Tolerance=.005;self.PreserveStructure=False;self.QuickPreview=False
  def ease(self,t):
   t=max(0.,min(1.,t));return t*t*t*(10+t*(-15+6*t))
  def MorphPoint(self,p):
   spread=5+22*self.ease((p.Z-12)/18)
   def band(a,b):return self.ease((p.X-(a-spread))/spread)*self.ease(((b+spread)-p.X)/spread)
   wx=max(band(33,94),band(186,247))
   wy=self.ease((p.Y-94)/4)
   wz=self.ease((p.Z-2)/6)*(1-self.ease((p.Z-55)/17))
   return G.Point3d(p.X,p.Y,p.Z-3*wx*wy*wz)
 b=source.Geometry.DuplicateBrep();log('Computing wider upper blends; original lower hole zones retained')
 if not Deform().Morph(b) or not b.IsValid or not b.IsSolid:raise Exception('Invalid refinement; current retained')
 a=current.Attributes.Duplicate();a.Mode=Rhino.DocObjects.ObjectMode.Normal
 id=d.Objects.AddBrep(b,a)
 if id==System.Guid.Empty:raise Exception('Add failed')
 d.Objects.Hide(current.Id,True);d.Views.Redraw()
 log('Valid closed shell committed; saving')
 opts=Rhino.FileIO.FileWriteOptions();opts.UpdateDocumentPath=False;opts.IncludeRenderMeshes=True;opts.SuppressDialogBoxes=True;opts.SuppressAllInput=True;opts.FileVersion=8
 path=root+u'\u5c0f\u8f66_\u5e95\u677f5mm\u5411\u4e0b\u52a0\u539a_\u7535\u673a\u652f\u67b6\u4e0b\u79fb3mm_20261101.3dm'
 if not d.WriteFile(path,opts):raise Exception('Save failed')
 log('SUCCESS')
 print('SUCCESS wider collar blends, valid closed shell, saved')
except:log(traceback.format_exc());print(traceback.format_exc())
