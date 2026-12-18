var doc=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var view=doc.Views.ActiveView;var vp=view.ActiveViewport;
var oldView=new Rhino.DocObjects.ViewportInfo(vp);var oldTarget=vp.CameraTarget;var oldMode=vp.DisplayMode;
var replacedIds=new[]{id,Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d")};
var oldHidden=replacedIds.ToDictionary(g=>g,g=>doc.Objects.FindId(g).IsHidden);
var temps=new System.Collections.Generic.List<Guid>();
try{
    using(var file=Rhino.FileIO.File3dm.Read(root+"streamlined_shell_candidate.3dm")){
        foreach(var source in file.Objects){
            if(source==null||!(source.Geometry is Rhino.Geometry.Brep b))continue;
            var a=source.Attributes.Duplicate();a.ObjectId=Guid.NewGuid();a.LayerIndex=doc.Objects.FindId(id).Attributes.LayerIndex;
            var temp=doc.Objects.AddBrep(b,a);if(temp==Guid.Empty)throw new Exception("Preview object failed");temps.Add(temp);
        }
        if(temps.Count!=2)throw new Exception("Expected shell and extended baseplate preview");
    }
    foreach(var g in replacedIds)doc.Objects.Hide(g,true);
    vp.DisplayMode=Rhino.Display.DisplayModeDescription.FindByName("Shaded");vp.ChangeToParallelProjection(true);
    var bounds=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-65,-48,-45),new Rhino.Geometry.Point3d(345,118,110));
    var cap=new Rhino.Display.ViewCapture{Width=1500,Height=950,ScaleScreenItems=false,DrawGrid=false,DrawAxes=false,DrawGridAxes=false};
    foreach(var kind in new[]{"drive","tube","top","side"}){
        if(kind=="drive")vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,35,40),new Rhino.Geometry.Point3d(-160,400,220));
        else if(kind=="tube")vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,35,40),new Rhino.Geometry.Point3d(370,-330,210));
        else if(kind=="side")vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,55,45),new Rhino.Geometry.Point3d(140,600,45));
        else vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,35,0),new Rhino.Geometry.Point3d(140,35,500));
        vp.CameraUp=kind=="top"?Rhino.Geometry.Vector3d.YAxis:Rhino.Geometry.Vector3d.ZAxis;
        vp.ZoomBoundingBox(kind=="top"?new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-130,-120,0),new Rhino.Geometry.Point3d(410,190,110)):bounds);doc.Views.Redraw();
        using(var bmp=cap.CaptureToBitmap(view)){if(bmp==null)throw new Exception("Preview capture failed");bmp.Save(root+"streamlined_shell_preview_"+kind+".png",System.Drawing.Imaging.ImageFormat.Png);}
    }
}finally{
    foreach(var g in temps)doc.Objects.Delete(g,true);foreach(var g in replacedIds)if(!oldHidden[g])doc.Objects.Show(g,true);
    vp.SetViewProjection(oldView,false);vp.SetCameraTarget(oldTarget,false);vp.DisplayMode=oldMode;oldView.Dispose();doc.Views.Redraw();
}
