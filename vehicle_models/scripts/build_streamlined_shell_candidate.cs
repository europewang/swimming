var doc=__rhino_doc__;
const double tol=0.001;
var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var shellId=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var original=(Rhino.Geometry.Brep)doc.Objects.FindId(shellId).Geometry;
Func<Rhino.Geometry.Brep,string,Rhino.Geometry.Brep> valid=(b,label)=>{
    if(b==null||!b.IsValid||!b.IsSolid)throw new Exception(label+" is not a valid solid");
    if(b.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)b.Flip();return b;
};
Func<Rhino.Geometry.Curve[],Rhino.Geometry.Curve> join=segments=>{
    var c=Rhino.Geometry.Curve.JoinCurves(segments,1e-6);
    if(c.Length!=1||!c[0].IsClosed)throw new Exception("Profile join failed");
    if(c[0].ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.CounterClockwise)c[0].Reverse();return c[0];
};
Func<double,double,Rhino.Geometry.Point3d> p=(x,y)=>new Rhino.Geometry.Point3d(x,y,0);
Func<double,double,double,double,Rhino.Geometry.Brep> dome=(a,b,z0,h)=>{
    // Analytic monotone axial stations and four smooth Bezier quarters avoid ripples.
    var rings=new System.Collections.Generic.List<Rhino.Geometry.Curve>();
    for(int station=1;station<64;station++){
        var angle=-Math.PI/2+Math.PI*station/64;var s=Math.Sin(angle);
        var x=140+a*s;var scale=Math.Sqrt(Math.Max(0,1-Math.Pow(Math.Abs(s),2.8)));
        var ry=b*scale;var rz=h*scale;const double k=0.68;
        Func<double,double,Rhino.Geometry.Point3d> q=(y,z)=>new Rhino.Geometry.Point3d(x,y,z);
        var quarters=new Rhino.Geometry.Curve[]{
            new Rhino.Geometry.BezierCurve(new[]{q(ry,0),q(ry,k*rz),q(k*ry,rz),q(0,rz)}).ToNurbsCurve(),
            new Rhino.Geometry.BezierCurve(new[]{q(0,rz),q(-k*ry,rz),q(-ry,k*rz),q(-ry,0)}).ToNurbsCurve(),
            new Rhino.Geometry.BezierCurve(new[]{q(-ry,0),q(-ry,-k*rz),q(-k*ry,-rz),q(0,-rz)}).ToNurbsCurve(),
            new Rhino.Geometry.BezierCurve(new[]{q(0,-rz),q(k*ry,-rz),q(ry,-k*rz),q(ry,0)}).ToNurbsCurve()};
        var joined=Rhino.Geometry.Curve.JoinCurves(quarters,1e-6);
        if(joined.Length!=1||!joined[0].IsClosed)throw new Exception("Smooth rounded crown profile failed");
        rings.Add(joined[0].ToNurbsCurve());
    }
    var full=Rhino.Geometry.Brep.CreateFromLoft(rings,new Rhino.Geometry.Point3d(140-a,0,0),new Rhino.Geometry.Point3d(140+a,0,0),Rhino.Geometry.LoftType.Normal,false);
    if(full==null||full.Length!=1||!full[0].IsSolid)throw new Exception("Broad rounded body loft failed");
    var ellipsoid=full[0];var fullBox=ellipsoid.GetBoundingBox(true);
    var transform=Rhino.Geometry.Transform.Identity;
    transform.M11=2*b/(fullBox.Max.Y-fullBox.Min.Y);transform.M22=2*h/(fullBox.Max.Z-fullBox.Min.Z);transform.M13=55;transform.M23=z0;
    if(!ellipsoid.Transform(transform))throw new Exception("Rounded body placement failed");
    var upperBox=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-100,-100,z0),new Rhino.Geometry.Point3d(400,250,z0+h+10)).ToBrep();
    var upper=Rhino.Geometry.Brep.CreateBooleanIntersection(new[]{ellipsoid},new[]{upperBox},tol);
    if(upper==null||upper.Length!=1)throw new Exception("Smooth ellipsoid trimming failed");
    return valid(upper[0],"Dome");
};
var outer=dome(158,55,2,90);
var inner=dome(155,52,1,88);
var outerBox=outer.GetBoundingBox(true);
if(Math.Abs(outerBox.Max.Y-outerBox.Min.Y-110)>0.01||Math.Abs(outerBox.Max.Z-92)>0.01)throw new Exception("Outer envelope width/height incorrect");
Rhino.RhinoApp.WriteLine("DOMES outer="+outer.GetBoundingBox(true)+" inner="+inner.GetBoundingBox(true));
var hollow=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{outer},new[]{inner},tol);
if(hollow==null||hollow.Length!=1)throw new Exception("Hollow shell subtraction failed");
var skin=valid(hollow[0],"Hollow shell");
var parts=new System.Collections.Generic.List<Rhino.Geometry.Brep>{skin};
// Extend the original ends by 30mm; keep the exposed mounting ears.
foreach(var interval in new[]{new[]{-30.0,-12.0},new[]{292.0,310.0}})
    parts.Add(new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(interval[0],0,2),new Rhino.Geometry.Point3d(interval[1],110,4.5)).ToBrep());
