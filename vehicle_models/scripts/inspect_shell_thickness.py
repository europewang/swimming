import Rhino
G=Rhino.Geometry
d=list(Rhino.RhinoDoc.OpenDocuments())[0]
o=[o for o in d.Objects if not o.IsHidden and (o.Attributes.Name or '').startswith('integral_')][0]
m=G.Mesh()
mp=G.MeshingParameters();mp.MaximumEdgeLength=.7;mp.Tolerance=.003;mp.RefineGrid=True
for mm in G.Mesh.CreateFromBrep(o.Geometry,mp):m.Append(mm)
for x,y in [(140,55),(110,55),(170,55)]:
 pts=G.Intersect.Intersection.MeshLine(m,G.Line(G.Point3d(x,y,110),G.Point3d(x,y,65)))
 zs=sorted(set(round(p.Z,3) for p in pts),reverse=True)
 print('Top '+str((x,y))+' Z='+str(zs))
for x,z in [(140,20),(140,35),(140,50)]:
 pts=G.Intersect.Intersection.MeshLine(m,G.Line(G.Point3d(x,125,z),G.Point3d(x,80,z)))
 ys=sorted(set(round(p.Y,3) for p in pts),reverse=True)
 print('Wheel-side '+str((x,z))+' Y='+str(ys))
