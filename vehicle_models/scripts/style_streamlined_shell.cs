var doc=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";const double tol=0.001;
var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var original=((Rhino.Geometry.Brep)doc.Objects.FindId(id).Geometry).DuplicateBrep();
Rhino.Geometry.Brep shell;
using(var file=Rhino.FileIO.File3dm.Read(root+"streamlined_filleted_candidate.3dm"))shell=((Rhino.Geometry.Brep)file.Objects.First(o=>o!=null&&o.Id==id).Geometry).DuplicateBrep();
if(!shell.IsValid||!shell.IsSolid)throw new Exception("Filleted shell is invalid");
var outer=shell.Faces.OrderByDescending(f=>Rhino.Geometry.AreaMassProperties.Compute(f).Area).First();
var outerIndex=outer.FaceIndex;var faceBrep=outer.DuplicateFace(false);
Func<double,double> wave=x=>59+8*Math.Cos(2*Math.PI*(x+50)/380)+3*Math.Sin(2*Math.PI*(x+50)/380);
var splitCurves=new System.Collections.Generic.List<Rhino.Geometry.Curve>();
foreach(var delta in new[]{-0.35,0.35}){
    var points=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
    for(int i=0;i<=40;i++){var x=-65+i*10.5;points.Add(new Rhino.Geometry.Point3d(x,-100,wave(x)+delta));}
    var c=Rhino.Geometry.Curve.CreateInterpolatedCurve(points,3);
    var sheet=Rhino.Geometry.Surface.CreateExtrusion(c,new Rhino.Geometry.Vector3d(0,350,0)).ToBrep();
    Rhino.Geometry.Curve[] curves;Rhino.Geometry.Point3d[] hits;
    if(!Rhino.Geometry.Intersect.Intersection.BrepBrep(faceBrep,sheet,tol,out curves,out hits)||curves.Length==0)throw new Exception("Flowing surface stripe intersection failed");
    splitCurves.AddRange(Rhino.Geometry.Curve.JoinCurves(curves,tol));
}
Rhino.Geometry.Curve[] belt;Rhino.Geometry.Point3d[] beltPoints;
if(!Rhino.Geometry.Intersect.Intersection.BrepPlane(faceBrep,new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0,0,9),Rhino.Geometry.Vector3d.ZAxis),tol,out belt,out beltPoints))throw new Exception("Lower belt intersection failed");
splitCurves.AddRange(belt);
var split=outer.Split(splitCurves,tol);
if(split==null||split.Faces.Count<4)throw new Exception("Surface styling split failed");
Rhino.RhinoApp.WriteLine("STYLE_SPLIT originalFaces="+shell.Faces.Count+" splitFaces="+split.Faces.Count+" splitSolid="+split.IsSolid);
var pearl=System.Drawing.Color.FromArgb(235,242,245);
var panel=System.Drawing.Color.FromArgb(205,218,224);
var graphite=System.Drawing.Color.FromArgb(36,49,58);
var cyan=System.Drawing.Color.FromArgb(26,190,203);
int stripeCount=0,lowerCount=0,panelCount=0,upperCount=0;
var outerSurface=outer.UnderlyingSurface();
var styledFaces=split.Faces.Where(f=>{
    foreach(var t in new[]{0.23,0.51,0.73}){
        var point=f.PointAt(f.Domain(0).ParameterAt(t),f.Domain(1).ParameterAt(t));double u,v;
        if(!outerSurface.ClosestPoint(point,out u,out v)||outerSurface.PointAt(u,v).DistanceTo(point)>0.0001)return false;
    }
    return true;
}).ToArray();
if(styledFaces.Length<4)throw new Exception("Could not identify the split outer skin patches");
foreach(var face in split.Faces){
    var bounds=face.GetBoundingBox(true);face.PerFaceColor=bounds.Max.Z<9.05?graphite:pearl;
    if(Math.Abs(bounds.Min.Y-113.5)<1e-5&&Math.Abs(bounds.Max.Y-113.5)<1e-5)face.PerFaceColor=graphite;
    Rhino.Geometry.Cylinder cylinder;
    if(face.TryGetCylinder(out cylinder,1e-5)&&Math.Abs(cylinder.Radius-20.2)<1e-5)face.PerFaceColor=cyan;
}
foreach(var face in styledFaces){
    var meshes=Rhino.Geometry.Mesh.CreateFromBrep(face.DuplicateFace(false),Rhino.Geometry.MeshingParameters.FastRenderMesh);
    var vertices=meshes.SelectMany(m=>m.Vertices.Select(v=>new Rhino.Geometry.Point3d(v.X,v.Y,v.Z))).ToArray();
    if(vertices.Length==0)throw new Exception("Cannot classify styling patch");
    var offsets=vertices.Select(v=>v.Z-wave(v.X)).ToArray();
    if(vertices.Max(v=>v.Z)<9.05){face.PerFaceColor=graphite;lowerCount++;}
    else if(offsets.Max(v=>Math.Abs(v))<0.65){face.PerFaceColor=cyan;stripeCount++;}
    else if(offsets.Average()>0){face.PerFaceColor=pearl;upperCount++;}
    else{face.PerFaceColor=panel;panelCount++;}
}
if(stripeCount<1||lowerCount<1||panelCount<1||upperCount<1)throw new Exception("Missing one of the intended color regions");
// BrepFace.Split returns the complete parent Brep, including unchanged faces.
var result=split;
if(!result.IsValid||!result.IsSolid)throw new Exception("Styled shell is no longer a closed valid solid");
if(Math.Abs(Rhino.Geometry.VolumeMassProperties.Compute(result).Volume-Rhino.Geometry.VolumeMassProperties.Compute(shell).Volume)>0.05)throw new Exception("Surface styling changed shell material volume");
foreach(var otherId in new[]{Guid.Parse("565e7ac4-8c49-4fb8-87e9-46c38ea8faa5"),Guid.Parse("9c72c415-1024-4f04-8044-b50aab8ff31e"),Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb"),Guid.Parse("6a7b1ebe-401f-43d1-92f3-3be5f70767a1")}){
    var b=(Rhino.Geometry.Brep)doc.Objects.FindId(otherId).Geometry;
    var overlap=Rhino.Geometry.Brep.CreateBooleanIntersection(new[]{result},new[]{b},tol);
    if(overlap!=null&&overlap.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0)>0.02)throw new Exception("Styled shell interferes with an existing component");
}
foreach(var face in result.Faces){
    var pieces=Rhino.Geometry.Mesh.CreateFromBrep(face.DuplicateFace(false),Rhino.Geometry.MeshingParameters.Smooth);
    var cache=new Rhino.Geometry.Mesh();
    foreach(var mesh in pieces){mesh.VertexColors.CreateMonotoneMesh(face.PerFaceColor);cache.Append(mesh);}
    if(cache.Vertices.Count>0)face.SetMesh(Rhino.Geometry.MeshType.Render,cache);
}
var a=doc.Objects.FindId(id).Attributes.Duplicate();a.Name="流线圆润外壳_340_宽圆顶_珍珠白石墨灰青色饰线";a.WireDensity=-1;a.ObjectColor=pearl;
a.SetUserString("Appearance","Real Brep face color regions: pearl curved roof, soft gray panel, graphite lower belt, 0.7mm flowing cyan painted stripe; motor-to-body concave blends R1.5; stripes are color divisions, not open grooves");
a.SetUserString("SourceVolume",Rhino.Geometry.VolumeMassProperties.Compute(original).Volume.ToString("R"));
using(var file=new Rhino.FileIO.File3dm()){a.LayerIndex=0;file.Objects.AddBrep(result,a);file.Settings.ModelUnitSystem=Rhino.UnitSystem.Millimeters;file.Settings.ModelAbsoluteTolerance=tol;if(!file.Write(root+"streamlined_styled_candidate.3dm",8))throw new Exception("Styled candidate save failed");}
Rhino.RhinoApp.WriteLine("STYLE_READY stripeFaces="+stripeCount+" lower="+lowerCount+" panel="+panelCount+" roof="+upperCount+" solid="+result.IsSolid+" faces="+result.Faces.Count);
