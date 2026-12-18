import os
import System
import Rhino
ROOT=r'D:\myflie\ALL_CODE\swimming\vehicle_models'
source=open(os.path.join(ROOT,'scripts','build_steel_tube_assembly_20261103.py'),encoding='utf-8').read()
exec(source.split('\ndef main():')[0])
from Rhino.Geometry import BoundingBox
STATUS=os.path.join(ROOT,'flat_usb_chamber_status.txt')
d=__rhino_doc__
old=next(o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('钢管_双隔板_内部独立隔离腔'))
currentbox=old.Geometry.GetBoundingBox(True)
offset=Vector3d((currentbox.Min.X+currentbox.Max.X)/2-140,(currentbox.Min.Y+currentbox.Max.Y)/2-CY,0)
if abs(currentbox.Min.Z+238)>.01:raise Exception('Unexpected tube orientation')
# Start before the unwanted cylindrical wall and rod sleeves were added.
ref=Rhino.FileIO.File3dm.Read(os.path.join(ROOT,'小车_钢管内部半包加厚2mm_20261103.3dm'))
b=next(o.Geometry.DuplicateBrep() for o in ref.Objects if o.Attributes.Name=='钢管_双隔板_内侧半包加厚2mm_上窗口27点2乘34')
bb=b.GetBoundingBox(True)
b.Transform(Transform.Translation(140-(bb.Min.X+bb.Max.X)/2,CY-(bb.Min.Y+bb.Max.Y)/2,0))
# Remove only the obsolete intermediate disk; the lower isolation deck stays.
b=difference(b,[cyl(15.001,-10.01,-6.99)],'remove intermediate USB disk',135000)
def box(x0,x1,y0,y1,z0,z1):
    return BoundingBox(Point3d(x0,y0,z0),Point3d(x1,y1,z1)).ToBrep()
inner=cyl(15.4,7,47)
# Flat wall is behind the cross-bolt axes, not a central cylindrical wall.
wall=require_one(Brep.CreateBooleanIntersection(inner,box(119,161,CY-6,CY-3,7,47),.001),'flat chamber back wall',3000)
usb=xz_slot(133.2,146.8,CY-8,CY,23.8,30.2,.35)
wall=difference(wall,[usb],'USB-A opening in back wall',2800)
parts=[b,wall]
for z0,z1 in [(7,10.1),(43.9,47)]:
    cap=require_one(Brep.CreateBooleanIntersection(cyl(15.4,z0,z1),box(119,161,CY-6,0,z0-1,z1+1),.001),'chordal chamber cover',1200)
    parts.append(cap)
b=require_one(Brep.CreateBooleanUnion(parts,.001),'flat back half chamber integral tube',140000)
feature_check('USB wall and removed structures',b,[(140,CY-4.5,27,False),
    (150,CY-4.5,27,True),(140,CY-4.5,35,True),
    (140,CY+7,27,False),(140,CY,14,False),(140,CY,40,False),
    (140,CY+3,14,False),(140,CY,-8.5,False),(150,CY,-8.5,False),
    (140,CY,-222.5,True),(140,-4,27,False)])
b.Transform(Transform.Translation(offset))
a=old.Attributes.Duplicate();a.Name='钢管_双隔板_孔后平壁半包_USB_A口_无中间隔板'
f=Rhino.FileIO.File3dm();f.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters
attr=ObjectAttributes();attr.Name=a.Name
f.Objects.AddBrep(b,attr)
if not f.Write(os.path.join(ROOT,'钢管_孔后半包USB口_单件_20261103.3dm'),8):raise Exception('Candidate save failed')
undo=d.BeginUndoRecord('Replace central cylinder by flat USB compartment behind bolt holes')
oid=System.Guid.Empty
try:
    oid=d.Objects.AddBrep(b,a)
    if oid==System.Guid.Empty:raise Exception('Add failed')
    if not d.Objects.Hide(old,True):raise Exception('Hide failed')
    d.Views.Redraw()
    log('COMMITTED '+str(oid)+' flat wall yCY-6..CY-3; USB13.6x6.4; center cylinders and intermediate disk removed; lower deck retained')
except Exception:
    d.Objects.Show(old.Id,True)
    if oid!=System.Guid.Empty:d.Objects.Delete(oid,True)
    raise
finally:d.EndUndoRecord(undo)
