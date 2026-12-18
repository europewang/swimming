import os
import System
import Rhino
ROOT=r'D:\myflie\ALL_CODE\swimming\vehicle_models'
source=open(os.path.join(ROOT,'scripts','build_steel_tube_assembly_20261103.py'),encoding='utf-8').read()
exec(source.split('\ndef main():')[0])
STATUS=os.path.join(ROOT,'tube_window_inset5_status.txt')
d=__rhino_doc__
old=next(o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('钢管_双隔板_挂耳上下内收20'))
b=difference(old.Geometry.DuplicateBrep(),[xz_slot(126.4,153.6,-20.5,10,10,44,1)],'window27.2x34',135000)
feature_check('window',b,[(140,-4,11,False),(140,-4,43,False),
    (140,-4,9,True),(140,-4,45,True),(150,CY,-8.5,True)])
a=old.Attributes.Duplicate();a.Name='钢管_双隔板_挂耳上下内收5_窗口27点2乘34'
undo=d.BeginUndoRecord('Inset tube opening 5mm from lug bounds')
newid=System.Guid.Empty
try:
    newid=d.Objects.AddBrep(b,a)
    if newid==System.Guid.Empty:raise Exception('Add failed')
    if not d.Objects.Hide(old,True):raise Exception('Hide failed')
    d.Views.Redraw()
    log('COMMITTED '+str(newid)+' window Z10..44 width27.2 valid closed')
except Exception:
    d.Objects.Show(old.Id,True)
    if newid!=System.Guid.Empty:d.Objects.Delete(newid,True)
    raise
finally:d.EndUndoRecord(undo)
