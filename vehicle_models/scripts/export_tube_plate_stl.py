import os
import struct
from collections import Counter
import Rhino

folder = os.path.join(r'D:\myflie\ALL_CODE\swimming\vehicle_models', '\u94a2\u7ba1\u4e0e\u5c0f\u7247_\u72ec\u7acb\u96f6\u4ef6_20261105')
names = ['01_\u94a2\u7ba1', '02_\u5e95\u90e8\u5c0f\u7247']
parameters = Rhino.Geometry.MeshingParameters()
parameters.Tolerance = 0.01
parameters.MaximumEdgeLength = 1.5
parameters.MinimumEdgeLength = 0.001
parameters.RefineGrid = True
parameters.JaggedSeams = False
for name in names:
    source = Rhino.FileIO.File3dm.Read(os.path.join(folder,name+'.3dm'))
    if source.Settings.ModelUnitSystem != Rhino.UnitSystem.Millimeters:
        raise ValueError('Expected millimeter source')
    mesh = Rhino.Geometry.Mesh()
    for obj in source.Objects:
        pieces = Rhino.Geometry.Mesh.CreateFromBrep(obj.Geometry, parameters)
        if not pieces:
            raise ValueError('Meshing failed')
        for part in pieces:
            mesh.Append(part)
    mesh.Vertices.CombineIdentical(True,True)
    mesh.Weld(3.141592653589793)
    mesh.Faces.ConvertQuadsToTriangles()
    mesh.UnifyNormals()
    mesh.Normals.ComputeNormals()
    mesh.Compact()
    mesh.Vertices.Align(0.005, None)
    mesh.Vertices.CombineIdentical(True,True)
    mesh.Faces.CullDegenerateFaces()
    if not mesh.IsClosed:
        mesh.HealNakedEdges(0.001)
        mesh.Faces.ConvertQuadsToTriangles()
        mesh.Vertices.CombineIdentical(True,True)
        mesh.UnifyNormals()
        mesh.Normals.ComputeNormals()
        mesh.Compact()
    if not mesh.IsValid or not mesh.IsClosed:
        raise ValueError('Invalid or open mesh: '+name+' '+str(mesh.IsValidWithLog()))
    mesh.Vertices.UseDoublePrecisionVertices = False
    mesh.MatchEdges(0.005, True)
    mesh.Faces.ConvertQuadsToTriangles()
    mesh.Vertices.CombineIdentical(True,True)
    mesh.Faces.CullDegenerateFaces()
    mesh.Compact()
    if mesh.SolidOrientation() < 0:
        mesh.Flip(True,True,True)
    records = []
    for f in mesh.Faces:
        points = [mesh.Vertices[i] for i in (f.A,f.B,f.C)]
        a,b,c = [Rhino.Geometry.Point3d(p) for p in points]
        normal = Rhino.Geometry.Vector3d.CrossProduct(b-a,c-a)
        if not normal.Unitize():
            raise ValueError('Degenerate triangle')
        values = [normal.X,normal.Y,normal.Z]
        for p in points:
            values.extend((p.X,p.Y,p.Z))
        records.append(struct.pack('<12fH',*values,0))
    path = os.path.join(folder,name+'.stl')
    with open(path,'wb') as output:
        output.write(b'Binary STL; coordinates in millimeters'.ljust(80,b' '))
        output.write(struct.pack('<I',len(records)))
        output.writelines(records)
    # Validate the serialized triangles, not just the in-memory mesh.
    data = open(path,'rb').read()
    count = struct.unpack_from('<I',data,80)[0]
    if len(data) != 84+50*count:
        raise ValueError('STL byte count mismatch')
    edges = Counter()
    for i in range(count):
        v = struct.unpack_from('<12fH',data,84+50*i)
        pts = [tuple(v[j:j+3]) for j in (3,6,9)]
        for j in range(3):
            edges[tuple(sorted((pts[j],pts[(j+1)%3])))] += 1
    if any(n!=2 for n in edges.values()):
        print('EDGE COUNTS',Counter(edges.values()))
        print('BAD EDGES',[(e,n) for e,n in edges.items() if n!=2][:8])
        raise ValueError(str(Counter(edges.values()))+' '+str([(e,n) for e,n in edges.items() if n!=2][:4]))
    print('EXPORTED',path,'triangles',count,'closed manifold edges verified','bytes',len(data))
    source.Dispose()
