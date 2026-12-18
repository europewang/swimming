var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");var source=((Rhino.Geometry.Brep)d.Objects.FindId(id).Geometry).DuplicateBrep();var attributes=d.Objects.FindId(id).Attributes.Duplicate();
System.Threading.Tasks.Task.Run(()=>{try{
 Action<string> progress=s=>System.IO.File.WriteAllText(root+"hanger_access_status.txt",s);progress("RUNNING local internal clearance");
 Func<double,double,double,double,double,double,double,Rhino.Geometry.Brep> roundedCut=(x0,x1,z0,z1,y0,y1,r)=>{
  var plane=new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0,y0,0),Rhino.Geometry.Vector3d.XAxis,Rhino.Geometry.Vector3d.ZAxis);
  var outline=new Rhino.Geometry.Rectangle3d(plane,new Rhino.Geometry.Interval(x0,x1),new Rhino.Geometry.Interval(z0,z1)).ToNurbsCurve();
  var curve=Rhino.Geometry.Curve.CreateFilletCornersCurve(outline,r,.001,.01);if(curve==null)throw new Exception("Access outline failed");
  var solid=Rhino.Geometry.Surface.CreateExtrusion(curve,new Rhino.Geometry.Vector3d(0,y1-y0,0)).ToBrep().CapPlanarHoles(.001);if(solid.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)solid.Flip();return solid;
 };
 // Retain the existing side ribs and the outer printed skin.
 var recess=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(116.8,-.6,7.295),new Rhino.Geometry.Point3d(163.2,80,46.2)).ToBrep();
 // Match the tube's 12 x 8 cable opening with 0.5 mm clearance per side.
 var cable=roundedCut(133.5,146.5,22.5,31.5,-12,20,1.5);
 var cut=Rhino.Geometry.Brep.CreateBooleanDifference(source,recess,.001);
 if(cut==null||cut.Length!=1)throw new Exception("Inner recess subtraction failed");
 using(var check=new Rhino.FileIO.File3dm()){check.Objects.AddBrep(recess,new Rhino.DocObjects.ObjectAttributes());check.Write(root+"hanger_access_recess_cutter.3dm",8);}
 cut=Rhino.Geometry.Brep.CreateBooleanDifference(cut,new[]{cable},.001,false);
 if(cut==null||cut.Length!=1||!cut[0].IsValid||!cut[0].IsSolid)throw new Exception("Access cut not a valid single solid");
 var b=cut[0];var seen=new System.Collections.Generic.HashSet<int>{0};var queue=new System.Collections.Generic.Queue<int>();queue.Enqueue(0);while(queue.Count>0)foreach(int e in b.Faces[queue.Dequeue()].AdjacentEdges())foreach(int f in b.Edges[e].AdjacentFaces())if(seen.Add(f))queue.Enqueue(f);if(seen.Count!=b.Faces.Count)throw new Exception("Support became disconnected");
 foreach(var f in b.Faces)if(f.PerFaceColor.IsEmpty)f.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
 using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(b,attributes);file.Write(root+"hanger_internal_access_candidate.3dm",8);}
 progress("READY valid/solid/connected=True faces="+b.Faces.Count);
}catch(Exception e){System.IO.File.WriteAllText(root+"hanger_access_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Local recess and aligned tube opening queued in background; current model unchanged.");
