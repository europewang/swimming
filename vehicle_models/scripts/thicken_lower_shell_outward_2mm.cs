var doc=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";const double tol=0.001;
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var obj=doc.Objects.FindId(id);if(obj==null)throw new Exception("Shell not found");
var original=((Rhino.Geometry.Brep)obj.Geometry).DuplicateBrep();
if(!original.IsValid||!original.IsSolid)throw new Exception("Original shell is not a valid solid");
var gray=System.Drawing.Color.FromArgb(205,218,224);var graphite=System.Drawing.Color.FromArgb(36,49,58);
var panel=original.Faces.Where(f=>f.PerFaceColor.ToArgb()==gray.ToArgb()).OrderByDescending(f=>Rhino.Geometry.AreaMassProperties.Compute(f).Area).FirstOrDefault();
if(panel==null)throw new Exception("Cannot identify the lower panel below the cyan line");
var support=panel.UnderlyingSurface();
Func<Rhino.Geometry.BrepFace,bool> sameSurface=f=>{
    foreach(var t in new[]{0.23,0.51,0.73}){
        var p=f.PointAt(f.Domain(0).ParameterAt(t),f.Domain(1).ParameterAt(t));double u,v;
        if(!support.ClosestPoint(p,out u,out v)||support.PointAt(u,v).DistanceTo(p)>0.0001)return false;
    }return true;
};
var faces=original.Faces.Where(f=>f.FaceIndex==panel.FaceIndex||(f.PerFaceColor.ToArgb()==graphite.ToArgb()&&!f.IsPlanar(tol)&&Rhino.Geometry.AreaMassProperties.Compute(f).Area>500&&sameSurface(f))).ToArray();
if(faces.Length!=3)throw new Exception("Expected exactly the lower panel and two lower belt patches");
var joined=Rhino.Geometry.Brep.JoinBreps(faces.Select(f=>f.DuplicateFace(false)),tol);
if(joined==null||joined.Length!=1)throw new Exception("Cannot join the selected exterior band");
Rhino.Geometry.Brep[] blends,walls;
var offset=Rhino.Geometry.Brep.CreateOffsetBrep(joined[0],2,true,false,tol,out blends,out walls);
if(offset==null||offset.Length==0)throw new Exception("The 2mm normal offset failed");
foreach(var b in offset){if(!b.IsValid||!b.IsSolid)throw new Exception("Offset is not a closed valid coating solid");if(b.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)b.Flip();}
Func<double,double,Rhino.Geometry.Point3d> q=(x,z)=>new Rhino.Geometry.Point3d(x,z,0);
var keepouts=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
// Protect the complete protruding motor housings, including a small root margin.
foreach(var x in new[]{63.5,234.0}){
    const double r=29,zc=25.5;
    var segments=new Rhino.Geometry.Curve[]{new Rhino.Geometry.LineCurve(q(-r,1.5),q(r,1.5)),new Rhino.Geometry.LineCurve(q(r,1.5),q(r,zc)),new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(q(r,zc),q(0,zc+r),q(-r,zc))),new Rhino.Geometry.LineCurve(q(-r,zc),q(-r,1.5))};
    var c=Rhino.Geometry.Curve.JoinCurves(segments,tol)[0];
    if(c.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.CounterClockwise)c.Reverse();
    var b=Rhino.Geometry.Extrusion.Create(c,32,true).ToBrep(true);var t=Rhino.Geometry.Transform.Identity;
    t.M03=x;t.M11=0;t.M12=1;t.M13=94;t.M21=1;t.M22=0;b.Transform(t);if(b.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)b.Flip();keepouts.Add(b);
}
var protectedOffset=Rhino.Geometry.Brep.CreateBooleanDifference(offset,keepouts,tol);
if(protectedOffset==null||protectedOffset.Length==0)throw new Exception("Motor keepout subtraction failed");
foreach(var b in protectedOffset)if(b.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)b.Flip();
// Retain the existing USB-C minimum clear opening through the added material.
var pieces=new System.Collections.Generic.List<Rhino.Geometry.Curve>();double w=4.405,h=1.505,rr=1.2,k=rr/Math.Sqrt(2);
pieces.Add(new Rhino.Geometry.LineCurve(q(-w+rr,-h),q(w-rr,-h)));
pieces.Add(new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(q(w-rr,-h),q(w-rr+k,-h+rr-k),q(w,-h+rr))));
pieces.Add(new Rhino.Geometry.LineCurve(q(w,-h+rr),q(w,h-rr)));
pieces.Add(new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(q(w,h-rr),q(w-rr+k,h-rr+k),q(w-rr,h))));
pieces.Add(new Rhino.Geometry.LineCurve(q(w-rr,h),q(-w+rr,h)));
pieces.Add(new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(q(-w+rr,h),q(-w+rr-k,h-rr+k),q(-w,h-rr))));
pieces.Add(new Rhino.Geometry.LineCurve(q(-w,h-rr),q(-w,-h+rr)));
pieces.Add(new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(q(-w,-h+rr),q(-w+rr-k,-h+rr-k),q(-w+rr,-h))));
var usbProfile=Rhino.Geometry.Curve.JoinCurves(pieces,tol)[0];if(usbProfile.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.CounterClockwise)usbProfile.Reverse();
var usb=Rhino.Geometry.Extrusion.Create(usbProfile,110,true).ToBrep(true);
var ut=Rhino.Geometry.Transform.Identity;ut.M00=0;ut.M01=0;ut.M02=1;ut.M03=-60;ut.M10=1;ut.M11=0;ut.M12=0;ut.M13=55;ut.M20=0;ut.M21=1;ut.M22=0;ut.M23=48;usb.Transform(ut);
if(usb.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)usb.Flip();
var skin=Rhino.Geometry.Brep.CreateBooleanDifference(protectedOffset,new[]{usb},tol);
if(skin==null||skin.Length==0)throw new Exception("USB-C clearance subtraction failed; skins="+string.Join(";",protectedOffset.Select(b=>b.IsValid+"/"+b.IsSolid+"/"+Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume)));
foreach(var b in skin){if(!b.IsValid||!b.IsSolid)throw new Exception("A trimmed skin piece is not a valid solid");if(b.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)b.Flip();}
// Sew the offset envelope to unchanged faces instead of booleaning coincident skins.
var assemblyFaces=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
var targetIndices=new System.Collections.Generic.HashSet<int>(faces.Select(f=>f.FaceIndex));
foreach(var face in original.Faces)if(!targetIndices.Contains(face.FaceIndex))assemblyFaces.Add(face.DuplicateFace(false));
int removedSkinBases=0,retainedRootPatches=0;
foreach(var b in skin)foreach(var face in b.Faces){
    if(sameSurface(face)){removedSkinBases++;continue;}
    assemblyFaces.Add(face.DuplicateFace(false));
}
if(removedSkinBases<3)throw new Exception("Cannot identify all original contact faces of the coating");
Func<Rhino.Geometry.BrepFace,Rhino.Geometry.Point3d> insidePoint=face=>{
    foreach(var mesh in Rhino.Geometry.Mesh.CreateFromBrep(face.DuplicateFace(false),Rhino.Geometry.MeshingParameters.Smooth))foreach(var f in mesh.Faces){
        var a=mesh.Vertices[f.A];var b=mesh.Vertices[f.B];var c=mesh.Vertices[f.C];
        var center=new Rhino.Geometry.Point3d((a.X+b.X+c.X)/3,(a.Y+b.Y+c.Y)/3,(a.Z+b.Z+c.Z)/3);double u,v;
        if(face.ClosestPoint(center,out u,out v)&&face.IsPointOnFace(u,v)==Rhino.Geometry.PointFaceRelation.Interior)return face.PointAt(u,v);
    }
    throw new Exception("Cannot find an interior point of an exclusion patch");
};
foreach(var face in faces){
    var isolated=face.DuplicateFace(false);var cuts=new System.Collections.Generic.List<Rhino.Geometry.Curve>();
    foreach(var mask in keepouts){Rhino.Geometry.Curve[] lines;Rhino.Geometry.Point3d[] points;
        Rhino.Geometry.Intersect.Intersection.BrepBrep(isolated,mask,tol,out lines,out points);if(lines!=null)cuts.AddRange(lines.Where(c=>c.GetLength()>0.005));
    }
    var fragments=cuts.Count==0?isolated:isolated.Faces[0].Split(cuts,tol);
    if(fragments==null)throw new Exception("Cannot split the original surface at a motor keepout");
    foreach(var fragment in fragments.Faces){var p=insidePoint(fragment);
        if(keepouts.Any(mask=>mask.IsPointInside(p,tol,false))){assemblyFaces.Add(fragment.DuplicateFace(false));retainedRootPatches++;}
    }
}
var union=Rhino.Geometry.Brep.JoinBreps(assemblyFaces,0.01);
if(union!=null&&union.Length==1&&!union[0].IsSolid)union[0].JoinNakedEdges(0.015);
if(union!=null&&union.Length==1&&!union[0].IsValid)union[0].Repair(0.01);
if(union==null||union.Length!=1||!union[0].IsValid||!union[0].IsSolid){
    using(var debug=new Rhino.FileIO.File3dm()){foreach(var b in assemblyFaces)debug.Objects.AddBrep(b,new Rhino.DocObjects.ObjectAttributes());debug.Write(root+"lower_offset_sewing_debug.3dm",8);}
    throw new Exception("Offset surface sewing incomplete: bases="+removedSkinBases+" rootPatches="+retainedRootPatches+" count="+(union==null?-1:union.Length)+" results="+(union==null?"none":string.Join(";",union.Select(b=>b.IsValid+"/"+b.IsSolid+"/naked="+b.DuplicateNakedEdgeCurves(true,true).Length))));
}
var result=union[0];if(result.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)result.Flip();
var oldVolume=Rhino.Geometry.VolumeMassProperties.Compute(original).Volume;var newVolume=Rhino.Geometry.VolumeMassProperties.Compute(result).Volume;
if(newVolume<=oldVolume+1000)throw new Exception("No meaningful material was added");
// Verify the original roof, stripe, inner cavity and motor housing surfaces stay put.
var protectedFaces=original.Faces.Where(f=>
    (f.PerFaceColor.ToArgb()==System.Drawing.Color.FromArgb(235,242,245).ToArgb()&&Rhino.Geometry.AreaMassProperties.Compute(f).Area>20000)||
    f.FaceIndex==115||f.FaceIndex==136||new[]{87,88,89,90,108,109,110,111,112,113,116,117,118}.Contains(f.FaceIndex)).ToArray();
