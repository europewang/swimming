var doc=__rhino_doc__;
var view=doc.Views.ActiveView;var vp=view.ActiveViewport;
var oldProjection=new Rhino.DocObjects.ViewportInfo(vp);var oldTarget=vp.CameraTarget;var oldMode=vp.DisplayMode;
var hidden=new System.Collections.Generic.List<Guid>();var temp=new System.Collections.Generic.List<Guid>();
try
{
    var keep=new System.Collections.Generic.HashSet<Guid>{
        Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c"),
        Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d"),
        Guid.Parse("565e7ac4-8c49-4fb8-87e9-46c38ea8faa5"),
        Guid.Parse("9c72c415-1024-4f04-8044-b50aab8ff31e")};
    foreach(var o in doc.Objects)if(!o.IsDeleted&&!o.IsHidden&&!keep.Contains(o.Id)&&doc.Objects.Hide(o.Id,true))hidden.Add(o.Id);
    var attr=new Rhino.DocObjects.ObjectAttributes{Name="TEMP_square_port_locator"};attr.ColorSource=Rhino.DocObjects.ObjectColorSource.ColorFromObject;attr.ObjectColor=System.Drawing.Color.Red;
    var ring=new Rhino.Geometry.Circle(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(63.5,111,17),Rhino.Geometry.Vector3d.YAxis),22).ToNurbsCurve();temp.Add(doc.Objects.AddCurve(ring,attr));
    var dot=new Rhino.Geometry.TextDot("原有方口约 x=48–79 mm（请确认是否指这里）",new Rhino.Geometry.Point3d(63.5,111,55));dot.FontFace="Microsoft YaHei";dot.FontHeight=16;temp.Add(doc.Objects.AddTextDot(dot,attr));
    var shaded=Rhino.Display.DisplayModeDescription.FindByName("Shaded");if(shaded!=null)vp.DisplayMode=shaded;
    vp.ChangeToParallelProjection(true);vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,55,40),new Rhino.Geometry.Point3d(140,520,40));vp.CameraUp=Rhino.Geometry.Vector3d.ZAxis;
    vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-25,104,-10),new Rhino.Geometry.Point3d(305,116,105)));
    doc.Views.Redraw();
    var cap=new Rhino.Display.ViewCapture{Width=1600,Height=900,ScaleScreenItems=false,DrawGrid=false,DrawAxes=false,DrawGridAxes=false,TransparentBackground=false};
    using(var image=cap.CaptureToBitmap(view)){if(image==null)throw new Exception("Could not capture the side-port check.");image.Save(@"D:\myflie\ALL_CODE\swimming\vehicle_models\小车外壳_原方口位置确认.png",System.Drawing.Imaging.ImageFormat.Png);}
}
finally
{
    foreach(var id in temp)if(id!=Guid.Empty)doc.Objects.Delete(id,true);foreach(var id in hidden)doc.Objects.Show(id,true);
    vp.SetViewProjection(oldProjection,false);vp.SetCameraTarget(oldTarget,false);vp.DisplayMode=oldMode;oldProjection.Dispose();doc.Views.Redraw();
}
