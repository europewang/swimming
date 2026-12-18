var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";var shell=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c")).Geometry).DuplicateBrep();var pcb=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb")).Geometry).DuplicateBrep();
System.Threading.Tasks.Task.Run(()=>{try{
 var lines=new System.Collections.Generic.List<string>();Action<string> log=s=>{lines.Add(s);System.IO.File.WriteAllLines(root+"stacked_battery_fit.txt",lines);};log("RUNNING two packs stacked along thickness: 68x56x38 total incl1mm separator. PCB unchanged above deck.");
 Func<Rhino.Geometry.Brep,Rhino.Geometry.Brep,double> overlap=(a,b)=>{var hit=Rhino.Geometry.Brep.CreateBooleanIntersection(a,b,.001);return hit==null?0:hit.Sum(p=>Rhino.Geometry.VolumeMassProperties.Compute(p)?.Volume??0);};
 double best=-1,bestAngle=0,bestY=0,bestZ=0;Rhino.Geometry.Brep[] bestPacks=null;
 foreach(double degree in new[]{10.0,15.0,20.0,25.0,30.0})foreach(double y in new[]{74.0,76.0,78.0}){
  double rad=degree*Math.PI/180,c=Math.Cos(rad),s=Math.Sin(rad),z=5+28*c+19*s;var transform=Rhino.Geometry.Transform.Translation(140,y,z)*Rhino.Geometry.Transform.Rotation(rad,Rhino.Geometry.Vector3d.XAxis,Rhino.Geometry.Point3d.Origin);
  var packs=new[]{new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-34,-19,-28),new Rhino.Geometry.Point3d(34,-.5,28)).ToBrep(),new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-34,.5,-28),new Rhino.Geometry.Point3d(34,19,28)).ToBrep()};foreach(var p in packs)p.Transform(transform);
  double collision=packs.Sum(p=>overlap(p,shell)+overlap(p,pcb));if(collision>.02){log("angle="+degree+" centerY="+y+" collision_mm3="+collision);continue;}
  double clearance=double.MaxValue;foreach(double x in new[]{-34.0,0,34.0})foreach(double v in new[]{-19.0,0,19.0})foreach(double w in new[]{-28.0,0,28.0}){var p=new Rhino.Geometry.Point3d(x,v,w);p.Transform(transform);clearance=Math.Min(clearance,Math.Min(p.DistanceTo(shell.ClosestPoint(p)),p.DistanceTo(pcb.ClosestPoint(p))));}
  log("CLEAR angle="+degree+" centerY="+y+" centerZ="+z+" sampled_clearance="+clearance);
  if(clearance>best){best=clearance;bestAngle=degree;bestY=y;bestZ=z;bestPacks=packs;}
 }
 if(bestPacks==null)throw new Exception("No stacked layout fits available shell/PCB");
 using(var file=new Rhino.FileIO.File3dm()){for(int i=0;i<2;i++)file.Objects.AddBrep(bestPacks[i],new Rhino.DocObjects.ObjectAttributes{Name="stacked_battery_"+(i+1)});file.Write(root+"stacked_tilted_battery_group_trial.3dm",8);}
 System.IO.File.WriteAllText(root+"stacked_battery_parameters.txt",bestAngle.ToString("R")+","+bestY.ToString("R")+","+bestZ.ToString("R"));
 log("READY best_angle="+bestAngle+" centerY="+bestY+" centerZ="+bestZ+" sampled_clearance="+best+"; packs span X106..174 between bracket footprints X83.5..196.5; latch and service path not yet checked");
}catch(Exception e){System.IO.File.AppendAllText(root+"stacked_battery_fit.txt","\nFAILED "+e);}});
Rhino.RhinoApp.WriteLine("Stacked tilted battery-group search started; original model and PCB unchanged.");
