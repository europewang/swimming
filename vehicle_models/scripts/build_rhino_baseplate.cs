var doc = __rhino_doc__;
var oldId = Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d");
var oldObject = doc.Objects.FindId(oldId);
if (oldObject == null) throw new Exception("Existing baseplate not found.");
var target = oldObject.Geometry.GetBoundingBox(true);
var targetLength = target.Max.X - target.Min.X;
var targetWidth = target.Max.Y - target.Min.Y;
var thickness = target.Max.Z - target.Min.Z;
var folder = @"D:\myflie\ALL_CODE\swimming\vehicle_models\";
using (var sourceFile = Rhino.FileIO.File3dm.Read(folder + "小车底板_源模型导入.3dm"))
{
    var curves = sourceFile.Objects.Select(o => o.Geometry as Rhino.Geometry.Curve)
        .Where(c => c != null).ToArray();
    var cornerArcs = curves.OfType<Rhino.Geometry.ArcCurve>()
        .Where(c => !c.IsClosed && Math.Abs(c.Radius - 10) < 1e-6).ToArray();
    if (cornerArcs.Length != 4) throw new Exception("Expected four original R10 outside corners.");
    var sourceBounds = Rhino.Geometry.BoundingBox.Empty;
    foreach (var c in cornerArcs) sourceBounds.Union(c.GetBoundingBox(true));
    var sourceLength = sourceBounds.Max.X - sourceBounds.Min.X;
    var sourceWidth = sourceBounds.Max.Y - sourceBounds.Min.Y;
    if (Math.Abs(sourceWidth - targetWidth) > 1e-6)
        throw new Exception("Source width does not match the existing baseplate.");
    var extension = (targetLength - sourceLength) / 2;
    if (extension < 0) throw new Exception("The current baseplate is shorter than the source.");
    var align = Rhino.Geometry.Transform.Translation(
        target.Center.X - sourceBounds.Center.X,
        target.Center.Y - sourceBounds.Center.Y,
        target.Min.Z - sourceBounds.Min.Z);

    var slotArcs = curves.OfType<Rhino.Geometry.ArcCurve>()
        .Where(c => !c.IsClosed && Math.Abs(c.Radius - 3) < 1e-6).ToArray();
    var endpoints = slotArcs.SelectMany(c => new[] { c.PointAtStart, c.PointAtEnd }).ToArray();
    var slotLines = curves.Where(c => c is Rhino.Geometry.LineCurve
        && endpoints.Any(p => p.DistanceTo(c.PointAtStart) < 1e-6)
        && endpoints.Any(p => p.DistanceTo(c.PointAtEnd) < 1e-6)).ToArray();
    var slots = Rhino.Geometry.Curve.JoinCurves(
        slotArcs.Cast<Rhino.Geometry.Curve>().Concat(slotLines), 1e-6);
    var circles = curves.Where(c => c.IsClosed).ToArray();
    if (circles.Length != 26 || slots.Length != 4 || slots.Any(c => !c.IsClosed))
        throw new Exception("Unexpected source hole or slot count.");
    var holes = circles.Concat(slots).Select(c => c.DuplicateCurve()).ToArray();
    foreach (var c in holes)
    {
        c.Transform(align);
        if (c.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)
            != Rhino.Geometry.CurveOrientation.Clockwise) c.Reverse();
    }

    // Move only the end corners; retain all source hole and slot geometry.
    var outside = new System.Collections.Generic.List<Rhino.Geometry.Curve>();
    foreach (var arc in cornerArcs)
    {
        var c = arc.DuplicateCurve();
        c.Transform(align);
        c.Transform(Rhino.Geometry.Transform.Translation(
            arc.Arc.Center.X < sourceBounds.Center.X ? -extension : extension, 0, 0));
        outside.Add(c);
    }
    outside.Add(new Rhino.Geometry.LineCurve(
        new Rhino.Geometry.Point3d(target.Min.X, target.Min.Y + 10, target.Min.Z),
        new Rhino.Geometry.Point3d(target.Min.X, target.Max.Y - 10, target.Min.Z)));
    outside.Add(new Rhino.Geometry.LineCurve(
        new Rhino.Geometry.Point3d(target.Max.X, target.Min.Y + 10, target.Min.Z),
        new Rhino.Geometry.Point3d(target.Max.X, target.Max.Y - 10, target.Min.Z)));
    outside.Add(new Rhino.Geometry.LineCurve(
        new Rhino.Geometry.Point3d(target.Min.X + 10, target.Min.Y, target.Min.Z),
        new Rhino.Geometry.Point3d(target.Max.X - 10, target.Min.Y, target.Min.Z)));
    outside.Add(new Rhino.Geometry.LineCurve(
        new Rhino.Geometry.Point3d(target.Min.X + 10, target.Max.Y, target.Min.Z),
        new Rhino.Geometry.Point3d(target.Max.X - 10, target.Max.Y, target.Min.Z)));
    var outlines = Rhino.Geometry.Curve.JoinCurves(outside, 1e-6);
    if (outlines.Length != 1 || !outlines[0].IsClosed)
        throw new Exception("Extended perimeter did not close.");
    var outline = outlines[0];
    if (outline.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)
        != Rhino.Geometry.CurveOrientation.CounterClockwise) outline.Reverse();
    var extrusion = Rhino.Geometry.Extrusion.Create(outline, thickness, true);
    if (extrusion == null) throw new Exception("Cannot extrude the outside boundary.");
    Rhino.Geometry.Transform worldToProfile;
    if (!extrusion.GetProfileTransformation(0).TryGetInverse(out worldToProfile))
        throw new Exception("Cannot resolve the extrusion profile coordinate system.");
    foreach (var hole in holes)
    {
        var profile = hole.DuplicateCurve();
        profile.Transform(worldToProfile);
        if (!extrusion.AddInnerProfile(profile)) throw new Exception("Cannot add an original hole profile.");
    }
    var plate = extrusion.ToBrep(true);
    if (plate != null && !plate.IsValid) plate.Repair(doc.ModelAbsoluteTolerance);
    if (plate == null || !plate.IsValid || !plate.IsSolid)
    {
        string log;
        var valid = plate != null && plate.IsValidWithLog(out log);
        Rhino.RhinoApp.WriteLine("PLATE_DIAGNOSTIC " + (plate == null ? "null" : "valid=" + plate.IsValid
            + " solid=" + plate.IsSolid + " faces=" + plate.Faces.Count));
        if (plate != null) { plate.IsValidWithLog(out log); Rhino.RhinoApp.WriteLine(log); }
        if (plate != null) foreach (var trim in plate.Trims)
        {
            var tb = trim.TrimCurve.GetBoundingBox(true);
            var f = trim.Face;
            var u = f.Domain(0); var v = f.Domain(1);
            if (tb.Min.X < u.T0 || tb.Max.X > u.T1 || tb.Min.Y < v.T0 || tb.Max.Y > v.T1)
                Rhino.RhinoApp.WriteLine("TRIM " + trim.TrimIndex + " face=" + f.FaceIndex
                    + " type=" + f.UnderlyingSurface().GetType().Name + " uv=" + u + "/" + v
                    + " trimBounds=" + tb.Min + ".." + tb.Max);
        }
        return;
    }
    var bb = plate.GetBoundingBox(true);
    if (bb.Min.DistanceTo(target.Min) > 1e-6 || bb.Max.DistanceTo(target.Max) > 1e-6)
        throw new Exception("Generated outer dimensions changed unexpectedly.");
    var holeArea = holes.Sum(c => Rhino.Geometry.AreaMassProperties.Compute(c).Area);
    var expectedVolume = (Rhino.Geometry.AreaMassProperties.Compute(outline).Area - holeArea) * thickness;
    var actualVolume = Rhino.Geometry.VolumeMassProperties.Compute(plate).Volume;
    if (Math.Abs(actualVolume - expectedVolume) > 1e-4)
        throw new Exception("Volume does not match the exact source cutouts.");
    var top = plate.Faces.Where(f => {
        var bounds = f.GetBoundingBox(true);
        return Math.Abs(bounds.Min.Z - target.Max.Z) < 1e-6
            && Math.Abs(bounds.Max.Z - target.Max.Z) < 1e-6;
    }).OrderByDescending(f => f.Loops.Count).First();
    if (top.Loops.Count != holes.Length + 1)
        throw new Exception("Top face does not contain every source hole and slot.");

    using (var candidate = new Rhino.FileIO.File3dm())
    {
        candidate.Settings.ModelUnitSystem = Rhino.UnitSystem.Millimeters;
        candidate.Settings.ModelAbsoluteTolerance = doc.ModelAbsoluteTolerance;
        var attributes = new Rhino.DocObjects.ObjectAttributes();
        attributes.Name = "底板_280x110x2_原孔位不缩放_两端各延长15";
        attributes.SetUserString("Source", @"D:\myflie\xwechat_files\wxid_h1gbbmrl6hkq22_7247\msg\file\2026-10\小车底板模型.SLDPRT");
        attributes.SetUserString("SourceSize_mm", sourceLength + "x" + sourceWidth);
        attributes.SetUserString("ExtensionEachEnd_mm", extension.ToString());
        attributes.SetUserString("HoleCount", circles.Length.ToString());
        attributes.SetUserString("RoundedSlotCount", slots.Length.ToString());
        attributes.SetUserString("SourceToAssemblyTranslation_mm", align.M03 + "," + align.M13 + "," + align.M23);
        candidate.Objects.AddBrep(plate, attributes);
        if (!candidate.Write(folder + "小车底板_两端延长15mm_280x110x2.3dm", 8))
            throw new Exception("Cannot save candidate baseplate.");
    }
    Rhino.RhinoApp.WriteLine("CANDIDATE_READY length=" + targetLength + " width=" + targetWidth
        + " thickness=" + thickness + " extensionEach=" + extension + " holes=" + circles.Length
        + " slots=" + slots.Length + " topLoops=" + top.Loops.Count + " volume=" + actualVolume
        + " alignment=" + align.M03 + "," + align.M13 + "," + align.M23);
}
