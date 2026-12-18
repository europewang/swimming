import Rhino
import System
from System.Drawing import Color
d=[x for x in Rhino.RhinoDoc.OpenDocuments() if x.RuntimeSerialNumber==268435458][0]
log=[]
for i in range(d.Materials.Count):
    src=d.Materials[i]
    name=src.Name or ''
    if src.IsDeleted or not (name.startswith('Cart_') or name.startswith('StrokeLock_')):
        continue
    m=Rhino.DocObjects.Material(src)
    m.ToPhysicallyBased()
    pb=m.PhysicallyBased
    pb.Metallic=0.0
    pb.Roughness=0.65 if 'Black' in name else 0.58
    m.SetUserString('Appearance','PETG nonmetal plastic; soft highlights')
    ok=d.Materials.Modify(m,i,True)
    log.append(name+': '+str(ok)+' metallic=0 roughness='+str(pb.Roughness))
mode=[x for x in Rhino.Display.DisplayModeDescription.GetDisplayModes() if x.EnglishName=='Rendered'][0]
d.Views.ActiveView.ActiveViewport.DisplayMode=mode
d.Views.Redraw()
opts=Rhino.FileIO.FileWriteOptions()
opts.UpdateDocumentPath=False
opts.IncludeRenderMeshes=True
opts.SuppressDialogBoxes=True
opts.SuppressAllInput=True
opts.FileVersion=8
path=u'D:\\myflie\\ALL_CODE\\swimming\\vehicle_models\\\u5c0f\u8f66_\u94f6\u7070PETG\u6d6e\u96d5\u7248_20261101.3dm'
log.append('saved='+str(d.WriteFile(path,opts)))
cap=Rhino.Display.ViewCapture()
cap.Width=1400
cap.Height=850
cap.ScaleScreenItems=True
bitmap=cap.CaptureToBitmap(d.Views.ActiveView)
if bitmap:
    bitmap.Save(r'D:\myflie\ALL_CODE\swimming\vehicle_models\petg_relief_render_preview.png')
    bitmap.Dispose()
System.IO.File.WriteAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\petg_material_result.txt','\n'.join(log))
print('\n'.join(log))
