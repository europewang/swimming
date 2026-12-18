var doc=__rhino_doc__;
const double tol=0.001;
var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var pcbId=Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb");
var plateId=Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d");
var pcbObject=doc.Objects.FindId(pcbId);var plateObject=doc.Objects.FindId(plateId);
if(pcbObject==null||plateObject==null)throw new Exception("PCB or plate not found");
var oldPcb=((Rhino.Geometry.Brep)pcbObject.Geometry).DuplicateBrep();
var oldPlate=((Rhino.Geometry.Brep)plateObject.Geometry).DuplicateBrep();
var oldPcbAttr=pcbObject.Attributes.Duplicate();var oldPlateAttr=plateObject.Attributes.Duplicate();
var pb=oldPcb.GetBoundingBox(true);var bb=oldPlate.GetBoundingBox(true);
var targetX=(bb.Min.X+bb.Max.X)/2;var targetY=(bb.Min.Y+bb.Max.Y)/2;
var pcb=oldPcb.DuplicateBrep();
pcb.Transform(Rhino.Geometry.Transform.Translation(targetX-(pb.Min.X+pb.Max.X)/2,targetY-(pb.Min.Y+pb.Max.Y)/2,bb.Max.Z+5-pb.Min.Z));
var bottom=pcb.GetBoundingBox(true).Min.Z;
var holes=new System.Collections.Generic.List<Rhino.Geometry.Circle>();
foreach(var e in pcb.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,1e-5)&&Math.Abs(c.Center.Z-bottom)<1e-5&&Math.Abs(c.Radius-1.5)<0.01)holes.Add(c);}
if(holes.Count!=4)throw new Exception("Expected exactly four original PCB corner holes");
foreach(var o in doc.Objects){
    if(o.IsDeleted||o.Id==pcbId||o.Id==plateId||!(o.Geometry is Rhino.Geometry.Brep other))continue;
    var box=other.GetBoundingBox(true);var q=pcb.GetBoundingBox(true);
    if(box.Max.X<q.Min.X||box.Min.X>q.Max.X||box.Max.Y<q.Min.Y||box.Min.Y>q.Max.Y||box.Max.Z<q.Min.Z||box.Min.Z>q.Max.Z)continue;
    var overlap=Rhino.Geometry.Brep.CreateBooleanIntersection(new[]{pcb},new[]{other},tol);
    if(overlap!=null&&overlap.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0)>0.01)throw new Exception("PCB collides with "+o.Attributes.Name);
}
var cutters=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
foreach(var h in holes){
    if(h.Center.X-1.6<=bb.Min.X||h.Center.X+1.6>=bb.Max.X||h.Center.Y-1.6<=bb.Min.Y||h.Center.Y+1.6>=bb.Max.Y)throw new Exception("PCB hole outside baseplate");
    var circle=new Rhino.Geometry.Circle(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(h.Center.X,h.Center.Y,bb.Min.Z-1),Rhino.Geometry.Vector3d.ZAxis),1.6);
    cutters.Add(new Rhino.Geometry.Cylinder(circle,bb.Max.Z-bb.Min.Z+2).ToBrep(true,true));
}
var cut=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{oldPlate},cutters,tol);
if(cut==null||cut.Length!=1||!cut[0].IsValid||!cut[0].IsSolid)throw new Exception("Baseplate drilling failed");
var plate=cut[0];plate.MergeCoplanarFaces(tol,tol);
var top=plate.Faces.Where(f=>Math.Abs(f.GetBoundingBox(true).Min.Z-bb.Max.Z)<1e-5&&Math.Abs(f.GetBoundingBox(true).Max.Z-bb.Max.Z)<1e-5).OrderByDescending(f=>f.Loops.Count).First();
if(top.Loops.Count!=13)throw new Exception("Expected eight motor holes plus four PCB holes");
var topCircles=new System.Collections.Generic.List<Rhino.Geometry.Circle>();
foreach(var l in top.Loops){Rhino.Geometry.Circle c;if(l.To3dCurve().TryGetCircle(out c,1e-5))topCircles.Add(c);}
foreach(var h in holes)if(!topCircles.Any(c=>Math.Abs(c.Center.X-h.Center.X)<1e-5&&Math.Abs(c.Center.Y-h.Center.Y)<1e-5&&Math.Abs(c.Radius-1.6)<1e-5))throw new Exception("PCB hole alignment failed");
foreach(var e in oldPlate.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,1e-5)&&Math.Abs(c.Center.Z-bb.Max.Z)<1e-5&&!topCircles.Any(h=>h.Center.DistanceTo(c.Center)<1e-5&&Math.Abs(h.Radius-c.Radius)<1e-5))throw new Exception("An existing motor hole changed");}
var backup=root+"before_pcb_base_center_"+Guid.NewGuid().ToString("N").Substring(0,8)+".3dm";
if(!doc.Write3dmFile(backup,new Rhino.FileIO.FileWriteOptions{UpdateDocumentPath=false,SuppressDialogBoxes=true,SuppressAllInput=true}))throw new Exception("Backup failed");
var record=doc.BeginUndoRecord("Place PCB at baseplate center and drill four matching holes");
try{
    if(!doc.Objects.Replace(pcbId,pcb,false)||!doc.Objects.Replace(plateId,plate,false))throw new Exception("Replacement failed");
    var pa=oldPcbAttr.Duplicate();pa.Name="PCB1_定位板_底板中心_离板5mm";pa.SetUserString("Mounting","XY outline centered on baseplate; underside Z7mm; provisional 5mm clearance above plate; no standoffs modeled; four native PCB holes retained");doc.Objects.ModifyAttributes(pcbId,pa,true);
    var ba=oldPlateAttr.Duplicate();ba.Name="底板_280x110x2_电机8孔_PCB4孔";ba.SetUserString("PCBMountHoles","4 x D3.2 at "+string.Join(";",holes.Select(h=>h.Center.X.ToString("F6")+","+h.Center.Y.ToString("F6"))));doc.Objects.ModifyAttributes(plateId,ba,true);
    Rhino.RhinoApp.WriteLine("PCB_PLACED center="+targetX+","+targetY+" underside="+bottom+" clearance=5mm thickness="+(pcb.GetBoundingBox(true).Max.Z-bottom)+" PCBholes="+string.Join(";",holes.Select(h=>h.Center.ToString()))+" baseplateHoles=12 existingMotorHolesPreserved=true collisionCheck=passed backup="+backup);
}catch{doc.Objects.Replace(pcbId,oldPcb,false);doc.Objects.Replace(plateId,oldPlate,false);doc.Objects.ModifyAttributes(pcbId,oldPcbAttr,true);doc.Objects.ModifyAttributes(plateId,oldPlateAttr,true);throw;}
finally{doc.EndUndoRecord(record);doc.Views.Redraw();}
