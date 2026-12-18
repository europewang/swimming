"""Build the revised tube and lower camera/wheel plate without changing the live doc."""

import math
import os
import traceback

import Rhino
from Rhino.Geometry import (
    BoundingBox, Brep, Circle, Curve, Cylinder, Interval, Plane, Point3d,
    PolylineCurve, Rectangle3d, Sphere, Surface, Transform, Vector3d,
)
from Rhino.DocObjects import ObjectAttributes


ROOT = r"D:\myflie\ALL_CODE\swimming\vehicle_models"
STATUS = os.path.join(ROOT, "steel_tube_candidate_status.txt")
CANDIDATE = os.path.join(ROOT, u"钢管_隔板加厚与底部孔位上移_候选_20261103.3dm")
CX, CY = 140.0, -23.5
TOL = 0.001
SHIFT = 50.0


def log(message):
    with open(STATUS, "a", encoding="utf-8") as output:
        output.write(message + "\n")


def cylinder(radius, z0, z1):
    base = Plane(Point3d(CX, CY, z0), Vector3d.ZAxis)
    return Cylinder(Circle(base, radius), z1 - z0).ToBrep(True, True)


def axis_cylinder(radius, center, direction, length):
    return Cylinder(Circle(Plane(center, direction), radius), length).ToBrep(True, True)


def one(result, label):
    pieces = list(result or [])
    if len(pieces) != 1 or not pieces[0].IsValid or not pieces[0].IsSolid:
        raise ValueError("{} produced {} pieces".format(label, len(pieces)))
    log("{}: {} faces".format(label, pieces[0].Faces.Count))
    return pieces[0]


def subtract(shape, tool, label):
    return one(Brep.CreateBooleanDifference(shape, tool, TOL), label)


def join(shapes, label):
    result = Brep.CreateBooleanUnion(shapes, TOL)
    if result is not None and len(result) != 1:
        for index, piece in enumerate(result):
            box = piece.GetBoundingBox(True)
            props = Rhino.Geometry.VolumeMassProperties.Compute(piece)
            log("{} result {}: solid={} valid={} orientation={} volume={} bounds={}..{}".format(
                label, index, piece.IsSolid, piece.IsValid, piece.SolidOrientation,
                props.Volume if props else None, box.Min, box.Max))
    return one(result, label)


def combine_closed_void(result, label):
    pieces = list(result or [])
    outside = [piece for piece in pieces if
               piece.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Outward]
    inside = [piece for piece in pieces if
              piece.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward]
    if len(outside) != 1 or len(outside) + len(inside) != len(pieces):
        raise ValueError("{} has unexpected shells: {}".format(label, len(pieces)))
    whole = outside[0].DuplicateBrep()
    for cavity in inside:
        whole.Append(cavity)
    if not whole.IsValid or not whole.IsSolid:
        raise ValueError(label + " combined shell invalid")
    log("{}: {} outward shell + {} inward cavities".format(label, 1, len(inside)))
    return whole


def rounded_prism(x0, x1, y0, y1, z0, z1, radius):
    plane = Plane(Point3d(0, y0, 0), Vector3d.XAxis, Vector3d.ZAxis)
    wire = Rectangle3d(plane, Interval(x0, x1), Interval(z0, z1)).ToNurbsCurve()
    wire = Curve.CreateFilletCornersCurve(wire, radius, TOL, 0.001)
    if wire is None:
        raise ValueError("Rounded cutter outline failed")
    result = Surface.CreateExtrusion(wire, Vector3d(0, y1 - y0, 0)).ToBrep()
    result = result.CapPlanarHoles(TOL)
    if result is None or not result.IsSolid:
        raise ValueError("Rounded cutter solid failed")
    return result


def vertical_port(z0, z1):
    # USB-A panel aperture, same 13.6 x 6.4 mm nominal opening as the side port.
    plane = Plane(Point3d(0, 0, z0), Vector3d.XAxis, Vector3d.YAxis)
    wire = Rectangle3d(plane, Interval(133.2, 146.8),
                       Interval(CY - 3.2, CY + 3.2)).ToNurbsCurve()
    wire = Curve.CreateFilletCornersCurve(wire, 0.35, TOL, 0.001)
    if wire is None:
        raise ValueError("USB partition aperture outline failed")
    cut = Surface.CreateExtrusion(wire, Vector3d(0, 0, z1-z0)).ToBrep()
    cut = cut.CapPlanarHoles(TOL)
    if cut is None or not cut.IsSolid:
        raise ValueError("USB partition aperture cutter failed")
    return cut


def nut_socket(z):
    # M3 hex nut: 5.8 mm across flats, socket open toward the tube interior.
    radius = 5.8 / math.sqrt(3.0)
    points = []
    for index in range(7):
        angle = (index % 6) * math.pi / 3.0
        points.append(Point3d(CX + radius * math.cos(angle), -39.3,
                              z + radius * math.sin(angle)))
    wire = PolylineCurve(points)
    cut = Surface.CreateExtrusion(wire, Vector3d(0, 4.8, 0)).ToBrep()
    cut = cut.CapPlanarHoles(TOL)
    if cut is None or not cut.IsSolid:
        raise ValueError("Nut pocket cutter failed")
    return cut


