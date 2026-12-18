import os
import System
import Rhino
ROOT=r'D:\myflie\ALL_CODE\swimming\vehicle_models'
source=open(os.path.join(ROOT,'scripts','build_steel_tube_assembly_20261103.py'),encoding='utf-8').read()
exec(source.split('\ndef main():')[0])
from Rhino.Geometry import BoundingBox
STATUS=os.path.join(ROOT,'repair_chamber_cheeks_status.txt')
d=__rhino_doc__
old=next(o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('钢管_半包内腔平整'))
b=old.Geometry.DuplicateBrep();bb=b.GetBoundingBox(True)
offset=Vector3d((bb.Min.X+bb.Max.X)/2-140,(bb.Min.Y+bb.Max.Y)/2-CY,0)
b.Transform(Transform.Translation(-offset.X,-offset.Y,0))
def box(x0,x1,y0,y1,z0,z1):
    return BoundingBox(Point3d(x0,y0,z0),Point3d(x1,y1,z1)).ToBrep()
parts=[b,box(153.4,155.5,CY-3.2,CY+.3,9.8,44.2),box(124.5,126.6,CY-3.2,CY+.3,9.8,44.2)]
b=require_one(Brep.CreateBooleanUnion(parts,.001),'fill missing rear half of both cheeks',143729)
cuts=[box(126.4,153.6,CY-3,10,10,44)]+[axial(2.15,Point3d(110,CY,z),Vector3d.XAxis,60) for z in (14,40)]
b=difference(b,cuts,'coplanar cheeks and full bolt apertures',143729)
b.MergeCoplanarFaces(.001,.001)
if not b.IsValid or not b.IsSolid:raise Exception('Invalid finished body')
feature_check('complete cheeks',b,[(154,CY-1,27,True),(126,CY-1,27,True),
    (154,CY+1,27,True),(126,CY+1,27,True),
    (154,CY-1,14,False),(126,CY-1,40,False),
    (140,CY-4.5,27,False),(150,CY-4.5,27,True)])
for x in (126.5,153.5):
    for y in (CY-2.9,CY-1,CY+1,CY+5):
        for z in (10.2,14,27,40,43.8):
            if b.IsPointInside(Point3d(x,y,z),.001,True):raise Exception('Projection on cavity side')
# Check the two cavity cheek faces are planar and span the entire height.
for x in (126.4,153.6):
    fs=[]
    for f in b.Faces:
        q=f.DuplicateFace(False).GetBoundingBox(True)
        if abs(q.Min.X-x)<.002 and abs(q.Max.X-x)<.002 and q.Min.Z<10.01 and q.Max.Z>43.99:
            fs.append(f)
    if not fs or not all(f.IsPlanar(.001) for f in fs):raise Exception('Missing full height planar cheek')
b.Transform(Transform.Translation(offset))
a=old.Attributes.Duplicate();a.Name='钢管_半包内腔_双侧孔壁共面_错台修复'
undo=d.BeginUndoRecord('Repair missing rear cheek material and planar bolt-hole faces')
oid=System.Guid.Empty
try:
    oid=d.Objects.AddBrep(b,a)
    if oid==System.Guid.Empty:raise Exception('Add failed')
    if not d.Objects.Hide(old,True):raise Exception('Hide failed')
    d.Views.Redraw()
    log('COMMITTED '+str(oid)+' both cheek planes verified full Z10..44; bolt bores full; USB unchanged')
except Exception:
    d.Objects.Show(old.Id,True)
    if oid!=System.Guid.Empty:d.Objects.Delete(oid,True)
    raise
finally:d.EndUndoRecord(undo)
