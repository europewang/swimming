import os
import System
import Rhino

ROOT = r'D:\myflie\ALL_CODE\swimming\vehicle_models'
source = open(os.path.join(ROOT, 'scripts', 'build_steel_tube_assembly_20261103.py'), encoding='utf-8').read()
exec(source.split('\ndef main():')[0])
STATUS = os.path.join(ROOT, 'thicken_below_lowest_partition_status.txt')
doc = __rhino_doc__
old = doc.Objects.FindId(System.Guid('1e2d0cd8-eb96-4d56-b549-aa0fbf2954b4'))
if old is None or old.IsHidden:
    raise ValueError('Expected visible source tube not found; no changes made')
body = old.Geometry.DuplicateBrep()
bb = body.GetBoundingBox(True)
offset = Vector3d(bb.Center.X-CX, bb.Center.Y-CY, 0)
body.Transform(Transform.Translation(-offset))
ring = difference(cyl(24, -238, -224), [cyl(19, -239, -223)], '5mm bottom wall ring', 9000)
result = require_one(Brep.CreateBooleanUnion([body, ring], TOL), 'integrated bottom widening', 140000)
result = difference(result, [axial(3.25, Point3d(CX, CY+10, -228), Vector3d.YAxis, 20)], 'retain bottom independent hole', 140000)
feature_check('bottom thickness and fixed partition', result, [
    (CX+18.9, CY, -232, False), (CX+19.1, CY, -232, True),
    (CX+23.9, CY, -232, True), (CX+24.1, CY, -232, False),
    (CX, CY, -232, False), (CX, CY, -222.5, True),
    (CX, CY+23, -228, False), (CX+21, CY, -220, False)])
# Compare both directions above the fixed partition: no upstream geometry may change.
from Rhino.Geometry import BoundingBox
clip = BoundingBox(Point3d(100,-70,-223.99), Point3d(180,20,80)).ToBrep()
before = require_one(Brep.CreateBooleanIntersection(body,clip,TOL), 'upper reference', 100000)
after = require_one(Brep.CreateBooleanIntersection(result,clip,TOL), 'upper unchanged', 100000)
volumes = [Rhino.Geometry.VolumeMassProperties.Compute(p).Volume for p in (before,after)]
if max(volumes)-min(volumes) > .01:
    raise ValueError('Unexpected upstream change')
for a,b in ((before,after),(after,before)):
    for edge in a.Edges:
        for t in (0,.25,.5,.75,1):
            p = edge.PointAt(edge.Domain.ParameterAt(t))
            if p.DistanceTo(b.ClosestPoint(p)) > .002:
                raise ValueError('Upstream boundary changed')
result.Transform(Transform.Translation(offset))
undo = doc.BeginUndoRecord('Widen bottom below fixed partition to 5mm wall')
new_id = System.Guid.Empty
try:
    attr = old.Attributes.Duplicate()
    attr.Name = '\u94a2\u7ba1_\u6700\u4e0b\u9694\u677f\u4ee5\u4e0b_\u5916\u5f8448_\u58c1\u539a5mm'
    new_id = doc.Objects.AddBrep(result, attr)
    if new_id == System.Guid.Empty:
        raise ValueError('Add failed')
    if not doc.Objects.Hide(old, True):
        raise ValueError('Could not hide source')
    doc.Views.Redraw()
    log('COMMITTED '+str(new_id)+' bottom Z=-238..-224 OD48 ID38 wall5; fixed deck unchanged; upstream unchanged')
except Exception:
    if new_id != System.Guid.Empty:
        doc.Objects.Delete(new_id, True)
    doc.Objects.Show(old.Id, True)
    raise
finally:
    doc.EndUndoRecord(undo)
