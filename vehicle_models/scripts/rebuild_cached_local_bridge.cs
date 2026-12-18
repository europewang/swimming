var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
System.Threading.Tasks.Task.Run(()=>{try{
Action<string> progress=s=>System.IO.File.WriteAllText(root+"local_bridge_status.txt",DateTime.Now.ToString("O")+" "+s);
var data=new System.Collections.Generic.Dictionary<string,System.Collections.Generic.List<Rhino.Geometry.Brep>>();
using(var file=Rhino.FileIO.File3dm.Read(root+"local_step_bridge_work.3dm"))foreach(var o in file.Objects)if(o.Geometry is Rhino.Geometry.Brep b){string key=o.Attributes.Name;if(!data.ContainsKey(key))data[key]=new System.Collections.Generic.List<Rhino.Geometry.Brep>();data[key].Add(b.DuplicateBrep());}
Func<double,double,double,double,double,double,Rhino.Geometry.Brep> box=(x0,y0,z0,x1,y1,z1)=>new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(x0,y0,z0),new Rhino.Geometry.Point3d(x1,y1,z1)).ToBrep();
progress("Building transition directly from cached boundary surfaces");
var volume=box(100,-43,43,180,8,48);
var cuts=data["leftCutter"].Concat(data["rightCutter"]).ToArray();
var bridge=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{volume},cuts,.001);if(bridge==null||bridge.Length==0)throw new Exception("Boundary surface trim failed");
var tube=new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(140,-23.5,42),Rhino.Geometry.Vector3d.ZAxis),20.31),7).ToBrep(true,true);
bridge=Rhino.Geometry.Brep.CreateBooleanDifference(bridge,new[]{tube,box(119.7,-44,42,160.3,-20,49)},.001);if(bridge==null||bridge.Length==0)throw new Exception("Tube clearance failed");
var inner=Rhino.Geometry.Brep.CreateBooleanIntersection(data["currentBand"],new[]{box(100,8,43,180,20,48)},.001);if(inner==null)throw new Exception("Preserved inner wall extraction failed");
progress("Assembling preserved geometry and local bridge");
var all=data["outside"].Concat(data["upper"]).Concat(inner).Concat(bridge).ToArray();
using(var f=new Rhino.FileIO.File3dm()){foreach(var p in all)f.Objects.AddBrep(p,new Rhino.DocObjects.ObjectAttributes());f.Write(root+"local_bridge_assembly_parts.3dm",8);}
var result=Rhino.Geometry.Brep.CreateBooleanUnion(all,.001,false);if(result==null||result.Length!=1)result=Rhino.Geometry.Brep.CreateBooleanUnion(all,.005,false);
if(result==null||result.Length!=1||!result[0].IsValid||!result[0].IsSolid)throw new Exception("Direct bridge assembly failed");
foreach(var f in result[0].Faces)if(f.PerFaceColor.IsEmpty)f.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(result[0],new Rhino.DocObjects.ObjectAttributes());file.Write(root+"local_step_bridge_candidate.3dm",8);}
progress("READY valid/solid=True faces="+result[0].Faces.Count);
}catch(Exception e){System.IO.File.WriteAllText(root+"local_bridge_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Direct local bridge reconstruction started in background; active document unchanged.");
