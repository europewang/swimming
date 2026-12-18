import json
import os
import Rhino
import rhinoscriptsyntax as rs
import scriptcontext as sc

report_path = r"D:\myflie\ALL_CODE\swimming\vehicle_models\rhino_live_annotation_result.json"
model = sc.doc
objects = [o for o in model.Objects if o and not o.IsDeleted and o.Geometry and o.ObjectType != Rhino.DocObjects.ObjectType.Annotation]
boxes = [o.Geometry.GetBoundingBox(True) for o in objects]
if not boxes:
    raise Exception("当前打开的 Rhino 文档中没有可标注几何")
box = Rhino.Geometry.BoundingBox.Union(boxes)
dx = box.Max.X - box.Min.X
dy = box.Max.Y - box.Min.Y
gap = max(dx, dy) * 0.08
plane = Rhino.Geometry.Plane.WorldXY
p1 = Rhino.Geometry.Point3d(box.Min.X, box.Min.Y, 0)
p2 = Rhino.Geometry.Point3d(box.Max.X, box.Min.Y, 0)
p3 = Rhino.Geometry.Point3d((box.Min.X + box.Max.X) / 2, box.Min.Y - gap, 0)
p4 = Rhino.Geometry.Point3d(box.Max.X, box.Max.Y, 0)
p5 = Rhino.Geometry.Point3d(box.Max.X + gap, (box.Min.Y + box.Max.Y) / 2, 0)
dims = []
if dx > model.ModelAbsoluteTolerance:
    dims.append(Rhino.Geometry.LinearDimension.Create(plane, p1, p2, p3))
if dy > model.ModelAbsoluteTolerance:
    dims.append(Rhino.Geometry.LinearDimension.Create(plane, p2, p4, p5))
added = []
for dim in dims:
    if dim:
        added.append(str(model.Objects.AddLinearDimension(dim)))
if not added:
    raise Exception("Rhino 没有创建出尺寸对象")

model.Views.Redraw()
model.Modified = True
save_ok = bool(rs.Command("_Save", False))
result = {
    "document": model.Name,
    "unit": str(model.ModelUnitSystem),
    "overall_x": dx,
    "overall_y": dy,
    "added_dimension_ids": added,
    "save_command_accepted": save_ok,
}
with open(report_path, "w") as f:
    json.dump(result, f, ensure_ascii=False, indent=2)
