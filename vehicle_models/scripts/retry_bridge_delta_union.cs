var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
System.Threading.Tasks.Task.Run(()=>{try{
Action<string> progress=s=>System.IO.File.WriteAllText(root+"local_bridge_status.txt",DateTime.Now.ToString("O")+" "+s);
var data=new System.Collections.Generic.Dictionary<string,System.Collections.Generic.List<Rhino.Geometry.Brep>>();
using(var file=Rhino.FileIO.File3dm.Read(root+"local_step_bridge_work.3dm"))foreach(var o in file.Objects)if(o.Geometry is Rhino.Geometry.Brep b){string key=o.Attributes.Name;if(!data.ContainsKey(key))data[key]=new System.Collections.Generic.List<Rhino.Geometry.Brep>();data[key].Add(b.DuplicateBrep());}
progress("Computing reference-only local material");
var delta=Rhino.Geometry.Brep.CreateBooleanDifference(data["referenceBand"],data["currentBand"],.001,false);if(delta==null)throw new Exception("Reference difference failed");
progress("Joining adjacent local pieces");var pieces=data["currentBand"].Concat(delta).ToArray();var mid=Rhino.Geometry.Brep.CreateBooleanUnion(pieces,.001,false);
if(mid==null||mid.Length==0)throw new Exception("Delta union failed");
var cutterZone=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(90,-19,42),new Rhino.Geometry.Point3d(190,8,49)).ToBrep();var cutters=Rhino.Geometry.Brep.CreateBooleanIntersection(data["leftCutter"].Concat(data["rightCutter"]),new[]{cutterZone},.001);
var trimmed=Rhino.Geometry.Brep.CreateBooleanDifference(mid,cutters,.001);if(trimmed==null||trimmed.Length==0)throw new Exception("Boundary shaping failed");
progress("Final local assembly");var result=Rhino.Geometry.Brep.CreateBooleanUnion(data["outside"].Concat(data["upper"]).Concat(trimmed),.001,false);
if(result==null||result.Length!=1||!result[0].IsValid||!result[0].IsSolid)throw new Exception("Delta assembly failed");
foreach(var face in result[0].Faces)if(face.PerFaceColor.IsEmpty)face.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(result[0],new Rhino.DocObjects.ObjectAttributes());file.Write(root+"local_step_delta_candidate.3dm",8);}
progress("READY_DELTA valid/solid=True faces="+result[0].Faces.Count);
}catch(Exception e){System.IO.File.WriteAllText(root+"local_bridge_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Cached local difference candidate started; active document unchanged.");
