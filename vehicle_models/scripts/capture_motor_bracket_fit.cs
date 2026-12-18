var doc = __rhino_doc__;
var view = doc.Views.ActiveView;
var vp = view.ActiveViewport;
var originalProjection = new Rhino.DocObjects.ViewportInfo(vp);
var originalTarget = vp.CameraTarget;
var originalMode = vp.DisplayMode;
var hidden = new System.Collections.Generic.HashSet<Guid>();
var selected = doc.Objects.GetSelectedObjects(false, false).Select(o => o.Id).ToArray();
var plateId = Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d");
var shellId = Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var bracketIds = doc.Objects.Where(o => !o.IsDeleted && (o.Attributes.Name ?? "").StartsWith("电机支架_"))
    .Select(o => o.Id).ToArray();
if (bracketIds.Length != 2) throw new Exception("Expected two fitted motor brackets.");
var keep = new System.Collections.Generic.HashSet<Guid>(bracketIds) { plateId };
try
{
    foreach (var obj in doc.Objects)
        if (!obj.IsDeleted && !obj.IsHidden && !keep.Contains(obj.Id) && doc.Objects.Hide(obj.Id, true)) hidden.Add(obj.Id);
    doc.Objects.UnselectAll();
    var shaded = Rhino.Display.DisplayModeDescription.FindByName("Shaded");
    if (shaded != null) vp.DisplayMode = shaded;
    vp.ChangeToPerspectiveProjection(true, 50);
    vp.SetCameraLocations(new Rhino.Geometry.Point3d(234, 55, 22), new Rhino.Geometry.Point3d(340, -200, 220));
    vp.CameraUp = Rhino.Geometry.Vector3d.ZAxis;
    vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(
        new Rhino.Geometry.Point3d(207, -8, 0), new Rhino.Geometry.Point3d(262, 118, 55)));
    doc.Views.Redraw();
    var capture = new Rhino.Display.ViewCapture
    {
        Width = 1400, Height = 900, ScaleScreenItems = false,
        DrawGrid = false, DrawAxes = false, DrawGridAxes = false, TransparentBackground = false
    };
    using (var bitmap = capture.CaptureToBitmap(view))
    {
        if (bitmap == null) throw new Exception("Cannot capture the bolt alignment view.");
        bitmap.Save(@"D:\myflie\ALL_CODE\swimming\vehicle_models\电机支架_底板孔位对齐.png", System.Drawing.Imaging.ImageFormat.Png);
    }
    if (hidden.Contains(shellId)) { doc.Objects.Show(shellId, true); hidden.Remove(shellId); }
    vp.SetCameraLocations(new Rhino.Geometry.Point3d(234, 0, 27), new Rhino.Geometry.Point3d(335, -150, 105));
    vp.CameraUp = Rhino.Geometry.Vector3d.ZAxis;
    vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(
        new Rhino.Geometry.Point3d(209, -5, 0), new Rhino.Geometry.Point3d(260, 8, 55)));
    doc.Views.Redraw();
    using (var bitmap = capture.CaptureToBitmap(view))
    {
        if (bitmap == null) throw new Exception("Cannot capture the mating frame view.");
        bitmap.Save(@"D:\myflie\ALL_CODE\swimming\vehicle_models\电机支架_外壳嵌合核对.png", System.Drawing.Imaging.ImageFormat.Png);
    }
    // The opposing side receives the mirrored installation using its own four holes.
    vp.SetCameraLocations(new Rhino.Geometry.Point3d(234, 110, 27), new Rhino.Geometry.Point3d(335, 260, 105));
    vp.CameraUp = Rhino.Geometry.Vector3d.ZAxis;
    vp.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(
        new Rhino.Geometry.Point3d(209, 102, 0), new Rhino.Geometry.Point3d(260, 115, 55)));
    doc.Views.Redraw();
    using (var bitmap = capture.CaptureToBitmap(view))
    {
        if (bitmap == null) throw new Exception("Cannot capture the opposing mating frame.");
        bitmap.Save(@"D:\myflie\ALL_CODE\swimming\vehicle_models\电机支架_另一侧嵌合核对.png", System.Drawing.Imaging.ImageFormat.Png);
    }
    Rhino.RhinoApp.WriteLine("THREE_FIT_VIEWS_SAVED");
}
finally
{
    foreach (var id in hidden) doc.Objects.Show(id, true);
    vp.SetViewProjection(originalProjection, false);
    vp.SetCameraTarget(originalTarget, false);
    vp.DisplayMode = originalMode;
    foreach (var id in selected) doc.Objects.Select(id);
    originalProjection.Dispose();
    doc.Views.Redraw();
}
