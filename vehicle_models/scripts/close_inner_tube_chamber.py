import os
import System
import Rhino
ROOT=r'D:\myflie\ALL_CODE\swimming\vehicle_models'
source=open(os.path.join(ROOT,'scripts','build_steel_tube_assembly_20261103.py'),encoding='utf-8').read()
exec(source.split('\ndef main():')[0])
from Rhino.Geometry import BoundingBox
STATUS=os.path.join(ROOT,'close_inner_tube_chamber_status.txt')
d=__rhino_doc__
old=next(o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('钢管_双隔板_内部上下弧形半包边'))
b=old.Geometry.DuplicateBrep();bb=b.GetBoundingBox(True)
offset=Vector3d((bb.Min.X+bb.Max.X)/2-140,(bb.Min.Y+bb.Max.Y)/2-CY,0)
if abs(bb.Min.Z+238)>.01:raise Exception('Unexpected orientation')
b.Transform(Transform.Translation(-offset.X,-offset.Y,0))
def box(x0,x1,y0,y1,z0,z1):
    return BoundingBox(Point3d(x0,y0,z0),Point3d(x1,y1,z1)).ToBrep()
# Continuous inner wall follows the inner edge of both existing crescent covers.
wall=difference(cyl(8.3,7,47),[cyl(5.3,6,48)],'3mm curved chamber back wall',4500)
wall=require_one(Brep.CreateBooleanIntersection(wall,box(119,161,CY,0,6,48),.001),'half cylinder back wall',2000)
parts=[b,wall,box(145.1,155.4,CY-1.5,CY+1.5,7,47),
       box(124.6,134.9,CY-1.5,CY+1.5,7,47)]
# Sealed transverse sleeves isolate the screw channels from both internal spaces.
for z in (14,40):
    sleeve=axial(3.65,Point3d(120.5,CY,z),Vector3d.XAxis,39)
    parts.append(sleeve)
b=require_one(Brep.CreateBooleanUnion(parts,.001),'continuous enclosed chamber body',145000)
b=difference(b,[axial(2.15,Point3d(110,CY,z),Vector3d.XAxis,60) for z in (14,40)],'isolated 4.3mm rod channels',145000)
feature_check('chamber wall and opening',b,[(140,CY+7,27,True),(140,CY+11,27,False),
    (140,CY+2,27,False),(150,CY,27,True),(130,CY,27,True),
    (140,-4,27,False),(140,CY,14,False),(140,CY,40,False),
    (140,CY+3,14,True),(140,CY+3,40,True),
    (140,CY+10,8.5,True),(140,CY+10,45.5,True)])
if not b.IsValid or not b.IsSolid:raise Exception('Final geometry invalid')
b.Transform(Transform.Translation(offset))
if b.GetBoundingBox(True).Min.DistanceTo(bb.Min)>.01 or b.GetBoundingBox(True).Max.DistanceTo(bb.Max)>.01:
    raise Exception('External bounds changed')
a=old.Attributes.Duplicate();a.Name='钢管_双隔板_内部独立隔离腔_横杆密闭套管'
f=Rhino.FileIO.File3dm();f.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters
attr=ObjectAttributes();attr.Name=a.Name
f.Objects.AddBrep(b,attr)
if not f.Write(os.path.join(ROOT,'钢管_内部独立隔离腔_单件_20261103.3dm'),8):raise Exception('Candidate save failed')
undo=d.BeginUndoRecord('Enclose internal chamber and isolate cross-bolt sleeves')
oid=System.Guid.Empty
try:
    oid=d.Objects.AddBrep(b,a)
    if oid==System.Guid.Empty:raise Exception('Add failed')
    if not d.Objects.Hide(old,True):raise Exception('Hide failed')
    d.Views.Redraw()
    log('COMMITTED '+str(oid)+' valid closed solid; wall3mm; sleeves ID4.3 OD7.3; original position retained')
except Exception:
    d.Objects.Show(old.Id,True)
    if oid!=System.Guid.Empty:d.Objects.Delete(oid,True)
    raise
finally:d.EndUndoRecord(undo)
