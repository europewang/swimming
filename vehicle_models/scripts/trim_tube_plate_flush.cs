var doc=__rhino_doc__;
var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
Func<string,Rhino.Geometry.Brep> read=path=>{
 using(var f=Rhino.FileIO.File3dm.Read(path))foreach(var o in f.Objects)
  if(o!=null&&o.Geometry is Rhino.Geometry.Brep b)return b.DuplicateBrep();
 throw new Exception("No Brep in "+path);
};
var live=((Rhino.Geometry.Brep)doc.Objects.FindId(id).Geometry).DuplicateBrep();
var previous=read(root+"tube_plate_transition_candidate.3dm");
if(live.Faces.Count!=previous.Faces.Count||Math.Abs(Rhino.Geometry.VolumeMassProperties.Compute(live).Volume-Rhino.Geometry.VolumeMassProperties.Compute(previous).Volume)>.01)
 throw new Exception("Live shell differs from the last candidate; stopped to preserve later edits");
var original=read(root+"integral_motor_root_filled.3dm");
Func<double,double,Rhino.Geometry.Point3d> p=(y,z)=>new Rhino.Geometry.Point3d(y,z,0);
var ramp=new Rhino.Geometry.BezierCurve(new[]{p(-3.19,41),p(-3.19,47),p(1.5,53),p(7.5,57)}).ToNurbsCurve();
var profile=Rhino.Geometry.Curve.JoinCurves(new Rhino.Geometry.Curve[]{
 new Rhino.Geometry.LineCurve(p(-3.19,7.9),p(-3.19,41)),ramp,
 new Rhino.Geometry.LineCurve(p(7.5,57),p(10.5,57)),
 new Rhino.Geometry.LineCurve(p(10.5,57),p(10.5,7.9)),
 new Rhino.Geometry.LineCurve(p(10.5,7.9),p(-3.19,7.9))},.0001)[0];
if(profile.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.CounterClockwise)profile.Reverse();
var addition=Rhino.Geometry.Extrusion.Create(profile,49.6,true).ToBrep(true);
var tr=Rhino.Geometry.Transform.Identity;
tr.M00=0;tr.M01=0;tr.M02=1;tr.M03=115.2;
tr.M10=1;tr.M11=0;tr.M12=0;
tr.M20=0;tr.M21=1;tr.M22=0;
addition.Transform(tr);
if(addition.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)addition.Flip();
// Trim only the newly added transition, never the original shell or ears.
var limit=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(110,-10,0),new Rhino.Geometry.Point3d(170,15,49)).ToBrep();
var clipped=Rhino.Geometry.Brep.CreateBooleanIntersection(addition,limit,.001);
if(clipped==null||clipped.Length!=1)throw new Exception("Transition clipping failed");
if(Math.Abs(clipped[0].GetBoundingBox(true).Max.Z-49)>.001)throw new Exception("Incorrect trim height");
var united=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{original,clipped[0]},.001);
if(united==null||united.Length!=1)throw new Exception("Trimmed transition union failed");
var result=united[0];if(!result.IsValid)result.Repair(.001);
if(!result.IsValid||!result.IsSolid)throw new Exception("Result is not a valid closed solid");
var seen=new System.Collections.Generic.HashSet<int>{0};var todo=new System.Collections.Generic.Queue<int>();todo.Enqueue(0);
while(todo.Count>0){foreach(var e in result.Faces[todo.Dequeue()].AdjacentEdges())foreach(var f in result.Edges[e].AdjacentFaces())if(seen.Add(f))todo.Enqueue(f);}
if(seen.Count!=result.Faces.Count)throw new Exception("Result is disconnected");
var circles=new System.Collections.Generic.List<Rhino.Geometry.Circle>();
foreach(var e in result.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,.00001))circles.Add(c);}
foreach(var e in original.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,.00001)&&!circles.Any(n=>n.Center.DistanceTo(c.Center)<.01&&Math.Abs(n.Radius-c.Radius)<.0001))throw new Exception("Original circular feature changed");}
foreach(var f in result.Faces)if(f.PerFaceColor.IsEmpty)f.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
var backup=root+"before_trim_tube_plate_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".3dm";
if(!doc.WriteFile(backup,new Rhino.FileIO.FileWriteOptions()))throw new Exception("Backup failed");
var undo=doc.BeginUndoRecord("Trim backing plate flush with ear tops Z49");
try{if(!doc.Objects.Replace(id,result))throw new Exception("Replace failed");}finally{doc.EndUndoRecord(undo);}
doc.Objects.UnselectAll();doc.Views.ActiveView.Redraw();
var cap=new Rhino.Display.ViewCapture{Width=1450,Height=1000,DrawGrid=false,DrawAxes=false,DrawGridAxes=false};
using(var bmp=cap.CaptureToBitmap(doc.Views.ActiveView))bmp.Save(root+"tube_plate_trimmed_flush.png",System.Drawing.Imaging.ImageFormat.Png);
Rhino.RhinoApp.WriteLine("TRIMMED transition top=49mm; solid="+result.IsSolid+" valid="+result.IsValid+" connectedFaces="+seen.Count+" mainShellPreserved=True removedVolume="+(Rhino.Geometry.VolumeMassProperties.Compute(live).Volume-Rhino.Geometry.VolumeMassProperties.Compute(result).Volume));
