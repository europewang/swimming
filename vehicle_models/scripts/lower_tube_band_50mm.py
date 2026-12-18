import os
import System
import Rhino

ROOT = r'D:\myflie\ALL_CODE\swimming\vehicle_models'
# Reuse the validated, outward-oriented geometry helpers only.
source = open(os.path.join(ROOT, 'scripts', 'build_steel_tube_assembly_20261103.py'), encoding='utf-8').read()
exec(source.split('\ndef main():')[0])
STATUS = os.path.join(ROOT, 'lower_tube_band_50mm_status.txt')
from Rhino.Geometry import BoundingBox

def box(x0,x1,y0,y1,z0,z1):
    return BoundingBox(Point3d(x0,y0,z0),Point3d(x1,y1,z1)).ToBrep()

def run():
    d=__rhino_doc__
    oldtube=next(o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('钢管_双隔板'))
    oldpad=next(o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('底部摄像机贴板'))
    usb=xz_slot(133.2,146.8,-12,20,23.8,30.2,.35)
    pins=[axial(2.15,Point3d(110,CY,z),Vector3d.XAxis,60) for z in (14,40)]
    screws=[axial(1.6,Point3d(CX,-55,z),Vector3d.YAxis,25) for z in (-213,-175)]
    body=difference(cyl(20,-238,62),[cyl(19,-239,63)],'base',35000)
    body=difference(body,[usb]+pins+screws+[
        axial(3.25,Point3d(CX,-12,-228),Vector3d.YAxis,16),
        xz_slot(131,149,-49,-35,-207,-181,3)],'all outer openings',34000)
    liner=difference(cyl(19.3,-169,62),[cyl(15,-170,63)],'main liner',100000)
    liner=difference(liner,[usb]+pins,'liner openings',100000)
    short=difference(cyl(19.3,-221.2,-219),[cyl(15,-222,-218)],'lower short liner',900)
    lower=cyl(19.3,-224,-221)
    upper=difference(cyl(19.3,-10,-7),[xy_slot(-11,-6)],'upper partition',3200)
    ref=Rhino.FileIO.File3dm.Read(os.path.join(ROOT,'钢管_双隔板_加厚_底部上移50_候选_20261103.3dm'))
    dome=next(o.Geometry.DuplicateBrep() for o in ref.Objects if (o.Attributes.Name or '').startswith('钢管顶部'))
    bosses=[]
    for z in (-213,-175):
        boss=axial(5,Point3d(CX,-42.8,z),Vector3d.YAxis,7.3)
        bosses.append(difference(boss,[nut_hex(z),axial(1.6,Point3d(CX,-55,z),Vector3d.YAxis,25)],'M3 boss',350))
    tube=require_one(Brep.CreateBooleanUnion([body,liner,short,lower,upper,dome]+bosses,.001),'fused tube',130000)
    # Rebuild the curved plate at 50 mm height, keeping its original 2.5 mm radial thickness.
    pad=difference(cyl(22.8,-219,-169),[cyl(20.3,-220,-168)],'plate ring',16000)
    pad=require_one(Brep.CreateBooleanIntersection(pad,box(128,152,-50,-23.5,-220,-168),.001),'curved plate blank',2500)
    pad=difference(pad,screws+[box(135.75,144.25,-55,-34,-198.25,-189.75)],'plate square 8.5 mm',2500)
    feature_check('tube',tube,[(140,-23.5,-222.5,True),(140,-3.8,-228,False),
        (140,-43,-158,True),(140,-43,-194,False),(157,CY,-218,False),
        (157,CY,-170,False),(157,CY,-168,True),(140,CY,-8.5,False)])
    feature_check('square',pad,[(140,-45,-194,False),(145,-45,-194,True)])
    candidate=Rhino.FileIO.File3dm()
    candidate.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters
    for geom,name in [(tube,'钢管_薄壁带50mm_下隔板靠管底孔'),(pad,'底部摄像机贴板_高50_方孔8点5_M3')]:
        a=ObjectAttributes(); a.Name=name
        candidate.Objects.AddBrep(geom,a)
    path=os.path.join(ROOT,'钢管_薄壁带50mm下移_方孔8点5_20261103.3dm')
    if not candidate.Write(path,8): raise Exception('Candidate save failed')
    undo=d.BeginUndoRecord('Lower 50mm tube band and square camera plate aperture')
    added=[]; hidden=[]
    try:
        for geom,old,name in [(tube,oldtube,'钢管_双隔板_薄壁带50mm下移_圆弧封顶'),(pad,oldpad,'底部摄像机贴板_高50_方孔8点5_M3')]:
            a=old.Attributes.Duplicate(); a.Name=name
            objid=d.Objects.AddBrep(geom,a)
            if objid==System.Guid.Empty: raise Exception('Add failed')
            added.append(objid)
        for old in (oldtube,oldpad):
            if not d.Objects.Hide(old,True): raise Exception('Hide failed')
            hidden.append(old.Id)
        d.Views.Redraw()
        log('COMMITTED band Z -219..-169; deck -224..-221; boss bottom -218; gap 3; square 8.5x8.5; IDs '+str(added))
    except Exception:
        for oid in hidden: d.Objects.Show(oid,True)
        for oid in added: d.Objects.Delete(oid,True)
        raise
    finally: d.EndUndoRecord(undo)

try:
    run()
except Exception:
    log(traceback.format_exc())
    raise
