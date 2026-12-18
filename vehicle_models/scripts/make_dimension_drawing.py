import json
import math
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import rhino3dm

ROOT = Path(r"D:\myflie\ALL_CODE\swimming\vehicle_models")
source = ROOT / "小车外壳模型2_rhino.3dm"
target = ROOT / "小车外壳模型2_标注版.3dm"
png = ROOT / "小车外壳模型2_尺寸标注.png"
report_path = ROOT / "小车外壳模型2_尺寸报告.json"

doc = rhino3dm.File3dm.Read(str(source))
if doc is None:
    raise RuntimeError("无法读取现有 Rhino 3DM 文件")

curves = []
all_x, all_y, all_z = [], [], []
for obj in doc.Objects:
    geom = obj.Geometry
    if isinstance(geom, rhino3dm.Curve):
        bb = geom.GetBoundingBox()
        if not bb.IsValid:
            continue
        all_x.extend((bb.Min.X, bb.Max.X))
        all_y.extend((bb.Min.Y, bb.Max.Y))
        all_z.extend((bb.Min.Z, bb.Max.Z))
        pts = []
        dom = geom.Domain
        for i in range(81):
            t = dom.T0 + (dom.T1 - dom.T0) * i / 80
            p = geom.PointAt(t)
            pts.append((p.X, p.Y))
        curves.append(pts)
    elif isinstance(geom, rhino3dm.Point):
        p = geom.Location
        all_x.append(p.X); all_y.append(p.Y); all_z.append(p.Z)

if not all_x or not curves:
    raise RuntimeError("文件中未找到可绘制曲线")

xmin, xmax = min(all_x), max(all_x)
ymin, ymax = min(all_y), max(all_y)
zmin, zmax = min(all_z), max(all_z)
length, width, height = xmax - xmin, ymax - ymin, zmax - zmin
units = "mm" if str(doc.Settings.ModelUnitSystem).endswith("Millimeters") else str(doc.Settings.ModelUnitSystem).replace("UnitSystem.", "")