// Salvage the live model's external steel-tube attachment and internal battery ledges.
var regions=new[]{
    new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(100,-45,2),new Rhino.Geometry.Point3d(180,-0.01,65)),
    new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(110,1.7,2),new Rhino.Geometry.Point3d(170,14.7,8.5)),
    new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(110,95.3,2),new Rhino.Geometry.Point3d(170,108.5,8.5))};
foreach(var region in regions){
    var saved=Rhino.Geometry.Brep.CreateBooleanIntersection(new[]{original},new[]{region.ToBrep()},tol);
    if(saved==null||saved.Length==0)throw new Exception("An existing mounting feature could not be retained");
    foreach(var b in saved)parts.Add(valid(b,"Retained mounting feature"));
}
foreach(var xx in new[]{new[]{112.7,116.7},new[]{163.3,167.3}})
    parts.Add(new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(xx[0],-1,4.8),new Rhino.Geometry.Point3d(xx[1],12,46)).ToBrep());
Func<double,double,Rhino.Geometry.Curve> arch=(r,lower)=>join(new Rhino.Geometry.Curve[]{
    new Rhino.Geometry.LineCurve(p(-r,lower),p(r,lower)),
    new Rhino.Geometry.LineCurve(p(r,lower),p(r,25.5)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(r,25.5),p(0,25.5+r),p(-r,25.5))),
    new Rhino.Geometry.LineCurve(p(-r,25.5),p(-r,lower))});
