var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var current=((Rhino.Geometry.Brep)d.Objects.FindId(id).Geometry).DuplicateBrep();Rhino.Geometry.Brep reference=null;
using(var file=Rhino.FileIO.File3dm.Read(root+"hanger_root_curvature_blend.3dm"))foreach(var o in file.Objects)if(o.Geometry is Rhino.Geometry.Brep shape){reference=shape.DuplicateBrep();break;}
if(reference==null||!current.IsValid||!current.IsSolid)throw new Exception("Invalid source");
// Only the local upper mounting root is exchanged. Keep every other current face.
var region=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(100,-50,45.5),new Rhino.Geometry.Point3d(180,20,70)).ToBrep();
var removed=Rhino.Geometry.Brep.CreateBooleanDifference(current,region,.001);
var patch=Rhino.Geometry.Brep.CreateBooleanIntersection(reference,region,.001);
if(removed==null||patch==null||removed.Length==0||patch.Length==0)throw new Exception("Local extraction failed");
var pieces=new System.Collections.Generic.List<Rhino.Geometry.Brep>();pieces.AddRange(removed);pieces.AddRange(patch);
var joined=Rhino.Geometry.Brep.CreateBooleanUnion(pieces,.001);
if(joined==null||joined.Length!=1)joined=Rhino.Geometry.Brep.CreateBooleanUnion(pieces,.005,false);
if(joined==null||joined.Length!=1||!joined[0].IsValid||!joined[0].IsSolid)throw new Exception("Local replacement not closed");
var result=joined[0];
using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(result,d.Objects.FindId(id).Attributes.Duplicate());file.Write(root+"local_reference_step_splice_candidate.3dm",8);}
foreach(var edge in result.Edges){var bb=edge.GetBoundingBox(true);if(bb.Min.X>100&&bb.Max.X<180&&bb.Min.Y<9&&bb.Min.Z>45.49&&bb.Max.Z<45.51)Rhino.RhinoApp.WriteLine("SEAM "+edge.EdgeIndex+" faces="+string.Join(",",edge.AdjacentFaces())+" "+bb);}
Rhino.RhinoApp.WriteLine("LOCAL_SPLICE_READY faces="+result.Faces.Count);
