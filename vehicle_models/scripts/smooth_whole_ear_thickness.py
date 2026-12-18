import math
import Rhino
import System

doc = __rhino_doc__
root = r"D:\myflie\ALL_CODE\swimming\vehicle_models"
shell_id = System.Guid("57641f81-45b7-4aad-870f-ecdf6838379c")
source = doc.Objects.FindId(shell_id).Geometry.DuplicateBrep()

def ease(t):
    t = max(0.0, min(1.0, t))
    return t*t*t*(10.0-15.0*t+6.0*t*t)

class EarThicknessMorph(Rhino.Geometry.SpaceMorph):
    def __init__(self):
        super().__init__()
        self.Tolerance = 0.003
        self.PreserveStructure = False
        self.QuickPreview = False

    def MorphPoint(self, point):
        p = Rhino.Geometry.Point3d(point)
        if p.Y <= -42.0 or p.Y >= 0.0 or p.Z <= 1.0 or p.Z >= 55.0:
            return p
        x = min(p.X, 280.0-p.X)
        if x <= 100.0 or x >= 119.7:
            return p
        old = 7.5*ease((p.Y+20.0)/28.0)
        new = 7.5*ease((p.Y+42.0)/50.0)
        fade = 1.0-ease((p.Y+8.0)/8.0)
        weight = ease((x-100.0)/6.0)*ease((119.7-x)/5.0)
        weight *= ease((p.Z-1.0)/3.0)*ease((55.0-p.Z)/4.0)
        offset = max(0.0, new-old)*fade*weight
        p.X += -offset if p.X < 140.0 else offset
        return p

candidate = source.DuplicateBrep()
morph = EarThicknessMorph()
if not morph.Morph(candidate):
    raise Exception("Ear thickness deformation failed")
if not candidate.IsValid or not candidate.IsSolid:
    raise Exception("Deformed shell is invalid or open")

file = Rhino.FileIO.File3dm()
file.Objects.AddBrep(candidate, doc.Objects.FindId(shell_id).Attributes.Duplicate())
file.Write(root + r"\whole_ear_thickness_candidate.3dm", 8)
file.Dispose()
print("WHOLE_EAR_CANDIDATE valid/solid=True faces=" + str(candidate.Faces.Count))
