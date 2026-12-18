var doc=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";const double tol=0.001;
var shellId=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var live=(Rhino.Geometry.Brep)doc.Objects.FindId(shellId).Geometry;
Rhino.Geometry.Brep reference;
using(var file=Rhino.FileIO.File3dm.Read(root+"before_commit_lower_shell_2mm_20261030_232040.3dm"))reference=((Rhino.Geometry.Brep)file.Objects.First(o=>o!=null&&o.Id==shellId).Geometry).DuplicateBrep();
var band=Rhino.Geometry.Brep.JoinBreps(new[]{114,134,135}.Select(i=>reference.Faces[i].DuplicateFace(false)),tol);
if(band==null||band.Length!=1)throw new Exception("Reference exterior band could not be identified");
Rhino.Geometry.Brep[] blends,walls;
var inset=Rhino.Geometry.Brep.CreateOffsetBrep(band[0],-0.1,false,false,tol,out blends,out walls);
if(inset==null||inset.Length!=1)throw new Exception("Root fusion inset failed");
var coating=Rhino.Geometry.Brep.CreateOffsetBrep(inset[0],2.1,true,false,tol,out blends,out walls);
if(coating==null||coating.Length==0)throw new Exception("Root coating offset failed");
foreach(var b in coating){if(!b.IsValid||!b.IsSolid)throw new Exception("Invalid root coating");if(b.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)b.Flip();}
Func<double,double,Rhino.Geometry.Point3d> p=(x,z)=>new Rhino.Geometry.Point3d(x,z,0);
var localized=new System.Collections.Generic.List<Rhino.Geometry.Brep>();
foreach(var x in new[]{63.5,234.0}){
    const double r=30.5,zc=25.5;
    var c=Rhino.Geometry.Curve.JoinCurves(new Rhino.Geometry.Curve[]{new Rhino.Geometry.LineCurve(p(-r,1.5),p(r,1.5)),new Rhino.Geometry.LineCurve(p(r,1.5),p(r,zc)),new Rhino.Geometry.ArcCurve(new Rhino.Geometry.Arc(p(r,zc),p(0,zc+r),p(-r,zc))),new Rhino.Geometry.LineCurve(p(-r,zc),p(-r,1.5))},tol)[0];
    if(c.ClosedCurveOrientation(Rhino.Geometry.Plane.WorldXY)!=Rhino.Geometry.CurveOrientation.CounterClockwise)c.Reverse();
    var mask=Rhino.Geometry.Extrusion.Create(c,32,true).ToBrep(true);var t=Rhino.Geometry.Transform.Identity;t.M03=x;t.M11=0;t.M12=1;t.M13=94;t.M21=1;t.M22=0;mask.Transform(t);if(mask.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)mask.Flip();
    var patches=Rhino.Geometry.Brep.CreateBooleanIntersection(coating,new[]{mask},tol);
    if(patches==null||patches.Length==0)throw new Exception("Could not localize one motor root patch");
    foreach(var b in patches){if(!b.IsValid||!b.IsSolid)throw new Exception("Invalid localized root patch");if(b.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)b.Flip();localized.Add(b);}
}
using(var f=new Rhino.FileIO.File3dm()){f.Objects.AddBrep(live,new Rhino.DocObjects.ObjectAttributes{Name="Original"});foreach(var b in localized)f.Objects.AddBrep(b,new Rhino.DocObjects.ObjectAttributes{Name="RootAddition"});f.Write(root+"motor_root_additions_debug.3dm",8);}
var result=live.DuplicateBrep();
for(int i=0;i<localized.Count;i++){
    var joined=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{result,localized[i]},tol);
    if(joined==null||joined.Length!=1||!joined[0].IsValid||!joined[0].IsSolid)throw new Exception("Root fusion failed at patch "+i+" count="+(joined==null?-1:joined.Length));
    result=joined[0];
}
using(var file=new Rhino.FileIO.File3dm()){var a=doc.Objects.FindId(shellId).Attributes.Duplicate();a.SetUserString("SourceVolume",Rhino.Geometry.VolumeMassProperties.Compute(live).Volume.ToString("R"));file.Objects.AddBrep(result,a);if(!file.Write(root+"integral_motor_root_filled.3dm",8))throw new Exception("Filled root candidate could not be saved");}
Rhino.RhinoApp.WriteLine("ROOTS_FILLED valid="+result.IsValid+" solid="+result.IsSolid+" addedV="+(Rhino.Geometry.VolumeMassProperties.Compute(result).Volume-Rhino.Geometry.VolumeMassProperties.Compute(live).Volume)+" faces="+result.Faces.Count);
