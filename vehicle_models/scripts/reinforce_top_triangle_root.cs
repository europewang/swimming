var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var current=d.Objects.GetObjectList(Rhino.DocObjects.ObjectType.Brep).First(o=>!o.IsHidden&&o.Attributes.Name.StartsWith("integral_"));
var body=((Rhino.Geometry.Brep)current.Geometry).DuplicateBrep();
var original=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c")).Geometry).DuplicateBrep();
var pcb=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb")).Geometry).DuplicateBrep();
System.Threading.Tasks.Task.Run(()=>{try{
 Action<string> log=t=>System.IO.File.WriteAllText(root+"triangle_root_status.txt",t);log("RUNNING");
 double a=Math.PI/12,c=Math.Cos(a),s=Math.Sin(a),zc=5+28*c+19*s;
 Func<double,double> underside=y=>33.15+.65*y-3/Math.Cos(Math.Atan(.65));
 Func<double,double,double> roof=(x,y)=>{Rhino.Geometry.Curve[] cc;Rhino.Geometry.Point3d[] pp;Rhino.Geometry.Intersect.Intersection.CurveBrep(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(x,y,40),new Rhino.Geometry.Point3d(x,y,110)),original,.0002,out cc,out pp);if(pp==null||pp.Length==0)throw new Exception("Roof not located");return pp.Max(p=>p.Z);};
 var sections=new System.Collections.Generic.List<Rhino.Geometry.Curve>();
 Func<double,double> smooth=t=>t*t*(3-2*t);
 for(int j=0;j<=26;j++){
  double t=j/26.0,y=52+39*t,k=smooth(t),half=39+6*k,w=30.9-2.2*k;
  double bottom=zc+w/c+(y-79)*Math.Tan(a);var points=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
  for(int i=0;i<=6;i++){double x=140-half+2*half*i/6;double top=Math.Min(underside(y)+.5,roof(x,y)-.6);if(top-bottom<.5)throw new Exception("Root material too thin");points.Add(new Rhino.Geometry.Point3d(x,y,top));}
  points.Add(new Rhino.Geometry.Point3d(140+half,y,bottom));points.Add(new Rhino.Geometry.Point3d(140-half,y,bottom));points.Add(points[0]);sections.Add(new Rhino.Geometry.PolylineCurve(points));
 }
 var loft=Rhino.Geometry.Brep.CreateFromLoft(sections,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.LoftType.Straight,false);if(loft==null||loft.Length!=1)throw new Exception("Wedge loft failed");var wedge=loft[0].CapPlanarHoles(.001);if(wedge.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)wedge.Flip();if(!wedge.IsValid||!wedge.IsSolid)throw new Exception("Invalid wedge");
 Func<Rhino.Geometry.Brep,Rhino.Geometry.Brep,double> overlap=(b,q)=>{var r=Rhino.Geometry.Brep.CreateBooleanIntersection(b,q,.001);return r==null?0:r.Sum(p=>Rhino.Geometry.VolumeMassProperties.Compute(p)?.Volume??0);};
 if(overlap(wedge,pcb)>.02)throw new Exception("PCB interference");
 var pose=Rhino.Geometry.Transform.Translation(140,79,zc)*Rhino.Geometry.Transform.Rotation(a,Rhino.Geometry.Vector3d.XAxis,Rhino.Geometry.Point3d.Origin);
 foreach(var range in new[]{new[]{-19.0,-.5},new[]{.5,19.0}}){var p=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-34,range[0],-28),new Rhino.Geometry.Point3d(34,range[1],28)).ToBrep();p.Transform(pose);if(overlap(wedge,p)>.02)throw new Exception("Battery interference");}
 double margin=double.MaxValue;foreach(var mesh in Rhino.Geometry.Mesh.CreateFromBrep(wedge,Rhino.Geometry.MeshingParameters.Default))foreach(var p in mesh.Vertices){double m=roof(p.X,p.Y)-p.Z;margin=Math.Min(margin,m);if(m<.15)throw new Exception("Exterior protrusion risk");}
 log("Fusing flared thick-root wedge into current shell");var joined=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{body,wedge},.001,false);if(joined==null||joined.Length!=1||!joined[0].IsValid||!joined[0].IsSolid)throw new Exception("Wedge union failed");
 int addedSamples=0;foreach(double x in new[]{97.0,103,140,177,183})foreach(double y in new[]{70.0,80,88}){double t=(y-52)/39,k=smooth(t),w=30.9-2.2*k;double z=zc+(w+.3)/c+(y-79)*Math.Tan(a);var p=new Rhino.Geometry.Point3d(x,y,z);if(joined[0].IsPointInside(p,.001,true)&&!body.IsPointInside(p,.001,true))addedSamples++;}if(addedSamples==0)throw new Exception("No effective reinforcement detected");
 using(var file=new Rhino.FileIO.File3dm()){file.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters;file.Objects.AddBrep(joined[0],new Rhino.DocObjects.ObjectAttributes{Name="integral_shell_flared_triangular_root_reinforcement"});if(!file.Write(root+"triangle_root_reinforced_candidate.3dm",8))throw new Exception("Save failed");}
 log("READY: root width90mm tapered to78mm inward; root underside extended2.2mm toward battery, maintaining minimum local end gap0.7mm. One closed valid solid, no battery/PCB interference; sampled exterior margin="+margin+"mm; effective added-material samples="+addedSamples+". Existing hooks, nuts, raised ears preserved. Structural strength and extraction not validated.");
}catch(Exception e){System.IO.File.WriteAllText(root+"triangle_root_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Building flared triangular support with thicker wider shell root; current document unchanged pending checks.");
