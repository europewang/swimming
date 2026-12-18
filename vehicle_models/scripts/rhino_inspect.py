import rhinoscriptsyntax as rs
import Rhino
import scriptcontext as sc
import System
import json
import os

source = r"D:\myflie\xwechat_files\wxid_h1gbbmrl6hkq22_7247\msg\file\2026-10\小车外壳模型2.SLDPRT"
report = r"D:\myflie\ALL_CODE\swimming\vehicle_models\rhino_model_inspect.json"

rs.Command('_-Import "' + source + '" _Enter', False)
objs = [o for o in sc.doc.Objects if o and not o.IsDeleted and o.ObjectType != Rhino.DocObjects.ObjectType.Annotation]
boxes = [o.Geometry.GetBoundingBox(True) for o in objs if o.Geometry]
if not boxes:
    raise Exception("Rhino import produced no geometry")
box = Rhino.Geometry.BoundingBox.Union(boxes)
details = []
for o in objs:
    g = o.Geometry
    d = {"id": str(o.Id), "type": str(o.ObjectType), "name": o.Attributes.Name or ""}
    if isinstance(g, Rhino.Geometry.Brep):
        d["faces"] = g.Faces.Count
        d["edges"] = g.Edges.Count
        d["solid"] = g.IsSolid
        radii = []
        for face in g.Faces:
            srf = face.UnderlyingSurface()
            if isinstance(srf, Rhino.Geometry.Cylinder):
                radii.append(round(srf.Radius, 4))
        if radii:
            d["cylinder_radii"] = sorted(set(radii))
    details.append(d)
data = {
    "units": str(sc.doc.ModelUnitSystem),
    "bbox_min": [box.Min.X, box.Min.Y, box.Min.Z],
    "bbox_max": [box.Max.X, box.Max.Y, box.Max.Z],
    "size": [box.Max.X-box.Min.X, box.Max.Y-box.Min.Y, box.Max.Z-box.Min.Z],
    "objects": details,
}
with open(report, "w") as f:
    json.dump(data, f, ensure_ascii=False, indent=2)
rs.Command("_Zoom _Extents", False)
sc.doc.Views.Redraw()
sc.doc.Modified = True
sc.doc.WriteFile(r"D:\myflie\ALL_CODE\swimming\vehicle_models\小车外壳模型2_rhino.3dm", Rhino.FileIO.FileWriteOptions())
