var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";var obstacles=new[]{"57641f81-45b7-4aad-870f-ecdf6838379c","d0856b13-a1ea-455a-8d2d-4870a61cbacb"}.Select(s=>((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse(s)).Geometry).DuplicateBrep()).ToArray();
System.Threading.Tasks.Task.Run(()=>{try{
 Action<string> progress=s=>System.IO.File.WriteAllText(root+"battery_clip_trial_status.txt",s);progress("RUNNING upright battery and removable clip trial");
 Func<double,double,double,double,double,double,Rhino.Geometry.Brep> box=(x0,y0,z0,x1,y1,z1)=>new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(x0,y0,z0),new Rhino.Geometry.Point3d(x1,y1,z1)).ToBrep();
 var output=new System.Collections.Generic.List<Tuple<string,Rhino.Geometry.Brep>>();int pathChecks=0;
 foreach(double x in new[]{64.0,142.0}){
  var battery=box(x+3,65,8.3,x+71,83.5,64.3);var parts=new System.Collections.Generic.List<Rhino.Geometry.Brep>{box(x,80,5.3,x+74,96,7.3),box(x,83.5,7.2,x+74,85,10),box(x,84.7,7.2,x+3,88,65),box(x+71,84.7,7.2,x+74,88,65),box(x,84.7,64.5,x+74,88,67.5),box(x+30,64,64.8,x+44,85,66.5),box(x+30,63.5,63.8,x+44,65,66.5)};
  foreach(double xx in new[]{x,x+68})foreach(double z in new[]{10.0,55.0})parts.Add(box(xx,84.7,z,xx+6,88,z+10));
  var joined=Rhino.Geometry.Brep.CreateBooleanUnion(parts,.001,false);if(joined==null||joined.Length!=1)throw new Exception("Trial clip-frame union failed");var holder=joined[0];
  var slots=new System.Collections.Generic.List<Rhino.Geometry.Brep>();foreach(double xx in new[]{x+1.5,x+69.5})foreach(double z in new[]{11.5,56.5})slots.Add(box(xx,84,z,xx+3,89,z+7));
  var opened=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{holder},slots,.001,false);if(opened==null||opened.Length!=1||!opened[0].IsValid||!opened[0].IsSolid)throw new Exception("Four strap-ear slots failed");holder=opened[0];
  var seated=Rhino.Geometry.Brep.CreateBooleanIntersection(battery,holder,.001);if(seated!=null&&seated.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0)>.02)throw new Exception("Battery intersects retaining clip in seated position");
  var fixedHolder=Rhino.Geometry.Brep.CreateBooleanDifference(holder,box(x+29,63,63.7,x+45,85.1,67),.001);if(fixedHolder==null)throw new Exception("Released latch service model failed");
  Func<Rhino.Geometry.Brep,bool> blocked=shape=>{foreach(var obstacle in obstacles){var overlap=Rhino.Geometry.Brep.CreateBooleanIntersection(shape,obstacle,.001);if(overlap!=null&&overlap.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0)>.02)return true;}return false;};
  if(blocked(battery))throw new Exception("Battery pack does not fit upright trial");
  // Service assumption: base and motor brackets removed; upper latch manually released.
  for(int stage=0;stage<3;stage++)for(int i=0;i<=8;i++){
   double t=i/8.0,dy=stage==0?0:stage==1?-4.5*t:-4.5,dz=stage==0?2*t:stage==1?2:2-70*t;var moving=battery.DuplicateBrep();moving.Transform(Rhino.Geometry.Transform.Translation(0,dy,dz));if(blocked(moving))throw new Exception("Service path blocked at stage "+stage+" step "+i);foreach(var fixedPart in fixedHolder){var hit=Rhino.Geometry.Brep.CreateBooleanIntersection(moving,fixedPart,.001);if(hit!=null&&hit.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0)>.02)throw new Exception("Service path collides with fixed cradle");}pathChecks++;
  }
  // Open-side removal must clear the supporting floor after the inward shift.
  var shifted=battery.DuplicateBrep();shifted.Transform(Rhino.Geometry.Transform.Translation(0,-4.5,2));var fixedFloor=parts[0];var floorHit=Rhino.Geometry.Brep.CreateBooleanIntersection(shifted,fixedFloor,.001);if(floorHit!=null&&floorHit.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0)>.02)throw new Exception("Battery cannot clear lower cradle");
  output.Add(Tuple.Create("battery_"+x,battery));output.Add(Tuple.Create("holder_"+x,holder));
 }
 using(var file=new Rhino.FileIO.File3dm()){foreach(var item in output)file.Objects.AddBrep(item.Item2,new Rhino.DocObjects.ObjectAttributes{Name=item.Item1});file.Write(root+"battery_clip_service_trial.3dm",8);}
 progress("READY two max-size68x18.5x56 batteries; two trial holders; 8 strap slots7x3mm; service samples="+pathChecks+" clear of shell/PCB; base and motor brackets removed for service; latch flexure and actual motors not validated");
}catch(Exception e){System.IO.File.WriteAllText(root+"battery_clip_trial_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Battery clip and service-path trial started; original model unchanged.");
