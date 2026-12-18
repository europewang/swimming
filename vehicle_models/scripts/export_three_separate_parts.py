import Rhino,System,traceback
root='D:/myflie/ALL_CODE/swimming/vehicle_models/'
try:
 docs=list(Rhino.RhinoDoc.OpenDocuments())
 if len(docs)!=1:raise Exception('Expected one current Rhino document')
 d=docs[0]
 visible=[o for o in d.Objects if not o.IsHidden and not o.IsDeleted]
 def one(test):
  found=[o for o in visible if test(o.Attributes.Name or '')]
  if len(found)!=1:raise Exception('Part selection is ambiguous: '+str(len(found)))
  return found[0]
 shell=one(lambda n:n.startswith('integral_'))
 plate=one(lambda n:n.startswith('base_'))
 tube=one(lambda n:n.startswith(u'\u94a2\u7ba1_\u5916\u5f84'))
 parts=[(u'01_\u5916\u58f3_\u65e0Logo.3dm',shell),(u'02_\u5e95\u677f_5mm.3dm',plate),(u'03_\u94a2\u7ba1.3dm',tube)]
 folder=root+u'\u5c0f\u8f66\u65e0Logo_\u96f6\u4ef6\u62c6\u5206_20261102'
 if System.IO.Directory.Exists(folder):folder+='_'+System.DateTime.Now.ToString('HHmmss')
 System.IO.Directory.CreateDirectory(folder)
 opts=Rhino.FileIO.FileWriteOptions();opts.UpdateDocumentPath=False;opts.WriteSelectedObjectsOnly=True;opts.IncludeRenderMeshes=True;opts.IncludePreviewImage=True;opts.WriteGeometryOnly=False;opts.WriteUserData=True;opts.SuppressDialogBoxes=True;opts.SuppressAllInput=True;opts.FileVersion=8
 selected=[o.Id for o in d.Objects.GetSelectedObjects(False,False)]
 reports=[]
 try:
  for name,o in parts:
   if not isinstance(o.Geometry,Rhino.Geometry.Brep) or not o.Geometry.IsValid or not o.Geometry.IsSolid:raise Exception('Part is not a valid closed solid: '+str(o.Id))
   d.Objects.UnselectAll();d.Objects.Select(o.Id)
   path=folder+'/'+name
   if not d.WriteFile(path,opts):raise Exception('Export failed: '+path)
   f=Rhino.FileIO.File3dm.Read(path)
   exported=list(f.Objects)
   if len(exported)!=1 or exported[0].Attributes.Name!=o.Attributes.Name:raise Exception('Unexpected objects in output')
   g=exported[0].Geometry
   if not g.IsValid or not g.IsSolid:raise Exception('Output is not closed')
   reports.append(path+' | objects=1 | valid closed solid | '+str(g.GetBoundingBox(True)))
 finally:
  d.Objects.UnselectAll()
  for id in selected:d.Objects.Select(id)
  d.Views.Redraw()
 System.IO.File.WriteAllText(root+'three_parts_export_result.txt','\n'.join(reports))
 print('\n'.join(reports))
except:print(traceback.format_exc())
