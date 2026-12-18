var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var original=((Rhino.Geometry.Brep)d.Objects.FindId(id).Geometry).DuplicateBrep();
var result=original.DuplicateBrep();var black=System.Drawing.Color.FromArgb(36,49,58);
Func<Rhino.Geometry.BrepFace,bool> local=f=>{
 var box=f.DuplicateFace(false).GetBoundingBox(true);
 return box.Min.Y>75&&box.Max.Y>100&&((box.Min.X>28&&box.Max.X<99)||(box.Min.X>198&&box.Max.X<270));
};
var plane=new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0,0,9),Rhino.Geometry.Vector3d.ZAxis);
int splitCount=0;
for(int pass=0;pass<30;pass++){
 bool changed=false;
 for(int i=0;i<result.Faces.Count;i++){
  var f=result.Faces[i];if(!local(f))continue;
  var box=f.DuplicateFace(false).GetBoundingBox(true);if(box.Min.Z>=8.999||box.Max.Z<=9.001)continue;
  Rhino.Geometry.Curve[] curves;Rhino.Geometry.Point3d[] points;
  Rhino.Geometry.Intersect.Intersection.BrepPlane(f.DuplicateFace(false),plane,.0001,out curves,out points);
  if(curves==null||curves.Length==0)continue;
  var split=f.Split(curves,.001);
  if(split==null||split.Faces.Count<=result.Faces.Count)throw new Exception("Color boundary split failed at face "+i);
  result=split;splitCount++;changed=true;break;
 }
 if(!changed)break;if(pass==29)throw new Exception("Unexpected excessive color splits");
}
int painted=0;
foreach(var f in result.Faces){if(!local(f))continue;var box=f.DuplicateFace(false).GetBoundingBox(true);
 if(box.Max.Z<=9.002){f.PerFaceColor=black;painted++;}
}
if(painted==0)throw new Exception("No lower fairing faces colored");
if(!result.IsValid)result.Repair(.001);
if(!result.IsValid||!result.IsSolid)throw new Exception("Face color split damaged solid");
var oldVolume=Rhino.Geometry.VolumeMassProperties.Compute(original).Volume;
var newVolume=Rhino.Geometry.VolumeMassProperties.Compute(result).Volume;
// Surface subdivision slightly changes numerical volume integration, not the surfaces.
if(Math.Abs(oldVolume-newVolume)>.5)throw new Exception("Unexpected geometry volume change "+(newVolume-oldVolume));
foreach(var f in result.Faces){if(!local(f))continue;for(int u=1;u<4;u++)for(int v=1;v<4;v++){
 double a=f.Domain(0).ParameterAt(u/4.0),b=f.Domain(1).ParameterAt(v/4.0);if(f.IsPointOnFace(a,b)==Rhino.Geometry.PointFaceRelation.Exterior)continue;
 var p=f.PointAt(a,b);if(original.ClosestPoint(p).DistanceTo(p)>.001)throw new Exception("A sampled surface moved");
}}
if(!d.WriteFile(root+"before_black_fairing_border_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".3dm",new Rhino.FileIO.FileWriteOptions()))throw new Exception("Backup failed");
var undo=d.BeginUndoRecord("Continue graphite base border around motor fairings");try{if(!d.Objects.Replace(id,result))throw new Exception("Replace failed");}finally{d.EndUndoRecord(undo);}
d.Objects.UnselectAll();var view=d.Views.ActiveView;view.Redraw();
var cap=new Rhino.Display.ViewCapture{Width=1500,Height=950,DrawGrid=false,DrawAxes=false,DrawGridAxes=false};
using(var bmp=cap.CaptureToBitmap(view))bmp.Save(root+"motor_fairings_black_border.png",System.Drawing.Imaging.ImageFormat.Png);
Rhino.RhinoApp.WriteLine("BLACK_BORDER faces="+painted+" colorSplits="+splitCount+" valid="+result.IsValid+" solid="+result.IsSolid+" volumeDifference="+(newVolume-oldVolume));
