var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var sid=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var obj=d.Objects.FindId(sid);var original=((Rhino.Geometry.Brep)obj.Geometry).DuplicateBrep();
const double flats=5.8,top=8,depth=2.5;double radius=flats/Math.Sqrt(3);
var centers=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
var cutters=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
foreach(double x in new[]{0.0,280.0})foreach(double y in new[]{40.0,70.0}){
 centers.Add(new Rhino.Geometry.Point3d(x,y,top));var points=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
 for(int i=0;i<6;i++){double angle=(30+60*i)*Math.PI/180;points.Add(new Rhino.Geometry.Point3d(x+radius*Math.Cos(angle),y+radius*Math.Sin(angle),0));}points.Add(points[0]);
 var curve=new Rhino.Geometry.PolylineCurve(points);var solid=Rhino.Geometry.Extrusion.Create(curve,depth+.5,true).ToBrep(true);solid.Transform(Rhino.Geometry.Transform.Translation(0,0,top-depth));if(solid.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)solid.Flip();cutters.Add(solid);
}
var cut=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{original},cutters,.001);
if(cut==null||cut.Length!=1)throw new Exception("Nut-pocket cut did not yield one shell");
var result=cut[0];if(!result.IsValid)result.Repair(.001);if(!result.IsValid||!result.IsSolid)throw new Exception("Nut-pocket result is not a valid closed solid");
var seen=new System.Collections.Generic.HashSet<int>{0};var queue=new System.Collections.Generic.Queue<int>();queue.Enqueue(0);while(queue.Count>0)foreach(var e in result.Faces[queue.Dequeue()].AdjacentEdges())foreach(var f in result.Edges[e].AdjacentFaces())if(seen.Add(f))queue.Enqueue(f);if(seen.Count!=result.Faces.Count)throw new Exception("Shell has disconnected components");
var expected=centers.Count*depth*(Math.Sqrt(3)*flats*flats/2-Math.PI*1.6*1.6);
var removed=Rhino.Geometry.VolumeMassProperties.Compute(original).Volume-Rhino.Geometry.VolumeMassProperties.Compute(result).Volume;
if(Math.Abs(removed-expected)>.1)throw new Exception("Unexpected removed volume "+removed+", expected "+expected);
foreach(var p in centers){
 if(result.IsPointInside(new Rhino.Geometry.Point3d(p.X+2.2,p.Y,6.5),.001,true))throw new Exception("Pocket is not open");
 if(!result.IsPointInside(new Rhino.Geometry.Point3d(p.X+2.2,p.Y,5),.001,true))throw new Exception("Pocket floor is missing");
 if(!result.IsPointInside(new Rhino.Geometry.Point3d(p.X+3.1,p.Y,6.5),.001,true))throw new Exception("Pocket retaining wall is missing");
 if(result.IsPointInside(new Rhino.Geometry.Point3d(p.X,p.Y,4),.001,true))throw new Exception("Screw through-hole is obstructed");
 var hex=result.Faces.Any(f=>{var bb=f.DuplicateFace(false).GetBoundingBox(true);return Math.Abs(bb.Min.Z-5.5)<.001&&Math.Abs(bb.Max.Z-5.5)<.001&&Math.Abs(bb.Center.X-p.X)<.01&&Math.Abs(bb.Center.Y-p.Y)<.01;});if(!hex)throw new Exception("Pocket seating face missing");
}
foreach(var f in result.Faces)if(f.PerFaceColor.IsEmpty)f.PerFaceColor=System.Drawing.Color.FromArgb(36,49,58);
var backup=root+"before_end_nut_pockets_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".3dm";if(!d.WriteFile(backup,new Rhino.FileIO.FileWriteOptions()))throw new Exception("Backup failed");
var undo=d.BeginUndoRecord("Add four end-shelf hex nut pockets matching side shelves");try{if(!d.Objects.Replace(sid,result))throw new Exception("Replace failed");}finally{d.EndUndoRecord(undo);}
obj=d.Objects.FindId(sid);var attrs=obj.Attributes.Duplicate();attrs.SetUserString("EndNutPockets","4x hex AF5.8 depth2.5 topZ8 floorZ5.5; screw through bore3.2; centers X0/280 Y40/70; follows existing side pocket geometry; no thread modeled");d.Objects.ModifyAttributes(sid,attrs,true);
obj=d.Objects.FindId(sid);var mp=new Rhino.Geometry.MeshingParameters{MaximumEdgeLength=1.2,MinimumEdgeLength=.01,Tolerance=.005,RelativeTolerance=.0005,RefineGrid=true,JaggedSeams=false,SimplePlanes=true};obj.SetRenderMeshParameters(mp);obj.CreateMeshes(Rhino.Geometry.MeshType.Render,mp,false);
var live=(Rhino.Geometry.Brep)obj.Geometry;foreach(var f in live.Faces){var mesh=f.GetMesh(Rhino.Geometry.MeshType.Render);if(mesh==null)continue;mesh.VertexColors.CreateMonotoneMesh(f.PerFaceColor.IsEmpty?System.Drawing.Color.FromArgb(36,49,58):f.PerFaceColor);f.SetMesh(Rhino.Geometry.MeshType.Render,mesh);}
d.Views.Redraw();Rhino.RhinoApp.WriteLine("NUT_POCKETS_DONE count=4 flats=5.8 depth=2.5 floorThickness=3.5 removedVolume="+removed+" expected="+expected+" valid="+result.IsValid+" solid="+result.IsSolid+" componentCount=1 backup="+backup);
