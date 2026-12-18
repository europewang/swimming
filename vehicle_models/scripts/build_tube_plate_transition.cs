var doc=__rhino_doc__;
var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var original=((Rhino.Geometry.Brep)doc.Objects.FindId(id).Geometry).DuplicateBrep();
Func<double,double,Rhino.Geometry.Point3d> p=(y,z)=>new Rhino.Geometry.Point3d(y,z,0);
var ramp=new Rhino.Geometry.BezierCurve(new[]{p(-3.19,41),p(-3.19,47),p(1.5,53),p(7.5,57)}).ToNurbsCurve();
var profile=Rhino.Geometry.Curve.JoinCurves(new Rhino.Geometry.Curve[]{
 new Rhino.Geometry.LineCurve(p(-3.19,7.9),p(-3.19,41)),ramp,
 new Rhino.Geometry.LineCurve(p(7.5,57),p(10.5,57)),
 new Rhino.Geometry.LineCurve(p(10.5,57),p(10.5,7.9)),
 new Rhino.Geometry.LineCurve(p(10.5,7.9),p(-3.19,7.9))},.0001)[0];
if(profile.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.CounterClockwise)profile.Reverse();
var addition=Rhino.Geometry.Extrusion.Create(profile,49.6,true).ToBrep(true);
var tr=Rhino.Geometry.Transform.Identity;
tr.M00=0;tr.M01=0;tr.M02=1;tr.M03=115.2;
tr.M10=1;tr.M11=0;tr.M12=0;
tr.M20=0;tr.M21=1;tr.M22=0;
addition.Transform(tr);
// The nearest new surface is Y=-3.19; the tube envelope ends at Y=-3.5.
if(addition.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)addition.Flip();
var union=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{original,addition},.001);
if(union==null||union.Length!=1){Rhino.RhinoApp.WriteLine("TRANSITION_UNION_FAILED");return;}
var result=union[0];
if(!result.IsValid)result.Repair(.001);
if(!result.IsValid||!result.IsSolid)throw new Exception("Transition is not a valid closed solid");
foreach(var oid in new[]{"6a7b1ebe-401f-43d1-92f3-3be5f70767a1","8e84bbbb-2822-4d3e-beed-cd255db3462e","e8fd2136-89c7-4bbd-a568-e76778201043","d0856b13-a1ea-455a-8d2d-4870a61cbacb"}){
 var other=(Rhino.Geometry.Brep)doc.Objects.FindId(Guid.Parse(oid)).Geometry;
 var collisions=Rhino.Geometry.Brep.CreateBooleanIntersection(new[]{addition},new[]{other},.001);
 var volume=collisions==null?0:collisions.Sum(q=>Rhino.Geometry.VolumeMassProperties.Compute(q)?.Volume??0);
 if(volume>.02)throw new Exception("Added material interferes with separate part "+oid+" volume "+volume);
}
var oldCircles=new System.Collections.Generic.List<Rhino.Geometry.Circle>();
foreach(var e in original.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,.00001))oldCircles.Add(c);}
foreach(var c in oldCircles){bool found=false;foreach(var e in result.Edges){Rhino.Geometry.Circle n;if(e.TryGetCircle(out n,.00001)&&n.Center.DistanceTo(c.Center)<.01&&Math.Abs(n.Radius-c.Radius)<.0001){found=true;break;}}if(!found)throw new Exception("An existing circular feature changed at "+c.Center);}
foreach(var face in result.Faces)if(face.PerFaceColor.IsEmpty)face.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
using(var f=new Rhino.FileIO.File3dm()){f.Objects.AddBrep(result,doc.Objects.FindId(id).Attributes.Duplicate());f.Write(root+"tube_plate_transition_candidate.3dm",8);}
Rhino.RhinoApp.WriteLine("TRANSITION_READY valid="+result.IsValid+" solid="+result.IsSolid+" faces="+result.Faces.Count+" addedVolume="+(Rhino.Geometry.VolumeMassProperties.Compute(result).Volume-Rhino.Geometry.VolumeMassProperties.Compute(original).Volume));