Func<Rhino.Geometry.Curve,double,double,Rhino.Geometry.Curve> toSide=(c,x,y)=>{
    var t=Rhino.Geometry.Transform.Identity;t.M03=x;t.M11=0;t.M12=1;t.M13=y;t.M21=1;t.M22=0;
    var copy=c.DuplicateCurve();copy.Transform(t);return copy;
};
// Tapered motor-mount blisters bridge the new curved skin to unchanged steel brackets.
foreach(var x in new[]{63.5,234.0}){
    var profiles=new[]{toSide(arch(27,1.5),x,97),toSide(arch(25,1.5),x,104),toSide(arch(23.5,1.5),x,110),toSide(arch(23.2,1.5),x,113.5)};
    var loft=Rhino.Geometry.Brep.CreateFromLoft(profiles,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.LoftType.Normal,false);
    if(loft==null||loft.Length!=1)throw new Exception("Motor blister loft failed");
    parts.Add(valid(loft[0].CapPlanarHoles(tol),"Motor blister"));
}
var outerWithPods=outer.DuplicateBrep();
foreach(var pod in parts.Skip(8)){
    var fused=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{outerWithPods,pod},tol);
    if(fused==null||fused.Length!=1){Rhino.RhinoApp.WriteLine("OUTER_POD_UNION_FAILED");return;}
    outerWithPods=valid(fused[0],"Outer motor pod fusion");
}
var hollowPods=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{outerWithPods},new[]{inner},tol);
if(hollowPods==null||hollowPods.Length!=1)throw new Exception("Hollowing the curved motor housings failed");
var clipped=Rhino.Geometry.Brep.CreateBooleanIntersection(hollowPods,new[]{new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-100,-100,2),new Rhino.Geometry.Point3d(400,250,150)).ToBrep()},tol);
if(clipped==null||clipped.Length!=1)throw new Exception("Motor pod base trimming failed");
var fusedSkin=valid(clipped[0],"Hollow curved motor housings");
foreach(var index in new[]{1,2,4,5,6,7,3}){
    var fused=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{fusedSkin,parts[index]},tol);
    if(fused==null||fused.Length!=1){Rhino.RhinoApp.WriteLine("FEATURE_UNION_FAILED index="+index);return;}
    fusedSkin=valid(fused[0],"Mount fusion "+index);
}
var union=new[]{fusedSkin};
if(union==null||union.Length!=1){
    Rhino.RhinoApp.WriteLine("UNION pieces="+(union==null?-1:union.Length));
    for(int i=0;i<parts.Count;i++)Rhino.RhinoApp.WriteLine("PART "+i+" "+parts[i].GetBoundingBox(true)+" V="+Rhino.Geometry.VolumeMassProperties.Compute(parts[i]).Volume);
    if(union!=null)foreach(var u in union)Rhino.RhinoApp.WriteLine("UNJOINED "+u.GetBoundingBox(true)+" V="+Rhino.Geometry.VolumeMassProperties.Compute(u).Volume);
    using(var debug=new Rhino.FileIO.File3dm()){foreach(var b in parts)debug.Objects.AddBrep(b,new Rhino.DocObjects.ObjectAttributes());debug.Write(root+"streamlined_parts_debug.3dm",8);}
    return;
}
var shell=valid(union[0],"Fused shell");
var cutters=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
foreach(var x in new[]{63.5,234.0}){
    var ex=Rhino.Geometry.Extrusion.Create(arch(20.2,1.9),46,true).ToBrep(true);
    var t=Rhino.Geometry.Transform.Identity;t.M03=x;t.M11=0;t.M12=1;t.M13=70;t.M21=1;t.M22=0;
    ex.Transform(t);cutters.Add(valid(ex,"Motor cutter"));
}
foreach(var x in new[]{-25.0,305.0})foreach(var y in new[]{10.0,100.0})
    cutters.Add(new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Point3d(x,y,1),1.6),5).ToBrep(true,true));
// Re-create the live USB-C opening: 8.8 x 3 mm, corner radius 1.2, center Y55/Z48.
double w=4.4,h=1.5,r=1.2,k=r/Math.Sqrt(2);
var usb=join(new Rhino.Geometry.Curve[]{
    new Rhino.Geometry.LineCurve(p(-w+r,-h),p(w-r,-h)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(w-r,-h),p(w-r+k,-h+r-k),p(w,-h+r))),
    new Rhino.Geometry.LineCurve(p(w,-h+r),p(w,h-r)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(w,h-r),p(w-r+k,h-r+k),p(w-r,h))),
    new Rhino.Geometry.LineCurve(p(w-r,h),p(-w+r,h)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(-w+r,h),p(-w+r-k,h-r+k),p(-w,h-r))),
    new Rhino.Geometry.LineCurve(p(-w,h-r),p(-w,-h+r)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(-w,-h+r),p(-w+r-k,-h+r-k),p(-w+r,-h))) });
