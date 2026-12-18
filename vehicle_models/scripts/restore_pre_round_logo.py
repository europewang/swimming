import Rhino,System,json
d=list(Rhino.RhinoDoc.OpenDocuments())[0]
data=json.loads(System.IO.File.ReadAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\logo_bevel_input.json'))
original=[]
for a in data:
 o=d.Objects.FindId(System.Guid(a['id']))
 if o is None:raise Exception('Original relief missing; no changes made')
 original.append(o)
for o in list(d.Objects):
 if not o.IsHidden and (o.Attributes.Name or '').startswith('StrokeLock_exact_rounded_rim'):
  d.Objects.Hide(o.Id,True)
for o in original:d.Objects.Show(o.Id,True)
d.Views.Redraw()
opts=Rhino.FileIO.FileWriteOptions();opts.UpdateDocumentPath=False;opts.IncludeRenderMeshes=True;opts.SuppressDialogBoxes=True;opts.SuppressAllInput=True;opts.FileVersion=8
path=u'D:\\myflie\\ALL_CODE\\swimming\\vehicle_models\\\u5c0f\u8f66_PETG\u539f\u5b57\u5f62\u4fdd\u771f_\u5df2\u64a4\u56de\u5706\u89d2_20261101.3dm'
print('restored='+str(len(original))+' saved='+str(d.WriteFile(path,opts)))
