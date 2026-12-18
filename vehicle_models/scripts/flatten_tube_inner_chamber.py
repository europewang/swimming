import os
import System
import Rhino
ROOT=r'D:\myflie\ALL_CODE\swimming\vehicle_models'
source=open(os.path.join(ROOT,'scripts','build_steel_tube_assembly_20261103.py'),encoding='utf-8').read()
exec(source.split('\ndef main():')[0])
from Rhino.Geometry import BoundingBox
STATUS=os.path.join(ROOT,'flatten_tube_inner_chamber_status.txt')
d=__rhino_doc__
old=next(o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('钢管_双隔板_孔后平壁半包'))
b=old.Geometry.DuplicateBrep();bb=b.GetBoundingBox(True)
offset=Vector3d((bb.Min.X+bb.Max.X)/2-140,(bb.Min.Y+bb.Max.Y)/2-CY,0)
if abs(bb.Min.Z+238)>.01:raise Exception('Unexpected tube orientation')
b.Transform(Transform.Translation(-offset.X,-offset.Y,0))
before=b.DuplicateBrep()
# One rectangular cavity establishes coplanar cheeks, a flat back and flat caps.
# Its boundaries coincide with the intended aperture and back-wall interface.
tool=BoundingBox(Point3d(126.4,CY-3,10),Point3d(153.6,10,44)).ToBrep()
b=difference(b,[tool],'planar chamber cavity',135000)
b.MergeCoplanarFaces(.001,.001)
if not b.IsValid or not b.IsSolid:raise Exception('Planar result invalid')
feature_check('retained USB and planar wall',b,[(140,CY-4.5,27,False),
    (150,CY-4.5,27,True),(140,CY-4.5,35,True),
    (140,CY,14,False),(140,CY,40,False),(140,CY,-222.5,True),
    (140,CY,-8.5,False)])
for x in (126.5,130,140,150,153.5):
    for y in (CY-2.9,CY,CY+5,CY+10):
        for z in (10.1,14,27,40,43.9):
            if b.IsPointInside(Point3d(x,y,z),.001,True):raise Exception('Residual projection in cavity')
v0=Rhino.Geometry.VolumeMassProperties.Compute(before).Volume
v1=Rhino.Geometry.VolumeMassProperties.Compute(b).Volume
if not 0<v0-v1<5000:raise Exception('Unexpected trim volume')
b.Transform(Transform.Translation(offset))
if b.GetBoundingBox(True).Min.DistanceTo(bb.Min)>.01 or b.GetBoundingBox(True).Max.DistanceTo(bb.Max)>.01:raise Exception('Outer bounds changed')
a=old.Attributes.Duplicate();a.Name='钢管_半包内腔平整直角_USB_A保留'
undo=d.BeginUndoRecord('Flatten internal compartment walls without changing USB-A')
oid=System.Guid.Empty
try:
    oid=d.Objects.AddBrep(b,a)
    if oid==System.Guid.Empty:raise Exception('Add failed')
    if not d.Objects.Hide(old,True):raise Exception('Hide failed')
    d.Views.Redraw()
    log('COMMITTED '+str(oid)+' removed volume '+str(v0-v1)+'; 100 cavity probes clear; valid closed; USB unchanged')
except Exception:
    d.Objects.Show(old.Id,True)
    if oid!=System.Guid.Empty:d.Objects.Delete(oid,True)
    raise
finally:d.EndUndoRecord(undo)
