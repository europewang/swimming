var doc = __rhino_doc__;
const double tolerance = 0.001;
const double clearance = 0.2;
const double centerX = 234;
const double bottomZ = 2;
const double archCenter = 27.5;
var root = @"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var shellObject = doc.Objects.FindId(Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c"));
var shell = (Rhino.Geometry.Brep)shellObject.Geometry;
Func<double, double, Rhino.Geometry.Point3d> p = (x, y) => new Rhino.Geometry.Point3d(x, y, 0);
Func<System.Collections.Generic.IEnumerable<Rhino.Geometry.Curve>, Rhino.Geometry.Curve> join = segments =>
{
    var result = Rhino.Geometry.Curve.JoinCurves(segments, 1e-6);
    if (result.Length != 1 || !result[0].IsClosed) throw new Exception("A manufactured profile is not closed.");
    if (result[0].ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)
        != Rhino.Geometry.CurveOrientation.CounterClockwise) result[0].Reverse();
    return result[0];
};
Func<Rhino.Geometry.Curve, double, Rhino.Geometry.Curve[], Rhino.Geometry.Brep> extrude = (outside, depth, holes) =>
{
    var ex = Rhino.Geometry.Extrusion.Create(outside, depth, true);
    if (ex == null) throw new Exception("Profile extrusion failed.");
    Rhino.Geometry.Transform inverse;
    if (!ex.GetProfileTransformation(0).TryGetInverse(out inverse)) throw new Exception("Extrusion frame inversion failed.");
    foreach (var hole in holes)
    {
        var local = hole.DuplicateCurve();
        local.Transform(inverse);
        if (local.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)
            != Rhino.Geometry.CurveOrientation.Clockwise) local.Reverse();
        if (!ex.AddInnerProfile(local)) throw new Exception("Could not add a drilled opening.");
    }
    var b = ex.ToBrep(true);
    if (b == null || !b.IsValid || !b.IsSolid) throw new Exception("Extrusion is not a valid closed solid.");
    if (b.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward) b.Flip();
    return b;
};
Func<Rhino.Geometry.Brep, Rhino.Geometry.Transform, Rhino.Geometry.Brep> transform = (b, t) =>
{
    var c = b.DuplicateBrep();
    if (!c.Transform(t)) throw new Exception("Part transformation failed.");
    if (c.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward) c.Flip();
    return c;
};
Func<double, double, Rhino.Geometry.Curve> arch = (radius, lower) => join(new Rhino.Geometry.Curve[]
{
    new Rhino.Geometry.LineCurve(p(-radius, lower), p(radius, lower)),
    new Rhino.Geometry.LineCurve(p(radius, lower), p(radius, archCenter)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(radius, archCenter), p(0, archCenter + radius), p(-radius, archCenter))),
    new Rhino.Geometry.LineCurve(p(-radius, archCenter), p(-radius, lower))
});

// Horizontal foot: 40 x 41 overall, R3 on the two free corners, holes 30 x 24.
var d = 3 / Math.Sqrt(2);
var baseProfile = join(new Rhino.Geometry.Curve[]
{
    new Rhino.Geometry.LineCurve(p(-20, 3), p(20, 3)),
    new Rhino.Geometry.LineCurve(p(20, 3), p(20, 38)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(20, 38), p(17 + d, 38 + d), p(17, 41))),
    new Rhino.Geometry.LineCurve(p(17, 41), p(-17, 41)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(-17, 41), p(-17 - d, 38 + d), p(-20, 38))),
    new Rhino.Geometry.LineCurve(p(-20, 38), p(-20, 3))
});
var baseHoles = new System.Collections.Generic.List<Rhino.Geometry.Curve>();
foreach (var x in new[] { -15.0, 15.0 }) foreach (var y in new[] { 9.0, 33.0 })
    baseHoles.Add(new Rhino.Geometry.Circle(p(x, y), 1.6).ToNurbsCurve());
var horizontal = extrude(baseProfile, 2, baseHoles.ToArray());

// The upright is constructed in an X/height profile before mapping into X/Y/Z.
var uprightHoles = new System.Collections.Generic.List<Rhino.Geometry.Curve>();
for (var i = 0; i < 6; i++)
{
    var angle = i * Math.PI / 3;
    uprightHoles.Add(new Rhino.Geometry.Circle(p(15.5 * Math.Cos(angle), 26.5 + 15.5 * Math.Sin(angle)), 1.6).ToNurbsCurve());
}
uprightHoles.Add(join(new Rhino.Geometry.Curve[]
{
    new Rhino.Geometry.LineCurve(p(-6.5, 19.5), p(-6.5, 33.5)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(-6.5, 33.5), p(0, 40), p(6.5, 33.5))),
    new Rhino.Geometry.LineCurve(p(6.5, 33.5), p(6.5, 19.5)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(6.5, 19.5), p(0, 13), p(-6.5, 19.5)))
}));
var profileToUpright = Rhino.Geometry.Transform.Identity;
profileToUpright.M11 = 0; profileToUpright.M12 = 1;
profileToUpright.M21 = 1; profileToUpright.M22 = 0;
var vertical = transform(extrude(arch(20, 3), 2, uprightHoles.ToArray()), profileToUpright);

