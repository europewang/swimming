var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var shellObject=d.Objects.GetObjectList(Rhino.DocObjects.ObjectType.Brep).First(o=>!o.IsHidden&&o.Attributes.Name.StartsWith("integral_"));
var tubeObject=d.Objects.GetObjectList(Rhino.DocObjects.ObjectType.Brep).First(o=>!o.IsHidden&&o.Attributes.Name.StartsWith("钢管"));
var shell=((Rhino.Geometry.Brep)shellObject.Geometry).DuplicateBrep();var tube=((Rhino.Geometry.Brep)tubeObject.Geometry).DuplicateBrep();
Rhino.Geometry.Brep reference=null;using(var file=Rhino.FileIO.File3dm.Read(root+"before_internal_hanger_access_20261101_110343.3dm")){foreach(var obj in file.Objects)if(obj.Id==Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c")){reference=((Rhino.Geometry.Brep)obj.Geometry).DuplicateBrep();break;}}if(reference==null)throw new Exception("Local uncut shell reference missing");
System.Threading.Tasks.Task.Run(()=>{try{
 Action<string> log=t=>System.IO.File.WriteAllText(root+"usb_a_resize_status.txt",t);log("RUNNING restoring only original opening regions");
 Func<double,double,double,double,double,double,double,Rhino.Geometry.Brep> cutter=(x0,x1,z0,z1,y0,y1,r)=>{var plane=new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0,y0,0),Rhino.Geometry.Vector3d.XAxis,Rhino.Geometry.Vector3d.ZAxis);var wire=Rhino.Geometry.Curve.CreateFilletCornersCurve(new Rhino.Geometry.Rectangle3d(plane,new Rhino.Geometry.Interval(x0,x1),new Rhino.Geometry.Interval(z0,z1)).ToNurbsCurve(),r,.0001,.001);if(wire==null)throw new Exception("Port outline failed");var b=Rhino.Geometry.Surface.CreateExtrusion(wire,new Rhino.Geometry.Vector3d(0,y1-y0,0)).ToBrep().CapPlanarHoles(.0001);if(b.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)b.Flip();return b;};
 var recess=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(116.8,-.6,7.295),new Rhino.Geometry.Point3d(163.2,80,46.2)).ToBrep();
 var blank=Rhino.Geometry.Brep.CreateBooleanDifference(reference,recess,.001);if(blank==null||blank.Length!=1)throw new Exception("Reference recess failed");
 var repairWindow=cutter(133.3,146.7,22.3,31.7,-12,20,1.5);
 var patch=Rhino.Geometry.Brep.CreateBooleanIntersection(blank[0],repairWindow,.001);if(patch==null||patch.Length==0)throw new Exception("Shell local patch empty");
 var all=new System.Collections.Generic.List<Rhino.Geometry.Brep>{shell};all.AddRange(patch);var closedShell=Rhino.Geometry.Brep.CreateBooleanUnion(all,.001,false);if(closedShell==null||closedShell.Length!=1)throw new Exception("Shell port fill union failed");
 // Restore the original 1mm cylindrical wall in this narrow height band only.
 var planeZ=new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(140,-23.5,22),Rhino.Geometry.Vector3d.ZAxis);
 var outer=new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(planeZ,20),10).ToBrep(true,true);var inner=new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(planeZ,19),10).ToBrep(true,true);
 var rings=Rhino.Geometry.Brep.CreateBooleanDifference(outer,inner,.001);if(rings==null||rings.Length!=1)throw new Exception("Tube local wall band failed");var closedTube=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{tube,rings[0]},.001,false);if(closedTube==null||closedTube.Length!=1)throw new Exception("Tube port fill union failed");
 var opening=cutter(133.2,146.8,23.8,30.2,-12,20,.35);
 var newShell=Rhino.Geometry.Brep.CreateBooleanDifference(closedShell[0],opening,.001);var newTube=Rhino.Geometry.Brep.CreateBooleanDifference(closedTube[0],opening,.001);
 if(newShell==null||newShell.Length!=1||newTube==null||newTube.Length!=1)throw new Exception("Aligned USB-A opening cut failed");
 foreach(var b in new[]{newShell[0],newTube[0]})if(!b.IsValid||!b.IsSolid)throw new Exception("Invalid final solid");
 // Probe both components along the same insertion axis to detect residual obstructions.
 foreach(double x in new[]{133.7,140,146.3})foreach(double z in new[]{24.2,27,29.8})foreach(var b in new[]{newShell[0],newTube[0]}){Rhino.Geometry.Curve[] cc;Rhino.Geometry.Point3d[] pp;Rhino.Geometry.Intersect.Intersection.CurveBrep(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(x,-10,z),new Rhino.Geometry.Point3d(x,18,z)),b,.001,out cc,out pp);if(pp.Length>0)throw new Exception("Port path blocked x="+x+" z="+z);}
 // Old top/bottom bands must be restored, not merely hidden or painted over.
 foreach(double z in new[]{23.4,30.6}){if(!newTube[0].IsPointInside(new Rhino.Geometry.Point3d(140,-4,z),.001,true))throw new Exception("Tube band not filled");}
 using(var file=new Rhino.FileIO.File3dm()){file.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters;file.Objects.AddBrep(newShell[0],new Rhino.DocObjects.ObjectAttributes{Name="integral_shell_USB_A_aligned_13.6x6.4"});file.Objects.AddBrep(newTube[0],new Rhino.DocObjects.ObjectAttributes{Name="steel_tube_USB_A_aligned_13.6x6.4"});if(!file.Write(root+"usb_a_shell_tube_aligned_candidate.3dm",8))throw new Exception("Save failed");}
 log("READY: shell and tube have aligned13.6x6.4mm R0.35 ports centeredX140/Z27; original tall openings locally filled, tube cylindrical skin restored. Both valid closed solids; insertion-axis grid clear; tube upper/lower bands solid. USB-A generic bare-metal face allowance only; actual connector, retention/seal not validated.");
}catch(Exception e){System.IO.File.WriteAllText(root+"usb_a_resize_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Building locally restored shell/tube walls and aligned USB-A ports; live objects unchanged pending validation.");
