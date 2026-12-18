var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var current=((Rhino.Geometry.Brep)d.Objects.FindId(id).Geometry).DuplicateBrep();
Rhino.Geometry.Brep result=null;
using(var f=Rhino.FileIO.File3dm.Read(root+"smooth_motor_fairings_candidate.3dm"))foreach(var o in f.Objects)if(o!=null&&o.Geometry is Rhino.Geometry.Brep b){result=b.DuplicateBrep();break;}
if(result==null||!result.IsValid||!result.IsSolid)throw new Exception("Candidate invalid");
var seen=new System.Collections.Generic.HashSet<int>{0};var todo=new System.Collections.Generic.Queue<int>();todo.Enqueue(0);
while(todo.Count>0)foreach(var e in result.Faces[todo.Dequeue()].AdjacentEdges())foreach(var f in result.Edges[e].AdjacentFaces())if(seen.Add(f))todo.Enqueue(f);
if(seen.Count!=result.Faces.Count)throw new Exception("Candidate is disconnected");
var circles=new System.Collections.Generic.List<Rhino.Geometry.Circle>();
foreach(var e in result.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,.00001))circles.Add(c);}
foreach(var e in current.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,.00001)&&!circles.Any(n=>n.Center.DistanceTo(c.Center)<.01&&Math.Abs(n.Radius-c.Radius)<.0001))throw new Exception("Original circular feature changed at "+c.Center);}
foreach(var name in new[]{"565e7ac4-8c49-4fb8-87e9-46c38ea8faa5","9c72c415-1024-4f04-8044-b50aab8ff31e"}){
 var other=(Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse(name)).Geometry;
 var hits=Rhino.Geometry.Brep.CreateBooleanIntersection(new[]{result},new[]{other},.001);
 double volume=hits==null?0:hits.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0);
 if(volume>.02)throw new Exception("Motor bracket collision: "+volume);
}
foreach(double x in new[]{63.5,234.0})foreach(double z in new[]{15.0,25.5,40.0})foreach(double y in new[]{100.0,110.0,113.0})
 if(result.IsPointInside(new Rhino.Geometry.Point3d(x,y,z),.001,true))throw new Exception("Motor aperture blocked");
foreach(var face in result.Faces)if(face.PerFaceColor.IsEmpty)face.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
if(!d.WriteFile(root+"before_smooth_motor_fairings_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".3dm",new Rhino.FileIO.FileWriteOptions()))throw new Exception("Backup failed");
var undo=d.BeginUndoRecord("Widen and smooth motor pod root fairings");try{if(!d.Objects.Replace(id,result))throw new Exception("Replace failed");}finally{d.EndUndoRecord(undo);}
var attrs=d.Objects.FindId(id).Attributes.Duplicate();attrs.SetUserString("MotorRootFairing","Compact smooth-maximum blended exterior fairings; original motor apertures preserved; no G1/G2 certification at final Boolean intersection.");d.Objects.ModifyAttributes(id,attrs,true);
var obj=d.Objects.FindId(id);var mp=new Rhino.Geometry.MeshingParameters{MaximumEdgeLength=.9,MinimumEdgeLength=.005,Tolerance=.003,RelativeTolerance=.0003,RefineGrid=true,JaggedSeams=false,SimplePlanes=false};obj.SetRenderMeshParameters(mp);obj.CreateMeshes(Rhino.Geometry.MeshType.Render,mp,false);
d.Objects.UnselectAll();var view=d.Views.ActiveView;var vp=view.ActiveViewport;
vp.DisplayMode=Rhino.Display.DisplayModeDescription.FindByName("Shaded");vp.ChangeToParallelProjection(true);
vp.SetCameraLocations(new Rhino.Geometry.Point3d(145,95,35),new Rhino.Geometry.Point3d(-75,420,165));vp.CameraUp=Rhino.Geometry.Vector3d.ZAxis;
vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(23,85,0),new Rhino.Geometry.Point3d(276,116,75)));view.Redraw();
var capture=new Rhino.Display.ViewCapture{Width=1600,Height=950,DrawGrid=false,DrawAxes=false,DrawGridAxes=false};
using(var bmp=capture.CaptureToBitmap(view))bmp.Save(root+"smooth_motor_fairings_after.png",System.Drawing.Imaging.ImageFormat.Png);
Rhino.RhinoApp.WriteLine("INSTALLED fairings: valid="+result.IsValid+" solid="+result.IsSolid+" connectedFaces="+seen.Count+" addedVolume="+(Rhino.Geometry.VolumeMassProperties.Compute(result).Volume-Rhino.Geometry.VolumeMassProperties.Compute(current).Volume));