// R1 inside / R3 outside sheet-metal bend, with the same 2 mm wall thickness.
var r = 1 / Math.Sqrt(2);
var bendProfile = join(new Rhino.Geometry.Curve[]
{
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(0, 3), p(3 - d, 3 - d), p(3, 0))),
    new Rhino.Geometry.LineCurve(p(3, 0), p(3, 2)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(3, 2), p(3 - r, 3 - r), p(2, 3))),
    new Rhino.Geometry.LineCurve(p(2, 3), p(0, 3))
});
var bendTransform = new Rhino.Geometry.Transform(1);
bendTransform.M00 = 0; bendTransform.M01 = 0; bendTransform.M02 = 1; bendTransform.M03 = -20;
bendTransform.M10 = 1; bendTransform.M11 = 0; bendTransform.M12 = 0;
bendTransform.M20 = 0; bendTransform.M21 = 1; bendTransform.M22 = 0;
var bend = transform(extrude(bendProfile, 40, new Rhino.Geometry.Curve[0]), bendTransform);
var brackets = Rhino.Geometry.Brep.CreateBooleanUnion(new[] { horizontal, vertical, bend }, tolerance);
if (brackets == null || brackets.Length != 1 || !brackets[0].IsValid || !brackets[0].IsSolid)
{
    Rhino.RhinoApp.WriteLine("BRACKET_UNION_FAILED count=" + (brackets == null ? -1 : brackets.Length));
    return;
}
var bracket = brackets[0];
bracket.MergeCoplanarFaces(tolerance, tolerance);
var frontTransform = Rhino.Geometry.Transform.Translation(centerX, -3.5, bottomZ);
var rearTransform = Rhino.Geometry.Transform.Identity;
rearTransform.M11 = -1; rearTransform.M03 = centerX; rearTransform.M13 = 113.5; rearTransform.M23 = bottomZ;
var frontBracket = transform(bracket, frontTransform);
var rearBracket = transform(bracket, rearTransform);

