var doc=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");var view=doc.Views.ActiveView;var vp=view.ActiveViewport;
var oldView=new Rhino.DocObjects.ViewportInfo(vp);var oldTarget=vp.CameraTarget;var oldMode=vp.DisplayMode;var hidden=doc.Objects.FindId(id).IsHidden;Guid temp=Guid.Empty;
var mode=Rhino.Display.DisplayModeDescription.FindByName("小车_圆润造型预览");
if(mode==null){var m=Rhino.Display.DisplayModeDescription.FindByName("Shaded");var newId=Rhino.Display.DisplayModeDescription.CopyDisplayMode(m.Id,"小车_圆润造型预览");mode=Rhino.Display.DisplayModeDescription.GetDisplayMode(newId);}
mode.DisplayAttributes.ShowSurfaceEdges=false;mode.DisplayAttributes.ShowTangentEdges=false;mode.DisplayAttributes.ShowIsoCurves=false;mode.DisplayAttributes.ShowMeshEdges=false;mode.DisplayAttributes.UseCustomObjectColor=false;mode.DisplayAttributes.FrontOverrideObjectColor=false;
Rhino.Display.DisplayModeDescription.UpdateDisplayMode(mode);
try{
    using(var file=Rhino.FileIO.File3dm.Read(root+"streamlined_styled_candidate.3dm")){var source=file.Objects.First(o=>o!=null&&o.Id==id);var a=source.Attributes.Duplicate();a.ObjectId=Guid.NewGuid();a.LayerIndex=doc.Objects.FindId(id).Attributes.LayerIndex;temp=doc.Objects.AddBrep((Rhino.Geometry.Brep)source.Geometry,a);if(temp==Guid.Empty)throw new Exception("Preview add failed");}
    doc.Objects.Hide(id,true);vp.DisplayMode=mode;vp.ChangeToParallelProjection(true);
    var cap=new Rhino.Display.ViewCapture{Width=1500,Height=950,ScaleScreenItems=false,DrawGrid=false,DrawAxes=false,DrawGridAxes=false};
    foreach(var kind in new[]{"drive","side","top"}){
        if(kind=="drive")vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,35,40),new Rhino.Geometry.Point3d(-160,400,220));
        else if(kind=="side")vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,55,45),new Rhino.Geometry.Point3d(140,600,45));
        else vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,35,0),new Rhino.Geometry.Point3d(140,35,500));
        vp.CameraUp=kind=="top"?Rhino.Geometry.Vector3d.YAxis:Rhino.Geometry.Vector3d.ZAxis;
        var bb=kind=="drive"?new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-65,-48,-45),new Rhino.Geometry.Point3d(345,118,110)):new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-130,-120,-20),new Rhino.Geometry.Point3d(410,190,130));
        vp.ZoomBoundingBox(bb);doc.Views.Redraw();
        using(var bmp=cap.CaptureToBitmap(view)){if(bmp==null)throw new Exception("Preview capture failed");bmp.Save(root+"streamlined_styled_"+kind+".png",System.Drawing.Imaging.ImageFormat.Png);}
    }
}finally{if(temp!=Guid.Empty)doc.Objects.Delete(temp,true);if(!hidden)doc.Objects.Show(id,true);vp.SetViewProjection(oldView,false);vp.SetCameraTarget(oldTarget,false);vp.DisplayMode=oldMode;oldView.Dispose();doc.Views.Redraw();}
