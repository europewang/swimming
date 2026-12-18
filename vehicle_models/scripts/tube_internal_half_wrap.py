import os
import System
import Rhino
ROOT=r'D:\myflie\ALL_CODE\swimming\vehicle_models'
source=open(os.path.join(ROOT,'scripts','build_steel_tube_assembly_20261103.py'),encoding='utf-8').read()
exec(source.split('\ndef main():')[0])
from Rhino.Geometry import BoundingBox
STATUS=os.path.join(ROOT,'tube_internal_half_wrap_status.txt')
d=__rhino_doc__
old=next(o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('钢管_双隔板_挂耳上下内收5'))
original=old.Geometry.DuplicateBrep()
bb=original.GetBoundingBox(True)
if abs(bb.Min.Y+43.5)>.01:raise Exception('Tube moved; inspect position before editing')
ring=difference(cyl(15.3,10,44),[cyl(13,9,45)],'2mm inside liner with overlap',6000)
halfbox=BoundingBox(Point3d(119,CY,9),Point3d(161,0,45)).ToBrep()
half=require_one(Brep.CreateBooleanIntersection(ring,halfbox,.001),'front half liner',3000)
window=xz_slot(126.4,153.6,-20.5,10,10,44,1)
cuts=[window]+[axial(2.15,Point3d(110,CY,z),Vector3d.XAxis,60) for z in (14,40)]
pieces=list(Brep.CreateBooleanDifference([half],cuts,.001) or [])
if not pieces or any(not b.IsValid or not b.IsSolid for b in pieces):raise Exception('Half-wrap cuts invalid')
b=require_one(Brep.CreateBooleanUnion([original]+pieces,.001),'integral half wrapped tube',139405)
newvol=Rhino.Geometry.VolumeMassProperties.Compute(b).Volume
oldvol=Rhino.Geometry.VolumeMassProperties.Compute(original).Volume
if not 10<newvol-oldvol<4000:raise Exception('Unexpected added volume')
feature_check('openings and reinforcement',b,[(140,-4,27,False),(140,-10,27,False),
    (154,-22,27,True),(126,-22,27,True),(140,-37.5,27,False),
    (154,CY,14,False),(126,CY,40,False),(150,CY,-8.5,True)])
newbox=b.GetBoundingBox(True)
if newbox.Min.DistanceTo(bb.Min)>.01 or newbox.Max.DistanceTo(bb.Max)>.01:raise Exception('External bounds changed')
a=old.Attributes.Duplicate();a.Name='钢管_双隔板_内侧半包加厚2mm_上窗口27点2乘34'
undo=d.BeginUndoRecord('Add integral internal half wrap within window height')
newid=System.Guid.Empty
try:
    newid=d.Objects.AddBrep(b,a)
    if newid==System.Guid.Empty:raise Exception('Add failed')
    if not d.Objects.Hide(old,True):raise Exception('Hide failed')
    d.Views.Redraw()
    log('COMMITTED '+str(newid)+' added volume='+str(newvol-oldvol)+' bounds unchanged; pin channels clear; valid closed')
except Exception:
    d.Objects.Show(old.Id,True)
    if newid!=System.Guid.Empty:d.Objects.Delete(newid,True)
    raise
finally:d.EndUndoRecord(undo)
