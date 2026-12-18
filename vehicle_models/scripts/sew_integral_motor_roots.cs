var doc=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";const double tol=0.01;
Rhino.Geometry.Brep leftPatch,rightFilled;
using(var file=Rhino.FileIO.File3dm.Read(root+"motor_root_additions_debug.3dm")){var parts=new System.Collections.Generic.List<Rhino.Geometry.Brep>();foreach(var o in file.Objects)if(o!=null&&o.Geometry is Rhino.Geometry.Brep b)parts.Add(b.DuplicateBrep());leftPatch=parts[1];}
using(var file=Rhino.FileIO.File3dm.Read(root+"motor_root_step_2.3dm"))rightFilled=((Rhino.Geometry.Brep)file.Objects.First(o=>o!=null).Geometry).DuplicateBrep();
var outputFaces=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
Func<Rhino.Geometry.BrepFace,Rhino.Geometry.Point2d> sample=face=>{
    foreach(var t in new[]{0.5,0.25,0.75})foreach(var s in new[]{0.5,0.25,0.75}){var u=face.Domain(0).ParameterAt(t);var v=face.Domain(1).ParameterAt(s);if(face.IsPointOnFace(u,v)==Rhino.Geometry.PointFaceRelation.Interior)return new Rhino.Geometry.Point2d(u,v);}
    foreach(var m in Rhino.Geometry.Mesh.CreateFromBrep(face.DuplicateFace(false),Rhino.Geometry.MeshingParameters.Smooth))foreach(var f in m.Faces){
        var a=m.Vertices[f.A];var b=m.Vertices[f.B];var c=m.Vertices[f.C];var p=new Rhino.Geometry.Point3d((a.X+b.X+c.X)/3,(a.Y+b.Y+c.Y)/3,(a.Z+b.Z+c.Z)/3);double u,v;
        if(face.ClosestPoint(p,out u,out v)&&face.IsPointOnFace(u,v)==Rhino.Geometry.PointFaceRelation.Interior)return new Rhino.Geometry.Point2d(u,v);
    }throw new Exception("Cannot sample a root fragment");
};
Func<Rhino.Geometry.BoundingBox,Rhino.Geometry.BoundingBox,bool> overlaps=(a,b)=>!(a.Max.X<b.Min.X-tol||a.Min.X>b.Max.X+tol||a.Max.Y<b.Min.Y-tol||a.Min.Y>b.Max.Y+tol||a.Max.Z<b.Min.Z-tol||a.Min.Z>b.Max.Z+tol);
int splitCount=0,dropped=0,kept=0;
foreach(var which in new[]{0,1}){
    var body=which==0?rightFilled:leftPatch;var other=which==0?leftPatch:rightFilled;var otherBox=other.GetBoundingBox(true);
    foreach(var face in body.Faces){
        var isolated=face.DuplicateFace(false);
        if(!overlaps(isolated.GetBoundingBox(true),otherBox)){outputFaces.Add(isolated);kept++;continue;}
        Rhino.Geometry.Curve[] curves;Rhino.Geometry.Point3d[] points;
        Rhino.Geometry.Intersect.Intersection.BrepBrep(isolated,other,0.005,out curves,out points);
        var cuts=curves==null?new System.Collections.Generic.List<Rhino.Geometry.Curve>():curves.Where(c=>c.GetLength()>0.005).ToList();
        var fragments=cuts.Count==0?isolated:isolated.Faces[0].Split(cuts,0.005);
        if(fragments==null)throw new Exception("Root face split failed at side "+which+" face "+face.FaceIndex);
        if(fragments.Faces.Count>1)splitCount++;
        foreach(var fragment in fragments.Faces){
            if(Rhino.Geometry.AreaMassProperties.Compute(fragment).Area<1e-7)continue;
            var uv=sample(fragment);var p=fragment.PointAt(uv.X,uv.Y);var n=fragment.NormalAt(uv.X,uv.Y);if(fragment.OrientationIsReversed)n.Reverse();n.Unitize();
            if(body.IsPointInside(p+n*0.05,0.001,true))n.Reverse();
            bool outward=other.IsPointInside(p+n*0.05,0.001,true);bool inward=other.IsPointInside(p-n*0.05,0.001,true);bool inside=other.IsPointInside(p,0.001,true);
            bool coincident=other.ClosestPoint(p).DistanceTo(p)<0.015;
            bool discard=outward;
            if(!discard&&inward&&coincident)discard=which==1;
            else if(!discard&&inside)discard=true;
            if(discard){dropped++;continue;}
            fragment.PerFaceColor=face.PerFaceColor;outputFaces.Add(fragment.DuplicateFace(false));kept++;
        }
    }
}
var joined=Rhino.Geometry.Brep.JoinBreps(outputFaces,0.015);
if(joined!=null&&joined.Length==1){if(!joined[0].IsSolid)joined[0].JoinNakedEdges(0.02);if(!joined[0].IsValid)joined[0].Repair(0.01);}
if(joined!=null&&joined.Length==1&&!joined[0].IsSolid){
    var tiny=Rhino.Geometry.Curve.JoinCurves(joined[0].DuplicateNakedEdgeCurves(true,true),0.02);
    if(tiny.Length>0&&tiny.All(c=>{
        if(!c.IsClosed)return false;var box=c.GetBoundingBox(true);
        if(c.GetLength()<0.1&&box.Diagonal.Length<0.05)return true;
        bool root=(box.Min.X>32&&box.Max.X<96)||(box.Min.X>202&&box.Max.X<267);
        return root&&box.Min.Y>93&&box.Max.Y<115&&Math.Abs(box.Min.Z-2)<0.01&&Math.Abs(box.Max.Z-2)<0.01&&c.GetLength()<30;
    })){
        var capped=joined[0].CapPlanarHoles(0.01);if(capped!=null){joined[0]=capped;if(!joined[0].IsValid)joined[0].Repair(0.01);}
    }
}
if(joined==null||joined.Length!=1||!joined[0].IsValid||!joined[0].IsSolid){
    using(var f=new Rhino.FileIO.File3dm()){foreach(var b in outputFaces)f.Objects.AddBrep(b,new Rhino.DocObjects.ObjectAttributes());f.Write(root+"motor_root_manual_parts.3dm",8);}
    throw new Exception("Root assembly incomplete; split="+splitCount+" kept="+kept+" dropped="+dropped+" results="+(joined==null?"null":string.Join(";",joined.Select(b=>b.Faces.Count+"/"+b.IsValid+"/"+b.IsSolid+"/naked"+b.DuplicateNakedEdgeCurves(true,true).Length))));
}
var result=joined[0];if(result.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)result.Flip();
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");var attrs=doc.Objects.FindId(id).Attributes.Duplicate();attrs.SetUserString("SourceVolume",Rhino.Geometry.VolumeMassProperties.Compute((Rhino.Geometry.Brep)doc.Objects.FindId(id).Geometry).Volume.ToString("R"));
using(var f=new Rhino.FileIO.File3dm()){f.Objects.AddBrep(result,attrs);if(!f.Write(root+"integral_motor_root_filled.3dm",8))throw new Exception("Root candidate save failed");}
Rhino.RhinoApp.WriteLine("ROOT_ASSEMBLY_READY split="+splitCount+" kept="+kept+" dropped="+dropped+" valid="+result.IsValid+" solid="+result.IsSolid+" V="+Rhino.Geometry.VolumeMassProperties.Compute(result).Volume);
