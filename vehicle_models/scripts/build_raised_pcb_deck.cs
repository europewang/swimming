var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var shell=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c")).Geometry).DuplicateBrep();
var plate=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d")).Geometry).DuplicateBrep();
var pcb=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb")).Geometry).DuplicateBrep();
System.Threading.Tasks.Task.Run(()=>{try{
 Action<string> progress=s=>System.IO.File.WriteAllText(root+"pcb_deck_status.txt",s);progress("RUNNING PCB deck generation");
 var bb=pcb.GetBoundingBox(true);var holes=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
 foreach(var e in pcb.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,.0001)&&Math.Abs(c.Center.Z-bb.Min.Z)<.001&&!holes.Any(p=>p.DistanceTo(c.Center)<.01))holes.Add(c.Center);}if(holes.Count!=4)throw new Exception("Expected four PCB holes");
 var deck=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(bb.Min.X-4,bb.Min.Y-4,49),new Rhino.Geometry.Point3d(bb.Max.X+4,bb.Max.Y+4,52)).ToBrep();
 var tongue=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(106.8,9.8,49),new Rhino.Geometry.Point3d(173.2,bb.Min.Y+2,52)).ToBrep();
 var joined=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{shell,deck,tongue},.001,false);
 if(joined==null||joined.Length!=1){var first=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{deck,tongue},.001,false);if(first!=null&&first.Length==1)joined=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{shell,first[0]},.005,false);}
 if(joined==null||joined.Length!=1)throw new Exception("Deck/beam union failed");
 var drills=holes.Select(p=>new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(p.X,p.Y,48),Rhino.Geometry.Vector3d.ZAxis),1.6),5).ToBrep(true,true)).ToArray();
 var drilled=Rhino.Geometry.Brep.CreateBooleanDifference(joined,drills,.001,false);if(drilled==null||drilled.Length!=1||!drilled[0].IsValid||!drilled[0].IsSolid)throw new Exception("Deck hole cutting failed");var newShell=drilled[0];
 progress("Filling only original PCB holes in removable base");
 var baseHoles=new System.Collections.Generic.List<Rhino.Geometry.Circle>();foreach(var e in plate.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,.0001)&&Math.Abs(c.Center.Z-2)<.001&&holes.Any(p=>Math.Abs(p.X-c.Center.X)<.01&&Math.Abs(p.Y-c.Center.Y)<.01)&&!baseHoles.Any(n=>n.Center.DistanceTo(c.Center)<.01))baseHoles.Add(c);}if(baseHoles.Count!=4)throw new Exception("Expected four old base PCB holes");
 var plugs=baseHoles.Select(c=>new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(c.Center.X,c.Center.Y,0),Rhino.Geometry.Vector3d.ZAxis),c.Radius+.02),2).ToBrep(true,true));
 var filled=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{plate}.Concat(plugs),.001,false);if(filled==null||filled.Length!=1||!filled[0].IsValid||!filled[0].IsSolid)throw new Exception("Original PCB hole filling failed");var newBase=filled[0];
 foreach(var c in baseHoles)if(!newBase.IsPointInside(new Rhino.Geometry.Point3d(c.Center.X,c.Center.Y,1),.001,true))throw new Exception("Old PCB hole remains open");
 var otherHoles=new System.Collections.Generic.List<Rhino.Geometry.Circle>();foreach(var e in plate.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,.0001)&&Math.Abs(c.Center.Z-2)<.001&&!baseHoles.Any(n=>n.Center.DistanceTo(c.Center)<.01))otherHoles.Add(c);}foreach(var c in otherHoles)if(newBase.IsPointInside(new Rhino.Geometry.Point3d(c.Center.X,c.Center.Y,1),.001,true))throw new Exception("Unrelated base hole filled");
 pcb.Transform(Rhino.Geometry.Transform.Translation(0,0,52-bb.Min.Z));
 var seen=new System.Collections.Generic.HashSet<int>{0};var q=new System.Collections.Generic.Queue<int>();q.Enqueue(0);while(q.Count>0)foreach(int e in newShell.Faces[q.Dequeue()].AdjacentEdges())foreach(int f in newShell.Edges[e].AdjacentFaces())if(seen.Add(f))q.Enqueue(f);if(seen.Count!=newShell.Faces.Count)throw new Exception("Deck not connected to shell");
 foreach(var f in newShell.Faces)if(f.PerFaceColor.IsEmpty)f.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);foreach(var f in newBase.Faces)f.PerFaceColor=System.Drawing.Color.FromArgb(36,49,58);
 using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(newShell,new Rhino.DocObjects.ObjectAttributes{Name="shell"});file.Objects.AddBrep(newBase,new Rhino.DocObjects.ObjectAttributes{Name="base"});file.Objects.AddBrep(pcb,new Rhino.DocObjects.ObjectAttributes{Name="pcb"});file.Write(root+"raised_pcb_deck_candidate.3dm",8);}
 progress("READY deck Z49..52; PCB bottom Z52; plate margin4mm; 4 M3 clearance holes; 4 old base holes filled; connected valid solids");
}catch(Exception e){System.IO.File.WriteAllText(root+"pcb_deck_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Raised PCB deck candidate started in background; document unchanged.");