int unchangedSamples=0;
foreach(var face in protectedFaces){var u=face.Domain(0);var v=face.Domain(1);
    for(int i=1;i<8;i++)for(int j=1;j<8;j++){
        var a=u.ParameterAt(i/8.0);var b=v.ParameterAt(j/8.0);if(face.IsPointOnFace(a,b)==Rhino.Geometry.PointFaceRelation.Exterior)continue;
        var p=face.PointAt(a,b);if(result.ClosestPoint(p).DistanceTo(p)>0.015)throw new Exception("An excluded surface moved: old face "+face.FaceIndex);unchangedSamples++;
    }
}
var expectedCircles=new System.Collections.Generic.List<Rhino.Geometry.Circle>();var actualCircles=new System.Collections.Generic.List<Rhino.Geometry.Circle>();
foreach(var e in original.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,1e-5))expectedCircles.Add(c);}
foreach(var e in result.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,1e-5))actualCircles.Add(c);}
foreach(var c in expectedCircles)if(!actualCircles.Any(a=>a.Center.DistanceTo(c.Center)<0.01&&Math.Abs(a.Radius-c.Radius)<1e-5))throw new Exception("An existing circular mounting hole changed");
foreach(var x in new[]{63.5,234.0})foreach(var y in new[]{100.0,110.0,114.0})if(result.IsPointInside(new Rhino.Geometry.Point3d(x,y,20),tol,true))throw new Exception("A motor opening is obstructed");
foreach(var x in new[]{-30.0,-10.0,0.0,5.0,15.0,30.0})if(result.IsPointInside(new Rhino.Geometry.Point3d(x,55,48),tol,true))throw new Exception("USB-C center clearance is obstructed");
foreach(var otherId in new[]{Guid.Parse("565e7ac4-8c49-4fb8-87e9-46c38ea8faa5"),Guid.Parse("9c72c415-1024-4f04-8044-b50aab8ff31e"),Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb"),Guid.Parse("6a7b1ebe-401f-43d1-92f3-3be5f70767a1")}){
    var other=(Rhino.Geometry.Brep)doc.Objects.FindId(otherId).Geometry;var overlap=Rhino.Geometry.Brep.CreateBooleanIntersection(new[]{result},new[]{other},tol);
    if(overlap!=null&&overlap.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0)>0.02)throw new Exception("The added material collides with an existing component");
}
// Check the actual exterior against a +2mm normal offset at unaffected panel samples.
int verifiedOffsets=0;
foreach(var target in new[]{new Rhino.Geometry.Point3d(140,125,30),new Rhino.Geometry.Point3d(140,-15,30),new Rhino.Geometry.Point3d(100,125,25),new Rhino.Geometry.Point3d(190,-15,25)}){
    double u,v;if(!panel.ClosestPoint(target,out u,out v)||panel.IsPointOnFace(u,v)==Rhino.Geometry.PointFaceRelation.Exterior)continue;
    var p=panel.PointAt(u,v);var n=panel.NormalAt(u,v);if(panel.OrientationIsReversed)n.Reverse();n.Unitize();
    if(original.IsPointInside(p+n*0.1,tol,true))n.Reverse();
    var expected=p+n*2;if(result.ClosestPoint(expected).DistanceTo(expected)>0.025)throw new Exception("A checked exterior sample is not offset by 2mm");verifiedOffsets++;
}
if(verifiedOffsets<2)throw new Exception("Too few exterior offset samples verified");
// Preserve inherited face colors; newly generated lower faces use the original panel palette.
foreach(var f in result.Faces){if(!f.PerFaceColor.IsEmpty)continue;var b=f.GetBoundingBox(true);f.PerFaceColor=b.Max.Z<9.1?graphite:gray;}
var attrs=obj.Attributes.Duplicate();attrs.Name="流线圆润外壳_340_蓝线以下外加厚2mm_轮毂凸起不变";
attrs.SetUserString("LowerShellThickening","+2mm exterior normal offset below cyan stripe including lower belt; original inner surfaces, upper roof, mounting ears and motor protrusions retained; motor keepouts R29 Y94..126; USB-C clearance retained");
attrs.SetUserString("SourceVolume",oldVolume.ToString("R"));
using(var file=new Rhino.FileIO.File3dm()){attrs.LayerIndex=0;file.Objects.AddBrep(result,attrs);file.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters;file.Settings.ModelAbsoluteTolerance=tol;if(!file.Write(root+"lower_shell_outward_2mm_candidate.3dm",8))throw new Exception("Candidate write failed");}
Rhino.RhinoApp.WriteLine("LOWER_OFFSET_READY targets="+string.Join(",",faces.Select(f=>f.FaceIndex))+" oldV="+oldVolume+" newV="+newVolume+" addedV="+(newVolume-oldVolume)+" protectedSurfaceSamples="+unchangedSamples+" verifiedNormalOffsets="+verifiedOffsets+" faces="+result.Faces.Count+" bounds="+result.GetBoundingBox(true));
