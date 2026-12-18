import os
import System
import Rhino
ROOT=r'D:\myflie\ALL_CODE\swimming\vehicle_models'
source=open(os.path.join(ROOT,'scripts','build_steel_tube_assembly_20261103.py'),encoding='utf-8').read()
exec(source.split('\ndef main():')[0])
from Rhino.Geometry import BoundingBox
STATUS=os.path.join(ROOT,'complete_inner_wrap_status.txt')
d=__rhino_doc__
old=next(o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('钢管_双隔板_内侧半包加厚2mm'))
original=old.Geometry.DuplicateBrep()
bb=original.GetBoundingBox(True)
offset=Vector3d((bb.Min.X+bb.Max.X)/2-140,(bb.Min.Y+bb.Max.Y)/2-CY,0)
if abs(bb.Min.Z+238)>.01:raise Exception('Tube height changed; inspect first')
original.Transform(Transform.Translation(-offset.X,-offset.Y,0))
localbox=original.GetBoundingBox(True)
pieces=[]
for z0,z1 in [(7,10.1),(43.9,47)]:
    ring=difference(cyl(15.4,z0,z1),[cyl(8,z0-1,z1+1)],'annular wrap lip',1500)
    half=BoundingBox(Point3d(119,CY,z0-1),Point3d(161,0,z1+1)).ToBrep()
    lip=require_one(Brep.CreateBooleanIntersection(ring,half,.001),'semicircular inner lip',700)
    pieces.append(lip)
b=require_one(Brep.CreateBooleanUnion([original]+pieces,.001),'tube with upper and lower wrapping lips',141000)
feature_check('half wrap and clearances',b,[(140,CY+10,8.5,True),(140,CY+10,45.5,True),
    (140,CY-10,8.5,False),(140,CY-10,45.5,False),
    (140,-4,27,False),(140,-10,27,False),(140,CY+10,27,False),
    (154,CY,14,False),(126,CY,40,False),(140,CY,-8.5,False)])
if b.GetBoundingBox(True).Min.DistanceTo(localbox.Min)>.01 or b.GetBoundingBox(True).Max.DistanceTo(localbox.Max)>.01:
    raise Exception('Outer bounds changed')
b.Transform(Transform.Translation(offset))
# Persist a separate single-part candidate before replacing the assembly object.
f=Rhino.FileIO.File3dm();f.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters
a=old.Attributes.Duplicate();a.Name='钢管_双隔板_内部上下弧形半包边_一体'
plain=ObjectAttributes();plain.Name=a.Name
f.Objects.AddBrep(b,plain)
if not f.Write(os.path.join(ROOT,'钢管_内部弧形半包结构_单件_20261103.3dm'),8):raise Exception('Candidate save failed')
undo=d.BeginUndoRecord('Complete internal upper and lower wrapping lips')
oid=System.Guid.Empty
try:
    oid=d.Objects.AddBrep(b,a)
    if oid==System.Guid.Empty:raise Exception('Add failed')
    if not d.Objects.Hide(old,True):raise Exception('Hide failed')
    d.Views.Redraw()
    log('COMMITTED '+str(oid)+' lips z7..10 and44..47 radial8..15; single closed solid; aperture and pins clear')
except Exception:
    d.Objects.Show(old.Id,True)
    if oid!=System.Guid.Empty:d.Objects.Delete(oid,True)
    raise
finally:d.EndUndoRecord(undo)
