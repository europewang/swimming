var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var live=((Rhino.Geometry.Brep)d.Objects.FindId(id).Geometry).DuplicateBrep();
Rhino.Geometry.Brep original=null;
using(var f=Rhino.FileIO.File3dm.Read(root+"before_smooth_motor_fairings_20261031_194211.3dm"))foreach(var o in f.Objects)if(o!=null&&o.Geometry is Rhino.Geometry.Brep b&&b.DuplicateBrep().GetBoundingBox(true).Max.Z>90){original=b.DuplicateBrep();break;}
if(original==null)throw new Exception("Original shell reference missing");
Rhino.Geometry.Brep reference=null;
using(var f=Rhino.FileIO.File3dm.Read(root+"integral_motor_root_filled.3dm"))foreach(var o in f.Objects)if(o!=null&&o.Geometry is Rhino.Geometry.Brep bb){reference=bb.DuplicateBrep();break;}
var bodySurface=reference.Faces[191].UnderlyingSurface().ToBrep();
var lowerSurface=reference.Faces[195].UnderlyingSurface().ToBrep();
Func<double,double,double> bodyY=(x,z)=>{
 Rhino.Geometry.Curve[] overlaps;Rhino.Geometry.Point3d[] hits;
 var ray=new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(x,55,z),new Rhino.Geometry.Point3d(x,150,z));
 Rhino.Geometry.Intersect.Intersection.CurveBrep(ray,z<9.04?lowerSurface:bodySurface,.0001,out overlaps,out hits);
 if(hits==null||hits.Length==0)Rhino.Geometry.Intersect.Intersection.CurveBrep(ray,bodySurface,.0001,out overlaps,out hits);
 if(hits==null||hits.Length==0)throw new Exception("Missing body reference at "+x+","+z);
 return hits.Max(q=>q.Y);
};
Func<double,double> ease=t=>{t=Math.Max(0,Math.Min(1,t));return t*t*t*(10-15*t+6*t*t);};
var additions=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
foreach(double center in new[]{63.5,234.0}){
 var outerGrid=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
 var innerGrid=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
 const int nu=65,nv=97;
 var outerSurface=Rhino.Geometry.NurbsSurface.Create(3,false,4,4,nu,nv);
 var innerSurface=Rhino.Geometry.NurbsSurface.Create(3,false,4,4,nu,nv);
 foreach(var s in new[]{outerSurface,innerSurface}){s.KnotsU.CreateUniformKnots(1);s.KnotsV.CreateUniformKnots(1);}
 Func<int,bool,double> greville=(i,u)=>{var knots=u?outerSurface.KnotsU:outerSurface.KnotsV;return (knots[i]+knots[i+1]+knots[i+2])/3;};
 for(int j=0;j<nu;j++){
  double z=2+58*greville(j,true)/outerSurface.Domain(0).Max;
  var outside=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
  var inside=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
  for(int i=0;i<nv;i++){
   double x=center-34+68*greville(i,false)/outerSurface.Domain(1).Max;double baseY=bodyY(x,z);
   double radius=Math.Sqrt((x-center)*(x-center)+Math.Pow(Math.Max(0,z-25.5),2));
   double delta=radius-23.2;
   double dr=.5*(delta+Math.Sqrt(delta*delta+.09));
   double podY=113.5-4*(dr-1+Math.Exp(-dr));
   double diff=baseY-podY;
   double height=.5*(baseY+podY+Math.Sqrt(diff*diff+36));
   double stripe=59+8*Math.Cos(2*Math.PI*(x+50)/380)+3*Math.Sin(2*Math.PI*(x+50)/380);
   double taper=ease((34-radius)/5)*ease((stripe-.8-z)/4);
   height=baseY+(height-baseY)*taper;
   outside.Add(new Rhino.Geometry.Point3d(x,height,z));
   inside.Add(new Rhino.Geometry.Point3d(x,baseY-.8,z));
  }
  outerGrid.AddRange(outside);innerGrid.AddRange(inside);
 }
 for(int j=0;j<nu;j++)for(int i=0;i<nv;i++){outerSurface.Points.SetPoint(j,i,outerGrid[j*nv+i]);innerSurface.Points.SetPoint(j,i,innerGrid[j*nv+i]);}
 if(outerSurface==null||innerSurface==null)throw new Exception("Tensor surface interpolation failed");
 foreach(int dir in new[]{0,1}){outerSurface.SetDomain(dir,new Rhino.Geometry.Interval(0,1));innerSurface.SetDomain(dir,new Rhino.Geometry.Interval(0,1));}
 var patches=new System.Collections.Generic.List<Rhino.Geometry.Brep>{outerSurface.ToBrep(),innerSurface.ToBrep()};
 foreach(int dir in new[]{0,1})foreach(int side in new[]{0,1}){
  var dom=outerSurface.Domain(1-dir);double t=side==0?dom.Min:dom.Max;
  var a=outerSurface.IsoCurve(dir,t);var b=innerSurface.IsoCurve(dir,t);
  patches.Add(Rhino.Geometry.NurbsSurface.CreateRuledSurface(a,b).ToBrep());
 }
 var stitched=Rhino.Geometry.Brep.JoinBreps(patches,.001);
 if(stitched==null||stitched.Length!=1)throw new Exception("Tensor fairing did not join");
 var solid=stitched[0];if(!solid.IsValid)solid.Repair(.001);if(!solid.IsValid||!solid.IsSolid){string log;solid.IsValidWithLog(out log);throw new Exception("Fairing solid is invalid solid="+solid.IsSolid+" naked="+solid.DuplicateNakedEdgeCurves(true,true).Length+" "+log);}
 // Sink the zero-height skirt inside the original skin to avoid coincident Booleans.
 solid.Transform(Rhino.Geometry.Transform.Translation(0,-.06,0));
 if(solid.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)solid.Flip();
 // Preserve the original mounting aperture, including its underside opening.
 double rr=20.2;Func<double,double,Rhino.Geometry.Point3d> p=(x,z)=>new Rhino.Geometry.Point3d(x,z,0);
 var arch=Rhino.Geometry.Curve.JoinCurves(new Rhino.Geometry.Curve[]{new Rhino.Geometry.LineCurve(p(-rr,1.9),p(rr,1.9)),new Rhino.Geometry.LineCurve(p(rr,1.9),p(rr,25.5)),new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(rr,25.5),p(0,25.5+rr),p(-rr,25.5))),new Rhino.Geometry.LineCurve(p(-rr,25.5),p(-rr,1.9))},.0001)[0];
 var cutter=Rhino.Geometry.Extrusion.Create(arch,90,true).ToBrep(true);
 var tr=Rhino.Geometry.Transform.Identity;tr.M03=center;tr.M11=0;tr.M12=1;tr.M13=50;tr.M21=1;tr.M22=0;cutter.Transform(tr);
 if(cutter.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)cutter.Flip();
 var cut=Rhino.Geometry.Brep.CreateBooleanDifference(solid,cutter,.001);
 if(cut==null||cut.Length!=1)throw new Exception("Fairing opening cut failed");
 var topPoints=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
 for(int i=0;i<=80;i++){double x=center-35+70*i/80.0;double z=59+8*Math.Cos(2*Math.PI*(x+50)/380)+3*Math.Sin(2*Math.PI*(x+50)/380)-.8;topPoints.Add(new Rhino.Geometry.Point3d(x,z,0));}
 var top=Rhino.Geometry.Curve.CreateInterpolatedCurve(topPoints,3);
 var maskProfile=Rhino.Geometry.Curve.JoinCurves(new Rhino.Geometry.Curve[]{top,new Rhino.Geometry.LineCurve(top.PointAtEnd,new Rhino.Geometry.Point3d(center+35,0,0)),new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(center+35,0,0),new Rhino.Geometry.Point3d(center-35,0,0)),new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(center-35,0,0),top.PointAtStart)},.0001)[0];
 if(maskProfile.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.CounterClockwise)maskProfile.Reverse();
 var mask=Rhino.Geometry.Extrusion.Create(maskProfile,113.5,true).ToBrep(true);
 var mt=Rhino.Geometry.Transform.Identity;mt.M11=0;mt.M12=1;mt.M21=1;mt.M22=0;mask.Transform(mt);if(mask.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)mask.Flip();
 var bounded=Rhino.Geometry.Brep.CreateBooleanIntersection(cut[0],mask,.001);
 if(bounded==null||bounded.Length!=1)throw new Exception("Stripe protection trim failed count="+(bounded==null?-1:bounded.Length)+" mask="+mask.GetBoundingBox(true)+" fairing="+cut[0].GetBoundingBox(true)+" maskValid="+mask.IsValid+" maskSolid="+mask.IsSolid);
 additions.Add(bounded[0]);
 Rhino.RhinoApp.WriteLine("FAIRING_READY center="+center+" faces="+bounded[0].Faces.Count);
}
using(var f=new Rhino.FileIO.File3dm()){foreach(var b in additions)f.Objects.AddBrep(b,new Rhino.DocObjects.ObjectAttributes());f.Write(root+"smooth_motor_fairing_additions.3dm",8);}
var result=original;
foreach(var a in additions){
 var union=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{result,a},.001);
 if(union==null||union.Length!=1){Rhino.RhinoApp.WriteLine("FAIRING_UNION_FAILED; live model unchanged");return;}
 result=union[0];if(!result.IsValid)result.Repair(.001);
 if(!result.IsValid||!result.IsSolid)throw new Exception("Joined fairing invalid");
}
foreach(var face in result.Faces)if(face.PerFaceColor.IsEmpty)face.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
using(var f=new Rhino.FileIO.File3dm()){f.Objects.AddBrep(result,d.Objects.FindId(id).Attributes.Duplicate());f.Write(root+"smooth_motor_fairings_candidate.3dm",8);}
Rhino.RhinoApp.WriteLine("SMOOTH_FAIRING_CANDIDATE valid="+result.IsValid+" solid="+result.IsSolid+" faces="+result.Faces.Count+" addedVolume="+(Rhino.Geometry.VolumeMassProperties.Compute(result).Volume-Rhino.Geometry.VolumeMassProperties.Compute(original).Volume));
