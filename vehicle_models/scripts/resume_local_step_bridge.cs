var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
System.Threading.Tasks.Task.Run(()=>{try{
Action<string> progress=s=>System.IO.File.WriteAllText(root+"local_bridge_status.txt",DateTime.Now.ToString("O")+" "+s);
var data=new System.Collections.Generic.Dictionary<string,System.Collections.Generic.List<Rhino.Geometry.Brep>>();
using(var file=Rhino.FileIO.File3dm.Read(root+"local_step_bridge_work.3dm"))foreach(var o in file.Objects)if(o.Geometry is Rhino.Geometry.Brep b){string key=o.Attributes.Name;if(!data.ContainsKey(key))data[key]=new System.Collections.Generic.List<Rhino.Geometry.Brep>();data[key].Add(b.DuplicateBrep());}
progress("Resolving coincident bridge faces");
foreach(var b in data["referenceBand"])b.Transform(Rhino.Geometry.Transform.Translation(.002,.003,.004));
var source=data["currentBand"].Concat(data["referenceBand"]).ToArray();
var mid=Rhino.Geometry.Brep.CreateBooleanUnion(source,.0001,false);
if(mid==null||mid.Length==0)throw new Exception("Perturbed local union failed");
var box=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(100,-50,43),new Rhino.Geometry.Point3d(180,20,48)).ToBrep();
mid=Rhino.Geometry.Brep.CreateBooleanIntersection(mid,new[]{box},.001);
progress("Trimming bridge outer sides");
var trimmed=Rhino.Geometry.Brep.CreateBooleanDifference(mid,data["leftCutter"].Concat(data["rightCutter"]),.001);
if(trimmed==null||trimmed.Length==0)throw new Exception("Local side trimming failed");
progress("Joining preserved current parts and reference interface");
var all=data["outside"].Concat(data["upper"]).Concat(trimmed).ToArray();
var result=Rhino.Geometry.Brep.CreateBooleanUnion(all,.001,false);
if(result==null||result.Length!=1)result=Rhino.Geometry.Brep.CreateBooleanUnion(all,.005,false);
if(result==null||result.Length!=1||!result[0].IsValid||!result[0].IsSolid)throw new Exception("Local assembly failed");
foreach(var f in result[0].Faces)if(f.PerFaceColor.IsEmpty)f.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(result[0],new Rhino.DocObjects.ObjectAttributes());file.Write(root+"local_step_bridge_candidate.3dm",8);}
progress("READY valid/solid=True faces="+result[0].Faces.Count);
}catch(Exception e){System.IO.File.WriteAllText(root+"local_bridge_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Resuming cached local candidate in background; active document unchanged.");
