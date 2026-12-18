var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");Rhino.Geometry.Brep candidate=null;
using(var f=Rhino.FileIO.File3dm.Read(root+"mathematical_ear_redesign_candidate.3dm"))foreach(var o in f.Objects)if(o.Geometry is Rhino.Geometry.Brep b){candidate=b.DuplicateBrep();break;}
if(candidate==null||!candidate.IsValid||!candidate.IsSolid)throw new Exception("Candidate not a valid closed solid");
var seen=new System.Collections.Generic.HashSet<int>{0};var queue=new System.Collections.Generic.Queue<int>();queue.Enqueue(0);while(queue.Count>0)foreach(int e in candidate.Faces[queue.Dequeue()].AdjacentEdges())foreach(int f in candidate.Edges[e].AdjacentFaces())if(seen.Add(f))queue.Enqueue(f);
if(seen.Count!=candidate.Faces.Count)throw new Exception("Disconnected printed part");
foreach(string name in new[]{"6a7b1ebe-401f-43d1-92f3-3be5f70767a1","8e84bbbb-2822-4d3e-beed-cd255db3462e","e8fd2136-89c7-4bbd-a568-e76778201043"}){
 var other=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse(name)).Geometry).DuplicateBrep();var overlap=Rhino.Geometry.Brep.CreateBooleanIntersection(new[]{candidate},new[]{other},.001);
 double volume=overlap==null?0:overlap.Sum(s=>Rhino.Geometry.VolumeMassProperties.Compute(s)?.Volume??0);if(volume>.02)throw new Exception("Pin/tube interference "+volume);
}
double previous=double.MaxValue;int samples=0;for(int i=0;i<=18;i++){
 double y=-40+2*i;Rhino.Geometry.Curve[] curves;Rhino.Geometry.Point3d[] points;Rhino.Geometry.Intersect.Intersection.CurveBrep(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(100,y,28),new Rhino.Geometry.Point3d(120,y,28)),candidate,.001,out curves,out points);
 var hits=points.Where(p=>p.X>100&&p.X<119.7).ToArray();if(hits.Length==0)throw new Exception("Missing ear section");double x=hits.Min(p=>p.X);if(x>previous+.04)throw new Exception("Ear outline has a reverse waist");previous=x;samples++;
}
if(!d.WriteFile(root+"before_mathematical_ear_redesign_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".3dm",new Rhino.FileIO.FileWriteOptions()))throw new Exception("Backup failed");
var undo=d.BeginUndoRecord("Continuous quintic ear and shell-root transition");try{if(!d.Objects.Replace(id,candidate))throw new Exception("Replacement failed");}finally{d.EndUndoRecord(undo);}
var ob=d.Objects.FindId(id);var mp=new Rhino.Geometry.MeshingParameters{MaximumEdgeLength=.7,MinimumEdgeLength=.005,Tolerance=.002,RefineGrid=true,JaggedSeams=false};ob.SetRenderMeshParameters(mp);ob.CreateMeshes(Rhino.Geometry.MeshType.Render,mp,false);
foreach(var f in ((Rhino.Geometry.Brep)ob.Geometry).Faces){var mesh=f.GetMesh(Rhino.Geometry.MeshType.Render);if(mesh==null)continue;mesh.VertexColors.CreateMonotoneMesh(f.PerFaceColor.IsEmpty?System.Drawing.Color.FromArgb(205,218,224):f.PerFaceColor);f.SetMesh(Rhino.Geometry.MeshType.Render,mesh);}
d.Views.Redraw();Rhino.RhinoApp.WriteLine("Installed: valid/solid/connected=True; pin/tube interference=0; monotone outer ear section samples="+samples);
