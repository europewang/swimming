var originalShell=shell.DuplicateBrep();var originalPlate=plate.DuplicateBrep();
var lows=footprint.DuplicateCurve();lows.Transform(Rhino.Geometry.Transform.Translation(0,0,1.95));var highs=upperFoot.DuplicateCurve();highs.Transform(Rhino.Geometry.Transform.Translation(0,0,8));
var loft=Rhino.Geometry.Brep.CreateFromLoft(new[]{lows,highs},Rhino.Geometry.Point3d.Unset,Rhino.Geometry.Point3d.Unset,Rhino.Geometry.LoftType.Straight,false);var envelope=check(loft[0].CapPlanarHoles(.001),"Envelope");
var additions=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
foreach(bool left in new[]{true,false}){
 var limit=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(left?-25:242,-5,1.9),new Rhino.Geometry.Point3d(left?38:305,115,8.1)).ToBrep();
 var cap=Rhino.Geometry.Brep.CreateBooleanIntersection(envelope,limit,.001)[0];
 var relief=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(left?12:241,34,1.8),new Rhino.Geometry.Point3d(left?39:268,76,8.2)).ToBrep();
 var u=Rhino.Geometry.Brep.CreateBooleanDifference(cap,relief,.001);if(u==null||u.Length!=1)throw new Exception("Arc arm relief failed");additions.Add(u[0]);
}
foreach(var yy in new[]{new[]{3.0,15.0},new[]{95.0,107.0}})additions.Add(new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(96,yy[0],1.95),new Rhino.Geometry.Point3d(184,yy[1],7.3)).ToBrep());
foreach(var a in additions){var u=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{shell,a},.001);if(u==null||u.Length!=1)u=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{a,shell},.001);if(u==null||u.Length!=1)throw new Exception("Extended shelf fusion failed");shell=check(u[0],"Extended shelf");}
var floor=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-50,-60,2),new Rhino.Geometry.Point3d(330,150,150)).ToBrep();shell=check(Rhino.Geometry.Brep.CreateBooleanIntersection(shell,floor,.001)[0],"Floor");
var stations=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
foreach(double x in new[]{0.0,280.0})foreach(double y in new[]{40.0,70.0})stations.Add(new Rhino.Geometry.Point3d(x,y,8));
foreach(double x in new[]{24.0,256.0})foreach(double y in new[]{25.0,85.0})stations.Add(new Rhino.Geometry.Point3d(x,y,8));
foreach(double x in new[]{100.0,120.0,140.0,160.0,180.0})foreach(double y in new[]{9.0,101.0})stations.Add(new Rhino.Geometry.Point3d(x,y,7.3));
var bores=new System.Collections.Generic.List<Rhino.Geometry.Brep>();var hexes=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
foreach(var p in stations){
 bores.Add(new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Point3d(p.X,p.Y,-1),1.6),10).ToBrep(true,true));
 var points=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();for(int i=0;i<6;i++){double t=(30+i*60)*Math.PI/180;points.Add(new Rhino.Geometry.Point3d(p.X+5.8/Math.Sqrt(3)*Math.Cos(t),p.Y+5.8/Math.Sqrt(3)*Math.Sin(t),0));}points.Add(points[0]);var h=prism(new Rhino.Geometry.PolylineCurve(points),p.Z-2.5,3);hexes.Add(h);
}
var cut=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{shell},bores.Concat(hexes),.001);if(cut==null||cut.Length!=1)throw new Exception("M3 pocket cuts failed");shell=check(cut[0],"M3 shell");
// Drill only new holes into the unchanged, already flush base outline.
var more=new System.Collections.Generic.List<Rhino.Geometry.Brep>();foreach(var p in stations){bool existing=plate.Edges.Any(e=>{Rhino.Geometry.Circle c;return e.TryGetCircle(out c,.00001)&&Math.Abs(c.Center.X-p.X)<.001&&Math.Abs(c.Center.Y-p.Y)<.001;});if(!existing)more.Add(new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Point3d(p.X,p.Y,-1),1.6),4).ToBrep(true,true));}
var pc=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{plate},more,.001);if(pc==null||pc.Length!=1)throw new Exception("Base drilling failed");plate=check(pc[0],"Base");
foreach(var p in stations){if(!shell.IsPointInside(new Rhino.Geometry.Point3d(p.X+2.2,p.Y,p.Z-3),.001,true))throw new Exception("Pocket has insufficient floor at "+p);if(shell.IsPointInside(new Rhino.Geometry.Point3d(p.X+2.2,p.Y,p.Z-1),.001,true))throw new Exception("Pocket blocked at "+p);foreach(var dx in new[]{-3.3,3.3})if(!shell.IsPointInside(new Rhino.Geometry.Point3d(p.X+dx,p.Y,p.Z-1),.001,true))throw new Exception("Pocket retaining wall missing at "+p);}
foreach(var id in new[]{"565e7ac4-8c49-4fb8-87e9-46c38ea8faa5","9c72c415-1024-4f04-8044-b50aab8ff31e","d0856b13-a1ea-455a-8d2d-4870a61cbacb"}){var other=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse(id)).Geometry).DuplicateBrep();foreach(var a in additions){var hit=Rhino.Geometry.Brep.CreateBooleanIntersection(new[]{a},new[]{other},.001);double v=hit==null?0:hit.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0);if(v>.02)throw new Exception("Shelf interference "+id+" V="+v);}}
foreach(var b in new[]{shell,plate}){var visited=new System.Collections.Generic.HashSet<int>{0};var q=new System.Collections.Generic.Queue<int>();q.Enqueue(0);while(q.Count>0)foreach(var e in b.Faces[q.Dequeue()].AdjacentEdges())foreach(var f in b.Edges[e].AdjacentFaces())if(visited.Add(f))q.Enqueue(f);if(visited.Count!=b.Faces.Count)throw new Exception("Disconnected result");}
foreach(var f in shell.Faces)if(f.PerFaceColor.IsEmpty)f.PerFaceColor=System.Drawing.Color.FromArgb(36,49,58);
if(!d.WriteFile(root+"before_extended_m3_shelves_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".3dm",new Rhino.FileIO.FileWriteOptions()))throw new Exception("Backup failed");
var undo=d.BeginUndoRecord("Extend interior shelves and add independent M3 captive nut stations");try{d.Objects.Replace(sid,shell);d.Objects.Replace(pid,plate);}finally{d.EndUndoRecord(undo);}
foreach(var id in new[]{sid,pid}){var o=d.Objects.FindId(id);var mp=new Rhino.Geometry.MeshingParameters{MaximumEdgeLength=1.2,Tolerance=.005,RefineGrid=true,JaggedSeams=false};o.SetRenderMeshParameters(mp);o.CreateMeshes(Rhino.Geometry.MeshType.Render,mp,false);var b=(Rhino.Geometry.Brep)o.Geometry;foreach(var f in b.Faces){var m=f.GetMesh(Rhino.Geometry.MeshType.Render);if(m==null)continue;var color=id==pid?System.Drawing.Color.FromArgb(36,49,58):f.PerFaceColor;if(color.IsEmpty)color=System.Drawing.Color.FromArgb(36,49,58);m.VertexColors.CreateMonotoneMesh(color);f.SetMesh(Rhino.Geometry.MeshType.Render,m);}}
d.Views.Redraw();Rhino.RhinoApp.WriteLine("EXTENDED_M3_DONE captiveStations=18 newBaseHoles="+more.Count+" shellValid="+shell.IsValid+" shellSolid="+shell.IsSolid+" plateSolid="+plate.IsSolid);
