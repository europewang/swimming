var doc=__rhino_doc__;
const double tol=0.001;
var ids=new[]{Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c"),Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d")};
var original=ids.ToDictionary(id=>id,id=>((Rhino.Geometry.Brep)doc.Objects.FindId(id).Geometry).DuplicateBrep());
var attributes=ids.ToDictionary(id=>id,id=>doc.Objects.FindId(id).Attributes.Duplicate());
var centers=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
foreach(var x in new[]{5.0,275.0})foreach(var y in new[]{10.0,100.0})centers.Add(new Rhino.Geometry.Point3d(x,y,0));
// Limit the cut to the lower flange and baseplate, not the upper shell.
var cutters=centers.Select(p=>new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(p.X,p.Y,-1),Rhino.Geometry.Vector3d.ZAxis),1.6),6.5).ToBrep(true,true)).ToArray();
Func<Rhino.Geometry.Brep,System.Collections.Generic.List<Rhino.Geometry.Circle>> circles=b=>{
    var result=new System.Collections.Generic.List<Rhino.Geometry.Circle>();
    foreach(var e in b.Edges){Rhino.Geometry.Circle c;if(e.TryGetCircle(out c,1e-5))result.Add(c);}return result;
};
var replacements=new System.Collections.Generic.Dictionary<Guid,Rhino.Geometry.Brep>();
foreach(var id in ids){
    var old=original[id];var cut=Rhino.Geometry.Brep.CreateBooleanDifference(new[]{old},cutters,tol);
    if(cut==null||cut.Length!=1||!cut[0].IsValid||!cut[0].IsSolid)throw new Exception("Flange/baseplate drilling failed: "+id);
    var result=cut[0];result.MergeCoplanarFaces(tol,tol);
    var zs=id==ids[0]?new[]{2.0,4.5}:new[]{0.0,2.0};
    var expectedRemoved=4*Math.PI*1.6*1.6*(zs[1]-zs[0]);
    var actualRemoved=Rhino.Geometry.VolumeMassProperties.Compute(old).Volume-Rhino.Geometry.VolumeMassProperties.Compute(result).Volume;
    if(Math.Abs(actualRemoved-expectedRemoved)>0.02)throw new Exception("Unexpected material removal: "+actualRemoved+" expected "+expectedRemoved);
    var newCircles=circles(result);
    foreach(var p in centers)foreach(var z in zs)if(!newCircles.Any(c=>c.Center.DistanceTo(new Rhino.Geometry.Point3d(p.X,p.Y,z))<1e-5&&Math.Abs(c.Radius-1.6)<1e-5&&Math.Abs(c.Normal.Z)>.99))throw new Exception("A through-hole edge is missing");
    foreach(var c in circles(old))if(!newCircles.Any(n=>n.Center.DistanceTo(c.Center)<1e-5&&Math.Abs(n.Radius-c.Radius)<1e-5&&Math.Abs(n.Normal*c.Normal)>.99))throw new Exception("An existing circular hole changed");
    if(!result.IsValid||!result.IsSolid)throw new Exception("Final solid validation failed");
    replacements[id]=result;
}
var top=replacements[ids[1]].Faces.Where(f=>Math.Abs(f.GetBoundingBox(true).Min.Z-2)<1e-5&&Math.Abs(f.GetBoundingBox(true).Max.Z-2)<1e-5).OrderByDescending(f=>f.Loops.Count).First();
if(top.Loops.Count!=17)throw new Exception("Baseplate must retain 8 motor + 4 PCB holes and gain 4 flange holes");
var backup=@"D:\myflie\ALL_CODE\swimming\vehicle_models\before_outer_flange_holes_"+Guid.NewGuid().ToString("N").Substring(0,8)+".3dm";
if(!doc.Write3dmFile(backup,new Rhino.FileIO.FileWriteOptions{UpdateDocumentPath=false,SuppressDialogBoxes=true,SuppressAllInput=true}))throw new Exception("Backup failed");
var undo=doc.BeginUndoRecord("Drill four aligned outer-flange and baseplate mounting holes");
try{
    foreach(var id in ids){
        if(!doc.Objects.Replace(id,replacements[id],false))throw new Exception("Object replacement failed");
        var a=attributes[id].Duplicate();a.SetUserString("OuterFlangeMountHoles","4 x D3.2 vertical through holes; centers X5/X275, Y10/Y100 mm; shell flange Z2..4.5 and base Z0..2; original motor/PCB holes retained");
        if(id==ids[1])a.Name="底板_280x110x2_电机8孔_PCB4孔_外壳压边4孔";
        doc.Objects.ModifyAttributes(id,a,true);
    }
    Rhino.RhinoApp.WriteLine("FLANGE_HOLES_COMPLETE centers=(5,10),(5,100),(275,10),(275,100); diameter=3.2; shellHoles=4 Z2..4.5; alignedBaseHoles=4 Z0..2; baseTotalHoles=16; existingHolesPreserved=true; solidsValid=true; backup="+backup);
}catch{foreach(var id in ids){doc.Objects.Replace(id,original[id],false);doc.Objects.ModifyAttributes(id,attributes[id],true);}throw;}
finally{doc.EndUndoRecord(undo);doc.Views.Redraw();}
