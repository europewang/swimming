var doc=__rhino_doc__;
var view=doc.Views.ActiveView;var vp=view.ActiveViewport;
var oldView=new Rhino.DocObjects.ViewportInfo(vp);var oldTarget=vp.CameraTarget;var oldMode=vp.DisplayMode;
var hidden=new System.Collections.Generic.List<Guid>();
var shellId=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var plateId=Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d");
var bracketIds=new[]{Guid.Parse("565e7ac4-8c49-4fb8-87e9-46c38ea8faa5"),Guid.Parse("9c72c415-1024-4f04-8044-b50aab8ff31e")};
try {
    var keep=new System.Collections.Generic.HashSet<Guid>(bracketIds.Concat(new[]{shellId,plateId}));
    foreach(var o in doc.Objects)if(!o.IsDeleted&&!o.IsHidden&&!keep.Contains(o.Id)&&doc.Objects.Hide(o.Id,true))hidden.Add(o.Id);
    var mode=Rhino.Display.DisplayModeDescription.FindByName("Shaded");if(mode!=null)vp.DisplayMode=mode;
    vp.ChangeToParallelProjection(true);
    var cap=new Rhino.Display.ViewCapture{Width=1400,Height=650,ScaleScreenItems=false,DrawGrid=false,DrawAxes=false,DrawGridAxes=false,TransparentBackground=false};
    foreach(var side in new[]{1,-1}){
        if(side<0)foreach(var id in bracketIds)doc.Objects.Hide(id,true);
        vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,55,46),new Rhino.Geometry.Point3d(140,side>0?600:-500,46));vp.CameraUp=Rhino.Geometry.Vector3d.ZAxis;
        vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-8,side>0?107:-1,-9),new Rhino.Geometry.Point3d(288,side>0?115:3,106)));
        doc.Views.Redraw();
        using(var bmp=cap.CaptureToBitmap(view)){if(bmp==null)throw new Exception("Capture failed");bmp.Save(@"D:\myflie\ALL_CODE\swimming\vehicle_models\"+(side>0?"motor_layout_corrected_drive_side.png":"motor_layout_corrected_closed_side.png"),System.Drawing.Imaging.ImageFormat.Png);}
    }
}finally{
    foreach(var id in bracketIds)doc.Objects.Show(id,true);
    foreach(var id in hidden)doc.Objects.Show(id,true);
    vp.SetViewProjection(oldView,false);vp.SetCameraTarget(oldTarget,false);vp.DisplayMode=oldMode;oldView.Dispose();doc.Views.Redraw();
}
