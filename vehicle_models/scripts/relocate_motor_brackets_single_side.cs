var doc = __rhino_doc__;
if (doc.ModelUnitSystem != Rhino.UnitSystem.Millimeters) throw new Exception("Expected millimetres.");
const double tol = 0.001;
const double innerRadius = 20.2;
const double outerRadius = 23.2;
const double archCenter = 25.5;
const double shellBottom = 2.0;
const double wallY = 110.0;
const double bracketZShift = -4.0;
var root = @"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var shellId = Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var plateId = Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d");
var bracketAId = Guid.Parse("565e7ac4-8c49-4fb8-87e9-46c38ea8faa5");
var bracketBId = Guid.Parse("9c72c415-1024-4f04-8044-b50aab8ff31e");
foreach (var id in new[] { shellId, plateId, bracketAId, bracketBId })
    if (doc.Objects.FindId(id) == null) throw new Exception("Required assembly object missing: " + id);
Func<double, double, Rhino.Geometry.Point3d> p = (x, y) => new Rhino.Geometry.Point3d(x, y, 0);
Func<System.Collections.Generic.IEnumerable<Rhino.Geometry.Curve>, Rhino.Geometry.Curve> join = curves =>
{
    var joined = Rhino.Geometry.Curve.JoinCurves(curves, 1e-6);
    if (joined.Length != 1 || !joined[0].IsClosed) throw new Exception("Profile failed to close.");
    if (joined[0].ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY) != Rhino.Geometry.CurveOrientation.CounterClockwise) joined[0].Reverse();
    return joined[0];
};
Func<Rhino.Geometry.Curve, double, Rhino.Geometry.Brep> extrude = (profile, depth) =>
{
    var ex = Rhino.Geometry.Extrusion.Create(profile, depth, true);
    if (ex == null) throw new Exception("Extrusion failed.");
    var b = ex.ToBrep(true);
    if (b == null || !b.IsValid || !b.IsSolid) throw new Exception("Extruded profile is not a closed valid solid.");
    if (b.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward) b.Flip();
    return b;
};
Func<Rhino.Geometry.Brep, Rhino.Geometry.Transform, Rhino.Geometry.Brep> xform = (brep, transform) =>
{
    var b = brep.DuplicateBrep();
    if (!b.Transform(transform)) throw new Exception("Transform failed.");
    if (b.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward) b.Flip();
    return b;
};
Func<double, double, double, double, Rhino.Geometry.Transform> matrix = (xScale, yScale, zShift, yShift) =>
{
    var t = Rhino.Geometry.Transform.Identity;
    t.M00 = xScale; t.M03 = 0;
    t.M11 = yScale; t.M13 = yShift;
    t.M23 = zShift;
    return t;
};
using (var source = Rhino.FileIO.File3dm.Read(root + "小车外壳模型2_rhino_两处电机支架修改前_df825173.3dm"))
{
    var original = source.Objects.FirstOrDefault(o => o.Id == shellId)?.Geometry as Rhino.Geometry.Brep;
    if (original == null || !original.IsSolid) throw new Exception("Clean pre-motor shell backup is unavailable.");
    var cutters = new System.Collections.Generic.List<Rhino.Geometry.Brep>();
    var frames = new System.Collections.Generic.List<Rhino.Geometry.Brep>();
    foreach (var centerX in new[] { 110.0, 220.0 })
    {
        var cut = join(new Rhino.Geometry.Curve[]
        {
            new Rhino.Geometry.LineCurve(p(-innerRadius, 1.9), p(innerRadius, 1.9)),
            new Rhino.Geometry.LineCurve(p(innerRadius, 1.9), p(innerRadius, archCenter)),
            new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(innerRadius, archCenter), p(0, archCenter + innerRadius), p(-innerRadius, archCenter))),
            new Rhino.Geometry.LineCurve(p(-innerRadius, archCenter), p(-innerRadius, 1.9))
        });
        var cutter = extrude(cut, 12);
        var toSide = Rhino.Geometry.Transform.Identity;
        toSide.M00 = 1; toSide.M03 = centerX;
        toSide.M11 = 0; toSide.M12 = 1; toSide.M13 = 104;
        toSide.M21 = 1; toSide.M22 = 0;
        if (!cutter.Transform(toSide)) throw new Exception("Cutter placement failed.");
        if (cutter.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward) cutter.Flip();
        cutters.Add(cutter);

        var frame = join(new Rhino.Geometry.Curve[]
        {
            new Rhino.Geometry.LineCurve(p(-outerRadius, shellBottom), p(-outerRadius, archCenter)),
            new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(-outerRadius, archCenter), p(0, archCenter + outerRadius), p(outerRadius, archCenter))),
            new Rhino.Geometry.LineCurve(p(outerRadius, archCenter), p(outerRadius, shellBottom)),
            new Rhino.Geometry.LineCurve(p(outerRadius, shellBottom), p(innerRadius, shellBottom)),
            new Rhino.Geometry.LineCurve(p(innerRadius, shellBottom), p(innerRadius, archCenter)),
            new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(innerRadius, archCenter), p(0, archCenter + innerRadius), p(-innerRadius, archCenter))),
            new Rhino.Geometry.LineCurve(p(-innerRadius, archCenter), p(-innerRadius, shellBottom)),
            new Rhino.Geometry.LineCurve(p(-innerRadius, shellBottom), p(-outerRadius, shellBottom))
        });
        var frameBrep = extrude(frame, 6.05);
        var frameToSide = Rhino.Geometry.Transform.Identity;
        frameToSide.M00 = 1; frameToSide.M03 = centerX;
        frameToSide.M11 = 0; frameToSide.M12 = 1; frameToSide.M13 = 107.45;
        frameToSide.M21 = 1; frameToSide.M22 = 0;
        if (!frameBrep.Transform(frameToSide)) throw new Exception("Frame placement failed.");
        if (frameBrep.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward) frameBrep.Flip();
        frames.Add(frameBrep);
    }
    var cutShell = Rhino.Geometry.Brep.CreateBooleanDifference(new[] { original }, cutters, tol);
    if (cutShell == null || cutShell.Length != 1 || !cutShell[0].IsValid || !cutShell[0].IsSolid)
        throw new Exception("Two new shell openings failed.");
    var joinedShell = Rhino.Geometry.Brep.CreateBooleanUnion(new[] { cutShell[0] }.Concat(frames), tol);
    if (joinedShell == null || joinedShell.Length != 1 || !joinedShell[0].IsValid || !joinedShell[0].IsSolid)
        throw new Exception("The new bracket mating frames did not fuse to the shell.");
    var newShell = joinedShell[0];
    newShell.MergeCoplanarFaces(tol, tol);
    if (!newShell.IsValid || !newShell.IsSolid) throw new Exception("Final shell is invalid.");

    var oldB = (Rhino.Geometry.Brep)doc.Objects.FindId(bracketBId).Geometry;
    var first = xform(oldB, Rhino.Geometry.Transform.Translation(-124, 0, bracketZShift));
    var second = xform(oldB, Rhino.Geometry.Transform.Translation(-14, 0, bracketZShift));
    foreach (var b in new[] { first, second })
    {
        var overlap = Rhino.Geometry.Brep.CreateBooleanIntersection(new[] { newShell }, new[] { b }, tol);
        var volume = overlap == null ? 0 : overlap.Sum(x => Rhino.Geometry.VolumeMassProperties.Compute(x)?.Volume ?? 0);
        if (volume > 0.01) throw new Exception("Bracket intersects the shell by " + volume + " mm3.");
    }
    var plateTop = Rhino.Geometry.Curve.CreateControlPointCurve(new[] { p(0,0), p(280,0), p(280,110), p(0,110), p(0,0) }, 1);
    if (plateTop.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY) != Rhino.Geometry.CurveOrientation.CounterClockwise) plateTop.Reverse();
    var plateEx = Rhino.Geometry.Extrusion.Create(plateTop, 2, true);
    Rhino.Geometry.Transform inverse;
    if (plateEx == null || !plateEx.GetProfileTransformation(0).TryGetInverse(out inverse)) throw new Exception("Base profile transform failed.");
    var holes = new System.Collections.Generic.List<Rhino.Geometry.Circle>();
    foreach (var station in new[] { 110.0, 220.0 })
        foreach (var x in new[] { station - 15, station + 15 })
            foreach (var y in new[] { 80.5, 104.5 }) holes.Add(new Rhino.Geometry.Circle(p(x,y), 1.6));
    foreach (var circle in holes)
    {
        var c = circle.ToNurbsCurve();
        c.Transform(inverse);
        if (c.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY) != Rhino.Geometry.CurveOrientation.Clockwise) c.Reverse();
        if (!plateEx.AddInnerProfile(c)) throw new Exception("Cannot cut one of the new support holes.");
    }
    var newPlate = plateEx.ToBrep(true);
    if (newPlate == null || !newPlate.IsValid || !newPlate.IsSolid || newPlate.Faces.First(f => Math.Abs(f.GetBoundingBox(true).Min.Z-2)<1e-6 && Math.Abs(f.GetBoundingBox(true).Max.Z-2)<1e-6).Loops.Count != 9)
        throw new Exception("New plate must be a solid with exactly eight holes.");
    var expectedV = (280*110 - 8*Math.PI*1.6*1.6)*2;
    var actualV = Rhino.Geometry.VolumeMassProperties.Compute(newPlate).Volume;
    if (Math.Abs(actualV-expectedV)>0.01) throw new Exception("New baseplate hole/volume check failed.");
    foreach (var h in holes)
        if (h.Center.X < 0 || h.Center.X > 280 || h.Center.Y < 0 || h.Center.Y > 110) throw new Exception("A support hole falls outside the plate.");

    var shellAttrs = doc.Objects.FindId(shellId).Attributes.Duplicate();
    shellAttrs.SetUserString("DriveLayout", "Two 85 mm drive wheels, same side away from steel tube; X=110 and 220 mm; single steel-tube guide wheel retained as third support.");
    shellAttrs.SetUserString("MotorOpenings", "Two arch openings and 3.5mm mating rims on y=110 side; centers x=110,220; opening clearance 0.2mm per side.");
    var plateAttrs = doc.Objects.FindId(plateId).Attributes.Duplicate();
    plateAttrs.Name = "底板_280x110x2_电机支架新孔位8孔";
    plateAttrs.SetUserString("RemovedOldHoles", "All prior holes and slots removed; no original hole/slot retained.");
    plateAttrs.SetUserString("NewMountHoles", "8 x D3.2; centers x=95,125,205,235; y=80.5,104.5 mm.");
    var bracketAttrsA = doc.Objects.FindId(bracketAId).Attributes.Duplicate();
    var bracketAttrsB = doc.Objects.FindId(bracketBId).Attributes.Duplicate();
    bracketAttrsA.SetUserString("Layout", "Same tube-opposite side, forward station X=110; foot below plate, z=-2..0.");
    bracketAttrsB.SetUserString("Layout", "Same tube-opposite side, aft station X=220; foot below plate, z=-2..0.");

    using (var candidate = new Rhino.FileIO.File3dm())
    {
        candidate.Settings.ModelUnitSystem = Rhino.UnitSystem.Millimeters;
        candidate.Settings.ModelAbsoluteTolerance = tol;
        var sourceDoc = Rhino.FileIO.File3dm.Read(root + "小车外壳模型2_rhino_两处电机支架修改前_df825173.3dm");
        foreach (var o in sourceDoc.Objects)
        {
            if (o.Id == shellId) candidate.Objects.AddBrep(newShell, shellAttrs);
            else if (o.Id == plateId) candidate.Objects.AddBrep(newPlate, plateAttrs);
            else candidate.Objects.Add(o.Geometry, o.Attributes);
        }
        sourceDoc.Dispose();
        candidate.Objects.AddBrep(first, bracketAttrsA);
        candidate.Objects.AddBrep(second, bracketAttrsB);
        var pcbPath = root + "小车外壳模型2_rhino_PCB定位板添加前_75e3926e.3dm";
        using (var pcbDoc = Rhino.FileIO.File3dm.Read(pcbPath))
        {
            var pcb = pcbDoc.Objects.FirstOrDefault(o => o.Name.Contains("PCB1_定位板"));
            if (pcb != null) candidate.Objects.Add(pcb.Geometry, pcb.Attributes);
        }
        if (!candidate.Write(root + "小车外壳_同侧双驱动轮_候选.3dm", 8)) throw new Exception("Candidate file save failed.");
    }
    Rhino.RhinoApp.WriteLine("LAYOUT_CANDIDATE_READY stations=110,220 bracketsBelowPlate=true brackets="+first.GetBoundingBox(true).Min+".."+second.GetBoundingBox(true).Max+" baseHoles=8 diameter=3.2 shellFaces="+newShell.Faces.Count+" shellClosed="+newShell.IsSolid+" plateVolume="+actualV);
}
