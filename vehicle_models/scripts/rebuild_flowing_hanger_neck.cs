var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
Rhino.Geometry.Brep original=null;
using(var f=Rhino.FileIO.File3dm.Read(root+"analytic_blend_candidate.3dm"))foreach(var o in f.Objects)if(o.Geometry is Rhino.Geometry.Brep b){original=b.DuplicateBrep();break;}
Func<double,double> ease=t=>{t=Math.Max(0,Math.Min(1,t));return t*t*t*(10-15*t+6*t*t);};
var roof=original.Faces[375];var roofSurface=roof.UnderlyingSurface().ToBrep();
var contactData=new System.Collections.Generic.Dictionary<double,double[]>();
Func<double,double[]> contact=x=>{
 double xx=Math.Min(x,280-x);if(Math.Abs(xx-140)<.00001)xx=139.99999;
 double key=Math.Round(xx,8);if(contactData.ContainsKey(key))return contactData[key];
 double t=(xx-140)/124,z=55.5+24*t*t-10*Math.Pow(t,4);
 Rhino.Geometry.Curve[] curves;Rhino.Geometry.Point3d[] pts;
 Rhino.Geometry.Intersect.Intersection.CurveBrep(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(xx,-20,z),new Rhino.Geometry.Point3d(xx,20,z)),roofSurface,.00001,out curves,out pts);
 if(pts==null||pts.Length==0)throw new Exception("Missing roof contact");var p=pts.OrderBy(q=>q.Y).First();
 double u,v;roof.ClosestPoint(p,out u,out v);var n=roof.NormalAt(u,v);double slope=-n.Y/n.Z;
 Func<double,double> height=y=>{Rhino.Geometry.Curve[] cc;Rhino.Geometry.Point3d[] pp;Rhino.Geometry.Intersect.Intersection.CurveBrep(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(xx,y,40),new Rhino.Geometry.Point3d(xx,y,80)),roofSurface,.00001,out cc,out pp);if(pp==null||pp.Length==0)throw new Exception("Missing roof section");return pp.OrderBy(q=>Math.Abs(q.Z-z)).First().Z;};
 double curvature=(height(p.Y+.05)-2*z+height(p.Y-.05))/.0025;
 var data=new[]{p.Y,z,slope,curvature};contactData[key]=data;return data;
};
// Match the shell's height, tangent and second derivative at the step.
Func<double,double,double> topHeight=(x,y)=>{
 var data=contact(x);double length=data[0]+20,t=(y+20)/length,delta=data[1]-49-.02;
 if(t>=1){double h=y-data[0];return data[1]+data[2]*h+.5*data[3]*h*h-.02-.4*ease(h/1.5);}
 if(t<=0)return 49;double power=48,B=power*delta-data[2]*length,C=(data[3]*length*length-power*(power-1)*delta+2*power*B)/2;
 return 49+Math.Pow(t,power)*(delta+B*(1-t)+C*(1-t)*(1-t));
};
var sections=new System.Collections.Generic.List<Rhino.Geometry.Curve>();
var maskSections=new System.Collections.Generic.List<Rhino.Geometry.Curve>();
for(int i=0;i<=30;i++){
 double y=-20+30.0*i/30, s=ease((y+20)/28),topWeight=ease((y+20)/23);
 double xl=114.7-7.5*s,zl=5-2.8*s,zh=49+6.55*topWeight;
 var plane=new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0,y,0),Rhino.Geometry.Vector3d.XAxis,Rhino.Geometry.Vector3d.ZAxis);
 var maskPlane=new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0,-19.97+29.94*i/30,0),Rhino.Geometry.Vector3d.XAxis,Rhino.Geometry.Vector3d.ZAxis);
 maskSections.Add(new Rhino.Geometry.Rectangle3d(maskPlane,new Rhino.Geometry.Interval(xl+.03,280-xl-.03),new Rhino.Geometry.Interval(49.03,80)).ToNurbsCurve());
 var rect=new Rhino.Geometry.Rectangle3d(plane,new Rhino.Geometry.Interval(xl,280-xl),new Rhino.Geometry.Interval(zl,zh));
 var profile=Rhino.Geometry.Curve.CreateFilletCornersCurve(rect.ToNurbsCurve(),.05+3.95*s,.001,.01);
 if(profile==null)throw new Exception("Rounded profile failed");
 var shaped=new Rhino.Geometry.PolyCurve();
 foreach(var segment in profile.DuplicateSegments()){
  var bounds=segment.GetBoundingBox(true);
  if(Math.Abs(bounds.Min.Z-zh)<.00001&&Math.Abs(bounds.Max.Z-zh)<.00001){
   var samples=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
   for(int j=0;j<=16;j++){double x=segment.PointAtStart.X+(segment.PointAtEnd.X-segment.PointAtStart.X)*j/16.0;samples.Add(new Rhino.Geometry.Point3d(x,y,topHeight(x,y)));}
   shaped.Append(Rhino.Geometry.Curve.CreateInterpolatedCurve(samples,3));
  }else{
   var ns=segment.ToNurbsCurve();ns.IncreaseDegree(6);
   for(int j=0;j<ns.Points.Count;j++){var cp=ns.Points[j];var p=cp.Location;double fraction=Math.Max(0,Math.Min(1,(p.Z-zl)/(zh-zl)));p.Z+=(topHeight(p.X,y)-zh)*Math.Pow(fraction,4);ns.Points.SetPoint(j,p,cp.Weight);}
   shaped.Append(ns);
  }
 }
 if(!shaped.IsClosed)throw new Exception("Curved step profile failed");
 sections.Add(shaped);
}
var loft=Rhino.Geometry.Brep.CreateFromLoft(sections,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.LoftType.Normal,false);
if(loft==null||loft.Length!=1)throw new Exception("Neck loft failed");
var neck=loft[0].CapPlanarHoles(.001);if(neck==null||!neck.IsValid||!neck.IsSolid)throw new Exception("Neck not closed");
if(neck.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)neck.Flip();
// Replace the local stepped skin rather than stacking another surface over it.
var maskLoft=Rhino.Geometry.Brep.CreateFromLoft(maskSections,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.LoftType.Normal,false);
var mask=maskLoft[0].CapPlanarHoles(.001);if(mask.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)mask.Flip();
var above=Rhino.Geometry.Brep.CreateBooleanDifference(mask,neck,.001);
if(above==null||above.Length==0)throw new Exception("Top skin mask failed");
var railPoints=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
for(int i=0;i<=40;i++){double x=90+100.0*i/40;railPoints.Add(new Rhino.Geometry.Point3d(x,contact(x)[0]-.01,0));}
var rail=Rhino.Geometry.Curve.CreateInterpolatedCurve(railPoints,3);var wire=new Rhino.Geometry.PolyCurve();wire.Append(rail);wire.Append(new Rhino.Geometry.LineCurve(rail.PointAtEnd,new Rhino.Geometry.Point3d(190,-30,0)));wire.Append(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(190,-30,0),new Rhino.Geometry.Point3d(90,-30,0)));wire.Append(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(90,-30,0),rail.PointAtStart));
var front=Rhino.Geometry.Surface.CreateExtrusion(wire,new Rhino.Geometry.Vector3d(0,0,90)).ToBrep().CapPlanarHoles(.001);if(front.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)front.Flip();
var skinCut=Rhino.Geometry.Brep.CreateBooleanIntersection(above,new[]{front},.001);
if(skinCut==null||skinCut.Length==0)throw new Exception("Skin region intersection failed");
var trimmed=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{original},skinCut,.001);
if(trimmed==null||trimmed.Length!=1)throw new Exception("Original skin reshape failed");original=trimmed[0];
// Do not let the new neck occupy the existing internal nut shelves.
var shelfKeepout=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(90,2.8,0),new Rhino.Geometry.Point3d(190,25,9.03)).ToBrep();
var cropped=Rhino.Geometry.Brep.CreateBooleanDifference(neck,shelfKeepout,.001);
if(cropped==null||cropped.Length!=1)throw new Exception("Shelf clearance failed");neck=cropped[0];
// Keep the steel tube independent, with a radial assembly clearance.
var cutter=new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(140,-23.5,-5),Rhino.Geometry.Vector3d.ZAxis),20.31),75).ToBrep(true,true);
var clear=Rhino.Geometry.Brep.CreateBooleanDifference(neck,cutter,.001);
if(clear==null||clear.Length==0)throw new Exception("Tube clearance subtraction failed");
var pieces=new System.Collections.Generic.List<Rhino.Geometry.Brep>{original};pieces.AddRange(clear);
using(var file=new Rhino.FileIO.File3dm()){foreach(var p in pieces)file.Objects.AddBrep(p,new Rhino.DocObjects.ObjectAttributes());file.Write(root+"flowing_neck_debug.3dm",8);}
var union=Rhino.Geometry.Brep.CreateBooleanUnion(pieces,.001);
if(union==null||union.Length!=1){foreach(var p in pieces)p.Faces.ShrinkFaces();union=Rhino.Geometry.Brep.CreateBooleanUnion(pieces,.005,false);}
if(union==null||union.Length!=1)throw new Exception("Neck union failed "+(union==null?-1:union.Length));
var result=union[0];if(!result.IsValid)result.Repair(.001);
if(!result.IsValid||!result.IsSolid)throw new Exception("Neck result not a valid solid");
foreach(var face in result.Faces)if(face.PerFaceColor.IsEmpty)face.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(result,d.Objects.FindId(id).Attributes.Duplicate());file.Write(root+"tangent_matched_hanger_candidate.3dm",8);}
Rhino.RhinoApp.WriteLine("FLOWING_NECK_READY faces="+result.Faces.Count+" valid="+result.IsValid+" solid="+result.IsSolid);