plt.rcParams["font.sans-serif"] = ["Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "DejaVu Sans"]
plt.rcParams["axes.unicode_minus"] = False
fig = plt.figure(figsize=(16, 10), facecolor="#f6f5f1")
ax = fig.add_axes([0.08, 0.17, 0.84, 0.69])
ax.set_facecolor("#fbfaf7")
for pts in curves:
    xs, ys = zip(*pts)
    ax.plot(xs, ys, color="#163b50", linewidth=0.8, alpha=0.78)

pad_x = max(length * 0.34, 20)
pad_y = max(width * 0.30, 12)
ax.set_xlim(xmin - pad_x, xmax + pad_x)
ax.set_ylim(ymin - pad_y, ymax + pad_y * 0.74)
ax.set_aspect("equal", adjustable="box")
ax.set_title("小车外壳模型 | 平面线框尺寸标注", fontsize=22, color="#163b50", pad=18, loc="left")
ax.set_xlabel(f"X ({units})", fontsize=11)
ax.set_ylabel(f"Y ({units})", fontsize=11)
ax.grid(True, color="#d9dedc", linewidth=0.55, alpha=0.7)
ax.spines[["top", "right"]].set_visible(False)

offset = max(width * 0.12, 8)
ax.annotate("", xy=(xmax, ymin - offset), xytext=(xmin, ymin - offset),
            arrowprops=dict(arrowstyle="<->", color="#c45236", linewidth=1.8))
ax.plot([xmin, xmin], [ymin, ymin-offset*1.12], color="#c45236", linewidth=1)
ax.plot([xmax, xmax], [ymin, ymin-offset*1.12], color="#c45236", linewidth=1)
ax.text((xmin+xmax)/2, ymin-offset*1.28, f"总长  {length:.2f} {units}", ha="center", va="top",
        color="#a83f2a", fontsize=13, fontweight="bold",
        bbox=dict(boxstyle="round,pad=0.35", fc="#fffaf5", ec="#c45236", lw=1))

offx = max(length * 0.10, 8)
ax.annotate("", xy=(xmax+offx, ymax), xytext=(xmax+offx, ymin),
            arrowprops=dict(arrowstyle="<->", color="#c45236", linewidth=1.8))
ax.plot([xmax, xmax+offx*1.12], [ymin, ymin], color="#c45236", linewidth=1)
ax.plot([xmax, xmax+offx*1.12], [ymax, ymax], color="#c45236", linewidth=1)
ax.text(xmax+offx*1.3, (ymin+ymax)/2, f"总宽\n{width:.2f} {units}", ha="left", va="center",
        color="#a83f2a", fontsize=12, fontweight="bold",
        bbox=dict(boxstyle="round,pad=0.35", fc="#fffaf5", ec="#c45236", lw=1))

fig.text(0.08, 0.08,
         f"外形范围：X {length:.2f} × Y {width:.2f} × Z {height:.2f} {units}     |     "
         f"曲线对象：{len(curves)}\n"
         "说明：当前导入的 3DM 仅包含平面线框（Z 范围为 0），不含可验证的实体厚度；图中尺寸为该线框的整体包围尺寸。",
         ha="left", va="center", fontsize=10, color="#3d555d", linespacing=1.7)
fig.savefig(png, dpi=180, facecolor=fig.get_facecolor())
plt.close(fig)

# Write dimension graphics and labels directly into the existing Rhino model.
def add_line(a, b):
    doc.Objects.AddLine(rhino3dm.Point3d(a[0], a[1], 0), rhino3dm.Point3d(b[0], b[1], 0))

def arrow_tip(x, y, angle, size):
    for side in (-1, 1):
        theta = angle + math.pi + side * 0.55
        add_line((x, y), (x + size * math.cos(theta), y + size * math.sin(theta)))

# Horizontal overall dimension and extension lines.
y_dim = ymin - offset
add_line((xmin, y_dim), (xmax, y_dim))
add_line((xmin, ymin), (xmin, y_dim - offset * 0.18))
add_line((xmax, ymin), (xmax, y_dim - offset * 0.18))
arrow_tip(xmin, y_dim, 0, max(length, width) * 0.012)
arrow_tip(xmax, y_dim, math.pi, max(length, width) * 0.012)
doc.Objects.AddTextDot(f"总长 {length:.2f} {units}", rhino3dm.Point3d((xmin+xmax)/2, y_dim - offset*0.32, 0))

# Vertical overall dimension and extension lines.
x_dim = xmax + offx
add_line((x_dim, ymin), (x_dim, ymax))
add_line((xmax, ymin), (x_dim + offx * 0.18, ymin))
add_line((xmax, ymax), (x_dim + offx * 0.18, ymax))
arrow_tip(x_dim, ymin, math.pi/2, max(length, width) * 0.012)
arrow_tip(x_dim, ymax, -math.pi/2, max(length, width) * 0.012)
doc.Objects.AddTextDot(f"总宽 {width:.2f} {units}", rhino3dm.Point3d(x_dim + offx*0.24, (ymin+ymax)/2, 0))
temp_target = target.with_name(target.stem + "_tmp.3dm")
if not doc.Write(str(temp_target), 8):
    raise RuntimeError("写入临时 Rhino 3DM 文件失败")
if target.exists():
    target.unlink()
temp_target.replace(target)

report = {
    "source": str(source), "output_3dm": str(target), "output_image": str(png),
    "units": units, "overall_size": {"X": length, "Y": width, "Z": height},
    "bounds": {"min": [xmin, ymin, zmin], "max": [xmax, ymax, zmax]},
    "curve_objects": len(curves), "note": "Imported document contains planar wireframe curves, not a solid body."
}
report_path.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(report, ensure_ascii=False, indent=2))
