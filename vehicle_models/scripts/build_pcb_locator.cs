var doc = __rhino_doc__;
if (doc.ModelUnitSystem != Rhino.UnitSystem.Millimeters) throw new Exception("Expected millimetres.");
var existingBoards = doc.Objects.Where(o => !o.IsDeleted && o.Attributes.GetUserString("PCB_Source_UUID") == "24c77cb922887704").ToArray();
if (existingBoards.Length > 1) throw new Exception("Multiple PCB locator copies exist.");
const double mil = 0.0254;
const double thickness = 62.994 * mil;
const double tabDepth = 570 * mil;
var root = @"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var outline = new Rhino.Geometry.PolyCurve();
var current = new Rhino.Geometry.Point3d(941.457 * mil, tabDepth, 0);
Action<double, double> line = (x, y) =>
{
    var end = new Rhino.Geometry.Point3d(x * mil, y * mil + tabDepth, 0);
    if (current.DistanceTo(end) > 1e-9) outline.Append(new Rhino.Geometry.LineCurve(current, end));
    current = end;
};
Action<double, double, double> arc = (degrees, x, y) =>
{
    var end = new Rhino.Geometry.Point3d(x * mil, y * mil + tabDepth, 0);
    var chord = end - current;
    var angle = degrees * Math.PI / 180.0;
    var center = (current + end) / 2.0 + new Rhino.Geometry.Vector3d(-chord.Y, chord.X, 0) / (2.0 * Math.Tan(angle / 2.0));
    var radius = current - center;
    var half = angle / 2.0;
    var middle = center + new Rhino.Geometry.Vector3d(radius.X * Math.Cos(half) - radius.Y * Math.Sin(half), radius.X * Math.Sin(half) + radius.Y * Math.Cos(half), 0);
    var a = new Rhino.Geometry.Arc(current, middle, end);
    if (!a.IsValid) throw new Exception("Invalid source arc.");
    outline.Append(new Rhino.Geometry.ArcCurve(a));
    current = end;
};
// Exact board-layer source contour. Two 5-mil drafting gaps are closed only in this mechanical copy.
line(118.1102, 0); arc(-90, 0, 118.1102);
line(0, 1771.6536); arc(-90, 118.1102, 1889.7638);
line(3228.3465, 1889.7638); arc(-90, 3346.4567, 1771.6536);
line(3346.4567, 118.1102); arc(-90, 3228.3465, 0);
line(2416.0391, 0); line(2421.0391, 0);
line(2421.0391, -451.8898); arc(-90, 2302.9289, -570);
line(1067.3783, -570); arc(-89.6439, 949.2704, -452.6239);
line(946.457, 0); line(941.457, 0);
if (!outline.IsValid || !outline.IsClosed) throw new Exception("Board outline is not closed.");
var extrusion = Rhino.Geometry.Extrusion.Create(outline, thickness, true);
if (extrusion == null) throw new Exception("Board extrusion failed.");
var board = extrusion.ToBrep();
if (board.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward) board.Flip();
var initialBounds = board.GetBoundingBox(true);
board.Transform(Rhino.Geometry.Transform.Translation(0, 0, -initialBounds.Min.Z));
var positions = new double[,] { {118.1,118.1}, {3228.3,118.1}, {3228.3,1771.7}, {118.1,1771.7} };
double radiusMm = 118.1102 * mil / 2;
for (int i = 0; i < 4; i++)
{
    var p = new Rhino.Geometry.Point3d(positions[i,0] * mil, positions[i,1] * mil + tabDepth, -1);
    var cutter = new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Plane(p, Rhino.Geometry.Vector3d.ZAxis), radiusMm), thickness + 2).ToBrep(true, true);
    var cut = Rhino.Geometry.Brep.CreateBooleanDifference(board, cutter, 0.001);
    if (cut == null || cut.Length != 1) throw new Exception("Mounting hole cut failed.");
    board = cut[0];
}
if (!board.IsValid || !board.IsSolid) throw new Exception("PCB is not a valid closed solid.");
if (board.SolidOrientation == Rhino.Geometry.BrepSolidOrientation.Inward) board.Flip();
var upper = doc.Objects.FindId(Guid.Parse("67d65d69-f41e-4796-9560-2ec7da4f6b4d"));
if (upper == null) throw new Exception("Upper plate missing.");
var box = board.GetBoundingBox(true);
var plateBox = upper.Geometry.GetBoundingBox(true);
var shift = new Rhino.Geometry.Vector3d(plateBox.Center.X - box.Center.X, plateBox.Center.Y - box.Center.Y, plateBox.Max.Z + 10);
var attributes = new Rhino.DocObjects.ObjectAttributes { Name = "PCB1_定位板_仅板框四角孔_临时安装高度" };
attributes.ColorSource = Rhino.DocObjects.ObjectColorSource.ColorFromObject;
attributes.ObjectColor = System.Drawing.Color.FromArgb(30, 135, 77);
attributes.SetUserString("PCB_Source_UUID", "24c77cb922887704");
attributes.SetUserString("PCB_Source", "JLCEDA Pro / 龙龙哥项目 / Board1 / PCB1; units converted mil to mm");
attributes.SetUserString("PCB_Thickness_mm", thickness.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
attributes.SetUserString("PCB_Holes", "4 round holes D=118.1102 mil; source XY=(118.1,118.1),(3228.3,118.1),(3228.3,1771.7),(118.1,1771.7) mil");
attributes.SetUserString("PCB_Outline_Repair", "Two 5 mil / 0.127 mm gaps bridged on y=0; EDA source unchanged.");
attributes.SetUserString("PCB_Placement", "PREVIEW ONLY: centered over upper plate, board underside 10mm above plate top; no component clearances or mounts represented.");
var standalone = new Rhino.FileIO.File3dm();
standalone.Settings.ModelUnitSystem = Rhino.UnitSystem.Millimeters;
standalone.Objects.AddBrep(board, attributes);
if (!standalone.Write(root + "PCB1_定位板_仅外形四孔.3dm", 8)) throw new Exception("Standalone model save failed.");
standalone.Dispose();
var placed = board.DuplicateBrep(); placed.Transform(Rhino.Geometry.Transform.Translation(shift));
var checkIds = new [] {"57641f81-45b7-4aad-870f-ecdf6838379c", "67d65d69-f41e-4796-9560-2ec7da4f6b4d"};
foreach (var id in checkIds)
{
    var other = doc.Objects.FindId(Guid.Parse(id)).Geometry as Rhino.Geometry.Brep;
    var overlap = Rhino.Geometry.Brep.CreateBooleanIntersection(placed, other, 0.001);
    if (overlap != null && overlap.Any(b => { var m = Rhino.Geometry.VolumeMassProperties.Compute(b); return m != null && m.Volume > 0.001; }))
        throw new Exception("PCB preview intersects shell or upper plate.");
}
var backup = root + "小车外壳模型2_rhino_PCB定位板添加前_" + Guid.NewGuid().ToString("N").Substring(0,8) + ".3dm";
if (!doc.Write3dmFile(backup, new Rhino.FileIO.FileWriteOptions { UpdateDocumentPath = false, SuppressDialogBoxes = true, SuppressAllInput = true })) throw new Exception("Backup failed.");
uint undo = doc.BeginUndoRecord("Add simplified PCB locator");
Guid added = Guid.Empty;
try
{
    int layerIndex = doc.Layers.FindByFullPath("05_PCB定位参考_无元器件", -1);
    if (layerIndex < 0) layerIndex = doc.Layers.Add("05_PCB定位参考_无元器件", attributes.ObjectColor);
    attributes.LayerIndex = layerIndex;
    if (existingBoards.Length == 1)
    {
        added = existingBoards[0].Id;
        if (!doc.Objects.Replace(added, placed)) throw new Exception("Failed replacing PCB preview.");
        doc.Objects.ModifyAttributes(added, attributes, true);
    }
    else added = doc.Objects.AddBrep(placed, attributes);
    if (added == Guid.Empty) throw new Exception("Failed adding PCB.");
    doc.Objects.UnselectAll(); doc.Objects.Select(added);
}
finally { doc.EndUndoRecord(undo); doc.Views.Redraw(); }
Rhino.RhinoApp.WriteLine("PCB_ID=" + added + " localBounds=" + box.Min + " -> " + box.Max + " thickness=" + thickness + " holeDiameter=" + (2 * radiusMm) + " holeSpacing=" + ((3228.3-118.1)*mil) + "x" + ((1771.7-118.1)*mil) + " shift=" + shift + " backup=" + backup);
