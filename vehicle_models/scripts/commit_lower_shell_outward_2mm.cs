var doc=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var obj=doc.Objects.FindId(id);var old=((Rhino.Geometry.Brep)obj.Geometry).DuplicateBrep();var oldAttrs=obj.Attributes.Duplicate();
Rhino.Geometry.Brep candidate;Rhino.DocObjects.ObjectAttributes attrs;
using(var file=Rhino.FileIO.File3dm.Read(root+"lower_shell_outward_2mm_candidate.3dm")){
    var source=file.Objects.First(o=>o!=null&&o.Id==id);candidate=((Rhino.Geometry.Brep)source.Geometry).DuplicateBrep();attrs=source.Attributes.Duplicate();
}
double sourceVolume;if(!double.TryParse(attrs.GetUserString("SourceVolume"),out sourceVolume)||Math.Abs(sourceVolume-Rhino.Geometry.VolumeMassProperties.Compute(old).Volume)>0.01)throw new Exception("Live shell changed; do not overwrite");
if(!candidate.IsValid||!candidate.IsSolid||Math.Abs(candidate.GetBoundingBox(true).Max.Z-old.GetBoundingBox(true).Max.Z)>0.01)throw new Exception("Candidate failed final validation");
var others=doc.Objects.Where(o=>!o.IsDeleted&&o.Id!=id).ToDictionary(o=>o.Id,o=>o.Geometry.GetBoundingBox(true));
var backup=root+"before_commit_lower_shell_2mm_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".3dm";
if(!doc.Write3dmFile(backup,new Rhino.FileIO.FileWriteOptions{UpdateDocumentPath=false,SuppressDialogBoxes=true,SuppressAllInput=true}))throw new Exception("Backup failed");
var meshing=new Rhino.Geometry.MeshingParameters{MaximumEdgeLength=2.5,MinimumEdgeLength=0.05,Tolerance=0.015,RelativeTolerance=0.01,RefineGrid=true,JaggedSeams=false,SimplePlanes=true};
foreach(var face in candidate.Faces){
    var mesh=new Rhino.Geometry.Mesh();foreach(var piece in Rhino.Geometry.Mesh.CreateFromBrep(face.DuplicateFace(false),meshing)){piece.VertexColors.CreateMonotoneMesh(face.PerFaceColor.IsEmpty?attrs.ObjectColor:face.PerFaceColor);mesh.Append(piece);}face.SetMesh(Rhino.Geometry.MeshType.Render,mesh);
}
var undo=doc.BeginUndoRecord("Add 2mm outward lower shell skin, excluding motor protrusions");
try{
    attrs.LayerIndex=oldAttrs.LayerIndex;attrs.ObjectId=id;
    if(!doc.Objects.Replace(id,candidate,false)||!doc.Objects.ModifyAttributes(id,attrs,true))throw new Exception("Shell replacement failed");
    var result=((Rhino.Geometry.Brep)doc.Objects.FindId(id).Geometry).DuplicateBrep();
    if(!result.IsValid||!result.IsSolid)throw new Exception("Installed shell is not a valid closed solid");
    foreach(var pair in others){var current=doc.Objects.FindId(pair.Key).Geometry.GetBoundingBox(true);if(current.Min.DistanceTo(pair.Value.Min)>1e-6||current.Max.DistanceTo(pair.Value.Max)>1e-6)throw new Exception("Another component moved");}
    Rhino.RhinoApp.WriteLine("LOWER_SHELL_INSTALLED offset=2mm outward; singleValidSolid=true; roofHeightUnchanged="+result.GetBoundingBox(true).Max.Z+" otherComponentsUnchanged="+others.Count+" addedVolume="+(Rhino.Geometry.VolumeMassProperties.Compute(result).Volume-sourceVolume)+" backup="+backup);
}catch{doc.Objects.Replace(id,old,false);doc.Objects.ModifyAttributes(id,oldAttrs,true);throw;}
finally{doc.EndUndoRecord(undo);doc.Objects.UnselectAll();doc.Views.Redraw();}
