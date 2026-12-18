var doc = __rhino_doc__;
var view = doc.Views.ActiveView;
var vp = view.ActiveViewport;
var savedProjection = new Rhino.DocObjects.ViewportInfo(vp);
var savedTarget = vp.CameraTarget;
var savedMode = vp.DisplayMode;
var hidden = new System.Collections.Generic.List<Guid>();
var temporary = new System.Collections.Generic.List<Guid>();
var selected = doc.Objects.GetSelectedObjects(false, false).Select(o => o.Id).ToArray();
var folder = @"D:\myflie\ALL_CODE\swimming\vehicle_models\";
try
{
    using (var candidate = Rhino.FileIO.File3dm.Read(folder + "小车外壳_同侧双驱动轮_候选.3dm"))
    {
        foreach (var o in doc.Objects)
            if (!o.IsDeleted && !o.IsHidden && doc.Objects.Hide(o.Id, true)) hidden.Add(o.Id);
        var ghost = Rhino.Display.DisplayModeDescription.FindByName("Ghosted");
        if (ghost != null) vp.DisplayMode = ghost;
        foreach (var source in candidate.Objects)
        {
            if (source.Id.ToString() == "6a7b1ebe-401f-43d1-92f3-3be5f70767a1" || source.Id.ToString() == "99a66fe6-a4b0-407d-8f7f-288791f55ecb") continue;
            var attr = new Rhino.DocObjects.ObjectAttributes();
            attr.Name = "TEMP_LAYOUT_" + source.Name;
            attr.ColorSource = Rhino.DocObjects.ObjectColorSource.ColorFromObject;
            attr.ObjectColor = source.Name.Contains("外壳") ? System.Drawing.Color.FromArgb(70,145,150)
                : source.Name.Contains("支架") ? System.Drawing.Color.FromArgb(45,48,52)
                : source.Name.Contains("PCB") ? System.Drawing.Color.FromArgb(45,150,80)
                : System.Drawing.Color.FromArgb(145,150,155);
            var id = source.Geometry is Rhino.Geometry.Brep b ? doc.Objects.AddBrep(b, attr)
                : source.Geometry is Rhino.Geometry.GeometryBase g ? doc.Objects.Add(g, attr) : Guid.Empty;
            if (id != Guid.Empty) temporary.Add(id);
        }
        var textAttr = new Rhino.DocObjects.ObjectAttributes { Name = "TEMP_LAYOUT_LABEL" };
        textAttr.ColorSource = Rhino.DocObjects.ObjectColorSource.ColorFromObject;
        textAttr.ObjectColor = System.Drawing.Color.FromArgb(35,55,65);
        var label = new Rhino.Geometry.TextDot("PCB定位板为示意；双驱动轮同侧前后布置；支架底脚在底板下", new Rhino.Geometry.Point3d(140,55,113));
        label.FontFace = "Microsoft YaHei"; label.FontHeight = 13;
        temporary.Add(doc.Objects.AddTextDot(label, textAttr));
        var shaded = Rhino.Display.DisplayModeDescription.FindByName("Shaded");
        if (shaded != null) vp.DisplayMode = shaded;
        vp.ChangeToParallelProjection(true);
        vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,55,40), new Rhino.Geometry.Point3d(-210,420,205));
        vp.CameraUp = Rhino.Geometry.Vector3d.ZAxis;
        vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-25,-18,-16),new Rhino.Geometry.Point3d(305,135,125)));
        doc.Views.Redraw();
        var capture = new Rhino.Display.ViewCapture { Width=1600, Height=1050, ScaleScreenItems=false, DrawGrid=false, DrawAxes=false, DrawGridAxes=false, TransparentBackground=false };
        using (var image=capture.CaptureToBitmap(view))
        {
            if(image==null) throw new Exception("Assembly preview capture failed.");
            image.Save(folder+"小车_同侧双驱动轮_布局预览.png",System.Drawing.Imaging.ImageFormat.Png);
        }
        foreach (var id in temporary.ToArray()) if (id!=Guid.Empty) doc.Objects.Delete(id,true);
        temporary.Clear();
        foreach (var id in hidden) doc.Objects.Show(id,true);
        hidden.Clear();
        foreach (var o in doc.Objects)
            if (!o.IsDeleted && !o.IsHidden && doc.Objects.Hide(o.Id,true)) hidden.Add(o.Id);
        foreach (var source in candidate.Objects.Where(o=>o.Name.Contains("底板_") || o.Name.Contains("支架_")))
        {
            var attr = new Rhino.DocObjects.ObjectAttributes { Name="TEMP_BOTTOM_"+source.Name };
            attr.ColorSource=Rhino.DocObjects.ObjectColorSource.ColorFromObject;
            attr.ObjectColor=source.Name.Contains("支架")?System.Drawing.Color.FromArgb(45,48,52):System.Drawing.Color.FromArgb(135,145,150);
            var id=doc.Objects.AddBrep((Rhino.Geometry.Brep)source.Geometry,attr);
            if(id!=Guid.Empty) temporary.Add(id);
        }
        if (shaded != null) vp.DisplayMode = shaded;
        vp.SetCameraLocations(new Rhino.Geometry.Point3d(140,55,0),new Rhino.Geometry.Point3d(140,55,-450));
        vp.CameraUp=Rhino.Geometry.Vector3d.YAxis;
        vp.ChangeToParallelProjection(true);
        vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-25,-45,-20),new Rhino.Geometry.Point3d(305,155,10)));
        doc.Views.Redraw();
        using (var image=capture.CaptureToBitmap(view))
        {
            if(image==null) throw new Exception("Bottom plate preview capture failed.");
            image.Save(folder+"小车底板_电机支架新孔位_底视图.png",System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
finally
{
    foreach(var id in temporary) if(id!=Guid.Empty) doc.Objects.Delete(id,true);
    foreach(var id in hidden) doc.Objects.Show(id,true);
    vp.SetViewProjection(savedProjection,false);
    vp.SetCameraTarget(savedTarget,false);
    vp.DisplayMode=savedMode;
    foreach(var id in selected) doc.Objects.Select(id);
    savedProjection.Dispose();
    doc.Views.Redraw();
}
