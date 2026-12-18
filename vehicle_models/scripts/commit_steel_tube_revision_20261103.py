"""Replace visible tube and lower plate with validated revision in the live Rhino doc."""

import os
import traceback

import Rhino
from Rhino.Geometry import Brep, Point3d


ROOT = r"D:\myflie\ALL_CODE\swimming\vehicle_models"
SOURCE = os.path.join(ROOT, u"钢管_双隔板_加厚_底部上移50_候选_20261103.3dm")
STATUS = os.path.join(ROOT, "steel_tube_commit_status.txt")


def log(message):
    with open(STATUS, "a", encoding="utf-8") as output:
        output.write(message + "\n")


def check(tube):
    if not tube.IsValid or not tube.IsSolid:
        raise ValueError("Merged tube is not a closed valid solid")
    volume = Rhino.Geometry.VolumeMassProperties.Compute(tube).Volume
    if not 130000 < volume < 140000:
        raise ValueError("Unexpected tube volume: {}".format(volume))
    samples = [
        (140,-43,-208,True,"old rear opening filled"),
        (140,-43,-158,False,"raised rear opening clear"),
        (140,-43,-175,False,"lower M3 bolt hole clear"),
        (140,-23.5,-184.5,True,"lower partition solid"),
        (140,-23.5,-8.5,False,"upper USB passage clear"),
        (150,-23.5,-8.5,True,"upper partition material"),
        (140,-3.8,27,False,"existing side USB passage clear"),
        (140,-3.8,-228,False,"original low front hole retained"),
        (140,-23.5,68,True,"round top cap present"),
    ]
    for x,y,z,expected,label in samples:
        if tube.IsPointInside(Point3d(x,y,z),.001,True) != expected:
            raise ValueError(label + " check failed")
    log("merged tube passed {} occupancy checks; volume={:.3f}".format(
        len(samples),volume))


def main():
    if os.path.exists(STATUS):
        os.remove(STATUS)
    model = Rhino.FileIO.File3dm.Read(SOURCE)
    if model is None or len(list(model.Objects)) != 9:
        raise ValueError("Candidate subassembly missing or incomplete")
    tube_parts = [o.Geometry for o in model.Objects if not
                  (o.Attributes.Name or "").startswith(u"底部摄像机贴板")]
    pad = next(o.Geometry for o in model.Objects if
               (o.Attributes.Name or "").startswith(u"底部摄像机贴板"))
    merged = list(Brep.CreateBooleanUnion(tube_parts,.001) or [])
    if len(merged) != 1:
        raise ValueError("Tube Boolean union returned {} parts".format(len(merged)))
    tube=merged[0]
    check(tube)
    if not pad.IsValid or not pad.IsSolid:
        raise ValueError("Raised plate invalid")

    doc=__rhino_doc__
    visible=[o for o in doc.Objects if not o.IsHidden]
    old_tube=next(o for o in visible if
                  (o.Attributes.Name or "").startswith(u"钢管"))
    old_pad=next(o for o in visible if
                 (o.Attributes.Name or "").startswith(u"底部摄像机贴板"))
    tube_attributes=old_tube.Attributes.Duplicate()
    tube_attributes.Name=u"钢管_双隔板_分区壁厚5_底部孔上移50_圆弧封顶"
    pad_attributes=old_pad.Attributes.Duplicate()
    pad_attributes.Name=u"底部摄像机贴板_上移50_M3双孔"

    undo=doc.BeginUndoRecord("Revise steel tube isolation decks and wall thickness")
    new_ids=[]
    hidden=[]
    try:
        tube_id=doc.Objects.AddBrep(tube,tube_attributes)
        pad_id=doc.Objects.AddBrep(pad,pad_attributes)
        if tube_id == System.Guid.Empty or pad_id == System.Guid.Empty:
            raise ValueError("Adding replacement geometry failed")
        new_ids.extend((tube_id,pad_id))
        for old in (old_tube,old_pad):
            if not doc.Objects.Hide(old,True):
                raise ValueError("Could not hide source object {}".format(old.Id))
            hidden.append(old.Id)
        doc.Views.Redraw()
        log("COMMITTED tube={} pad={} old hidden {},{}".format(
            tube_id,pad_id,old_tube.Id,old_pad.Id))
    except Exception:
        for object_id in hidden:
            doc.Objects.Show(object_id,True)
        for object_id in new_ids:
            doc.Objects.Delete(object_id,True)
        raise
    finally:
        doc.EndUndoRecord(undo)


try:
    import System
    main()
except Exception:
    log("FAILED\n"+traceback.format_exc())
    raise
