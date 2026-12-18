var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var shell=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c")).Geometry).DuplicateBrep();
var pcb=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb")).Geometry).DuplicateBrep();
var basePlate=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d")).Geometry).DuplicateBrep();
System.Threading.Tasks.Task.Run(()=>{try{
 Action<string> log=t=>System.IO.File.WriteAllText(root+"battery_stops_status.txt",t);log("RUNNING");
 Func<double,double,double,double,double,double,Rhino.Geometry.Brep> box=(a,b,c,e,f,g)=>new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(a,b,c),new Rhino.Geometry.Point3d(e,f,g)).ToBrep();
 double theta=Math.PI/12,cs=Math.Cos(theta),sn=Math.Sin(theta),zc=5+28*cs+19*sn;
 var pose=Rhino.Geometry.Transform.Translation(140,79,zc)*Rhino.Geometry.Transform.Rotation(theta,Rhino.Geometry.Vector3d.XAxis,Rhino.Geometry.Point3d.Origin);
 Func<double,double,double,double,double,double,Rhino.Geometry.Brep> local=(a,b,c,e,f,g)=>{var p=box(a,b,c,e,f,g);p.Transform(pose);return p;};
 Func<Rhino.Geometry.Brep,Rhino.Geometry.Brep,double> overlap=(a,b)=>{var hits=Rhino.Geometry.Brep.CreateBooleanIntersection(a,b,.001);return hits==null?0:hits.Sum(h=>Rhino.Geometry.VolumeMassProperties.Compute(h)?.Volume??0);};
 var packs=new[]{local(-34,-19,-28,34,-.5,28),local(-34,.5,-28,34,19,28)};
 Func<double,double> seat=y=>zc-28.5/cs+(y-79)*Math.Tan(theta);
 var p0=new Rhino.Geometry.Point3d(100,58,2.5);
 var wire=new Rhino.Geometry.PolylineCurve(new[]{p0,new Rhino.Geometry.Point3d(100,105,2.5),new Rhino.Geometry.Point3d(100,105,seat(105)),new Rhino.Geometry.Point3d(100,67,seat(67)),new Rhino.Geometry.Point3d(100,58,seat(67)),p0});
 var tray=Rhino.Geometry.Surface.CreateExtrusion(wire,new Rhino.Geometry.Vector3d(80,0,0)).ToBrep().CapPlanarHoles(.001);if(tray.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)tray.Flip();
 var lip=local(-46,-29.7,-32,46,-19.7,-14);
 var cropped=Rhino.Geometry.Brep.CreateBooleanIntersection(lip,box(90,40,2.5,190,120,100),.001);if(cropped==null||cropped.Length!=1)throw new Exception("Bottom lip crop failed");
 var joined=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{tray,cropped[0],box(90,50,2.5,190,65,7.5)},.001);if(joined==null||joined.Length!=1)throw new Exception("Bottom lip tray union failed");tray=joined[0];
 foreach(double x in new[]{100.0,120,140,160,180}){var rr=Rhino.Geometry.Brep.CreateBooleanDifference(tray,box(x-4,97,0,x+4,106,25),.001);if(rr==null||rr.Length!=1)throw new Exception("Nut access cut failed");tray=rr[0];}
 foreach(double x in new[]{100.0,140.0,180.0}){
  var pts=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();double r=5.8/Math.Sqrt(3);for(int k=0;k<=6;k++){double a=Math.PI*k/3;pts.Add(new Rhino.Geometry.Point3d(x+r*Math.Cos(a),59.5+r*Math.Sin(a),4.8));}
  var hex=Rhino.Geometry.Surface.CreateExtrusion(new Rhino.Geometry.PolylineCurve(pts),new Rhino.Geometry.Vector3d(0,0,40)).ToBrep().CapPlanarHoles(.001);if(hex.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)hex.Flip();
  var bore=new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(x,59.5,-1),Rhino.Geometry.Vector3d.ZAxis),1.6),45).ToBrep(true,true);
  int ci=0;foreach(var cut in new[]{hex,bore}){var rr=Rhino.Geometry.Brep.CreateBooleanDifference(tray,cut,.001);if(rr==null||rr.Length!=1)throw new Exception("Front M3 pocket/bore failed at x="+x+" cut="+ci);tray=rr[0];ci++;}
  var bc=Rhino.Geometry.Brep.CreateBooleanDifference(basePlate,bore,.001);if(bc==null||bc.Length!=1)throw new Exception("Matching base bore failed");basePlate=bc[0];
 }
 var items=new System.Collections.Generic.List<Tuple<string,Rhino.Geometry.Brep>>{Tuple.Create("battery_front",packs[0]),Tuple.Create("battery_back",packs[1]),Tuple.Create("load_tray_raised_bottom_stop",tray)};
 // A low lip above the pack connects upward to the underside of the PCB deck.
 var top=local(-35,-19.7,28.7,35,-13.7,31.7);
 var upperWrap=local(-35,-25.7,20,35,-19.6,31.7);
 Func<double,double> underside=y=>33.15+.65*y-3/Math.Cos(Math.Atan(.65));
 var bb=top.GetBoundingBox(true);bb.Union(upperWrap.GetBoundingBox(true));double y0=bb.Min.Y-.2,y1=bb.Max.Y+.2;
 var t0=new Rhino.Geometry.Point3d(105,y0,bb.Min.Z+.1);
 var tw=new Rhino.Geometry.PolylineCurve(new[]{t0,new Rhino.Geometry.Point3d(105,y1,bb.Min.Z+.1),new Rhino.Geometry.Point3d(105,y1,underside(y1)+.6),new Rhino.Geometry.Point3d(105,y0,underside(y0)+.6),t0});
 var anchor=Rhino.Geometry.Surface.CreateExtrusion(tw,new Rhino.Geometry.Vector3d(70,0,0)).ToBrep().CapPlanarHoles(.001);if(anchor.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)anchor.Flip();
 var ac=Rhino.Geometry.Brep.CreateBooleanDifference(anchor,local(-40,-19.7,-40,40,30,28.7),.001);if(ac==null||ac.Length!=1)throw new Exception("Upper stop clearance trim failed");
 var uc=Rhino.Geometry.Brep.CreateBooleanDifference(upperWrap,local(-40,-19.7,-40,40,30,28.7),.001);if(uc==null||uc.Length!=1)throw new Exception("Upper wrap clearance failed");
 var fullSeat=local(-35,-19.7,28.7,35,20.7,31.7);var rearSeatRoot=local(-35,17,30.7,35,20.7,35.5);
 var tu=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{top,ac[0],uc[0],fullSeat,rearSeatRoot},.001);if(tu==null||tu.Length!=1)throw new Exception("Upper stop union failed");items.Add(Tuple.Create("upper_wrapped_stop_at_pcb_deck",tu[0]));
 foreach(double x in new[]{101.0,179.0})foreach(double z in new[]{32.0,56.0}){
  Func<double,double,double[]> hits=(xx,zz)=>{Rhino.Geometry.Curve[] cc;Rhino.Geometry.Point3d[] pp;Rhino.Geometry.Intersect.Intersection.CurveBrep(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(xx,65,zz),new Rhino.Geometry.Point3d(xx,120,zz)),shell,.0002,out cc,out pp);if(pp==null||pp.Length<2)throw new Exception("Wall anchor not found");return pp.Select(p=>p.Y).OrderBy(v=>v).ToArray();};
  double inside=hits(x,z).First(),end=double.MaxValue;foreach(double xx in new[]{x-3,x+3})foreach(double zz in new[]{z-6,z+6})end=Math.Min(end,hits(xx,zz).Last()-.7);
  if(end<inside+.1)throw new Exception("Wall overlap insufficient");
  var ear=box(x-3,inside-16,z-6,x+3,end,z+6);var hole=box(x-4,inside-13,z-1.75,x+4,inside-4,z+1.75);
  var cut=Rhino.Geometry.Brep.CreateBooleanDifference(ear,hole,.001);if(cut==null||cut.Length!=1)throw new Exception("Side slot failed");items.Add(Tuple.Create("wide_side_tie_ear_"+x+"_"+z,cut[0]));
 }
 log("Checking valid solids and battery/PCB clearance");
 foreach(var item in items.Skip(2)){
  if(!item.Item2.IsValid||!item.Item2.IsSolid)throw new Exception("Invalid "+item.Item1);
  double pv=overlap(item.Item2,pcb);if(pv>.02)throw new Exception("PCB collision "+item.Item1+" volume="+pv);
  foreach(var pack in packs){double v=overlap(item.Item2,pack);if(v>.02)throw new Exception("Battery collision "+item.Item1+" volume="+v);}
 }
 if(!basePlate.IsValid||!basePlate.IsSolid)throw new Exception("Invalid modified base");
 log("Fusing shell, PCB-deck upper stop, continuous solid lower tray and four side ears");
 var unionInput=new System.Collections.Generic.List<Rhino.Geometry.Brep>{shell};unionInput.AddRange(items.Skip(2).Select(i=>i.Item2));
 var integral=Rhino.Geometry.Brep.CreateBooleanUnion(unionInput,.001,false);
 if(integral==null||integral.Length!=1||!integral[0].IsValid||!integral[0].IsSolid)throw new Exception("Whole-shell union did not produce one valid closed solid; original document unchanged");
 items.RemoveRange(2,items.Count-2);items.Add(Tuple.Create("integral_shell_battery_stops_tray_four_ears",integral[0]));
 items.Add(Tuple.Create("base_with_two_battery_tray_M3_mount_holes",basePlate));
 using(var f=new Rhino.FileIO.File3dm()){f.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters;foreach(var item in items)f.Objects.AddBrep(item.Item2,new Rhino.DocObjects.ObjectAttributes{Name=item.Item1});if(!f.Write(root+"battery_ears_raised12_candidate.3dm",8))throw new Exception("Write failed");}
 log("READY: lower side ear pair raised12mm, upper pair raised6mm, centersZ32/56; height12mm thickness6mm slots9x3.5mm. Full top seat and continuous lower ledge retained; three M3 nut seats/base holes retained. One valid closed solid; no battery/PCB interference. Removal not validated.");
}catch(Exception e){System.IO.File.WriteAllText(root+"battery_stops_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Building raised upper/lower stops and four widened side tie ears in background.");
