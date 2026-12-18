var doc=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var ids=new[]{Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c"),Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d")};
var source=new System.Collections.Generic.Dictionary<Guid,Rhino.Geometry.Brep>();
var sourceAttributes=new System.Collections.Generic.Dictionary<Guid,Rhino.DocObjects.ObjectAttributes>();
using(var f=Rhino.FileIO.File3dm.Read(root+"streamlined_shell_candidate.3dm")){
    foreach(var id in ids){var o=f.Objects.FirstOrDefault(o=>o!=null&&o.Id==id);
        if(o==null||!(o.Geometry is Rhino.Geometry.Brep b)||!b.IsValid||!b.IsSolid)throw new Exception("Candidate is missing or invalid: "+id);
        source[id]=b.DuplicateBrep();sourceAttributes[id]=o.Attributes.Duplicate();
    }
}
var original=ids.ToDictionary(id=>id,id=>((Rhino.Geometry.Brep)doc.Objects.FindId(id).Geometry).DuplicateBrep());
var attrs=ids.ToDictionary(id=>id,id=>doc.Objects.FindId(id).Attributes.Duplicate());
foreach(var id in ids){
    double expected;
    if(!double.TryParse(sourceAttributes[id].GetUserString("SourceVolume"),out expected)||Math.Abs(Rhino.Geometry.VolumeMassProperties.Compute(original[id]).Volume-expected)>0.01)throw new Exception("Live model changed after candidate generation; do not overwrite");
}
var others=doc.Objects.Where(o=>!o.IsDeleted&&!ids.Contains(o.Id)).ToDictionary(o=>o.Id,o=>o.Geometry.GetBoundingBox(true));
var backup=root+"before_streamlined_commit_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".3dm";
if(!doc.Write3dmFile(backup,new Rhino.FileIO.FileWriteOptions{UpdateDocumentPath=false,SuppressDialogBoxes=true,SuppressAllInput=true}))throw new Exception("Could not back up live model");
var undo=doc.BeginUndoRecord("Install 340mm smooth rounded shell and matching baseplate");
try{
    foreach(var id in ids){
        if(!doc.Objects.Replace(id,source[id],false))throw new Exception("Replacement failed");
        var a=attrs[id].Duplicate();var s=sourceAttributes[id];a.Name=s.Name;a.ColorSource=s.ColorSource;a.ObjectColor=s.ObjectColor;a.WireDensity=-1;
        var strings=s.GetUserStrings();if(strings!=null)foreach(var key in strings.AllKeys)a.SetUserString(key,strings[key]);
        a.SetUserString("OuterFlangeMountHoles","4 x D3.2; X=-25,305 Y=10,100; shell Z2..4.5, base Z0..2");
        a.SetUserString("DriveLayout","Two unchanged motor brackets; original X63.5 and234; Y113.5 upright; feet Z-2..0");
        a.SetUserString("MotorOpenings","Two arched openings at original X63.5/234 on Y110 side; radial clearance0.2; opposite side closed except original steel-tube attachment");
        if(!doc.Objects.ModifyAttributes(id,a,true))throw new Exception("Attribute update failed");
    }
    var plate=(Rhino.Geometry.Brep)doc.Objects.FindId(ids[1]).Geometry;var shell=(Rhino.Geometry.Brep)doc.Objects.FindId(ids[0]).Geometry;
    var bb=plate.GetBoundingBox(true);
    // A document-owned trimmed revolved Brep can report a stale tight box.
    var checkedShell=shell.DuplicateBrep();var shellBounds=checkedShell.GetBoundingBox(true);
    var verificationMeshes=Rhino.Geometry.Mesh.CreateFromBrep(checkedShell,Rhino.Geometry.MeshingParameters.Smooth);
    var meshTop=verificationMeshes.Max(m=>m.GetBoundingBox(true).Max.Z);
    if(Math.Abs(bb.Max.X-bb.Min.X-340)>0.001||Math.Abs(bb.Max.Y-bb.Min.Y-110)>0.001||Math.Abs(shellBounds.Max.Z-92)>0.001||Math.Abs(meshTop-92)>0.25)throw new Exception("Post-commit size check failed: plate="+bb+" shell="+shellBounds+" meshTop="+meshTop);
    var top=plate.Faces.Where(f=>Math.Abs(f.GetBoundingBox(true).Min.Z-2)<1e-5&&Math.Abs(f.GetBoundingBox(true).Max.Z-2)<1e-5).OrderByDescending(f=>f.Loops.Count).First();
    if(top.Loops.Count!=17)throw new Exception("Expected 16 through holes in baseplate");
    foreach(var pair in others){var o=doc.Objects.FindId(pair.Key);if(o==null)throw new Exception("An unrelated component is missing");var b=o.Geometry.GetBoundingBox(true);if(b.Min.DistanceTo(pair.Value.Min)>1e-6||b.Max.DistanceTo(pair.Value.Max)>1e-6)throw new Exception("An unrelated component moved");}
    if(!shell.IsValid||!shell.IsSolid||!plate.IsValid||!plate.IsSolid)throw new Exception("Post-commit valid-solid check failed");
    Rhino.RhinoApp.WriteLine("STREAMLINED_INSTALLED overallLength=340 mainWidth=110 crownZ=92 baseThickness=2; baseThroughHoles=16; otherComponentsUnchanged="+others.Count+"; validSolids=true; backup="+backup);
}catch{foreach(var id in ids){doc.Objects.Replace(id,original[id],false);doc.Objects.ModifyAttributes(id,attrs[id],true);}throw;}
finally{doc.EndUndoRecord(undo);doc.Views.Redraw();}
var vp=doc.Views.ActiveView.ActiveViewport;vp.DisplayMode=Rhino.Display.DisplayModeDescription.FindByName("Shaded");vp.ChangeToParallelProjection(true);
vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,35,40),new Rhino.Geometry.Point3d(-160,400,220));vp.CameraUp=Rhino.Geometry.Vector3d.ZAxis;
vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-65,-48,-45),new Rhino.Geometry.Point3d(345,118,110)));doc.Views.Redraw();
