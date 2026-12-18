var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");Rhino.Geometry.Brep candidate=null;
using(var f=Rhino.FileIO.File3dm.Read(root+"mathematical_ear_redesign_candidate.3dm"))foreach(var o in f.Objects)if(o.Geometry is Rhino.Geometry.Brep b){candidate=b.DuplicateBrep();break;}
var temp=d.Objects.AddBrep(candidate,d.Objects.FindId(id).Attributes.Duplicate());
try{
 d.Objects.Hide(id,true);var ob=d.Objects.FindId(temp);var mp=new Rhino.Geometry.MeshingParameters{MaximumEdgeLength=.7,Tolerance=.002,RefineGrid=true,JaggedSeams=false};ob.CreateMeshes(Rhino.Geometry.MeshType.Render,mp,false);
 foreach(var face in ((Rhino.Geometry.Brep)ob.Geometry).Faces){var mesh=face.GetMesh(Rhino.Geometry.MeshType.Render);if(mesh==null)continue;mesh.VertexColors.CreateMonotoneMesh(face.PerFaceColor.IsEmpty?System.Drawing.Color.FromArgb(205,218,224):face.PerFaceColor);face.SetMesh(Rhino.Geometry.MeshType.Render,mesh);}
 var v=d.Views.ActiveView;var vp=v.ActiveViewport;vp.DisplayMode=Rhino.Display.DisplayModeDescription.GetDisplayModes().First(m=>m.EnglishName=="Shaded");vp.ChangeToParallelProjection(true);vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,-5,32),new Rhino.Geometry.Point3d(225,-210,130));vp.CameraUp=Rhino.Geometry.Vector3d.ZAxis;
 vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(100,-45,0),new Rhino.Geometry.Point3d(180,15,65)));v.Redraw();Rhino.RhinoApp.Wait();
 using(var bmp=new Rhino.Display.ViewCapture{Width=1400,Height=1000,DrawGrid=false,DrawAxes=false,DrawGridAxes=false}.CaptureToBitmap(v))bmp.Save(root+"math_ear_redesign_side.png");
 vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,-8,25),new Rhino.Geometry.Point3d(140,-8,240));vp.CameraUp=Rhino.Geometry.Vector3d.YAxis;vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(101,-46,0),new Rhino.Geometry.Point3d(179,13,58)));v.Redraw();Rhino.RhinoApp.Wait();
 using(var bmp=new Rhino.Display.ViewCapture{Width=1300,Height=1000,DrawGrid=false,DrawAxes=false,DrawGridAxes=false}.CaptureToBitmap(v))bmp.Save(root+"math_ear_redesign_top.png");
}finally{d.Objects.Delete(temp,true);d.Objects.Show(id,true);d.Views.Redraw();}
