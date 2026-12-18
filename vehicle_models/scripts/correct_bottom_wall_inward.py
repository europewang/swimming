import os
import System
import Rhino
ROOT = r'D:\myflie\ALL_CODE\swimming\vehicle_models'
exec(open(os.path.join(ROOT,'scripts','build_steel_tube_assembly_20261103.py'),encoding='utf-8').read().split('\ndef main():')[0])
STATUS = os.path.join(ROOT,'correct_bottom_wall_inward_status.txt')
d = __rhino_doc__
old = d.Objects.FindId(System.Guid('b50de91b-7ed1-40a8-b908-78def91a6426'))
if old is None or old.IsHidden:
    raise ValueError('Expected current tube not visible')
b = old.Geometry.DuplicateBrep()
bb = b.GetBoundingBox(True)
offset = Vector3d(bb.Center.X-CX,bb.Center.Y-CY,0)
b.Transform(Transform.Translation(-offset))
outside = difference(cyl(30,-239,-224),[cyl(20,-240,-223)],'outside removal tool',10000)
trimmed = difference(b,[outside],'restore OD40',140000)
inner = difference(cyl(19.5,-238,-224),[cyl(15,-239,-223)],'inward reinforcement',6000)
result = require_one(Brep.CreateBooleanUnion([trimmed,inner],TOL),'inward solid union',140000)
result = difference(result,[axial(3.25,Point3d(CX,CY+10,-228),Vector3d.YAxis,20)],'reopen bottom hole',140000)
feature_check('5mm inward wall',result,[(CX+14.9,CY,-232,False),(CX+15.1,CY,-232,True),
    (CX+19.9,CY,-232,True),(CX+20.1,CY,-232,False),(CX,CY,-232,False),
    (CX,CY,-222.5,True),(CX,CY+17,-228,False)])
from Rhino.Geometry import BoundingBox
clip = BoundingBox(Point3d(100,-70,-223.99),Point3d(180,20,80)).ToBrep()
before = require_one(Brep.CreateBooleanIntersection(b,clip,TOL),'upper before',100000)
after = require_one(Brep.CreateBooleanIntersection(result,clip,TOL),'upper after',100000)
if abs(Rhino.Geometry.VolumeMassProperties.Compute(before).Volume-Rhino.Geometry.VolumeMassProperties.Compute(after).Volume) > .01:
    raise ValueError('Upper volume changed')
for a,c in ((before,after),(after,before)):
    for edge in a.Edges:
        for t in (0,.25,.5,.75,1):
            p = edge.PointAt(edge.Domain.ParameterAt(t))
            if p.DistanceTo(c.ClosestPoint(p)) > .002:
                raise ValueError('Upper boundary changed')
q=result.GetBoundingBox(True)
if abs(q.Max.X-q.Min.X-40)>.002:
    raise ValueError('Unexpected outside diameter')
result.Transform(Transform.Translation(offset))
u=d.BeginUndoRecord('Correct bottom wall inward 5mm')
newid=System.Guid.Empty
try:
    a=old.Attributes.Duplicate()
    a.Name='Tube_Bottom_Inward5mm_OD40_ID30'
    newid=d.Objects.AddBrep(result,a)
    if newid==System.Guid.Empty: raise ValueError('Add failed')
    if not d.Objects.Hide(old,True): raise ValueError('Hide failed')
    d.Views.Redraw()
    log('COMMITTED '+str(newid)+' OD40 ID30 wall5; deck and upper unchanged; valid closed solid')
    print('COMMITTED',newid,'OD40 ID30 wall5')
except Exception:
    if newid!=System.Guid.Empty:d.Objects.Delete(newid,True)
    d.Objects.Show(old.Id,True)
    raise
finally:d.EndUndoRecord(u)