var usbCut=Rhino.Geometry.Extrusion.Create(usb,110,true).ToBrep(true);
var ut=Rhino.Geometry.Transform.Identity;ut.M00=0;ut.M01=0;ut.M02=1;ut.M03=-60;ut.M10=1;ut.M11=0;ut.M12=0;ut.M13=55;ut.M20=0;ut.M21=1;ut.M22=0;ut.M23=48;
usbCut.Transform(ut);cutters.Add(valid(usbCut,"USB cutter"));
var cutResult=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{shell},cutters,tol);
if(cutResult==null||cutResult.Length!=1)throw new Exception("Functional openings failed");
var result=valid(cutResult[0],"Finished shell");result.MergeCoplanarFaces(tol,tol);
foreach(var bracketId in new[]{Guid.Parse("565e7ac4-8c49-4fb8-87e9-46c38ea8faa5"),Guid.Parse("9c72c415-1024-4f04-8044-b50aab8ff31e"),Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb"),Guid.Parse("6a7b1ebe-401f-43d1-92f3-3be5f70767a1")}){
    var b=(Rhino.Geometry.Brep)doc.Objects.FindId(bracketId).Geometry;
    var intersection=Rhino.Geometry.Brep.CreateBooleanIntersection(new[]{result},new[]{b},tol);
    var volume=intersection==null?0:intersection.Sum(s=>Rhino.Geometry.VolumeMassProperties.Compute(s)?.Volume??0);
    Rhino.RhinoApp.WriteLine("INTERFERENCE "+doc.Objects.FindId(bracketId).Attributes.Name+" volume="+volume);
    if(volume>0.02)throw new Exception("Interference with existing assembly");
}
var circles=new System.Collections.Generic.List<Rhino.Geometry.Circle>();
foreach(var e in result.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,1e-5))circles.Add(c);}
foreach(var x in new[]{-25.0,305.0})foreach(var y in new[]{10.0,100.0})foreach(var z in new[]{2.0,4.5})
    if(!circles.Any(c=>c.Center.DistanceTo(new Rhino.Geometry.Point3d(x,y,z))<1e-5&&Math.Abs(c.Radius-1.6)<1e-5))throw new Exception("External ear screw hole missing");
foreach(var e in original.Edges){Rhino.Geometry.Circle c;if(!e.TryGetCircle(out c,1e-5)||c.Center.Y>=-1)continue;
    if(!circles.Any(n=>n.Center.DistanceTo(c.Center)<1e-5&&Math.Abs(n.Radius-c.Radius)<1e-5))throw new Exception("An existing steel-tube bolt hole changed");
}
foreach(var x in new[]{120.0,160.0})foreach(var y in new[]{9.0,101.0})foreach(var z in new[]{2.0,4.8})
    if(!circles.Any(c=>c.Center.DistanceTo(new Rhino.Geometry.Point3d(x,y,z))<1e-5&&Math.Abs(c.Radius-1.6)<1e-5))throw new Exception("A retained internal ledge mounting hole changed");
