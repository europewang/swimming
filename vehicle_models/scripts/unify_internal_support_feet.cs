var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");var source=((Rhino.Geometry.Brep)d.Objects.FindId(id).Geometry).DuplicateBrep();var attributes=d.Objects.FindId(id).Attributes.Duplicate();
System.Threading.Tasks.Task.Run(()=>{try{
 Action<string> progress=s=>System.IO.File.WriteAllText(root+"support_feet_status.txt",s);progress("RUNNING uniform mirrored support feet");
 var left=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(106.75,2.8,2.1),new Rhino.Geometry.Point3d(116.75,12.8,50.1)).ToBrep();
 var right=left.DuplicateBrep();right.Transform(Rhino.Geometry.Transform.Mirror(new Rhino.Geometry.Point3d(140,0,0),Rhino.Geometry.Vector3d.XAxis));if(right.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)right.Flip();
 var union=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{source,left,right},.001,false);
 if(union==null||union.Length!=1)union=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{left,right,source},.005,false);
 if(union==null||union.Length!=1){var first=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{source,left},.01,false);if(first!=null&&first.Length==1)union=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{first[0],right},.01,false);}
 if(union==null||union.Length!=1){source.Faces.ShrinkFaces();union=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{source,left,right},.02,false);}
 if(union==null||union.Length!=1){var cut=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{source},new[]{left,right},.001,false);if(cut!=null&&cut.Length>0)union=Rhino.Geometry.Brep.CreateBooleanUnion(cut.Concat(new[]{left,right}),.005,false);}
 if(union!=null&&union.Length==1&&!union[0].IsValid)union[0].Repair(.01);
 if(union==null||union.Length!=1||!union[0].IsValid||!union[0].IsSolid)throw new Exception("Uniform support union failed");
 var b=union[0];var seen=new System.Collections.Generic.HashSet<int>{0};var queue=new System.Collections.Generic.Queue<int>();queue.Enqueue(0);while(queue.Count>0)foreach(int e in b.Faces[queue.Dequeue()].AdjacentEdges())foreach(int f in b.Edges[e].AdjacentFaces())if(seen.Add(f))queue.Enqueue(f);if(seen.Count!=b.Faces.Count)throw new Exception("Disconnected support foot");
 foreach(double x in new[]{109.0,114.7,165.3,171.0})foreach(double z in new[]{3.0,7.0,8.0,9.0,15.0,30.0,45.0,48.0})if(!b.IsPointInside(new Rhino.Geometry.Point3d(x,11,z),.001,true))throw new Exception("Support has a gap");
 foreach(double x in new[]{120.0,140.0,160.0})foreach(double z in new[]{7.5,15.0,30.0,44.0})if(b.IsPointInside(new Rhino.Geometry.Point3d(x,9,z),.001,true))throw new Exception("Nut access obstructed");
 foreach(double y in new[]{-5.0,-1.0,5.0,10.0})if(b.IsPointInside(new Rhino.Geometry.Point3d(140,y,27),.001,true))throw new Exception("Cable opening obstructed");
 foreach(var f in b.Faces)if(f.PerFaceColor.IsEmpty)f.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
 using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(b,attributes);file.Write(root+"uniform_internal_support_feet_candidate.3dm",8);}
 progress("READY valid/solid/connected=True; both feet 10 x 10 mm; continuous into shelf; nut/cable clear");
}catch(Exception e){System.IO.File.WriteAllText(root+"support_feet_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Uniform support-foot candidate started; active document unchanged.");
