var doc = __rhino_doc__;
const double tol = 0.001;
var root = @"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var ids = new[] { Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c"), Guid.Parse("68ddba32-e31f-4db3-95fe-301035b5038d"), Guid.Parse("565e7ac4-8c49-4fb8-87e9-46c38ea8faa5"), Guid.Parse("9c72c415-1024-4f04-8044-b50aab8ff31e") };
var old = ids.ToDictionary(id => id, id => ((Rhino.Geometry.Brep)doc.Objects.FindId(id).Geometry).DuplicateBrep());
var attrs = ids.ToDictionary(id => id, id => doc.Objects.FindId(id).Attributes.Duplicate());
var shell = old[ids[0]];
Func<double,double,Rhino.Geometry.Point3d> p = (x,z) => new Rhino.Geometry.Point3d(x,z,0);
Func<Rhino.Geometry.Curve[],Rhino.Geometry.Curve> join = segments => {
    var c=Rhino.Geometry.Curve.JoinCurves(segments,1e-6);
    if(c.Length!=1 || !c[0].IsClosed) throw new Exception("Open profile");
    if(c[0].ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.CounterClockwise)c[0].Reverse();
    return c[0];
};
Func<Rhino.Geometry.Curve,double,double,double,Rhino.Geometry.Brep> sideExtrude = (c,depth,x,y) => {
    var b=Rhino.Geometry.Extrusion.Create(c,depth,true).ToBrep(true);
    var t=Rhino.Geometry.Transform.Identity;t.M03=x;t.M11=0;t.M12=1;t.M13=y;t.M21=1;t.M22=0;
    b.Transform(t);if(b.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)b.Flip();return b;
};
// Fill only the two unused square notches, within the original wall thickness.
var patches = new[] {
    new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(47.9,0,2),new Rhino.Geometry.Point3d(79.1,2.5,27.4)).ToBrep(),
    new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(218.9,0,2),new Rhino.Geometry.Point3d(249.1,2.5,27.4)).ToBrep()
};
var filled=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{shell}.Concat(patches),tol);
if(filled==null||filled.Length!=1||!filled[0].IsValid||!filled[0].IsSolid)throw new Exception("Unused-side patch union failed");
foreach(var x in new[]{63.5,234.0})foreach(var z in new[]{3.0,15.0,26.0})
    if(!filled[0].IsPointInside(new Rhino.Geometry.Point3d(x,1.25,z),tol,true))throw new Exception("An unused-side square notch is not filled");
