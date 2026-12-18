import Rhino
import scriptcontext as sc
import json
import math

path = r"D:\myflie\ALL_CODE\swimming\vehicle_models\rhino_geometry_report.json"
objects = [o for o in sc.doc.Objects if o and not o.IsDeleted and o.Geometry and o.ObjectType != Rhino.DocObjects.ObjectType.Annotation]
boxes = [o.Geometry.GetBoundingBox(True) for o in objects]
if not boxes:
    raise Exception("No imported geometry found")
box = Rhino.Geometry.BoundingBox.Union(boxes)
report = {
    "units": str(sc.doc.ModelUnitSystem),
    "bbox_min": [box.Min.X, box.Min.Y, box.Min.Z],
    "bbox_max": [box.Max.X, box.Max.Y, box.Max.Z],
    "size": [box.Max.X-box.Min.X, box.Max.Y-box.Min.Y, box.Max.Z-box.Min.Z],
    "objects": []
}
for obj in objects:
    geom = obj.Geometry
    item = {"type": str(obj.ObjectType), "name": obj.Attributes.Name or "", "bbox_min": [], "bbox_max": []}
    bb = geom.GetBoundingBox(True)
    item["bbox_min"] = [bb.Min.X, bb.Min.Y, bb.Min.Z]
    item["bbox_max"] = [bb.Max.X, bb.Max.Y, bb.Max.Z]
    if isinstance(geom, Rhino.Geometry.Brep):
        item["faces"] = geom.Faces.Count
        item["edges"] = geom.Edges.Count
        item["solid"] = geom.IsSolid
        circles = []
        radii = []
        for edge in geom.Edges:
            ok, circle = edge.TryGetCircle()
            if ok:
                radius = circle.Radius
                center = circle.Center
                circles.append({"radius": radius, "diameter": 2*radius, "center": [center.X,center.Y,center.Z]})
        for face in geom.Faces:
            srf = face.UnderlyingSurface()
            if isinstance(srf, Rhino.Geometry.Cylinder):
                radii.append(srf.Radius)
        item["circular_edges"] = circles
        item["cylindrical_face_radii"] = sorted(set(radii))
    report["objects"].append(item)
with open(path, "w") as f:
    json.dump(report, f, ensure_ascii=False, indent=2)
