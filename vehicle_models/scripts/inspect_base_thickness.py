import Rhino
for d in Rhino.RhinoDoc.OpenDocuments():
 for o in d.Objects:
  if o.IsHidden or o.IsDeleted:continue
  if (o.Attributes.Name or '').startswith('base_'):
   b=o.Geometry.GetBoundingBox(True)
   print('BASE '+str(o.Id)+' Zmin='+str(b.Min.Z)+' Zmax='+str(b.Max.Z)+' thickness='+str(b.Max.Z-b.Min.Z))
