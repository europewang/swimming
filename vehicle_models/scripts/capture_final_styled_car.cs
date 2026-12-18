var doc=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var view=doc.Views.ActiveView;var vp=view.ActiveViewport;
var oldView=new Rhino.DocObjects.ViewportInfo(vp);var oldTarget=vp.CameraTarget;var oldMode=vp.DisplayMode;
var hidden=new System.Collections.Generic.List<Guid>();var temporary=new System.Collections.Generic.List<Guid>();
var mode=Rhino.Display.DisplayModeDescription.FindByName("Shaded");
mode.DisplayAttributes.XrayAllObjects=false;mode.DisplayAttributes.DisableTransparency=true;mode.DisplayAttributes.ShadeVertexColors=true;mode.DisplayAttributes.ShowSurfaceEdges=false;mode.DisplayAttributes.ShowMeshEdges=false;mode.DisplayAttributes.ShowIsoCurves=false;
Rhino.Display.DisplayModeDescription.UpdateDisplayMode(mode);
try{
    var objects=doc.Objects.Where(o=>!o.IsDeleted&&!o.IsHidden&&o.Geometry is Rhino.Geometry.Brep).ToArray();
    foreach(var obj in objects){
        var brep=((Rhino.Geometry.Brep)obj.Geometry).DuplicateBrep();var display=new Rhino.Geometry.Mesh();
        foreach(var face in brep.Faces){
            var color=face.PerFaceColor.IsEmpty?obj.Attributes.ObjectColor:face.PerFaceColor;
            foreach(var mesh in Rhino.Geometry.Mesh.CreateFromBrep(face.DuplicateFace(false),Rhino.Geometry.MeshingParameters.Smooth)){mesh.VertexColors.CreateMonotoneMesh(color);display.Append(mesh);}
        }
        var a=new Rhino.DocObjects.ObjectAttributes{Name="TEMP_CAD_COLOR_PREVIEW",ColorSource=Rhino.DocObjects.ObjectColorSource.ColorFromObject,ObjectColor=System.Drawing.Color.White};a.SetDisplayModeOverride(mode);
        var id=doc.Objects.AddMesh(display,a);if(id==Guid.Empty)throw new Exception("Cannot create CAD-color preview mesh");temporary.Add(id);
        if(doc.Objects.Hide(obj.Id,true))hidden.Add(obj.Id);
    }
    vp.DisplayMode=mode;vp.ChangeToParallelProjection(true);
    foreach(var kind in new[]{"perspective","end","side"}){
        Rhino.Geometry.BoundingBox bounds;int width,height;
        if(kind=="perspective"){
            vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,35,40),new Rhino.Geometry.Point3d(-160,400,220));vp.CameraUp=Rhino.Geometry.Vector3d.ZAxis;
            bounds=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-50,-48,-40),new Rhino.Geometry.Point3d(330,118,105));width=1500;height=950;
        }else if(kind=="end"){
            vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,55,45),new Rhino.Geometry.Point3d(-500,55,45));vp.CameraUp=Rhino.Geometry.Vector3d.ZAxis;
            bounds=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-40,-30,-15),new Rhino.Geometry.Point3d(320,140,115));width=1000;height=900;
        }else{
            vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,55,45),new Rhino.Geometry.Point3d(140,600,45));vp.CameraUp=Rhino.Geometry.Vector3d.ZAxis;
            bounds=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-100,-48,-35),new Rhino.Geometry.Point3d(380,118,125));width=1500;height=800;
        }
        vp.ZoomBoundingBox(bounds);vp.DisplayMode=mode;doc.Views.Redraw();
        var capture=new Rhino.Display.ViewCapture{Width=width,Height=height,ScaleScreenItems=false,DrawGrid=false,DrawAxes=false,DrawGridAxes=false};
        using(var bmp=capture.CaptureToBitmap(view)){if(bmp==null)throw new Exception("Cannot capture final view");bmp.Save(root+"car_340_smooth_"+kind+".png",System.Drawing.Imaging.ImageFormat.Png);}
    }
}finally{
    foreach(var id in temporary)doc.Objects.Delete(id,true);foreach(var id in hidden)doc.Objects.Show(id,true);
    vp.SetViewProjection(oldView,false);vp.SetCameraTarget(oldTarget,false);vp.DisplayMode=oldMode;oldView.Dispose();doc.Views.Redraw();
}
