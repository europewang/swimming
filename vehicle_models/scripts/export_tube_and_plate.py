import os
import System
import Rhino

doc = __rhino_doc__
root = r'D:\myflie\ALL_CODE\swimming\vehicle_models'
folder = os.path.join(root, '\u94a2\u7ba1\u4e0e\u5c0f\u7247_\u72ec\u7acb\u96f6\u4ef6_20261105')
if os.path.exists(folder) and os.listdir(folder):
    folder += '_' + System.DateTime.Now.ToString('HHmmss')
os.makedirs(folder, exist_ok=True)
parts = [
    ('20d37fca-c245-4fa4-94a8-48210f9ce91b', '01_\u94a2\u7ba1.3dm'),
    ('21ed0e4f-b981-4693-82c2-c05a9d821e84', '02_\u5e95\u90e8\u5c0f\u7247.3dm'),
]
for oid, filename in parts:
    obj = doc.Objects.FindId(System.Guid(oid))
    if obj is None or obj.IsHidden or not obj.Geometry.IsValid or not obj.Geometry.IsSolid:
        raise ValueError('Source missing or not a visible valid solid: '+oid)
    model = Rhino.FileIO.File3dm()
    model.Settings.ModelUnitSystem = doc.ModelUnitSystem
    model.Settings.ModelAbsoluteTolerance = doc.ModelAbsoluteTolerance
    model.Settings.ModelAngleToleranceRadians = doc.ModelAngleToleranceRadians
    layer = Rhino.DocObjects.Layer()
    layer.Name = os.path.splitext(filename)[0]
    layer.Color = doc.Layers[obj.Attributes.LayerIndex].Color
    li = model.Layers.Add(layer)
    attr = obj.Attributes.Duplicate()
    attr.LayerIndex = 0
    attr.RemoveFromAllGroups()
    attr.Mode = Rhino.DocObjects.ObjectMode.Normal
    if attr.MaterialIndex >= 0:
        model.Materials.Add(doc.Materials[attr.MaterialIndex])
        attr.MaterialIndex = 0
    geometry = obj.Geometry.DuplicateBrep()
    model.Objects.AddBrep(geometry, attr)
    path = os.path.join(folder, filename)
    if not model.Write(path, 8):
        raise ValueError('Write failed: '+path)
    check = Rhino.FileIO.File3dm.Read(path)
    objects = list(check.Objects)
    if len(objects) != 1 or not objects[0].Geometry.IsValid or not objects[0].Geometry.IsSolid:
        raise ValueError('Readback validation failed: '+path)
    print('EXPORTED',path,'objects=1 valid closed solid units='+str(check.Settings.ModelUnitSystem))
    check.Dispose()
    model.Dispose()
print('FOLDER', folder)
