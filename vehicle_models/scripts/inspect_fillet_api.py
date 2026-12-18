import Rhino
for m in Rhino.Geometry.Brep.GetMethods() if False else []:pass
import clr,System
for m in clr.GetClrType(Rhino.Geometry.Brep).GetMethods():
 if m.Name in ['CreateFilletEdges','CreateFromOffsetFace']:print(str(m))
