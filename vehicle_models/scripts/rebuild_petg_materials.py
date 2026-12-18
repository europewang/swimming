import Rhino,System
from System.Drawing import Color
d=[x for x in Rhino.RhinoDoc.OpenDocuments() if x.RuntimeSerialNumber==268435458][0]
def material(name,color):
    m=Rhino.DocObjects.Material()
    m.Name=name
    m.DiffuseColor=color
    m.ReflectionColor=Color.Black
    m.Reflectivity=0
    m.Transparency=0
    m.Shine=12
    m.SpecularColor=Color.FromArgb(45,45,45)
    return m
top=Color.FromArgb(213,217,221)
mid=Color.FromArgb(153,162,171)
black=Color.FromArgb(20,23,26)
ti=d.Materials.Add(material('PETG_Silver_Top_Matte',top))
bi=d.Materials.Add(material('PETG_Black_Base_Matte',black))
parent=material('PETG_GraySilver_Parent_Matte',mid)
parent.MaterialChannelIndexFromId(d.Materials[ti].Id,True)
parent.MaterialChannelIndexFromId(d.Materials[bi].Id,True)
pi=d.Materials.Add(parent)
tc=d.Materials[pi].MaterialChannelIndexFromId(d.Materials[ti].Id,False)
bc=d.Materials[pi].MaterialChannelIndexFromId(d.Materials[bi].Id,False)
li=d.Materials.Add(material('PETG_SilverGray_Logo_Matte',Color.FromArgb(179,186,193)))
for o in list(d.Objects):
    if o.IsHidden or o.IsDeleted:continue
    name=o.Attributes.Name or ''
    if name.startswith('integral_'):
        b=o.Geometry.DuplicateBrep()
        for f in b.Faces:
            c=f.PerFaceColor
            if c.ToArgb()==top.ToArgb():f.MaterialChannelIndex=tc
            elif c.ToArgb()==black.ToArgb():f.MaterialChannelIndex=bc
            else:f.ClearMaterialChannelIndex()
        d.Objects.Replace(o.Id,b)
        a=o.Attributes.Duplicate()
        a.MaterialRefs.Clear()
        a.MaterialIndex=pi
        a.MaterialSource=Rhino.DocObjects.ObjectMaterialSource.MaterialFromObject
        d.Objects.ModifyAttributes(o.Id,a,True)
    elif name.startswith('StrokeLock_exact_') or name.startswith('base_'):
        a=o.Attributes.Duplicate()
        a.MaterialRefs.Clear()
        a.MaterialIndex=li if name.startswith('StrokeLock') else bi
        a.MaterialSource=Rhino.DocObjects.ObjectMaterialSource.MaterialFromObject
        d.Objects.ModifyAttributes(o.Id,a,True)
d.Views.Redraw()
opts=Rhino.FileIO.FileWriteOptions()
opts.UpdateDocumentPath=False
opts.IncludeRenderMeshes=True
opts.SuppressDialogBoxes=True
opts.SuppressAllInput=True
opts.FileVersion=8
path=u'D:\\myflie\\ALL_CODE\\swimming\\vehicle_models\\\u5c0f\u8f66_\u94f6\u7070PETG\u6d6e\u96d5\u7248_20261101.3dm'
print('saved='+str(d.WriteFile(path,opts)))
cap=Rhino.Display.ViewCapture()
cap.Width=1400
cap.Height=850
bitmap=cap.CaptureToBitmap(d.Views.ActiveView)
bitmap.Save(r'D:\myflie\ALL_CODE\swimming\vehicle_models\petg_relief_render_preview.png')
bitmap.Dispose()
print('PETG matte material bindings rebuilt')
