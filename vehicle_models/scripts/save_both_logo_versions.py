import Rhino,System,traceback
root='D:/myflie/ALL_CODE/swimming/vehicle_models/'
try:
 d=list(Rhino.RhinoDoc.OpenDocuments())[0]
 settings=Rhino.DocObjects.ObjectEnumeratorSettings();settings.DeletedObjects=True;settings.HiddenObjects=True;settings.NormalObjects=True;settings.LockedObjects=True
 deleted=[o for o in d.Objects.GetObjectList(settings) if o.IsDeleted and (o.Attributes.Name or '') in ['StrokeLock_exact_smooth_blue','StrokeLock_exact_smooth_dark']]
 if len(deleted)!=12:
  source=Rhino.FileIO.File3dm.Read(d.Path)
  originals=[o for o in source.Objects if o.Attributes.Mode==Rhino.DocObjects.ObjectMode.Normal and (o.Attributes.Name or '') in ['StrokeLock_exact_smooth_blue','StrokeLock_exact_smooth_dark']]
  if len(originals)!=12:raise Exception('Expected 12 original logo parts; found '+str(len(originals)))
 else:originals=[]
 keep=[o for o in d.Objects if not o.IsHidden and not o.IsDeleted and not (o.Attributes.Name or '').startswith('StrokeLock_')]
 ids=[]
 for o in originals:
  a=o.Attributes.Duplicate();a.Mode=Rhino.DocObjects.ObjectMode.Normal
  id=d.Objects.AddMesh(o.Geometry.DuplicateMesh(),a)
  if id==System.Guid.Empty:raise Exception('Original logo restore failed')
  ids.append(id)
 for o in deleted:
  if not d.Objects.Undelete(o):raise Exception('Restore failed')
  d.Objects.Show(o.Id,True);ids.append(o.Id)
 opts=Rhino.FileIO.FileWriteOptions();opts.UpdateDocumentPath=False;opts.WriteSelectedObjectsOnly=True;opts.IncludeRenderMeshes=True;opts.IncludePreviewImage=True;opts.WriteGeometryOnly=False;opts.WriteUserData=True;opts.SuppressDialogBoxes=True;opts.SuppressAllInput=True;opts.FileVersion=8
 base=root+u'\u5c0f\u8f66_\u5f53\u524d5mm\u5e95\u677f\u7248\u672c_'
 paths=[base+u'\u5e26Logo_20261102.3dm',base+u'\u65e0Logo_20261102.3dm']
 for i,path in enumerate(paths):
  if System.IO.File.Exists(path):path=path[:-4]+'_'+System.DateTime.Now.ToString('HHmmss')+'.3dm';paths[i]=path
 try:
  d.Objects.UnselectAll()
  for o in keep:d.Objects.Select(o.Id)
  for id in ids:d.Objects.Select(id)
  if not d.WriteFile(paths[0],opts):raise Exception('With-logo save failed')
 finally:
  d.Objects.UnselectAll()
  for id in ids:d.Objects.Hide(id,True)
 for o in keep:d.Objects.Select(o.Id)
 try:
  if not d.WriteFile(paths[1],opts):raise Exception('Without-logo save failed')
 finally:d.Objects.UnselectAll();d.Views.Redraw()
 report=[]
 for path in paths:
  f=Rhino.FileIO.File3dm.Read(path)
  logos=[o for o in f.Objects if (o.Attributes.Name or '').startswith('StrokeLock_')]
  report.append(path+' objects='+str(len(list(f.Objects)))+' logos='+str(len(logos)))
 System.IO.File.WriteAllText(root+'both_logo_versions_saved.txt','\n'.join(report))
 print('\n'.join(report))
except:print(traceback.format_exc())