var minimumSkin=double.MaxValue;
foreach(var face in outer.Faces){if(face.IsPlanar(tol))continue;var du=face.Domain(0);var dv=face.Domain(1);
    for(int i=1;i<32;i++)for(int j=1;j<32;j++){var u=du.ParameterAt(i/32.0);var v=dv.ParameterAt(j/32.0);if(face.IsPointOnFace(u,v)==Rhino.Geometry.PointFaceRelation.Exterior)continue;var point=face.PointAt(u,v);if(point.Z<4)continue;var nearest=inner.ClosestPoint(point);minimumSkin=Math.Min(minimumSkin,point.DistanceTo(nearest));}
}
Rhino.RhinoApp.WriteLine("SAMPLED_MIN_MAIN_SKIN="+minimumSkin+"mm (not a full wall-thickness certification)");
if(minimumSkin<2.5)throw new Exception("Main shell skin is too thin in the sampled section");
foreach(var x in new[]{63.5,234.0})if(result.IsPointInside(new Rhino.Geometry.Point3d(x,109,20),tol,true))throw new Exception("A motor opening is obstructed");
var attrs=doc.Objects.FindId(shellId).Attributes.Duplicate();attrs.Name="流线曲面外壳_保留外露固定耳_双驱动原位";
attrs.ColorSource=Rhino.DocObjects.ObjectColorSource.ColorFromObject;attrs.ObjectColor=System.Drawing.Color.FromArgb(215,224,228);
attrs.SetUserString("Redesign","Smooth Bezier-quarter crown and analytic monotone axial profile; broad rounded end-on roof without interpolation ripples; main width110; overall length340 incl exposed ears; crownZ92; nominal nested wall about3mm (variable); motor/PCB/steel tube retained; USB-C 8.8x3 R1.2 at Y55/Z48; sealing not certified");
attrs.SetUserString("SourceVolume",Rhino.Geometry.VolumeMassProperties.Compute(original).Volume.ToString("R"));
var plateId=Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d");
var oldPlate=(Rhino.Geometry.Brep)doc.Objects.FindId(plateId).Geometry;
var plateHoles=new System.Collections.Generic.List<Rhino.Geometry.Circle>();
foreach(var e in oldPlate.Edges){Rhino.Geometry.Circle c;if(!e.TryGetCircle(out c,1e-5)||Math.Abs(c.Center.Z-2)>1e-5)continue;
    if((c.Center.X<20||c.Center.X>280)&&(Math.Abs(c.Center.Y-10)<1e-5||Math.Abs(c.Center.Y-100)<1e-5))continue;
    if(!plateHoles.Any(n=>n.Center.DistanceTo(c.Center)<1e-5))plateHoles.Add(c);
}
if(plateHoles.Count!=12)throw new Exception("Expected twelve preserved motor and PCB holes");
foreach(var x in new[]{-25.0,305.0})foreach(var y in new[]{10.0,100.0})plateHoles.Add(new Rhino.Geometry.Circle(new Rhino.Geometry.Point3d(x,y,2),1.6));
var rectangle=new Rhino.Geometry.PolylineCurve(new[]{p(-30,0),p(310,0),p(310,110),p(-30,110),p(-30,0)});
var plateExtrusion=Rhino.Geometry.Extrusion.Create(rectangle,2,true);Rhino.Geometry.Transform inv;
if(plateExtrusion==null||!plateExtrusion.GetProfileTransformation(0).TryGetInverse(out inv))throw new Exception("Extended base profile failed");
foreach(var hole in plateHoles){var c=new Rhino.Geometry.Circle(new Rhino.Geometry.Point3d(hole.Center.X,hole.Center.Y,0),hole.Radius).ToNurbsCurve();c.Transform(inv);if(c.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.Clockwise)c.Reverse();if(!plateExtrusion.AddInnerProfile(c))throw new Exception("Extended base hole failed");}
var newPlate=valid(plateExtrusion.ToBrep(true),"Extended baseplate");
var expectedPlateVolume=(340*110-plateHoles.Sum(c=>Math.PI*c.Radius*c.Radius))*2;
if(Math.Abs(Rhino.Geometry.VolumeMassProperties.Compute(newPlate).Volume-expectedPlateVolume)>0.01)throw new Exception("Extended plate volume check failed");
var plateAttrs=doc.Objects.FindId(plateId).Attributes.Duplicate();plateAttrs.Name="底板_340x110x2_原电机PCB孔位_两端外耳4孔";
plateAttrs.ColorSource=Rhino.DocObjects.ObjectColorSource.ColorFromObject;plateAttrs.ObjectColor=System.Drawing.Color.FromArgb(45,57,65);
plateAttrs.SetUserString("Extension","Total length340; middle 8 motor and4 PCB holes unchanged; ear holes X-25/305 Y10/100");
plateAttrs.SetUserString("SourceVolume",Rhino.Geometry.VolumeMassProperties.Compute(oldPlate).Volume.ToString("R"));
using(var candidate=new Rhino.FileIO.File3dm()){
    candidate.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters;candidate.Settings.ModelAbsoluteTolerance=tol;
    attrs.LayerIndex=0;plateAttrs.LayerIndex=0;candidate.Objects.AddBrep(result,attrs);candidate.Objects.AddBrep(newPlate,plateAttrs);
    if(!candidate.Write(root+"streamlined_shell_candidate.3dm",8))throw new Exception("Candidate write failed");
}
Rhino.RhinoApp.WriteLine("CANDIDATE_READY valid="+result.IsValid+" solid="+result.IsSolid+" bounds="+result.GetBoundingBox(true)+" faces="+result.Faces.Count+" volume="+Rhino.Geometry.VolumeMassProperties.Compute(result).Volume);
