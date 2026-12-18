import os
import System
import Rhino
ROOT=r'D:\myflie\ALL_CODE\swimming\vehicle_models'
source=open(os.path.join(ROOT,'scripts','build_steel_tube_assembly_20261103.py'),encoding='utf-8').read()
exec(source.split('\ndef main():')[0])
STATUS=os.path.join(ROOT,'tube_window_inset20_status.txt')
d=__rhino_doc__
old=next(o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('钢管_双隔板'))
model=Rhino.FileIO.File3dm.Read(os.path.join(ROOT,'小车_薄壁带50mm下移_小板方孔8点5_20261103.3dm'))
b=next(o.Geometry.DuplicateBrep() for o in model.Objects if o.Attributes.Name=='钢管_双隔板_薄壁带50mm下移_圆弧封顶')
ring=difference(cyl(20,22,32),[cyl(15,21,33)],'restore USB wall band',5000)
b=require_one(Brep.CreateBooleanUnion([b,ring],.001),'filled original USB port',140000)
b=difference(b,[xz_slot(126.4,153.6,-20.5,10,25,29,.7)],'27.2 x 4 inset window',140000)
feature_check('window',b,[(140,-4,27,False),(140,-4,24,True),(140,-4,30,True),
    (140,-4,0,True),(140,-4,50,True),(140,CY,-8.5,False)])
a=old.Attributes.Duplicate();a.Name='钢管_双隔板_挂耳上下内收20_窗口27点2乘4'
undo=d.BeginUndoRecord('Inset window 20mm from lug upper and lower bounds')
newid=System.Guid.Empty
try:
    newid=d.Objects.AddBrep(b,a)
    if newid==System.Guid.Empty: raise Exception('Add failed')
    if not d.Objects.Hide(old,True): raise Exception('Hide failed')
    d.Views.Redraw()
    log('COMMITTED '+str(newid)+' lug Z5..49 window Z25..29 width27.2')
except Exception:
    d.Objects.Show(old.Id,True)
    if newid!=System.Guid.Empty:d.Objects.Delete(newid,True)
    raise
finally:d.EndUndoRecord(undo)
