import os
import System
import Rhino
ROOT=r'D:\myflie\ALL_CODE\swimming\vehicle_models'
source=open(os.path.join(ROOT,'scripts','build_steel_tube_assembly_20261103.py'),encoding='utf-8').read()
exec(source.split('\ndef main():')[0])
from Rhino.Geometry import BoundingBox
STATUS=os.path.join(ROOT,'expand_lower_mount_status.txt')
d=__rhino_doc__
vis=[o for o in d.Objects if not o.IsHidden]
old=next(o for o in vis if (o.Attributes.Name or '').startswith('钢管_半包内腔_双侧'))
oldpad=next(o for o in vis if (o.Attributes.Name or '').startswith('底部摄像机'))
oldblock=next(o for o in vis if (o.Attributes.Name or '').startswith('占位块'))
b=old.Geometry.DuplicateBrep();q=b.GetBoundingBox(True)
offset=Vector3d((q.Min.X+q.Max.X)/2-140,(q.Min.Y+q.Max.Y)/2-CY,0)
b.Transform(Transform.Translation(-offset.X,-offset.Y,0))
def box(x0,x1,y0,y1,z0,z1):return BoundingBox(Point3d(x0,y0,z0),Point3d(x1,y1,z1)).ToBrep()
upper=difference(b,[box(100,180,-70,20,-250,-138)],'retain upper assembly',80000)
lower=difference(cyl(20,-238,-137.8),[cyl(19,-239,-224),cyl(17,-221,-137)],'lower3mm and fixed partition',20000)
screws=[axial(1.6,Point3d(CX,-55,z),Vector3d.YAxis,30) for z in (-215,-159)]
opening=xz_slot(125.5,154.5,-55,CY+1,-208,-166,.3)
lower=difference(lower,[opening,axial(3.25,Point3d(CX,-12,-228),Vector3d.YAxis,16)],'enlarged lower aperture',18000)
parts=[upper,lower]
for z in (-215,-159):
    boss=axial(4.5,Point3d(CX,-41.5,z),Vector3d.YAxis,6)
    parts.append(boss)
b=require_one(Brep.CreateBooleanUnion(parts,.001),'new lower integrated body',100000)
b=difference(b,screws+[nut_hex(z) for z in (-215,-159)],'upper lower M3 seats',100000)
pad=difference(cyl(22.8,-220,-152),[cyl(20.3,-221,-151)],'new enlarged plate ring',20000)
pad=require_one(Brep.CreateBooleanIntersection(pad,box(123,157,-55,CY,-221,-151),.001),'enlarged plate blank',4000)
pad=difference(pad,screws+[box(135.75,144.25,-55,CY,-191.25,-182.75)],'plate square8.5 and M3 holes',4000)
block=box(126,154,CY-7.5,CY+7.5,-207,-167)
for step in range(17):
    moved=block.DuplicateBrep();moved.Transform(Transform.Translation(0,-step*2,0))
    overlap=Brep.CreateBooleanIntersection(moved,b,.001)
    if overlap is None:raise Exception('Path test failed')
    volume=sum(abs(Rhino.Geometry.VolumeMassProperties.Compute(p).Volume) for p in overlap)
    if volume>.001:raise Exception('Insertion collision at '+str(step)+' volume '+str(volume))
feature_check('fixed deck and wall',b,[(140,CY,-222.5,True),(140,-3.8,-228,False),
    (158,CY,-190,True),(156.5,CY,-190,False),(140,-43,-187,False)])
for part in (b,pad,block):part.Transform(Transform.Translation(offset))
names=['钢管_半包内腔_下部扩容3mm_上下M3固定','底部摄像机贴板_高68宽34_方孔8点5','占位块_40x15x28_上移7mm_仅参考']
undo=d.BeginUndoRecord('Expand lower mount with upper and lower screws and3mm walls')
added=[];hidden=[]
try:
    for geom,src,name in zip((b,pad,block),(old,oldpad,oldblock),names):
        a=src.Attributes.Duplicate();a.Name=name
        oid=d.Objects.AddBrep(geom,a)
        if oid==System.Guid.Empty:raise Exception('Add failed')
        added.append(oid)
    for src in (old,oldpad,oldblock):
        if not d.Objects.Hide(src,True):raise Exception('Hide failed')
        hidden.append(src.Id)
    d.Views.Redraw()
    log('COMMITTED IDs '+str(added)+' deck -224..-221 unchanged; block shifted7; aperture29x42; screws z-215,-159; plate68x34; path17 positions clear with cover removed')
except Exception:
    for oid in hidden:d.Objects.Show(oid,True)
    for oid in added:d.Objects.Delete(oid,True)
    raise
finally:d.EndUndoRecord(undo)
