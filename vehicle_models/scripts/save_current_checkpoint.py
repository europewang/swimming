import Rhino,System
docs=list(Rhino.RhinoDoc.OpenDocuments())
if len(docs)!=1:raise Exception('Expected one Rhino document')
d=docs[0]
opts=Rhino.FileIO.FileWriteOptions()
opts.UpdateDocumentPath=False
opts.IncludeRenderMeshes=True
opts.SuppressDialogBoxes=True
opts.SuppressAllInput=True
opts.FileVersion=8
path=u'D:\\myflie\\ALL_CODE\\swimming\\vehicle_models\\\u5c0f\u8f66_\u7248\u672cB_\u5f53\u524d\u73b0\u573a_\u5e73\u6ed1\u672a\u5b8c\u6210_20261101.3dm'
ok=d.WriteFile(path,opts)
System.IO.File.WriteAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\checkpoint_save_result.txt',str(ok))
print('Checkpoint saved='+str(ok))
