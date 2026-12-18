import Rhino,System,traceback
root='D:/myflie/ALL_CODE/swimming/vehicle_models/'
try:
 docs=list(Rhino.RhinoDoc.OpenDocuments())
 if len(docs)!=1:raise Exception('Expected one current Rhino document')
 d=docs[0]
 visible=[o for o in d.Objects if not o.IsHidden and not o.IsDeleted]
 logos=[o for o in visible if (o.Attributes.Name or '').startswith('StrokeLock_')]
 if not logos:raise Exception('No visible StrokeLock objects; model unchanged')
 keep=[o for o in visible if o not in logos]
 if not any((o.Attributes.Name or '').startswith('integral_') for o in keep):raise Exception('Current shell missing')
 selected=[o.Id for o in d.Objects.GetSelectedObjects(False,False)]
 record=d.BeginUndoRecord('Remove top StrokeLock logo')
 try:
  for o in logos:
   if not d.Objects.Delete(o.Id,True):raise Exception('Logo delete failed')
 finally:d.EndUndoRecord(record)
 d.Objects.UnselectAll()
 for o in keep:d.Objects.Select(o.Id)
 opts=Rhino.FileIO.FileWriteOptions();opts.UpdateDocumentPath=False;opts.WriteSelectedObjectsOnly=True;opts.IncludeRenderMeshes=True;opts.IncludePreviewImage=True;opts.WriteGeometryOnly=False;opts.WriteUserData=True;opts.SuppressDialogBoxes=True;opts.SuppressAllInput=True;opts.FileVersion=8
 path=root+u'\u5c0f\u8f66_\u5f53\u524d\u7248\u672c_\u53bb\u9664\u9876\u90e8Logo_20261102.3dm'
 if System.IO.File.Exists(path):path=path[:-4]+'_'+System.DateTime.Now.ToString('HHmmss')+'.3dm'
 try:
  if not d.WriteFile(path,opts):raise Exception('Export failed')
 finally:
  d.Objects.UnselectAll()
  for id in selected:d.Objects.Select(id)
  d.Views.Redraw()
 file=Rhino.FileIO.File3dm.Read(path)
 count=0
 for o in file.Objects:
  count+=1
  if 'StrokeLock' in (o.Attributes.Name or ''):raise Exception('Logo remains in output')
 cap=Rhino.Display.ViewCapture();cap.Width=1400;cap.Height=850
 bitmap=cap.CaptureToBitmap(d.Views.ActiveView)
 if bitmap:bitmap.Save(root+'current_without_logo_preview.png');bitmap.Dispose()
 status='SUCCESS removed='+str(len(logos))+' exported='+str(count)+' logoObjectsInOutput=0 source='+str(d.Path)+' output='+path
 System.IO.File.WriteAllText(root+'without_logo_export_status.txt',status)
 print(status)
except:
 status=traceback.format_exc();System.IO.File.WriteAllText(root+'without_logo_export_status.txt',status);print(status)
