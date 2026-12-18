var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");var shell=((Rhino.Geometry.Brep)d.Objects.FindId(id).Geometry).DuplicateBrep();var pcb=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb")).Geometry).DuplicateBrep();var tube=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("6a7b1ebe-401f-43d1-92f3-3be5f70767a1")).Geometry).DuplicateBrep();var attributes=d.Objects.FindId(id).Attributes.Duplicate();
System.Threading.Tasks.Task.Run(()=>{try{
 Action<string> progress=s=>System.IO.File.WriteAllText(root+"deck_gussets_status.txt",s);progress("RUNNING high- and low-end triangular reinforcement");
 Func<double,double,double,double,double,double,Rhino.Geometry.Brep> triangle=(y0,z0,y1,z1,y2,z2)=>{
  var a=new Rhino.Geometry.Point3d(138.5,y0,z0);var b=new Rhino.Geometry.Point3d(138.5,y1,z1);var c=new Rhino.Geometry.Point3d(138.5,y2,z2);var outline=new Rhino.Geometry.PolylineCurve(new[]{a,b,c,a});var solid=Rhino.Geometry.Surface.CreateExtrusion(outline,new Rhino.Geometry.Vector3d(3,0,0)).ToBrep().CapPlanarHoles(.001);if(solid.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)solid.Flip();return solid;
 };
 var low=triangle(-2,31.6,-2,41.8,13,41.3);
 var high=triangle(71,79.0,71,88.2,80,84.85);
 var united=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{shell,low,high},.001,false);
 if(united==null||united.Length!=1){var a=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{shell,low},.005,false);if(a!=null&&a.Length==1)united=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{a[0],high},.005,false);}
 if(united==null||united.Length!=1||!united[0].IsValid||!united[0].IsSolid)throw new Exception("Triangular gussets could not fuse into shell");var result=united[0];
 foreach(var other in new[]{pcb,tube}){var overlap=Rhino.Geometry.Brep.CreateBooleanIntersection(result,other,.001);double volume=overlap==null?0:overlap.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0);if(volume>.02)throw new Exception("Gusset interferes with PCB or tube "+volume);}
 foreach(double y in new[]{-5.0,-1.0,5.0,10.0})foreach(double z in new[]{23.5,27.0,30.5})if(result.IsPointInside(new Rhino.Geometry.Point3d(140,y,z),.001,true))throw new Exception("Cable port obstructed");
 var seen=new System.Collections.Generic.HashSet<int>{0};var q=new System.Collections.Generic.Queue<int>();q.Enqueue(0);while(q.Count>0)foreach(int e in result.Faces[q.Dequeue()].AdjacentEdges())foreach(int f in result.Edges[e].AdjacentFaces())if(seen.Add(f))q.Enqueue(f);if(seen.Count!=result.Faces.Count)throw new Exception("Gusset disconnected");
 foreach(var f in result.Faces)if(f.PerFaceColor.IsEmpty)f.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
 using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(result,attributes);file.Write(root+"inclined_deck_gussets_candidate.3dm",8);}
 progress("READY two triangular gussets, thickness3mm; valid/solid/connected; PCB/tube interference0; cable port clear");
}catch(Exception e){System.IO.File.WriteAllText(root+"deck_gussets_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Two triangular gusset candidate started in background; active model unchanged.");