var cutters=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
var frames=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
foreach(var x in new[]{63.5,234.0}) {
    double ri=20.2,ro=23.2,zc=25.5;
    var cut=join(new Rhino.Geometry.Curve[]{new Rhino.Geometry.LineCurve(p(-ri,1.9),p(ri,1.9)),new Rhino.Geometry.LineCurve(p(ri,1.9),p(ri,zc)),new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(ri,zc),p(0,zc+ri),p(-ri,zc))),new Rhino.Geometry.LineCurve(p(-ri,zc),p(-ri,1.9))});
    cutters.Add(sideExtrude(cut,12,x,104));
    var frame=join(new Rhino.Geometry.Curve[]{new Rhino.Geometry.LineCurve(p(-ro,2),p(-ro,zc)),new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(-ro,zc),p(0,zc+ro),p(ro,zc))),new Rhino.Geometry.LineCurve(p(ro,zc),p(ro,2)),new Rhino.Geometry.LineCurve(p(ro,2),p(ri,2)),new Rhino.Geometry.LineCurve(p(ri,2),p(ri,zc)),new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(ri,zc),p(0,zc+ri),p(-ri,zc))),new Rhino.Geometry.LineCurve(p(-ri,zc),p(-ri,2)),new Rhino.Geometry.LineCurve(p(-ri,2),p(-ro,2))});
    frames.Add(sideExtrude(frame,6.05,x,107.45));
}
var cutShell=Rhino.Geometry.Brep.CreateBooleanDifference(filled,cutters,tol);
if(cutShell==null||cutShell.Length!=1||!cutShell[0].IsSolid)throw new Exception("Original-station motor opening cut failed");
var union=Rhino.Geometry.Brep.CreateBooleanUnion(cutShell.Concat(frames),tol);
if(union==null||union.Length!=1||!union[0].IsValid||!union[0].IsSolid)throw new Exception("Mating rim union failed");
var result=union[0];result.MergeCoplanarFaces(tol,tol);
var a=old[ids[2]].DuplicateBrep();var b=old[ids[3]].DuplicateBrep();
// Align the existing bracket centers to the original square notch centers.
var ba=a.GetBoundingBox(true);var bb=b.GetBoundingBox(true);
a.Transform(Rhino.Geometry.Transform.Translation(63.5-(ba.Min.X+ba.Max.X)/2,0,0));
b.Transform(Rhino.Geometry.Transform.Translation(234-(bb.Min.X+bb.Max.X)/2,0,0));
foreach(var bracket in new[]{a,b}) {
    var overlap=Rhino.Geometry.Brep.CreateBooleanIntersection(new[]{result},new[]{bracket},tol);
    if(overlap!=null && overlap.Sum(v=>Rhino.Geometry.VolumeMassProperties.Compute(v)?.Volume??0)>0.01)throw new Exception("Bracket intersects shell");
    if(Math.Abs(bracket.GetBoundingBox(true).Min.Z+2)>1e-5)throw new Exception("Bracket foot is not below the plate");
}
var outer=new Rhino.Geometry.PolylineCurve(new[]{new Rhino.Geometry.Point3d(0,0,0),new Rhino.Geometry.Point3d(280,0,0),new Rhino.Geometry.Point3d(280,110,0),new Rhino.Geometry.Point3d(0,110,0),new Rhino.Geometry.Point3d(0,0,0)});
var ex=Rhino.Geometry.Extrusion.Create(outer,2,true);Rhino.Geometry.Transform inverse;
if(ex==null||!ex.GetProfileTransformation(0).TryGetInverse(out inverse))throw new Exception("Plate profile failed");
var holeCenters=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
foreach(var station in new[]{63.5,234.0})foreach(var x in new[]{station-15,station+15})foreach(var y in new[]{80.5,104.5}){
    var center=new Rhino.Geometry.Point3d(x,y,0);holeCenters.Add(center);
    var c=new Rhino.Geometry.Circle(center,1.6).ToNurbsCurve();c.Transform(inverse);
    if(c.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.Clockwise)c.Reverse();
    if(!ex.AddInnerProfile(c))throw new Exception("Plate hole failed");
}
var plate=ex.ToBrep(true);
if(!plate.IsValid||!plate.IsSolid||Math.Abs(Rhino.Geometry.VolumeMassProperties.Compute(plate).Volume-(280*110-8*Math.PI*1.6*1.6)*2)>.01)throw new Exception("Plate validity/volume failed");
foreach(var x in new[]{63.5,234.0}) {
    if(!result.IsPointInside(new Rhino.Geometry.Point3d(x,1.25,15),tol,true))throw new Exception("Unused-side opening remains");
    if(result.IsPointInside(new Rhino.Geometry.Point3d(x,109,20),tol,true))throw new Exception("Motor-side opening is blocked");
}
foreach(var bracket in new[]{a,b})foreach(var edge in bracket.Edges){Rhino.Geometry.Circle c;if(edge.TryGetCircle(out c,1e-5)&&Math.Abs(c.Radius-1.6)<1e-5&&Math.Abs(c.Center.Z)<1e-5&&!holeCenters.Any(h=>h.DistanceTo(c.Center)<1e-5))throw new Exception("Bracket/plate hole mismatch");}
var backup=root+"before_correct_original_stations_"+Guid.NewGuid().ToString("N").Substring(0,8)+".3dm";
if(!doc.Write3dmFile(backup,new Rhino.FileIO.FileWriteOptions{UpdateDocumentPath=false,SuppressDialogBoxes=true,SuppressAllInput=true}))throw new Exception("Backup failed");
var record=doc.BeginUndoRecord("Correct original motor stations and seal unused side");
try {
    var replacements=new[]{result,plate,a,b};
    for(int i=0;i<ids.Length;i++)if(!doc.Objects.Replace(ids[i],replacements[i],false))throw new Exception("Object replacement failed");
    foreach(var id in ids){var at=attrs[id].Duplicate();at.SetUserString("LayoutCorrection","Original square opening centers X63.5/X234; motors on Y110 side; Y0 notches filled; bracket feet Z-2..0; eight matching D3.2 plate holes");doc.Objects.ModifyAttributes(id,at,true);}
    Rhino.RhinoApp.WriteLine("CORRECTED: original stations=63.5,234; drive side=Y110; unused Y0 square holes filled and fused; shell valid="+result.IsValid+" solid="+result.IsSolid+"; footZ=-2..0; plate holes=8 D3.2; backup="+backup);
}catch{foreach(var id in ids){doc.Objects.Replace(id,old[id],false);doc.Objects.ModifyAttributes(id,attrs[id],true);}throw;}
finally{doc.EndUndoRecord(record);doc.Views.Redraw();}
