var doc = __rhino_doc__;
var root = @"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var ids = new[]
{
    Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c"),
    Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d"),
    Guid.Parse("565e7ac4-8c49-4fb8-87e9-46c38ea8faa5"),
    Guid.Parse("9c72c415-1024-4f04-8044-b50aab8ff31e")
};
var backup = root + "小车外壳模型2_rhino_同侧双驱动轮修改前_" + Guid.NewGuid().ToString("N").Substring(0,8) + ".3dm";
if (!doc.Write3dmFile(backup, new Rhino.FileIO.FileWriteOptions { UpdateDocumentPath=false, SuppressDialogBoxes=true, SuppressAllInput=true })) throw new Exception("Could not save the pre-change backup.");
using (var candidate = Rhino.FileIO.File3dm.Read(root + "小车外壳_同侧双驱动轮_候选.3dm"))
{
    var replacements = ids.ToDictionary(id => id, id =>
    {
        var source = candidate.Objects.FirstOrDefault(o => o.Id == id);
        var live = doc.Objects.FindId(id);
        if (source == null || live == null || !(source.Geometry is Rhino.Geometry.Brep b) || !b.IsValid || !b.IsSolid)
            throw new Exception("Invalid or missing source/live Brep: " + id);
        return (geometry:(Rhino.Geometry.GeometryBase)source.Geometry.Duplicate(), attributes:live.Attributes.Duplicate(), sourceAttributes:source.Attributes);
    });
    var oldGeometry = ids.ToDictionary(id => id, id => doc.Objects.FindId(id).Geometry.Duplicate());
    var oldAttributes = ids.ToDictionary(id => id, id => doc.Objects.FindId(id).Attributes.Duplicate());
    uint undo = doc.BeginUndoRecord("Relocate two motor brackets to one side");
    var changed = new System.Collections.Generic.List<Guid>();
    try
    {
        foreach (var id in ids)
        {
            var replacement = replacements[id];
            foreach (var key in new[] { "DriveLayout", "MotorOpenings", "RemovedOldHoles", "NewMountHoles", "Layout" })
            {
                var value = replacement.sourceAttributes.GetUserString(key);
                if (value != null) replacement.attributes.SetUserString(key, value);
            }
            if (id == ids[1]) replacement.attributes.Name = "底板_280x110x2_电机支架新孔位8孔";
            if (!doc.Objects.Replace(id, (Rhino.Geometry.Brep)replacement.geometry, false)) throw new Exception("Brep replace failed: " + id);
            changed.Add(id);
            if (!doc.Objects.ModifyAttributes(id, replacement.attributes, true)) throw new Exception("Attribute replace failed: " + id);
        }
        var shell = doc.Objects.FindId(ids[0]).Geometry as Rhino.Geometry.Brep;
        var plate = doc.Objects.FindId(ids[1]).Geometry as Rhino.Geometry.Brep;
        var a = doc.Objects.FindId(ids[2]).Geometry as Rhino.Geometry.Brep;
        var b = doc.Objects.FindId(ids[3]).Geometry as Rhino.Geometry.Brep;
        if (shell == null || !shell.IsValid || !shell.IsSolid || plate == null || !plate.IsValid || !plate.IsSolid || a == null || !a.IsSolid || b == null || !b.IsSolid)
            throw new Exception("Post-replacement solid validation failed.");
        var bboxA = a.GetBoundingBox(true); var bboxB = b.GetBoundingBox(true);
        if (Math.Abs(bboxA.Min.Z + 2) > 1e-6 || Math.Abs(bboxB.Min.Z + 2) > 1e-6)
            throw new Exception("Bracket feet do not sit below the plate.");
        foreach (var bracket in new[] { a, b })
        {
            var footHolesAtPlate = bracket.Edges.Count(e => { Rhino.Geometry.Circle c; return e.TryGetCircle(out c,1e-5) && Math.Abs(c.Radius-1.6)<1e-5 && Math.Abs(c.Center.Z)<1e-6; });
            if (footHolesAtPlate != 4) throw new Exception("A bracket foot does not align with the plate plane.");
        }
        var upper = plate.Faces.First(f => Math.Abs(f.GetBoundingBox(true).Min.Z-2)<1e-6 && Math.Abs(f.GetBoundingBox(true).Max.Z-2)<1e-6);
        if (upper.Loops.Count != 9) throw new Exception("Plate does not have exactly eight new mounting holes.");
        var holes = new System.Collections.Generic.List<Rhino.Geometry.Circle>();
        foreach (var e in plate.Edges) { Rhino.Geometry.Circle c; if (e.TryGetCircle(out c,1e-5) && Math.Abs(c.Radius-1.6)<1e-5) holes.Add(c); }
        if (holes.Count != 16) throw new Exception("Expected eight through holes, top and bottom circular edges.");
        foreach (var expected in new[] { new Rhino.Geometry.Point2d(95,80.5),new Rhino.Geometry.Point2d(95,104.5),new Rhino.Geometry.Point2d(125,80.5),new Rhino.Geometry.Point2d(125,104.5),new Rhino.Geometry.Point2d(205,80.5),new Rhino.Geometry.Point2d(205,104.5),new Rhino.Geometry.Point2d(235,80.5),new Rhino.Geometry.Point2d(235,104.5) })
            if (!holes.Any(c => Math.Abs(c.Center.X-expected.X)<1e-5 && Math.Abs(c.Center.Y-expected.Y)<1e-5)) throw new Exception("A new mounting hole is missing at " + expected);
        var volume = Rhino.Geometry.VolumeMassProperties.Compute(plate).Volume;
        var expectedVolume = (280*110-8*Math.PI*1.6*1.6)*2;
        if (Math.Abs(volume-expectedVolume)>0.01) throw new Exception("Plate has unplanned holes or volume.");
        Rhino.RhinoApp.WriteLine("LAYOUT_COMMITTED ids="+string.Join(",",ids)+" shellClosed=true bracketsBelowPlate=true stations=110,220 plateThroughHoles=8 D3.2 plateVolume="+volume+" backup="+backup);
    }
    catch
    {
        foreach (var id in changed)
        {
            doc.Objects.Replace(id, (Rhino.Geometry.Brep)oldGeometry[id], false);
            doc.Objects.ModifyAttributes(id, oldAttributes[id], true);
        }
        throw;
    }
    finally { doc.EndUndoRecord(undo); doc.Views.Redraw(); }
}
