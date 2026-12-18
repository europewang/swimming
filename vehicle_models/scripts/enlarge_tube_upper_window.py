import os
import System
import Rhino
ROOT=r'D:\myflie\ALL_CODE\swimming\vehicle_models'
source=open(os.path.join(ROOT,'scripts','build_steel_tube_assembly_20261103.py'),encoding='utf-8').read()
exec(source.split('\ndef main():')[0])
STATUS=os.path.join(ROOT,'tube_upper_window_status.txt')
d=__rhino_doc__
old=next(o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('钢管_双隔板'))
b=old.Geometry.DuplicateBrep()
bb=b.GetBoundingBox(True)
dx=140-(bb.Min.X+bb.Max.X)/2
dy=-23.5-(bb.Min.Y+bb.Max.Y)/2
if abs(bb.Min.Z+238)>.01 or abs(bb.Max.Z-69)>.01:
    raise Exception('Tube orientation or height changed; stop for inspection')
b.Transform(Transform.Translation(dx,dy,0))
cut=xz_slot(126.4,153.6,-20.5,10,-5,54,1)
b=difference(b,[cut],'restored tube 27.2 x 59 upper window',130000)
feature_check('upper window',b,[(140,-4,0,False),(140,-4,50,False),
    (128,-9,25,False),(152,-9,25,False),(140,-4,-6,True),
    (150,-23.5,-8.5,True),(140,-23.5,68,True)])
attrs=old.Attributes.Duplicate()
attrs.Name='钢管_双隔板_薄壁带50_上窗口27点2乘59_已归位'
undo=d.BeginUndoRecord('Restore tube and enlarge upper access window')
newid=System.Guid.Empty
try:
    newid=d.Objects.AddBrep(b,attrs)
    if newid==System.Guid.Empty: raise Exception('Add failed')
    if not d.Objects.Hide(old,True): raise Exception('Hide old tube failed')
    d.Views.Redraw()
    log('COMMITTED '+str(newid)+' translation '+str((dx,dy,0))+' window width27.2 z-5..54 R1')
except Exception:
    d.Objects.Show(old.Id,True)
    if newid!=System.Guid.Empty: d.Objects.Delete(newid,True)
    raise
finally:
    d.EndUndoRecord(undo)