def main():
    if os.path.exists(STATUS):
        os.remove(STATUS)
    doc = __rhino_doc__
    old_tube = next(o for o in doc.Objects if not o.IsHidden and
                    (o.Attributes.Name or "").startswith(u"钢管"))
    old_pad = next(o for o in doc.Objects if not o.IsHidden and
                   (o.Attributes.Name or "").startswith(u"底部摄像机贴板"))
    log("source tube={} pad={}".format(old_tube.Id, old_pad.Id))

    tube = subtract(cylinder(20.0, -238.0, 62.0),
                    cylinder(19.0, -239.0, 63.0), "basic 1 mm tube")
    lower_liner = subtract(cylinder(19.3, -183.2, -178.0),
                           cylinder(15.0, -184.0, -177.0), "lower 5 mm liner")
    upper_liner = subtract(cylinder(19.3, -138.0, 62.0),
                           cylinder(15.0, -139.0, 63.0), "upper 5 mm liner")
    tube = join([tube, lower_liner, upper_liner,
                 cylinder(19.3, -186.0, -183.0)],
                "tube liners and lower deck")
    for z in (-175.0, -141.0):
        boss = axis_cylinder(5.0, Point3d(CX, -42.8, z),
                             Vector3d.YAxis, 7.3)
        tube = join([tube, boss], "inner M3 boss z={}".format(z))
    tube = combine_closed_void(
        Brep.CreateBooleanUnion([tube, cylinder(19.6, -10.0, -7.0)], TOL),
        "upper isolation deck")
    cuts = [
        rounded_prism(133.2, 146.8, -12, 20, 23.8, 30.2, 0.35),
        vertical_port(-11.0, -6.0),
        axis_cylinder(2.15, Point3d(110, CY, 14), Vector3d.XAxis, 60),
        axis_cylinder(2.15, Point3d(110, CY, 40), Vector3d.XAxis, 60),
        axis_cylinder(3.25, Point3d(CX, -12, -228), Vector3d.YAxis, 16),
        rounded_prism(131, 149, -49, -35, -171, -145, 3.0),
        axis_cylinder(1.6, Point3d(CX, -50, -175), Vector3d.YAxis, 16),
        axis_cylinder(1.6, Point3d(CX, -50, -141), Vector3d.YAxis, 16),
    ]
    cuts += [nut_socket(z) for z in (-175.0, -141.0)]
    tube = one(Brep.CreateBooleanDifference([tube], cuts, TOL),
               "all tube openings")
    log("old lower holes filled; rear plate holes +50 mm; USB and pin holes clear")

    # A shallow spherical dome closes the top without a flat sharp-edged plug.
    dome_height = 7.0
    sphere_radius = (20.0**2 + dome_height**2) / (2*dome_height)
    sphere_z = 62.0 - (sphere_radius - dome_height)
    outer = Sphere(Point3d(CX, CY, sphere_z), sphere_radius).ToBrep()
    outer = one(Brep.CreateBooleanIntersection(outer, cylinder(20, 61, 70), TOL),
                "outer top dome")
    inner = Sphere(Point3d(CX, CY, sphere_z), sphere_radius - 3.0).ToBrep()
    dome = subtract(outer, inner, "hollow rounded top")
    tube = join([tube, dome], "dome-tube union")

    pad = old_pad.Geometry.DuplicateBrep()
    if not pad.Transform(Transform.Translation(0, 0, SHIFT)):
        raise ValueError("Moving camera/wheel plate failed")
    for z in (-175.0, -141.0):
        pad = subtract(pad, axis_cylinder(1.6, Point3d(CX, -55, z),
                                          Vector3d.YAxis, 25),
                       "pad M3 clearance z={}".format(z))

    for name, shape in (("tube", tube), ("pad", pad)):
        if not shape.IsValid or not shape.IsSolid:
            raise ValueError(name + " is not a valid closed Brep")
        props = Rhino.Geometry.VolumeMassProperties.Compute(shape)
        box = shape.GetBoundingBox(True)
        log("{} solid={} valid={} volume={:.3f} bounds={} .. {}".format(
            name, shape.IsSolid, shape.IsValid, props.Volume, box.Min, box.Max))

    # The lower nut boss must stay entirely above the lower deck.
    if -175.0 - 5.0 <= -183.0:
        raise ValueError("Lower M3 nut boss intersects the partition")
    candidate = Rhino.FileIO.File3dm()
    candidate.Settings.ModelUnitSystem = Rhino.UnitSystem.Millimeters
    candidate.Objects.AddBrep(tube, ObjectAttributes(Name=u"钢管_壁厚5mm分区_双隔板_USB通道_圆弧封顶"))
    candidate.Objects.AddBrep(pad, ObjectAttributes(Name=u"底部摄像机贴板_上移50mm_M3双孔"))
    if not candidate.Write(CANDIDATE, 8):
        raise ValueError("Saving candidate failed")
    log("READY " + CANDIDATE)


try:
    main()
except Exception:
    log("FAILED\n" + traceback.format_exc())
    raise
