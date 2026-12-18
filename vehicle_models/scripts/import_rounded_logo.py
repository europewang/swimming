import Rhino,System,json,math,traceback
G=Rhino.Geometry
try:
 d=list(Rhino.RhinoDoc.OpenDocuments())[0]
 data=json.loads(System.IO.File.ReadAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\logo_bevel_output.json'))
 pending=[]
 for a in data:
  old=d.Objects.FindId(System.Guid(a['id']))
  if old is None or old.IsHidden:raise Exception('Source changed')
  m=G.Mesh()
  for p in a['v']:m.Vertices.Add(*p)
  for f in a['f']:
   if len(f)==4:m.Faces.AddFace(*f)
   else:
    for i in range(1,len(f)-1):m.Faces.AddFace(f[0],f[i],f[i+1])
  m.Vertices.CombineIdentical(True,True);m.UnifyNormals();m.Weld(math.pi/3);m.Normals.ComputeNormals();m.Compact()
  m.Faces.CullDegenerateFaces()
  if not m.IsValid or not m.IsClosed:raise Exception('Invalid rounded mesh valid='+str(m.IsValid)+' closed='+str(m.IsClosed)+' source='+a['id'])
  pending.append((old,m))
 for old,m in pending:
  at=old.Attributes.Duplicate();at.Name='StrokeLock_exact_rounded_rim_R0.3_limited'
  id=d.Objects.AddMesh(m,at)
  if id==System.Guid.Empty:raise Exception('Add failed')
  d.Objects.Hide(old.Id,True)
 d.Views.Redraw()
 opts=Rhino.FileIO.FileWriteOptions();opts.UpdateDocumentPath=False;opts.IncludeRenderMeshes=True;opts.SuppressDialogBoxes=True;opts.SuppressAllInput=True;opts.FileVersion=8
 path=u'D:\\myflie\\ALL_CODE\\swimming\\vehicle_models\\\u5c0f\u8f66_PETG\u5b57\u6807\u8fb9\u7f18\u5706\u89d2\u7248_20261101.3dm'
 print('Rounded closed parts='+str(len(pending))+' saved='+str(d.WriteFile(path,opts)))
 cap=Rhino.Display.ViewCapture();cap.Width=1600;cap.Height=900
 bitmap=cap.CaptureToBitmap(d.Views.ActiveView);bitmap.Save(r'D:\myflie\ALL_CODE\swimming\vehicle_models\rounded_logo_preview.png');bitmap.Dispose()
except:print(traceback.format_exc())
