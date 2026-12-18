var doc = __rhino_doc__;
var shellObject = doc.Objects.FindId(Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c"));
if (shellObject == null) throw new Exception("Shell object not found.");
var shell = shellObject.Geometry as Rhino.Geometry.Brep;
var plateObject = doc.Objects.FindId(Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d"));
var plateBounds = plateObject.Geometry.GetBoundingBox(true);
var jointZ = plateBounds.Max.Z;
var sectionZ = jointZ + 1.6;
Rhino.Geometry.Curve[] sectionCurves;
Rhino.Geometry.Point3d[] sectionPoints;
if (!Rhino.Geometry.Intersect.Intersection.BrepPlane(shell,
    new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0, 0, sectionZ), Rhino.Geometry.Vector3d.ZAxis),
    0.0001, out sectionCurves, out sectionPoints)) throw new Exception("Cannot section the lower shell.");
var loops = Rhino.Geometry.Curve.JoinCurves(sectionCurves, 0.001);
if (loops.Any(c => !c.IsClosed)) throw new Exception("The lower-shell footprint has open boundaries.");
var regions = Rhino.Geometry.Brep.CreatePlanarBreps(loops, 0.001);
if (regions == null || regions.Length != 4) throw new Exception("Unexpected lower-shell footprint.");
var pieces = new System.Collections.Generic.List<Rhino.Geometry.Brep> { shell.DuplicateBrep() };
foreach (var region in regions)
{
    var path = new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(0, 0, sectionZ),
        new Rhino.Geometry.Point3d(0, 0, jointZ));
    var foot = region.Faces[0].CreateExtrusion(path, true);
    if (foot == null || !foot.IsValid || !foot.IsSolid)
        throw new Exception("Cannot generate a closed straight shell foot.");
    if (foot.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward) foot.Flip();
    pieces.Add(foot);
    Rhino.RhinoApp.WriteLine("FOOT bounds=" + foot.GetBoundingBox(true).Min + ".." + foot.GetBoundingBox(true).Max);
}
var union = Rhino.Geometry.Brep.CreateBooleanUnion(pieces, 0.001);
if (union == null || union.Length != 1 || !union[0].IsValid || !union[0].IsSolid)
{
    Rhino.RhinoApp.WriteLine("UNION_DIAGNOSTIC count=" + (union == null ? -1 : union.Length));
    if (union != null) foreach (var item in union)
    {
        string log; item.IsValidWithLog(out log);
        Rhino.RhinoApp.WriteLine("valid=" + item.IsValid + " solid=" + item.IsSolid + " bounds="
            + item.GetBoundingBox(true).Min + ".." + item.GetBoundingBox(true).Max + " " + log);
    }
    return;
}
var result = union[0];
result.MergeCoplanarFaces(0.001, 0.001);
if (!result.IsValid || !result.IsSolid) throw new Exception("Merged shell is invalid.");
var oldBounds = shell.GetBoundingBox(true);
var newBounds = result.GetBoundingBox(true);
if (oldBounds.Min.DistanceTo(newBounds.Min) > 1e-6 || oldBounds.Max.DistanceTo(newBounds.Max) > 1e-6)
    throw new Exception("The shell overall dimensions changed.");
foreach (var point in new[] {
    new Rhino.Geometry.Point3d(100, 0.05, jointZ + 0.05),
    new Rhino.Geometry.Point3d(100, 2.45, jointZ + 0.05),
    new Rhino.Geometry.Point3d(100, 107.55, jointZ + 0.05),
    new Rhino.Geometry.Point3d(100, 109.95, jointZ + 0.05) })
    if (!result.IsPointInside(point, 0.001, true)) throw new Exception("A mating edge is still bevelled or raised.");
foreach (var point in new[] {
    new Rhino.Geometry.Point3d(60, 1, 3),
    new Rhino.Geometry.Point3d(234, 109, 3),
    new Rhino.Geometry.Point3d(100, 3, 3) })
    if (result.IsPointInside(point, 0.001, true) != shell.IsPointInside(point, 0.001, true))
        throw new Exception("An existing opening or internal clearance changed.");
Func<Rhino.Geometry.Brep, double> contactArea = brep => brep.Faces.Where(f => {
    var bounds = f.GetBoundingBox(true);
    return Math.Abs(bounds.Min.Z - jointZ) < 1e-6 && Math.Abs(bounds.Max.Z - jointZ) < 1e-6;
}).Sum(f => Rhino.Geometry.AreaMassProperties.Compute(f).Area);
var beforeArea = contactArea(shell);
var afterArea = contactArea(result);
using (var output = new Rhino.FileIO.File3dm())
{
    output.Settings.ModelUnitSystem = Rhino.UnitSystem.Millimeters;
    output.Settings.ModelAbsoluteTolerance = doc.ModelAbsoluteTolerance;
    var attributes = shellObject.Attributes.Duplicate();
    attributes.LayerIndex = 0;
    attributes.SetUserString("Joint", "Straight 90 degree foot; mating plane Z=" + jointZ);
    attributes.SetUserString("JointEditUpperLimit_mm", sectionZ.ToString());
    attributes.SetUserString("ContactAreaBefore_mm2", beforeArea.ToString("R"));
    attributes.SetUserString("ContactAreaAfter_mm2", afterArea.ToString("R"));
    output.Objects.AddBrep(result, attributes);
    if (!output.Write(@"D:\myflie\ALL_CODE\swimming\vehicle_models\外壳_底边直角接合_候选.3dm", 8))
        throw new Exception("Cannot save the straight-joint candidate.");
}
Rhino.RhinoApp.WriteLine("JOINT_CANDIDATE_READY valid=" + result.IsValid + " solid=" + result.IsSolid
    + " jointZ=" + jointZ + " contactAreaBefore=" + beforeArea + " contactAreaAfter=" + afterArea
    + " faces=" + result.Faces.Count);
