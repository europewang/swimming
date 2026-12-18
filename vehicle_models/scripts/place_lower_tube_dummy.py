import os
import Rhino
import System
from System.Drawing import Color
from Rhino.Geometry import BoundingBox,Point3d,Brep
d=__rhino_doc__
tube=next(o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('钢管_半包内腔_双侧孔壁共面'))
q=tube.Geometry.GetBoundingBox(True)
cx=(q.Min.X+q.Max.X)/2;cy=(q.Min.Y+q.Max.Y)/2
block=BoundingBox(Point3d(cx-14,cy-7.5,-214),Point3d(cx+14,cy+7.5,-174)).ToBrep()
common=Brep.CreateBooleanIntersection(block,tube.Geometry,.001)
if common is None:raise Exception('Intersection test failed')
volume=sum(abs(Rhino.Geometry.VolumeMassProperties.Compute(b).Volume) for b in common)
if volume>.001:raise Exception('Collision volume '+str(volume))
layer=Rhino.DocObjects.Layer();layer.Name='REFERENCE_40x15x28_DO_NOT_PRINT';layer.Color=Color.Orange
li=d.Layers.FindByFullPath(layer.Name,-1)
if li<0:li=d.Layers.Add(layer)
a=Rhino.DocObjects.ObjectAttributes();a.Name='占位块_高40_宽28_厚15mm_仅装配参考';a.LayerIndex=li
a.ObjectColor=Color.Orange;a.ColorSource=Rhino.DocObjects.ObjectColorSource.ColorFromObject
a.SetUserString('purpose','Assembly reference only; exclude from manufacturing exports')
undo=d.BeginUndoRecord('Place 40x15x28mm reference in lower thin tube band')
try:
    oid=d.Objects.AddBrep(block,a)
    if oid==System.Guid.Empty:raise Exception('Add failed')
    d.Objects.UnselectAll();d.Objects.Select(oid)
    d.Views.Redraw()
    print('PLACED',oid,'bounds',block.GetBoundingBox(True),'intersection volume',volume)
    print('Band height50mm; block40mm; top and bottom margin5mm. Assembly path not verified.')
finally:d.EndUndoRecord(undo)
