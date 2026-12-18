var doc = __rhino_doc__;
if (doc.ModelUnitSystem != Rhino.UnitSystem.Millimeters) throw new Exception("Expected millimetre units.");
var view = doc.Views.ActiveView;
var vp = view.ActiveViewport;
var savedProjection = new Rhino.DocObjects.ViewportInfo(vp);
var savedTarget = vp.CameraTarget;
var savedMode = vp.DisplayMode;
var shellId = Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var baseId = Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d");
var hidden = new System.Collections.Generic.List<Guid>();
var temporary = new System.Collections.Generic.List<Guid>();
var selected = doc.Objects.GetSelectedObjects(false, false).Select(o => o.Id).ToArray();
var shellBounds = doc.Objects.FindId(shellId).Geometry.GetBoundingBox(true);
var baseBounds = doc.Objects.FindId(baseId).Geometry.GetBoundingBox(true);
var length = baseBounds.Max.X - baseBounds.Min.X;
var width = baseBounds.Max.Y - baseBounds.Min.Y;
var height = shellBounds.Max.Z - baseBounds.Min.Z;
var shellWidth = shellBounds.Max.Y - shellBounds.Min.Y;
var shellHeight = shellBounds.Max.Z - shellBounds.Min.Z;
var attrs = new Rhino.DocObjects.ObjectAttributes();
attrs.Name = "TEMP_SHELL_OVERALL_DIMENSION";
attrs.LayerIndex = doc.Layers.CurrentLayerIndex;
attrs.ColorSource = Rhino.DocObjects.ObjectColorSource.ColorFromObject;
attrs.ObjectColor = System.Drawing.Color.FromArgb(35, 35, 40);
Action<Rhino.Geometry.Plane, Rhino.Geometry.Point2d, Rhino.Geometry.Point2d, Rhino.Geometry.Point2d> dimension =
    (plane, first, second, line) =>
{
    var dim = new Rhino.Geometry.LinearDimension(plane, first, second, line);
    dim.DimensionStyleId = doc.DimStyles.Current.Id;
    dim.Aligned = false;
    dim.TextHeight = 5.2;
    dim.ArrowSize = 3.2;
    temporary.Add(doc.Objects.AddLinearDimension(dim, attrs));
};
Action<string, Rhino.Geometry.Point3d> label = (text, point) =>
{
    var dot = new Rhino.Geometry.TextDot(text, point);
    dot.FontFace = "Microsoft YaHei";
    dot.FontHeight = 19;
    var at = attrs.Duplicate();
    at.ObjectColor = System.Drawing.Color.FromArgb(26, 60, 85);
    temporary.Add(doc.Objects.AddTextDot(dot, at));
};
Action clear = () =>
{
    foreach (var id in temporary) if (id != Guid.Empty) doc.Objects.Delete(id, true);
    temporary.Clear();
};
try
{
    foreach (var obj in doc.Objects)
        if (!obj.IsDeleted && !obj.IsHidden && obj.Id != shellId && obj.Id != baseId && doc.Objects.Hide(obj.Id, true))
            hidden.Add(obj.Id);
    doc.Objects.UnselectAll();
    var shaded = Rhino.Display.DisplayModeDescription.FindByName("Shaded");
    if (shaded != null) vp.DisplayMode = shaded;
    var capture = new Rhino.Display.ViewCapture
    {
        Width = 1600, Height = 1050, ScaleScreenItems = false,
        DrawGrid = false, DrawAxes = false, DrawGridAxes = false, TransparentBackground = false
    };
    // Three independent planes show the actual body length, width, and total height including the plate.
    dimension(Rhino.Geometry.Plane.WorldXY,
        new Rhino.Geometry.Point2d(0, 0), new Rhino.Geometry.Point2d(length, 0),
        new Rhino.Geometry.Point2d(length / 2, -66));
    dimension(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(length, 0, 0),
        Rhino.Geometry.Vector3d.YAxis, -Rhino.Geometry.Vector3d.XAxis),
        new Rhino.Geometry.Point2d(0, 0), new Rhino.Geometry.Point2d(width, 0),
        new Rhino.Geometry.Point2d(width / 2, -32));
    dimension(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0, 0, 0),
        Rhino.Geometry.Vector3d.ZAxis, -Rhino.Geometry.Vector3d.XAxis),
        new Rhino.Geometry.Point2d(0, 0), new Rhino.Geometry.Point2d(height, 0),
        new Rhino.Geometry.Point2d(height / 2, 30));
    label("外壳主体：280 × 110 × 98 mm（含现有 2 mm 底板）", new Rhino.Geometry.Point3d(140, 60, 133));
    vp.ChangeToParallelProjection(true);
    vp.SetCameraLocations(new Rhino.Geometry.Point3d(140, 35, 40), new Rhino.Geometry.Point3d(-400, -500, 330));
    vp.CameraUp = Rhino.Geometry.Vector3d.ZAxis;
    vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(
        new Rhino.Geometry.Point3d(-44, -80, -8), new Rhino.Geometry.Point3d(330, 120, 145)));
    doc.Views.Redraw();
    using (var image = capture.CaptureToBitmap(view))
    {
        if (image == null) throw new Exception("Cannot capture the dimensioned isometric view.");
        image.Save(@"D:\myflie\ALL_CODE\swimming\vehicle_models\小车外壳_整体尺寸_立体图.png", System.Drawing.Imaging.ImageFormat.Png);
    }
    clear();

    var topPlane = new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0, 0, 101), Rhino.Geometry.Vector3d.ZAxis);
    dimension(topPlane,
        new Rhino.Geometry.Point2d(0, width), new Rhino.Geometry.Point2d(length, width),
        new Rhino.Geometry.Point2d(length / 2, 142));
    dimension(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0, 0, 101),
        Rhino.Geometry.Vector3d.YAxis, -Rhino.Geometry.Vector3d.XAxis),
        new Rhino.Geometry.Point2d(0, 0), new Rhino.Geometry.Point2d(width, 0),
        new Rhino.Geometry.Point2d(width / 2, 23));
    dimension(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0, shellBounds.Min.Y, 101),
        Rhino.Geometry.Vector3d.YAxis, -Rhino.Geometry.Vector3d.XAxis),
        new Rhino.Geometry.Point2d(0, -140), new Rhino.Geometry.Point2d(shellWidth, -234),
        new Rhino.Geometry.Point2d(shellWidth / 2, -315));
    label("俯视图：主体宽 110；含夹持座及嵌合边的包络宽 155.5 mm", new Rhino.Geometry.Point3d(140, 163, 101));
    vp.SetCameraLocations(new Rhino.Geometry.Point3d(140, 50, 40), new Rhino.Geometry.Point3d(140, 50, 540));
    vp.CameraUp = Rhino.Geometry.Vector3d.YAxis;
    vp.ChangeToParallelProjection(true);
    vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(
        new Rhino.Geometry.Point3d(-38, -57, 0), new Rhino.Geometry.Point3d(337, 180, 106)));
    doc.Views.Redraw();
    using (var image = capture.CaptureToBitmap(view))
    {
        if (image == null) throw new Exception("Cannot capture the dimensioned top view.");
        image.Save(@"D:\myflie\ALL_CODE\swimming\vehicle_models\小车外壳_整体尺寸_俯视图.png", System.Drawing.Imaging.ImageFormat.Png);
    }
    clear();
    dimension(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0, -45, 0),
        Rhino.Geometry.Vector3d.XAxis, Rhino.Geometry.Vector3d.ZAxis),
        new Rhino.Geometry.Point2d(0, 0), new Rhino.Geometry.Point2d(length, 0),
        new Rhino.Geometry.Point2d(length / 2, -23));
    dimension(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(length, -45, 0),
        Rhino.Geometry.Vector3d.ZAxis, -Rhino.Geometry.Vector3d.XAxis),
        new Rhino.Geometry.Point2d(0, 0), new Rhino.Geometry.Point2d(height, 0),
        new Rhino.Geometry.Point2d(height / 2, -25));
    label("侧视图：总高 98 mm（含底板 2 mm）；外壳自身高 96 mm", new Rhino.Geometry.Point3d(140, -45, 122));
    vp.SetCameraLocations(new Rhino.Geometry.Point3d(140, 10, 45), new Rhino.Geometry.Point3d(140, -600, 45));
    vp.CameraUp = Rhino.Geometry.Vector3d.ZAxis;
    vp.ChangeToParallelProjection(true);
    vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(
        new Rhino.Geometry.Point3d(-70, -45, -60), new Rhino.Geometry.Point3d(370, 114, 165)));
    doc.Views.Redraw();
    using (var image = capture.CaptureToBitmap(view))
    {
        if (image == null) throw new Exception("Cannot capture the dimensioned side view.");
        image.Save(@"D:\myflie\ALL_CODE\swimming\vehicle_models\小车外壳_整体尺寸_侧视图.png", System.Drawing.Imaging.ImageFormat.Png);
    }
    Rhino.RhinoApp.WriteLine("DIMENSION_VIEWS_READY body=" + length + "x" + width + "x" + height
        + " shellEnvelope=" + (shellBounds.Max.X - shellBounds.Min.X) + "x" + shellWidth + "x" + shellHeight
        + " baseThickness=" + (baseBounds.Max.Z - baseBounds.Min.Z));
}
finally
{
    clear();
    foreach (var id in hidden) doc.Objects.Show(id, true);
    vp.SetViewProjection(savedProjection, false);
    vp.SetCameraTarget(savedTarget, false);
    vp.DisplayMode = savedMode;
    foreach (var id in selected) doc.Objects.Select(id);
    savedProjection.Dispose();
    doc.Views.Redraw();
}
