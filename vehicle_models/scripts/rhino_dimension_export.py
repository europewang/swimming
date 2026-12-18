import Rhino
import scriptcontext as sc
import rhinoscriptsyntax as rs
import json
import System

out = r"D:\myflie\ALL_CODE\swimming\vehicle_models"
geometry = [o for o in sc.doc.Objects if o and not o.IsDeleted and o.Geometry and o.ObjectType != Rhino.DocObjects.ObjectType.Annotation]
boxes = [o.Geometry.GetBoundingBox(True) for o in geometry]
if not boxes:
    raise Exception("当前 Rhino 文档没有可标注的模型几何")
b = Rhino.Geometry.BoundingBox.Union(boxes)
sx, sy, sz = b.Max.X-b.Min.X, b.Max.Y-b.Min.Y, b.Max.Z-b.Min.Z
report = {"units": str(sc.doc.ModelUnitSystem), "min": [b.Min.X,b.Min.Y,b.Min.Z], "max": [b.Max.X,b.Max.Y,b.Max.Z], "overall_size": [sx,sy,sz], "objects": len(geometry)}
with open(out + r"\小车外壳模型2_尺寸报告.json", "w") as f:
    json.dump(report, f, ensure_ascii=False, indent=2)

# Add clear overall dimensions in the Top construction plane around the model.
tol = sc.doc.ModelAbsoluteTolerance
plane = Rhino.Geometry.Plane.WorldXY
style = sc.doc.DimStyles.Current
gap = max(sx, sy, sz) * 0.08
dim1 = Rhino.Geometry.LinearDimension.Create(plane, Rhino.Geometry.Point3d(b.Min.X,b.Min.Y,0), Rhino.Geometry.Point3d(b.Max.X,b.Min.Y,0), Rhino.Geometry.Point3d((b.Min.X+b.Max.X)/2,b.Min.Y-gap,0))
dim2 = Rhino.Geometry.LinearDimension.Create(plane, Rhino.Geometry.Point3d(b.Max.X,b.Min.Y,0), Rhino.Geometry.Point3d(b.Max.X,b.Max.Y,0), Rhino.Geometry.Point3d(b.Max.X+gap,(b.Min.Y+b.Max.Y)/2,0))
for dim in (dim1, dim2):
    if dim:
        sc.doc.Objects.AddLinearDimension(dim)
sc.doc.Views.Redraw()

# Save a copy in Rhino format without altering the source SLDPRT.
sc.doc.WriteFile(out + r"\小车外壳模型2_已标注.3dm", Rhino.FileIO.FileWriteOptions())

# Capture the active viewport for a quick visual deliverable.
try:
    view = sc.doc.Views.ActiveView
    cap = Rhino.Display.ViewCapture()
    cap.Width = 1800
    cap.Height = 1200
    cap.ScaleScreenItems = True
    cap.DrawAxes = False
    cap.DrawGrid = False
    bmp = cap.CaptureToBitmap(view)
    if bmp:
        bmp.Save(out + r"\小车外壳模型2_标注预览.png", System.Drawing.Imaging.ImageFormat.Png)
except Exception as e:
    with open(out + r"\小车外壳模型2_捕获错误.txt", "w") as f:
        f.write(str(e))

sc.doc.Views.Redraw()
