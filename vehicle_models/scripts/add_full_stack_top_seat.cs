var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var current=d.Objects.GetObjectList(Rhino.DocObjects.ObjectType.Brep).First(o=>!o.IsHidden&&o.Attributes.Name.StartsWith("integral_"));
var body=((Rhino.Geometry.Brep)current.Geometry).DuplicateBrep();
var original=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c")).Geometry).DuplicateBrep();
var pcb=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb")).Geometry).DuplicateBrep();
System.IO.File.WriteAllText(root+"battery_top_seat_target.txt",current.Id.ToString());
System.Threading.Tasks.Task.Run(()=>{try{
 Action<string> log=t=>System.IO.File.WriteAllText(root+"battery_full_top_status.txt",t);log("RUNNING");
 double a=Math.PI/12,c=Math.Cos(a),s=Math.Sin(a),zc=5+28*c+19*s;var tr=Rhino.Geometry.Transform.Translation(140,79,zc)*Rhino.Geometry.Transform.Rotation(a,Rhino.Geometry.Vector3d.XAxis,Rhino.Geometry.Point3d.Origin);
 Func<double,double,double,double,double,double,Rhino.Geometry.Brep> local=(x0,y0,z0,x1,y1,z1)=>{var b=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(x0,y0,z0),new Rhino.Geometry.Point3d(x1,y1,z1)).ToBrep();b.Transform(tr);return b;};
 var shelf=local(-35,-19.7,28.7,35,20.7,31.7);
 var back=local(-35,17,30.7,35,20.7,35.5);
 Func<Rhino.Geometry.Brep,Rhino.Geometry.Brep,double> overlap=(b,q)=>{var rr=Rhino.Geometry.Brep.CreateBooleanIntersection(b,q,.001);return rr==null?0:rr.Sum(r=>Rhino.Geometry.VolumeMassProperties.Compute(r)?.Volume??0);};
 var packs=new[]{local(-34,-19,-28,34,-.5,28),local(-34,.5,-28,34,19,28)};
 foreach(var add in new[]{shelf,back}){
  if(overlap(add,pcb)>.01)throw new Exception("PCB interference");foreach(var p in packs)if(overlap(add,p)>.01)throw new Exception("Battery interference");
 }
 // Verify the new roof remains beneath the original exterior roof silhouette.
 double minMargin=double.MaxValue;
 foreach(double x in new[]{-35.0,-17.5,0,17.5,35})foreach(double v in new[]{-19.7,-10,0,10,17,19,20.7}){
  var p=new Rhino.Geometry.Point3d(x,v,v>=17?35.5:31.7);p.Transform(tr);
  Rhino.Geometry.Curve[] cc;Rhino.Geometry.Point3d[] pp;Rhino.Geometry.Intersect.Intersection.CurveBrep(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(p.X,p.Y,0),new Rhino.Geometry.Point3d(p.X,p.Y,110)),original,.001,out cc,out pp);
  if(pp==null||pp.Length==0)throw new Exception("Exterior roof not located");double margin=pp.Max(q=>q.Z)-p.Z;minMargin=Math.Min(minMargin,margin);if(margin<.1)throw new Exception("Exterior protrusion risk margin="+margin);
 }
 log("Fusing full-width top seat to current shell");
 var fused=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{body,shelf,back},.001,false);if(fused==null||fused.Length!=1||!fused[0].IsValid||!fused[0].IsSolid)throw new Exception("Top seat union failed");
 // Midpoints above both cells must now be occupied by the common top seat.
 foreach(double v in new[]{-10.0,10.0}){var p=new Rhino.Geometry.Point3d(0,v,30);p.Transform(tr);if(!fused[0].IsPointInside(p,.001,true))throw new Exception("Missing top restraint");}
 using(var file=new Rhino.FileIO.File3dm()){file.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters;file.Objects.AddBrep(fused[0],new Rhino.DocObjects.ObjectAttributes{Name="integral_shell_full_stack_top_seat"});if(!file.Write(root+"battery_full_stack_top_seat_candidate.3dm",8))throw new Exception("Write failed");}
 log("READY: full-stack top seat70x40.4mm thickness3mm,0.7mm battery end gap; connected to front deck and rear inner shell. Existing continuous lower ledge unchanged. Valid closed solid, no battery/PCB collision; sampled roof exterior margin="+minMargin+"mm. Removal not validated.");
}catch(Exception e){System.IO.File.WriteAllText(root+"battery_full_top_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Building top seat over both stacked batteries; current model unchanged until checks pass.");
