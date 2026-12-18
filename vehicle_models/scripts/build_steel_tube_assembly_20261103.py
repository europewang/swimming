"""Construct and validate the revised tube as a weldable Rhino subassembly."""

import math
import os
import traceback

import Rhino
from Rhino.Geometry import (
    Brep, Circle, Curve, Cylinder, Interval, Plane, Point3d, PolylineCurve,
    Rectangle3d, Sphere, Surface, Transform, Vector3d,
)
from Rhino.DocObjects import ObjectAttributes


ROOT = r"D:\myflie\ALL_CODE\swimming\vehicle_models"
STATUS = os.path.join(ROOT, "steel_tube_assembly_status.txt")
CANDIDATE = os.path.join(ROOT, u"钢管_双隔板_加厚_底部上移50_候选_20261103.3dm")
CX, CY, TOL = 140.0, -23.5, 0.001


def log(line):
    with open(STATUS, "a", encoding="utf-8") as output:
        output.write(line + "\n")


def cyl(radius, z0, z1):
    plane = Plane(Point3d(CX, CY, z0), Vector3d.ZAxis)
    return Cylinder(Circle(plane, radius), z1-z0).ToBrep(True, True)


def axial(radius, point, direction, length):
    return Cylinder(Circle(Plane(point, direction), radius), length).ToBrep(True, True)


def require_one(result, name, minimum_volume=0):
    pieces = list(result or [])
    if len(pieces) != 1 or not pieces[0].IsValid or not pieces[0].IsSolid:
        raise ValueError("{} yielded {} pieces".format(name, len(pieces)))
    volume = Rhino.Geometry.VolumeMassProperties.Compute(pieces[0]).Volume
    if volume <= minimum_volume:
        raise ValueError("{} suspicious volume {}".format(name, volume))
    log("{} valid closed volume={:.3f}".format(name, volume))
    return pieces[0]


def difference(shape, tools, name, minimum_volume=0):
    return require_one(Brep.CreateBooleanDifference([shape], list(tools), TOL),
                       name, minimum_volume)


def xz_slot(x0, x1, y0, y1, z0, z1, radius):
    plane = Plane(Point3d(0, y0, 0), Vector3d.XAxis, Vector3d.ZAxis)
    wire = Rectangle3d(plane, Interval(x0,x1), Interval(z0,z1)).ToNurbsCurve()
    wire = Curve.CreateFilletCornersCurve(wire, radius, TOL, 0.001)
    shape = Surface.CreateExtrusion(wire, Vector3d(0,y1-y0,0)).ToBrep()
    shape = shape.CapPlanarHoles(TOL)
    if shape.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward:
        shape.Flip()
    return shape


def xy_slot(z0, z1):
    plane = Plane(Point3d(0,0,z0), Vector3d.XAxis, Vector3d.YAxis)
    wire = Rectangle3d(plane, Interval(133.2,146.8),
                       Interval(CY-3.2,CY+3.2)).ToNurbsCurve()
    wire = Curve.CreateFilletCornersCurve(wire, .35, TOL, .001)
    shape = Surface.CreateExtrusion(wire, Vector3d(0,0,z1-z0)).ToBrep()
    shape = shape.CapPlanarHoles(TOL)
    if shape.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward:
        shape.Flip()
    return shape


def nut_hex(z):
    radius = 5.8 / math.sqrt(3)
    vertices = [Point3d(CX + radius*math.cos((i%6)*math.pi/3), -39.3,
                        z + radius*math.sin((i%6)*math.pi/3))
                for i in range(7)]
    shape = Surface.CreateExtrusion(PolylineCurve(vertices),
                                    Vector3d(0,4.8,0)).ToBrep()
    shape = shape.CapPlanarHoles(TOL)
    if shape.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward:
        shape.Flip()
    return shape


def feature_check(name, shape, points):
    for x,y,z,expected in points:
        actual = shape.IsPointInside(Point3d(x,y,z), TOL, True)
        if actual != expected:
            raise ValueError("{} occupancy failed at ({},{},{}) expected {}".format(
                name,x,y,z,expected))


