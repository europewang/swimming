var doc=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var pieces=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
using(var f=Rhino.FileIO.File3dm.Read(root+"motor_root_manual_parts.3dm"))foreach(var o in f.Objects)if(o!=null&&o.Geometry is Rhino.Geometry.Brep b)pieces.Add(b.DuplicateBrep());
var result=Rhino.Geometry.Brep.JoinBreps(pieces,0.015)[0];result.JoinNakedEdges(.02);result.Repair(.01);
var capped=result.CapPlanarHoles(.01);if(capped!=null)result=capped;
var naked=result.DuplicateNakedEdgeCurves(true,true);
Rhino.RhinoApp.WriteLine("MICRO_REPAIR naked="+naked.Length+" valid="+result.IsValid+" solid="+result.IsSolid);
if(!result.IsSolid){
    var chains=Rhino.Geometry.Curve.JoinCurves(naked,.0001);var added=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
    foreach(var chain in chains){
        if(!chain.IsClosed||chain.GetLength()>.1||chain.GetBoundingBox(true).Diagonal.Length>.05)throw new Exception("Unexpected non-micro seam remains");
        var segments=chain.DuplicateSegments();var patch=Rhino.Geometry.Brep.CreateEdgeSurface(segments);
        if(patch==null||!patch.IsValid)throw new Exception("Could not create precise micro seam closure");added.Add(patch);
    }
    var joined=Rhino.Geometry.Brep.JoinBreps(new[]{result}.Concat(added),.0001);
    if(joined==null||joined.Length!=1)throw new Exception("Micro seam closure did not join");result=joined[0];
    if(!result.IsSolid)result.JoinNakedEdges(.0001);if(!result.IsValid)result.Repair(.0001);
}
if(!result.IsValid||!result.IsSolid){string log;result.IsValidWithLog(out log);throw new Exception("Root candidate not closed: valid="+result.IsValid+" solid="+result.IsSolid+" naked="+result.DuplicateNakedEdgeCurves(true,true).Length+" log="+log);}
if(result.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)result.Flip();
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");var attrs=doc.Objects.FindId(id).Attributes.Duplicate();attrs.SetUserString("SourceVolume",Rhino.Geometry.VolumeMassProperties.Compute((Rhino.Geometry.Brep)doc.Objects.FindId(id).Geometry).Volume.ToString("R"));
using(var f=new Rhino.FileIO.File3dm()){f.Objects.AddBrep(result,attrs);if(!f.Write(root+"integral_motor_root_filled.3dm",8))throw new Exception("Could not write final filled root candidate");}
Rhino.RhinoApp.WriteLine("ROOTS_CLOSED valid="+result.IsValid+" solid="+result.IsSolid+" faces="+result.Faces.Count+" volume="+Rhino.Geometry.VolumeMassProperties.Compute(result).Volume);