// The short projecting frame bridges the offset implied by the existing mounting holes.
var innerRadius = 20 + clearance;
var outerRadius = innerRadius + 3;
var frameProfile = join(new Rhino.Geometry.Curve[]
{
    new Rhino.Geometry.LineCurve(p(-outerRadius, 0), p(-outerRadius, archCenter)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(-outerRadius, archCenter), p(0, archCenter + outerRadius), p(outerRadius, archCenter))),
    new Rhino.Geometry.LineCurve(p(outerRadius, archCenter), p(outerRadius, 0)),
    new Rhino.Geometry.LineCurve(p(outerRadius, 0), p(innerRadius, 0)),
    new Rhino.Geometry.LineCurve(p(innerRadius, 0), p(innerRadius, archCenter)),
    new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(innerRadius, archCenter), p(0, archCenter + innerRadius), p(-innerRadius, archCenter))),
    new Rhino.Geometry.LineCurve(p(-innerRadius, archCenter), p(-innerRadius, 0)),
    new Rhino.Geometry.LineCurve(p(-innerRadius, 0), p(-outerRadius, 0))
});
var frontFrame = transform(transform(extrude(frameProfile, 6.05, new Rhino.Geometry.Curve[0]), profileToUpright), frontTransform);
var rearFrame = transform(transform(extrude(frameProfile, 6.05, new Rhino.Geometry.Curve[0]), profileToUpright), rearTransform);
var cutterLocal = transform(extrude(arch(innerRadius, -0.1), 12, new Rhino.Geometry.Curve[0]), profileToUpright);
var frontCutter = transform(cutterLocal, Rhino.Geometry.Transform.Translation(centerX, -5, bottomZ));
var rearCutter = transform(cutterLocal, Rhino.Geometry.Transform.Translation(centerX, 103, bottomZ));
var trimmed = Rhino.Geometry.Brep.CreateBooleanDifference(new[] { shell }, new[] { frontCutter, rearCutter }, tolerance);
if (trimmed == null || trimmed.Length != 1 || !trimmed[0].IsValid || !trimmed[0].IsSolid)
{
    Rhino.RhinoApp.WriteLine("SHELL_CUT_FAILED count=" + (trimmed == null ? -1 : trimmed.Length));
    return;
}
var shellUnion = Rhino.Geometry.Brep.CreateBooleanUnion(new[] { trimmed[0], frontFrame, rearFrame }, tolerance);
if (shellUnion == null || shellUnion.Length != 1 || !shellUnion[0].IsValid || !shellUnion[0].IsSolid)
{
    Rhino.RhinoApp.WriteLine("SHELL_FRAME_UNION_FAILED count=" + (shellUnion == null ? -1 : shellUnion.Length));
    return;
}
var newShell = shellUnion[0];
newShell.MergeCoplanarFaces(tolerance, tolerance);
if (!newShell.IsValid || !newShell.IsSolid) throw new Exception("Final shell is not a valid closed solid.");
foreach (var b in new[] { frontBracket, rearBracket })
{
    var interference = Rhino.Geometry.Brep.CreateBooleanIntersection(new[] { newShell }, new[] { b }, tolerance);
    var overlap = interference == null ? 0 : interference.Sum(x => Rhino.Geometry.VolumeMassProperties.Compute(x).Volume);
    if (overlap > 0.01) throw new Exception("Bracket/shell interference: " + overlap + " mm3");
}
var baseObject = doc.Objects.FindId(Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d"));
var baseplate = (Rhino.Geometry.Brep)baseObject.Geometry;
var baseTop = baseplate.Faces.Where(f => Math.Abs(f.GetBoundingBox(true).Min.Z - 2) < 1e-6
    && Math.Abs(f.GetBoundingBox(true).Max.Z - 2) < 1e-6).OrderByDescending(f => f.Loops.Count).First();
var baseCircles = new System.Collections.Generic.List<Rhino.Geometry.Circle>();
foreach (var loop in baseTop.Loops.Where(l => l.LoopType == Rhino.Geometry.BrepLoopType.Inner))
{
    Rhino.Geometry.Circle circle;
    if (loop.To3dCurve().TryGetCircle(out circle, 1e-6)) baseCircles.Add(circle);
}
foreach (var placement in new[] { frontTransform, rearTransform })
    foreach (var x in new[] { -15.0, 15.0 }) foreach (var y in new[] { 9.0, 33.0 })
    {
        var point = new Rhino.Geometry.Point3d(x, y, 0); point.Transform(placement);
        if (!baseCircles.Any(c => c.Center.DistanceTo(point) < 1e-6 && Math.Abs(c.Radius - 1.6) < 1e-6))
            throw new Exception("A bracket mounting hole is not aligned with the baseplate.");
    }
// Verify that the other two rectangular openings retain their original material classification.
foreach (var x in new[] { 55.0, 65.0, 75.0 }) foreach (var y in new[] { 1.0, 109.0 })
    foreach (var z in new[] { 5.0, 15.0, 25.0, 35.0 })
    {
        var point = new Rhino.Geometry.Point3d(x, y, z);
        if (shell.IsPointInside(point, tolerance, true) != newShell.IsPointInside(point, tolerance, true))
            throw new Exception("An unrelated opening was changed.");
    }

using (var file = new Rhino.FileIO.File3dm())
{
    file.Settings.ModelUnitSystem = Rhino.UnitSystem.Millimeters;
    file.Settings.ModelAbsoluteTolerance = tolerance;
    var shellAttributes = shellObject.Attributes.Duplicate(); shellAttributes.LayerIndex = 0;
    shellAttributes.SetUserString("MotorBracketOpening", "Two locations only; X234; Y0 and Y110");
    shellAttributes.SetUserString("MotorBracketClearanceEachSide_mm", clearance.ToString());
    shellAttributes.SetUserString("MotorBracketFrameProjection_mm", "3.5");
    file.Objects.AddBrep(newShell, shellAttributes);
    for (var i = 0; i < 2; i++)
    {
        var attributes = new Rhino.DocObjects.ObjectAttributes();
        attributes.Name = i == 0 ? "电机支架_A_2mm钢板_四孔30x24" : "电机支架_B_2mm钢板_四孔30x24";
        attributes.ColorSource = Rhino.DocObjects.ObjectColorSource.ColorFromObject;
        attributes.ObjectColor = System.Drawing.Color.FromArgb(55, 60, 65);
        attributes.SetUserString("Drawing", "40x41 foot; H47.5; t2; outer R20; inner bend R1; foot corner R3");
        attributes.SetUserString("UprightHoles", "6xD3.2 PCD31; center height26.5; slot13x27 R6.5");
        attributes.SetUserString("BaseHoles", "4xD3.2, 30x24; diameter follows existing baseplate");
        attributes.SetUserString("MotorHoleCenterRelativeToOuterArchCenter_mm", "-1.0 per H47.5 and center26.5 drawing dimensions");
        attributes.SetUserString("ReferenceMass_g", (Rhino.Geometry.VolumeMassProperties.Compute(bracket).Volume * 0.00785).ToString("F3"));
        file.Objects.AddBrep(i == 0 ? frontBracket : rearBracket, attributes);
    }
    if (!file.Write(root + "两处电机支架嵌合_候选.3dm", 8)) throw new Exception("Cannot save bracket fit candidate.");
}
Rhino.RhinoApp.WriteLine("MOTOR_BRACKETS_CANDIDATE_READY shellFaces=" + newShell.Faces.Count
    + " bracketFaces=" + bracket.Faces.Count + " bracketVolume=" + Rhino.Geometry.VolumeMassProperties.Compute(bracket).Volume
    + " bracketBounds=" + bracket.GetBoundingBox(true).Min + ".." + bracket.GetBoundingBox(true).Max
    + " mountingHolesAligned=8 singleSideClearance=" + clearance + " projectingFrame=3.5");
