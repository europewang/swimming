import Rhino
from Rhino.Geometry import Circle, Cylinder, Plane, Point3d, Vector3d, Brep

def cyl(r,z0,z1):
    p=Plane(Point3d(140,-23.5,z0),Vector3d.ZAxis)
    return Cylinder(Circle(p,r),z1-z0).ToBrep(True,True)

def diff(a,b):
    pieces=Brep.CreateBooleanDifference(a,b,.001)
    assert pieces and len(pieces)==1
    return pieces[0]

def report(label,pieces):
    print(label,len(pieces or []))
    for i,b in enumerate(pieces or []):
        props=Rhino.Geometry.VolumeMassProperties.Compute(b)
        print(' ',i,'valid',b.IsValid,'solid',b.IsSolid,'orientation',b.SolidOrientation,
              'volume',round(props.Volume,2) if props else None,
              'center upper',b.IsPointInside(Point3d(140,-23.5,-8.5),.001,True),
              'deck offcenter',b.IsPointInside(Point3d(150,-23.5,-8.5),.001,True),
              'middle void',b.IsPointInside(Point3d(140,-23.5,-100),.001,True),
              'lower deck',b.IsPointInside(Point3d(140,-23.5,-184.5),.001,True))

base=diff(cyl(20,-238,62),cyl(19,-239,63))
lower=diff(cyl(19.3,-183.2,-178),cyl(15,-184,-177))
upper=diff(cyl(19.3,-138,62),cyl(15,-139,63))
res=Brep.CreateBooleanUnion([base,lower,upper,cyl(19.3,-186,-183)],.001)
report('base + liners + lower deck',res)
for i,b in enumerate(res or []):
    res2=Brep.CreateBooleanUnion([b,cyl(19.6,-10,-7)],.001)
    report('then upper deck from '+str(i),res2)
    if res2 and len(res2)==2:
        combined=res2[0].DuplicateBrep()
        combined.Append(res2[1])
        report('appended outer and inner shells',[combined])
