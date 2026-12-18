import os
import traceback

import Rhino


root = r"D:\myflie\ALL_CODE\swimming\vehicle_models\小车无Logo_零件拆分_20261102"
status = os.path.join(root, "shell_native_mesh_check.txt")

try:
    path = os.path.join(root, u"01_外壳.3dm")
    model = Rhino.FileIO.File3dm.Read(path)
    objects = list(model.Objects)
    if len(objects) != 1:
        raise Exception("Expected one shell")
    brep = objects[0].Geometry
    meshes = Rhino.Geometry.Mesh.CreateFromBrep(
        brep, Rhino.Geometry.MeshingParameters.QualityRenderMesh)
    if not meshes:
        raise Exception("Meshing failed")
    whole = Rhino.Geometry.Mesh()
    for part in meshes:
        whole.Append(part)
    whole.Vertices.CombineIdentical(True, True)
    whole.Weld(3.141592653589793)
    whole.UnifyNormals()
    info = "parts={} vertices={} faces={} closed={} valid={}".format(
        len(meshes), whole.Vertices.Count, whole.Faces.Count,
        whole.IsClosed, whole.IsValid)
    with open(status, "w") as output:
        output.write(info)
    print(info)
except Exception:
    error = traceback.format_exc()
    with open(status, "w") as output:
        output.write(error)
    print(error)