def main():
    if os.path.exists(STATUS):
        os.remove(STATUS)
    doc = __rhino_doc__
    originals = [o for o in doc.Objects if not o.IsHidden]
    source_pad = next(o for o in originals if
                      (o.Attributes.Name or "").startswith(u"底部摄像机贴板"))
    source_tube = next(o for o in originals if
                       (o.Attributes.Name or "").startswith(u"钢管"))
    log("source tube={} pad={}".format(source_tube.Id,source_pad.Id))

    side_usb = xz_slot(133.2,146.8,-12,20,23.8,30.2,.35)
    pins = [axial(2.15,Point3d(110,CY,z),Vector3d.XAxis,60)
            for z in (14,40)]
    front_bottom = axial(3.25,Point3d(CX,-12,-228),Vector3d.YAxis,16)
    rear_opening = xz_slot(131,149,-49,-35,-171,-145,3)
    rear_screws = [axial(1.6,Point3d(CX,-50,z),Vector3d.YAxis,16)
                   for z in (-175,-141)]

    body = difference(cyl(20,-238,62), [cyl(19,-239,63)],
                      "bare 1 mm tube", 35000)
    body = difference(body, [side_usb]+pins+[front_bottom,rear_opening]+rear_screws,
                      "tube with original upper and relocated lower holes", 34000)
    feature_check("tube",body,[
        (140,-43,-208,True), (140,-43,-158,False),
        (140,-43,-175,False), (140,-3.8,27,False),
        (140,-3.8,-228,False),
    ])

    upper_liner = difference(cyl(19.3,-138,62),[cyl(15,-139,63)],
                             "upper 5 mm wall liner", 90000)
    upper_liner = difference(upper_liner,[side_usb]+pins,
                             "upper liner USB and bolt passages", 88000)
    lower_liner = difference(cyl(19.3,-183.2,-178),[cyl(15,-184,-177)],
                             "short 5 mm lower liner", 2000)
    lower_deck = cyl(19.3,-186,-183)
    upper_deck = difference(cyl(19.3,-10,-7),[xy_slot(-11,-6)],
                             "upper USB partition", 3200)
    feature_check("upper partition",upper_deck,[
        (140,CY,-8.5,False), (150,CY,-8.5,True),
    ])

    dome_h=7.0
    sphere_r=(400+dome_h*dome_h)/(2*dome_h)
    sphere_z=62-(sphere_r-dome_h)
    outer=Sphere(Point3d(CX,CY,sphere_z),sphere_r).ToBrep()
    outer=require_one(Brep.CreateBooleanIntersection(outer,cyl(20,61,70),TOL),
                       "rounded top outer cap", 4000)
    inner=Sphere(Point3d(CX,CY,sphere_z),sphere_r-3).ToBrep()
    dome=difference(outer,[inner],"hollow 3 mm domed cap",3000)

    nuts=[]
    for z in (-175,-141):
        boss=axial(5,Point3d(CX,-42.8,z),Vector3d.YAxis,7.3)
        boss=difference(boss,[nut_hex(z),
                              axial(1.6,Point3d(CX,-50,z),Vector3d.YAxis,16)],
                        "M3 boss z={}".format(z),350)
        nuts.append(boss)
    if -175-5 <= -183:
        raise ValueError("Lower nut seat intersects lower deck")

    pad=source_pad.Geometry.DuplicateBrep()
    if not pad.Transform(Transform.Translation(0,0,50)):
        raise ValueError("Plate translation failed")
    pad=difference(pad,[axial(1.6,Point3d(CX,-55,z),Vector3d.YAxis,25)
                        for z in (-175,-141)],
                   "camera/wheel plate raised 50 mm and widened to M3",2000)

    parts = [
        ("钢管主体_原外径40_底部孔上移50",body),
        ("钢管内衬_上段壁厚5",upper_liner),
        ("钢管内衬_下段短接壁厚5",lower_liner),
        ("钢管隔板_下部实心_上表面Z负183",lower_deck),
        ("钢管隔板_上部USB_A_13点6乘6点4",upper_deck),
        ("钢管顶部_圆弧封盖_壁厚3",dome),
        ("钢管下部M3内螺母座_低",nuts[0]),
        ("钢管下部M3内螺母座_高",nuts[1]),
        ("底部摄像机贴板_上移50_M3双孔",pad),
    ]
    candidate=Rhino.FileIO.File3dm()
    candidate.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters
    for name,shape in parts:
        if not shape.IsValid or not shape.IsSolid:
            raise ValueError(name+" is not closed valid solid")
        attributes=ObjectAttributes()
        attributes.Name=name
        candidate.Objects.AddBrep(shape,attributes)
    if not candidate.Write(CANDIDATE,8):
        raise ValueError("Candidate file write failed")
    log("READY {} solids: {}".format(len(parts),CANDIDATE))


try:
    main()
except Exception:
    log("FAILED\n"+traceback.format_exc())
    raise
