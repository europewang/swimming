var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var sid=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");var pid=Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d");
var shell=((Rhino.Geometry.Brep)d.Objects.FindId(sid).Geometry).DuplicateBrep();
var plate=((Rhino.Geometry.Brep)d.Objects.FindId(pid).Geometry).DuplicateBrep();
Rhino.Geometry.Brep reference=null;using(var f=Rhino.FileIO.File3dm.Read(root+"integral_motor_root_filled.3dm"))foreach(var o in f.Objects)if(o!=null&&o.Geometry is Rhino.Geometry.Brep b){reference=b.DuplicateBrep();break;}
var lower=reference.Faces[195].UnderlyingSurface().ToBrep();
Func<double,Rhino.Geometry.Curve> outline=z=>{
 Rhino.Geometry.Curve[] cc;Rhino.Geometry.Point3d[] pp;
 Rhino.Geometry.Intersect.Intersection.BrepPlane(lower,new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0,0,z),Rhino.Geometry.Vector3d.ZAxis),.0001,out cc,out pp);
 if(cc!=null)cc=Rhino.Geometry.Curve.JoinCurves(cc,.01).Where(c=>c.GetLength()>10).ToArray();
 if(cc!=null&&cc.Length==1&&cc[0].IsClosed){var c=cc[0];c.Transform(Rhino.Geometry.Transform.Translation(0,0,-z));if(c.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.CounterClockwise)c.Reverse();return c;}
 if(cc==null||cc.Length!=2)throw new Exception("Expected two body perimeter halves at Z"+z+" count="+(cc==null?-1:cc.Length));
 var points=cc.SelectMany(c=>new[]{c.PointAtStart,c.PointAtEnd}).ToArray();var ends=new System.Collections.Generic.List<Rhino.Geometry.Curve>();
 foreach(bool left in new[]{true,false}){var pair=points.Where(p=>left?p.X<140:p.X>140).OrderBy(p=>p.Y).ToArray();if(pair.Length!=2)throw new Exception("Nose endpoints not found");var mid=new Rhino.Geometry.Point3d((pair[0].X+pair[1].X)/2+(left?-.05:.05),55,z);ends.Add(new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(pair[0],mid,pair[1])));}
 var joined=Rhino.Geometry.Curve.JoinCurves(cc.Concat(ends),.001);if(joined.Length!=1||!joined[0].IsClosed)throw new Exception("Perimeter did not close");
 joined[0].Transform(Rhino.Geometry.Transform.Translation(0,0,-z));if(joined[0].ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.CounterClockwise)joined[0].Reverse();return joined[0];
};
Func<Rhino.Geometry.Curve,double,double,Rhino.Geometry.Brep> prism=(curve,z,h)=>{var e=Rhino.Geometry.Extrusion.Create(curve,h,true).ToBrep(true);e.Transform(Rhino.Geometry.Transform.Translation(0,0,z));if(e.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)e.Flip();return e;};
Func<Rhino.Geometry.Brep,string,Rhino.Geometry.Brep> check=(b,label)=>{if(b==null)throw new Exception(label+" null");if(!b.IsValid)b.Repair(.001);if(!b.IsValid||!b.IsSolid)throw new Exception(label+" invalid or open");if(b.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)b.Flip();return b;};
var footprint=outline(2);var upperFoot=outline(9);
Func<Rhino.Geometry.Brep,Rhino.Geometry.Brep,Rhino.Geometry.Brep> sewUnion=(a,b)=>{
 var faces=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
 foreach(int side in new[]{0,1}){var body=side==0?a:b;var other=side==0?b:a;var ob=other.GetBoundingBox(true);
 foreach(var face in body.Faces){var isolated=face.DuplicateFace(false);var bb=isolated.GetBoundingBox(true);
 if(bb.Max.X<ob.Min.X-.01||bb.Min.X>ob.Max.X+.01||bb.Max.Y<ob.Min.Y-.01||bb.Min.Y>ob.Max.Y+.01||bb.Max.Z<ob.Min.Z-.01||bb.Min.Z>ob.Max.Z+.01){faces.Add(isolated);continue;}
 Rhino.Geometry.Curve[] curves;Rhino.Geometry.Point3d[] points;Rhino.Geometry.Intersect.Intersection.BrepBrep(isolated,other,.001,out curves,out points);
 var cuts=curves==null?new Rhino.Geometry.Curve[0]:curves.Where(c=>c.GetLength()>.001).ToArray();var fragments=cuts.Length==0?isolated:isolated.Faces[0].Split(cuts,.001);if(fragments==null)throw new Exception("Shelf surface split failed");
 foreach(var f in fragments.Faces){if(Rhino.Geometry.AreaMassProperties.Compute(f).Area<1e-7)continue;bool found=false;double u=0,v=0;
 foreach(double t in new[]{.5,.25,.75,.1,.9}){foreach(double s in new[]{.5,.25,.75,.1,.9}){u=f.Domain(0).ParameterAt(t);v=f.Domain(1).ParameterAt(s);if(f.IsPointOnFace(u,v)==Rhino.Geometry.PointFaceRelation.Interior){found=true;break;}}if(found)break;}
 if(!found)continue;var p=f.PointAt(u,v);var n=f.NormalAt(u,v);if(f.OrientationIsReversed)n.Reverse();if(body.IsPointInside(p+n*.03,.001,true))n.Reverse();
 bool outsideIn=other.IsPointInside(p+n*.03,.001,true),insideIn=other.IsPointInside(p-n*.03,.001,true),on=other.ClosestPoint(p).DistanceTo(p)<.005;
 if(outsideIn||(on&&insideIn&&side==1)||(!on&&other.IsPointInside(p,.001,true)))continue;
 f.PerFaceColor=face.PerFaceColor;faces.Add(f.DuplicateFace(false));
 }}}
 var joined=Rhino.Geometry.Brep.JoinBreps(faces,.01);if(joined==null||joined.Length!=1)throw new Exception("Shelf sewing produced multiple parts");var result=joined[0];if(!result.IsValid)result.Repair(.01);if(!result.IsSolid)result.JoinNakedEdges(.01);if(!result.IsValid||!result.IsSolid)throw new Exception("Shelf sewing not closed: naked="+result.DuplicateNakedEdgeCurves(true,true).Length);return result;
};
// Remove only the external end tabs; preserve the motor blisters and tube attachment.
var keep=prism(footprint,1.8,3);
foreach(var xx in new[]{new[]{-40.0,10.0},new[]{270.0,320.0}}){
 var region=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(xx[0],-5,1.99),new Rhino.Geometry.Point3d(xx[1],115,4.6)).ToBrep();
 var trimmed=Rhino.Geometry.Brep.CreateBooleanDifference(shell,region,.001);if(trimmed==null||trimmed.Length!=1)throw new Exception("End tab removal failed");shell=check(trimmed[0],"Tab removal");
}
// Full crescent-shaped end shelves follow the curved wall, rather than small isolated posts.
var lowRing=footprint.DuplicateCurve();lowRing.Transform(Rhino.Geometry.Transform.Translation(0,0,1.95));var topRing=upperFoot.DuplicateCurve();topRing.Transform(Rhino.Geometry.Transform.Translation(0,0,8));
var capLoft=Rhino.Geometry.Brep.CreateFromLoft(new[]{lowRing,topRing},Rhino.Geometry.Point3d.Unset,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.LoftType.Straight,false);
if(capLoft==null||capLoft.Length!=1)throw new Exception("Shelf wall loft failed");var capEnvelope=check(capLoft[0].CapPlanarHoles(.001),"Shelf envelope");
foreach(var xx in new[]{new[]{-25.0,12.0},new[]{268.0,305.0}}){
 var region=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(xx[0],-5,1.9),new Rhino.Geometry.Point3d(xx[1],115,8.1)).ToBrep();
 var cap=Rhino.Geometry.Brep.CreateBooleanIntersection(capEnvelope,region,.001);if(cap==null||cap.Length!=1)throw new Exception("Arc shelf construction failed");
 var united=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{shell,cap[0]},.001);if(united==null||united.Length!=1)united=new[]{sewUnion(shell,cap[0])};shell=check(united[0],"Arc shelf fusion");
}
var floorLimit=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-50,-60,2),new Rhino.Geometry.Point3d(330,150,150)).ToBrep();
var floored=Rhino.Geometry.Brep.CreateBooleanIntersection(shell,floorLimit,.001);if(floored==null||floored.Length!=1)throw new Exception("Shelf floor trim failed");shell=check(floored[0],"Shelf floor");
var newHoles=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();foreach(double x in new[]{0.0,280.0})foreach(double y in new[]{40.0,70.0})newHoles.Add(new Rhino.Geometry.Point3d(x,y,0));
var cutters=newHoles.Select(p=>new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Point3d(p.X,p.Y,1),1.6),8).ToBrep(true,true)).ToArray();
var bored=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{shell},cutters,.001);if(bored==null||bored.Length!=1)throw new Exception("End shelf holes failed");shell=check(bored[0],"Shelf holes");
// Follow the lower motor fairing silhouettes too, keeping the bracket fixing holes covered.
var contours=new System.Collections.Generic.List<Rhino.Geometry.Curve>{footprint};
foreach(double center in new[]{63.5,234.0}){
 var upper=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();var inner=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
 for(int i=0;i<=136;i++){double x=center-34+i*.5;Rhino.Geometry.Curve[] cs;Rhino.Geometry.Point3d[] ps;Rhino.Geometry.Intersect.Intersection.CurveBrep(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(x,55,2.001),new Rhino.Geometry.Point3d(x,150,2.001)),lower,.0001,out cs,out ps);if(ps==null||ps.Length==0)throw new Exception("Lower silhouette reference missing");double by=ps.Max(p=>p.Y),r=Math.Abs(x-center),delta=r-23.2,dr=.5*(delta+Math.Sqrt(delta*delta+.09)),py=113.5-4*(dr-1+Math.Exp(-dr)),diff=by-py;double t=Math.Max(0,Math.Min(1,(34-r)/5));t=t*t*t*(10-15*t+6*t*t);double height=by+(.5*(by+py+Math.Sqrt(diff*diff+36))-by)*t-.06;upper.Add(new Rhino.Geometry.Point3d(x,Math.Min(113.5,height),0));inner.Add(new Rhino.Geometry.Point3d(x,by-1,0));}
 var a=Rhino.Geometry.Curve.CreateInterpolatedCurve(upper,3);inner.Reverse();var b=Rhino.Geometry.Curve.CreateInterpolatedCurve(inner,3);var c=Rhino.Geometry.Curve.JoinCurves(new[]{a,new Rhino.Geometry.LineCurve(a.PointAtEnd,b.PointAtStart),b,new Rhino.Geometry.LineCurve(b.PointAtEnd,a.PointAtStart)},.001);if(c.Length!=1)throw new Exception("Pod silhouette failed");contours.Add(c[0]);
}
var unitedContours=Rhino.Geometry.Curve.CreateBooleanUnion(contours,.001);if(unitedContours==null||unitedContours.Length!=1)throw new Exception("Base outline union failed");var plateContour=unitedContours[0];if(plateContour.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.CounterClockwise)plateContour.Reverse();
var holes=new System.Collections.Generic.List<Rhino.Geometry.Circle>();
foreach(var e in plate.Edges){Rhino.Geometry.Circle c;if(!e.TryGetCircle(out c,.00001)||Math.Abs(c.Center.Z-2)>.001||c.Center.X<0||c.Center.X>280)continue;if(!holes.Any(h=>h.Center.DistanceTo(c.Center)<.001))holes.Add(c);}
if(holes.Count!=12)throw new Exception("Expected twelve preserved PCB and motor holes");
foreach(var p in newHoles)holes.Add(new Rhino.Geometry.Circle(new Rhino.Geometry.Point3d(p.X,p.Y,2),1.6));
// Complete the matching base holes for the four existing internal side ledges.
foreach(double x in new[]{120.0,160.0})foreach(double y in new[]{9.0,101.0})holes.Add(new Rhino.Geometry.Circle(new Rhino.Geometry.Point3d(x,y,2),1.6));
var newPlate=prism(plateContour,0,2);
// The steel bracket feet sit underneath; their upright plates require edge clearance.
foreach(double center in new[]{63.5,234.0}){var clearance=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(center-20.2,109.9,-1),new Rhino.Geometry.Point3d(center+20.2,115,3)).ToBrep();var notched=Rhino.Geometry.Brep.CreateBooleanDifference(newPlate,clearance,.001);if(notched==null||notched.Length!=1)throw new Exception("Steel upright clearance failed");newPlate=check(notched[0],"Bracket clearance");}
var plateCutters=holes.Select(c=>new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Point3d(c.Center.X,c.Center.Y,-1),c.Radius),4).ToBrep(true,true)).ToArray();
var plateResult=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{newPlate},plateCutters,.001);if(plateResult==null||plateResult.Length!=1)throw new Exception("Base drilling failed");newPlate=check(plateResult[0],"Curved base");
foreach(var f in shell.Faces)if(f.PerFaceColor.IsEmpty)f.PerFaceColor=System.Drawing.Color.FromArgb(36,49,58);
using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(shell,d.Objects.FindId(sid).Attributes.Duplicate());file.Objects.AddBrep(newPlate,d.Objects.FindId(pid).Attributes.Duplicate());file.Write(root+"internal_arc_mounts_candidate.3dm",8);}
Rhino.RhinoApp.WriteLine("ARC_MOUNTS_CANDIDATE shellFaces="+shell.Faces.Count+" plateHoles="+holes.Count+" shelfTopZ=8 shelfThickness=6 centers=(0,40),(0,70),(280,40),(280,70) plate="+newPlate.GetBoundingBox(true));
