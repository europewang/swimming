var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var current=d.Objects.GetObjectList(Rhino.DocObjects.ObjectType.Brep).First(o=>!o.IsHidden&&o.Attributes.Name.StartsWith("integral_"));
var body=((Rhino.Geometry.Brep)current.Geometry).DuplicateBrep();
using(var expected=Rhino.FileIO.File3dm.Read(root+"battery_strap_shoulders_candidate.3dm")){Rhino.Geometry.Brep previous=null;foreach(var o in expected.Objects){previous=o.Geometry as Rhino.Geometry.Brep;break;}if(previous==null||Math.Abs(Rhino.Geometry.VolumeMassProperties.Compute(previous).Volume-Rhino.Geometry.VolumeMassProperties.Compute(body).Volume)>.1)throw new Exception("Current geometry changed since last shoulder build; preserve user edits and inspect first");}
using(var source=Rhino.FileIO.File3dm.Read(root+"top_seat_deck_full_connection_candidate.3dm")){foreach(var o in source.Objects){body=((Rhino.Geometry.Brep)o.Geometry).DuplicateBrep();break;}}
var original=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c")).Geometry).DuplicateBrep();
var pcb=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb")).Geometry).DuplicateBrep();
var baseObj=d.Objects.GetObjectList(Rhino.DocObjects.ObjectType.Brep).First(o=>!o.IsHidden&&o.Attributes.Name.StartsWith("base_"));var basePlate=((Rhino.Geometry.Brep)baseObj.Geometry).DuplicateBrep();
System.Threading.Tasks.Task.Run(()=>{try{
 Action<string> log=t=>System.IO.File.WriteAllText(root+"strap_shoulder_status.txt",t);log("RUNNING");
 double a=Math.PI/12,c=Math.Cos(a),s=Math.Sin(a),zc=5+28*c+19*s;var tr=Rhino.Geometry.Transform.Translation(140,79,zc)*Rhino.Geometry.Transform.Rotation(a,Rhino.Geometry.Vector3d.XAxis,Rhino.Geometry.Point3d.Origin);
 Func<double,double,double,double,double,double,Rhino.Geometry.Brep> local=(x0,y0,z0,x1,y1,z1)=>{var b=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(x0,y0,z0),new Rhino.Geometry.Point3d(x1,y1,z1)).ToBrep();b.Transform(tr);return b;};
 Func<double,double> underside=y=>33.15+.65*y-3/Math.Cos(Math.Atan(.65));
 Func<double,double> floor=y=>zc+30.9/c+(y-79)*Math.Tan(a);
 Func<double,double,double> roof=(x,y)=>{Rhino.Geometry.Curve[] cc;Rhino.Geometry.Point3d[] pp;Rhino.Geometry.Intersect.Intersection.CurveBrep(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(x,y,0),new Rhino.Geometry.Point3d(x,y,110)),original,.0002,out cc,out pp);if(pp==null||pp.Length==0)throw new Exception("Roof not located");return pp.Max(p=>p.Z);};
 var sections=new System.Collections.Generic.List<Rhino.Geometry.Curve>();
 foreach(double x in new[]{101.0,120.5,140,159.5,179}){var points=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();for(int j=0;j<=26;j++){double y=52+39.0*j/26;double z=Math.Min(underside(y)+.5,roof(x,y)-.6);if(z<floor(y)+.1)throw new Exception("Connection exterior risk");points.Add(new Rhino.Geometry.Point3d(x,y,z));}points.Add(new Rhino.Geometry.Point3d(x,91,floor(91)));points.Add(new Rhino.Geometry.Point3d(x,52,floor(52)));points.Add(points[0]);sections.Add(new Rhino.Geometry.PolylineCurve(points));}
 var loft=Rhino.Geometry.Brep.CreateFromLoft(sections,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.LoftType.Straight,false);if(loft==null||loft.Length!=1)throw new Exception("Wide connector loft failed");var fill=loft[0].CapPlanarHoles(.001);if(fill.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)fill.Flip();
 Func<double,double,double,double,Rhino.Geometry.Brep> shoulder=(v0,v1,w0,w1)=>{
  double tip=v0+4;var pts=new[]{new Rhino.Geometry.Point3d(-35,v0,w0),new Rhino.Geometry.Point3d(-35,v1,w0),new Rhino.Geometry.Point3d(-35,v1,w0+4),new Rhino.Geometry.Point3d(-35,tip,w0+4),new Rhino.Geometry.Point3d(-35,tip,w1),new Rhino.Geometry.Point3d(-35,v0,w1),new Rhino.Geometry.Point3d(-35,v0,w0)};
  var wire=Rhino.Geometry.Curve.CreateFilletCornersCurve(new Rhino.Geometry.PolylineCurve(pts),.8,.001,.001);if(wire==null||!wire.IsClosed)throw new Exception("Shoulder corner rounding failed");var br=Rhino.Geometry.Surface.CreateExtrusion(wire,new Rhino.Geometry.Vector3d(70,0,0)).ToBrep().CapPlanarHoles(.001);if(br.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)br.Flip();br.Transform(tr);return br;
 };
 var top=shoulder(-35.7,-23.7,18,26);
 var topRoot=local(-35,-27.7,18.4,35,-19.7,31.7);
 var bottomPoints=new[]{new Rhino.Geometry.Point3d(-35,-39.7,-18.5),new Rhino.Geometry.Point3d(-35,-35.7,-18.5),new Rhino.Geometry.Point3d(-35,-35.7,-14.5),new Rhino.Geometry.Point3d(-35,-27.7,-14.5),new Rhino.Geometry.Point3d(-35,-27.7,-10.5),new Rhino.Geometry.Point3d(-35,-39.7,-10.5),new Rhino.Geometry.Point3d(-35,-39.7,-18.5)};
 var bottomWire=Rhino.Geometry.Curve.CreateFilletCornersCurve(new Rhino.Geometry.PolylineCurve(bottomPoints),.8,.001,.001);if(bottomWire==null)throw new Exception("Bottom reversed hook rounding failed");
 var lower=Rhino.Geometry.Surface.CreateExtrusion(bottomWire,new Rhino.Geometry.Vector3d(70,0,0)).ToBrep().CapPlanarHoles(.001);if(lower.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)lower.Flip();lower.Transform(tr);
 var bottomRoot=local(-35,-29.7,-18,35,-19.7,-10.7);
 var additions=new[]{fill,top,topRoot,lower,bottomRoot};
 Func<Rhino.Geometry.Brep,Rhino.Geometry.Brep,double> overlap=(b,q)=>{var rr=Rhino.Geometry.Brep.CreateBooleanIntersection(b,q,.001);return rr==null?0:rr.Sum(r=>Rhino.Geometry.VolumeMassProperties.Compute(r)?.Volume??0);};
 var packs=new[]{local(-34,-19,-28,34,-.5,28),local(-34,.5,-28,34,19,28)};
 foreach(var add in additions){if(!add.IsValid||!add.IsSolid)throw new Exception("Invalid added solid");if(overlap(add,pcb)>.02)throw new Exception("PCB collision");if(overlap(add,basePlate)>.02)throw new Exception("Base collision");foreach(var pack in packs)if(overlap(add,pack)>.02)throw new Exception("Battery collision");}
 double minMargin=double.MaxValue;foreach(var add in additions)foreach(var mesh in Rhino.Geometry.Mesh.CreateFromBrep(add,Rhino.Geometry.MeshingParameters.Default))foreach(var v in mesh.Vertices){double margin=roof(v.X,v.Y)-v.Z;minMargin=Math.Min(minMargin,margin);if(margin<.1)throw new Exception("Exterior protrusion risk");}
 log("Fusing rounded upper/lower strap shoulders and thick continuous connection");var all=new System.Collections.Generic.List<Rhino.Geometry.Brep>{body};all.AddRange(additions);var joined=Rhino.Geometry.Brep.CreateBooleanUnion(all,.001,false);if(joined==null||joined.Length!=1)throw new Exception("Shoulder union failed");var result=joined[0];
 // Re-open existing three nut seats if the extended lower shoulder crosses their access.
 foreach(double x in new[]{100.0,140,180}){
  var pts=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();for(int k=0;k<=6;k++){double t=Math.PI*k/3;pts.Add(new Rhino.Geometry.Point3d(x+5.8/Math.Sqrt(3)*Math.Cos(t),59.5+5.8/Math.Sqrt(3)*Math.Sin(t),4.8));}
  var hex=Rhino.Geometry.Surface.CreateExtrusion(new Rhino.Geometry.PolylineCurve(pts),new Rhino.Geometry.Vector3d(0,0,40)).ToBrep().CapPlanarHoles(.001);if(hex.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)hex.Flip();var bore=new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(x,59.5,-1),Rhino.Geometry.Vector3d.ZAxis),1.6),45).ToBrep(true,true);
  foreach(var cut in new[]{hex,bore}){var rr=Rhino.Geometry.Brep.CreateBooleanDifference(result,cut,.001);if(rr==null||rr.Length!=1)throw new Exception("Nut access reopening failed");result=rr[0];}
 }
 if(!result.IsValid||!result.IsSolid)throw new Exception("Final shell invalid");
 using(var f=new Rhino.FileIO.File3dm()){f.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters;f.Objects.AddBrep(result,new Rhino.DocObjects.ObjectAttributes{Name="integral_shell_reversed_lower_hook_continuous_upper_root"});if(!f.Write(root+"battery_corrected_hook_candidate.3dm",8))throw new Exception("Save failed");}
 log("READY: bottom hook reversed to inverted-L cap on top of raised lower ledge; old low upward-hook removed. Upper hook fully joined through8mm root into vertical stop and PCB-deck connector. Both70mm wide;4mm hook section;R0.8 long edges. Three M3 seats clear, continuous lower ledge and side ears unchanged. Valid closed solid; battery/PCB/base checks passed; exterior sampled margin="+minMargin+"mm. Threading/removal not validated.");
}catch(Exception e){System.IO.File.WriteAllText(root+"strap_shoulder_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Building wider solid upper connection and rounded raised strap stops at top and bottom.");
