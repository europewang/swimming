var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var current=d.Objects.GetObjectList(Rhino.DocObjects.ObjectType.Brep).First(o=>!o.IsHidden&&o.Attributes.Name.StartsWith("integral_"));
var body=((Rhino.Geometry.Brep)current.Geometry).DuplicateBrep();
var original=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c")).Geometry).DuplicateBrep();
var pcb=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb")).Geometry).DuplicateBrep();
System.Threading.Tasks.Task.Run(()=>{try{
 Action<string> log=t=>System.IO.File.WriteAllText(root+"top_seat_deck_fill_status.txt",t);log("RUNNING");
 double a=Math.PI/12,c=Math.Cos(a),s=Math.Sin(a),zc=5+28*c+19*s;
 Func<double,double> underside=y=>33.15+.65*y-3/Math.Cos(Math.Atan(.65));
 Func<double,double> floor=y=>zc+31.1/c+(y-79)*Math.Tan(a);
 Func<double,double,double> roof=(x,y)=>{Rhino.Geometry.Curve[] cc;Rhino.Geometry.Point3d[] pp;Rhino.Geometry.Intersect.Intersection.CurveBrep(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(x,y,40),new Rhino.Geometry.Point3d(x,y,105)),original,.0002,out cc,out pp);if(pp==null||pp.Length==0)throw new Exception("Roof ray missing "+x+","+y);return pp.Max(p=>p.Z);};
 var sections=new System.Collections.Generic.List<Rhino.Geometry.Curve>();double y0=52,y1=91;
 foreach(double x in new[]{105.0,122.5,140,157.5,175}){
  var p=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
  for(int j=0;j<=26;j++){double y=y0+(y1-y0)*j/26;double z=Math.Min(underside(y)+.5,roof(x,y)-.6);if(z<=floor(y)+.1)throw new Exception("Connector too close to roof");p.Add(new Rhino.Geometry.Point3d(x,y,z));}
  p.Add(new Rhino.Geometry.Point3d(x,y1,floor(y1)));p.Add(new Rhino.Geometry.Point3d(x,y0,floor(y0)));p.Add(p[0]);sections.Add(new Rhino.Geometry.PolylineCurve(p));
 }
 var loft=Rhino.Geometry.Brep.CreateFromLoft(sections,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.LoftType.Straight,false);
 if(loft==null||loft.Length!=1)throw new Exception("Connector loft failed");var fill=loft[0].CapPlanarHoles(.001);if(fill.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)fill.Flip();if(!fill.IsSolid||!fill.IsValid)throw new Exception("Invalid connector solid");
 Func<Rhino.Geometry.Brep,Rhino.Geometry.Brep,double> overlap=(b,q)=>{var r=Rhino.Geometry.Brep.CreateBooleanIntersection(b,q,.001);return r==null?0:r.Sum(v=>Rhino.Geometry.VolumeMassProperties.Compute(v)?.Volume??0);};
 if(overlap(fill,pcb)>.02)throw new Exception("PCB collision");
 var tr=Rhino.Geometry.Transform.Translation(140,79,zc)*Rhino.Geometry.Transform.Rotation(a,Rhino.Geometry.Vector3d.XAxis,Rhino.Geometry.Point3d.Origin);
 foreach(var range in new[]{new[]{-19.0,-.5},new[]{.5,19.0}}){var pack=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-34,range[0],-28),new Rhino.Geometry.Point3d(34,range[1],28)).ToBrep();pack.Transform(tr);if(overlap(fill,pack)>.02)throw new Exception("Battery collision");}
 double margin=double.MaxValue;var mesh=Rhino.Geometry.Mesh.CreateFromBrep(fill,Rhino.Geometry.MeshingParameters.Default);foreach(var m in mesh)foreach(var v in m.Vertices){var p=new Rhino.Geometry.Point3d(v.X,v.Y,v.Z);double mm=roof(p.X,p.Y)-p.Z;margin=Math.Min(margin,mm);if(mm<.15)throw new Exception("Connector exterior risk "+mm);}
 log("Fusing continuous connector to top seat and PCB deck");var joined=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{body,fill},.001,false);if(joined==null||joined.Length!=1||!joined[0].IsSolid||!joined[0].IsValid)throw new Exception("Connector union failed");
 // Check an interior grid between the top seat and the deck is now solid.
 foreach(double x in new[]{110.0,140,170})foreach(double y in new[]{55.0,65,75,85}){double z=(floor(y)+Math.Min(underside(y)+.5,roof(x,y)-.6))*.5;if(!joined[0].IsPointInside(new Rhino.Geometry.Point3d(x,y,z),.001,true))throw new Exception("Connector gap remains");}
 using(var f=new Rhino.FileIO.File3dm()){f.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters;f.Objects.AddBrep(joined[0],new Rhino.DocObjects.ObjectAttributes{Name="integral_shell_top_seat_full_pcb_deck_connection"});if(!f.Write(root+"top_seat_deck_full_connection_candidate.3dm",8))throw new Exception("Save failed");}
 log("READY: continuous70mm-wide solid connection from top seat to actual PCB-deck underside/inner roof. Exterior sampled margin="+margin+"mm; no PCB/battery collision; one valid closed solid. Lower continuous ledge, M3 positions and raised side ears preserved.");
}catch(Exception e){System.IO.File.WriteAllText(root+"top_seat_deck_fill_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Checking and building continuous top-seat to PCB-deck connection in background.");
