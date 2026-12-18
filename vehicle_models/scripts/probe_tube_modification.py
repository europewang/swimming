import os
import traceback

import Rhino


status = r"D:\myflie\ALL_CODE\swimming\vehicle_models\tube_modification_probe.txt"
try:
    docs = list(Rhino.RhinoDoc.OpenDocuments())
    if len(docs) != 1:
        raise Exception("Expected one open Rhino document, found {}".format(len(docs)))
    doc = docs[0]
    lines = ["document=" + str(doc.Path)]
    for obj in doc.Objects:
        if obj.IsHidden:
            continue
        name = obj.Attributes.Name or ""
        if name.startswith(u"钢管") or name.startswith(u"底部摄像机贴板"):
            box = obj.Geometry.GetBoundingBox(True)
            lines.append("{}|{}|valid={}|solid={}|bbox=({:.3f},{:.3f},{:.3f})-({:.3f},{:.3f},{:.3f})".format(
                obj.Id, name, obj.Geometry.IsValid, obj.Geometry.IsSolid,
                box.Min.X, box.Min.Y, box.Min.Z,
                box.Max.X, box.Max.Y, box.Max.Z))
    with open(status, "w") as output:
        output.write("\n".join(lines))
    print("tube probe complete")
except Exception:
    with open(status, "w") as output:
        output.write(traceback.format_exc())
    print("tube probe failed")
