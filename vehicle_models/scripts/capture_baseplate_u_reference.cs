var doc = __rhino_doc__;
var plateId = Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d");
var view = doc.Views.ActiveView;
var vp = view.ActiveViewport;
var savedProjection = new Rhino.DocObjects.ViewportInfo(vp);
var savedTarget = vp.CameraTarget;
var hidden = new System.Collections.Generic.List<Guid>();
var temporary = new System.Collections.Generic.List<Guid>();
var selected = doc.Objects.GetSelectedObjects(false, false).Select(o => o.Id).ToArray();
try
{
    foreach (var obj in doc.Objects)
        if (!obj.IsDeleted && !obj.IsHidden && obj.Id != plateId && doc.Objects.Hide(obj.Id, true))
            hidden.Add(obj.Id);
    doc.Objects.UnselectAll();
    var red = new Rhino.DocObjects.ObjectAttributes();
    red.LayerIndex = doc.Layers.CurrentLayerIndex;
    red.ColorSource = Rhino.DocObjects.ObjectColorSource.ColorFromObject;
    red.ObjectColor = System.Drawing.Color.FromArgb(230, 32, 32);
    red.PlotColorSource = Rhino.DocObjects.ObjectPlotColorSource.PlotColorFromObject;
    red.PlotColor = red.ObjectColor;
    red.Name = "TEMP_U_REFERENCE_MARKUP";
    const double left = 68.2357361373555;
    const double right = 157.17042972016708;
    using (var source = Rhino.FileIO.File3dm.Read(@"D:\myflie\ALL_CODE\swimming\vehicle_models\小车底板_源模型导入.3dm"))
    {
        var count = 0;
        foreach (var obj in source.Objects)
        {
            var line = obj.Geometry as Rhino.Geometry.LineCurve;
            if (line == null) continue;
            var a = line.PointAtStart;
            var b = line.PointAtEnd;
            Func<double, bool> atEdge = x => Math.Abs(x - left) < 1e-6 || Math.Abs(x - right) < 1e-6;
            if (!atEdge(a.X) || !atEdge(b.X)) continue;
            var curve = line.DuplicateCurve();
            curve.Transform(Rhino.Geometry.Transform.Translation(15, 0, 2.1));
            temporary.Add(doc.Objects.AddCurve(curve, red));
            count++;
        }
        if (count != 6) throw new Exception("Expected exactly six original U-outline segments.");
    }
    var centerX = (left + right) / 2 + 15;
    foreach (var centerY in new[] { (60.55899842486441 + 110) / 2, 47.20700821715765 / 2 })
    {
        var ellipse = new Rhino.Geometry.Ellipse(
            new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(centerX, centerY, 2.2), Rhino.Geometry.Vector3d.ZAxis),
            51, 27);
        temporary.Add(doc.Objects.AddCurve(ellipse.ToNurbsCurve(), red));
    }
    var upperLabel = new Rhino.Geometry.TextDot("A 上侧 U 形线（尚未切除）",
        new Rhino.Geometry.Point3d(centerX, 119, 2.2));
    upperLabel.FontFace = "Microsoft YaHei";
    upperLabel.FontHeight = 19;
    temporary.Add(doc.Objects.AddTextDot(upperLabel, red));
    var lowerLabel = new Rhino.Geometry.TextDot("B 下侧 U 形线（尚未切除）",
        new Rhino.Geometry.Point3d(centerX, -9, 2.2));
    lowerLabel.FontFace = "Microsoft YaHei";
    lowerLabel.FontHeight = 19;
    temporary.Add(doc.Objects.AddTextDot(lowerLabel, red));

    vp.SetCameraLocations(new Rhino.Geometry.Point3d(140, 55, 1), new Rhino.Geometry.Point3d(140, 55, 501));
    vp.CameraUp = Rhino.Geometry.Vector3d.YAxis;
    vp.ChangeToParallelProjection(true);
    vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(
        new Rhino.Geometry.Point3d(-15, -22, 0), new Rhino.Geometry.Point3d(295, 132, 3)));
    doc.Views.Redraw();
    var capture = new Rhino.Display.ViewCapture
    {
        Width = 1500,
        Height = 850,
        ScaleScreenItems = false,
        DrawGrid = false,
        DrawAxes = false,
        DrawGridAxes = false,
        TransparentBackground = false
    };
    using (var bitmap = capture.CaptureToBitmap(view))
    {
        if (bitmap == null) throw new Exception("Cannot capture the U-reference view.");
        bitmap.Save(@"D:\myflie\ALL_CODE\swimming\vehicle_models\小车底板_U形辅助线_红圈位置.png",
            System.Drawing.Imaging.ImageFormat.Png);
    }
    Rhino.RhinoApp.WriteLine("U_REFERENCE_CAPTURED originalSegments=6 upperDepth=49.44100157513559 lowerDepth=47.20700821715765 width=88.93469358281158");
}
finally
{
    foreach (var id in temporary) if (id != Guid.Empty) doc.Objects.Delete(id, true);
    foreach (var id in hidden) doc.Objects.Show(id, true);
    vp.SetViewProjection(savedProjection, false);
    vp.SetCameraTarget(savedTarget, false);
    foreach (var id in selected) doc.Objects.Select(id);
    savedProjection.Dispose();
    doc.Views.Redraw();
}
