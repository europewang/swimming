"""Export the saved single-part Rhino files using their embedded render meshes."""

from pathlib import Path
import math
import struct

import rhino3dm


ROOT = Path(r"D:\myflie\ALL_CODE\swimming\vehicle_models\小车无Logo_零件拆分_20261102")
HEADER = b"Rhino 3DM part export - millimeters"
FACET = struct.Struct("<12fH")


def triangles(mesh):
    vertices = mesh.Vertices
    for face in mesh.Faces:
        a, b, c, d = face
        yield vertices[a], vertices[b], vertices[c]
        if c != d:
            yield vertices[a], vertices[c], vertices[d]


def export_part(source):
    model = rhino3dm.File3dm.Read(str(source))
    if model is None or len(model.Objects) != 1:
        raise ValueError("Expected exactly one object: {}".format(source))
    brep = model.Objects[0].Geometry
    if not isinstance(brep, rhino3dm.Brep) or not brep.IsSolid:
        raise ValueError("Expected a closed Brep: {}".format(source))

    target = source.with_suffix(".stl")
    count = 0
    skipped = 0
    volume6 = 0.0
    bounds_min = [math.inf] * 3
    bounds_max = [-math.inf] * 3
    with target.open("wb") as output:
        output.write(HEADER.ljust(80, b"\0"))
        output.write(struct.pack("<I", 0))
        for surface in brep.Faces:
            mesh = surface.GetMesh(rhino3dm.MeshType.Render)
            if mesh is None:
                raise ValueError("Missing render mesh in {}".format(source))
            for points in triangles(mesh):
                p = [(point.X, point.Y, point.Z) for point in points]
                a, b, c = p
                ux, uy, uz = (b[i] - a[i] for i in range(3))
                vx, vy, vz = (c[i] - a[i] for i in range(3))
                nx = uy * vz - uz * vy
                ny = uz * vx - ux * vz
                nz = ux * vy - uy * vx
                magnitude = math.sqrt(nx * nx + ny * ny + nz * nz)
                if magnitude < 1e-12:
                    skipped += 1
                    continue
                normal = (nx / magnitude, ny / magnitude, nz / magnitude)
                output.write(FACET.pack(*(normal + a + b + c + (0,))))
                count += 1
                volume6 += a[0] * (b[1] * c[2] - b[2] * c[1])
                volume6 += a[1] * (b[2] * c[0] - b[0] * c[2])
                volume6 += a[2] * (b[0] * c[1] - b[1] * c[0])
                for point in p:
                    for axis in range(3):
                        bounds_min[axis] = min(bounds_min[axis], point[axis])
                        bounds_max[axis] = max(bounds_max[axis], point[axis])
        output.seek(80)
        output.write(struct.pack("<I", count))

    if target.stat().st_size != 84 + count * FACET.size:
        raise ValueError("Incorrect STL byte count: {}".format(target))
    return target, count, skipped, volume6 / 6, bounds_min, bounds_max


if __name__ == "__main__":
    for source in sorted(ROOT.glob("*.3dm")):
        target, count, skipped, volume, low, high = export_part(source)
        dimensions = [round(high[i] - low[i], 3) for i in range(3)]
        print("{}: {} triangles, {} skipped, volume={:.3f} mm3, size={} mm, {:.1f} MB".format(
            target.name, count, skipped, volume, dimensions,
            target.stat().st_size / 1000000))
