var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var current=((Rhino.Geometry.Brep)d.Objects.FindId(id).Geometry).DuplicateBrep();var attributes=d.Objects.FindId(id).Attributes.Duplicate();Rhino.Geometry.Brep reference=null;
using(var file=Rhino.FileIO.File3dm.Read(root+"hanger_root_curvature_blend.3dm"))foreach(var o in file.Objects)if(o.Geometry is Rhino.Geometry.Brep shape){reference=shape.DuplicateBrep();break;}
System.Threading.Tasks.Task.Run(()=>{try{
var timer=System.Diagnostics.Stopwatch.StartNew();Action<string> progress=message=>System.IO.File.WriteAllText(root+"local_bridge_status.txt",DateTime.Now.ToString("O")+" "+message);
progress("Started background geometry calculation");
Func<double,double> ease=t=>{t=Math.Max(0,Math.Min(1,t));return t*t*t*(10-15*t+6*t*t);};
const int ny=49,nz=17;
var field=Rhino.Geometry.NurbsSurface.Create(3,false,4,4,ny,nz);var back=Rhino.Geometry.NurbsSurface.Create(3,false,4,4,ny,nz);
foreach(var s in new[]{field,back}){s.KnotsU.CreateUniformKnots(1);s.KnotsV.CreateUniformKnots(1);}
var sectionCache=new System.Collections.Generic.Dictionary<string,Rhino.Geometry.Curve[]>();
Func<Rhino.Geometry.Brep,double,double,double> firstX=(shape,y,z)=>{
 string key=(Object.ReferenceEquals(shape,current)?"C":"R")+z.ToString("R");
 if(!sectionCache.ContainsKey(key))sectionCache[key]=Rhino.Geometry.Brep.CreateContourCurves(shape,new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0,0,z),Rhino.Geometry.Vector3d.ZAxis));
 var ray=new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(-100,y,z),new Rhino.Geometry.Point3d(120.01,y,z));var hits=new System.Collections.Generic.List<double>();
 foreach(var curve in sectionCache[key]){var events=Rhino.Geometry.Intersect.Intersection.CurveCurve(ray,curve,.0001,.0001);if(events==null)continue;foreach(var e in events){hits.Add(e.PointA.X);if(e.IsOverlap)hits.Add(e.PointA2.X);}}
 hits.Sort();var unique=new System.Collections.Generic.List<double>();foreach(double x in hits)if(unique.Count==0||x-unique[unique.Count-1]>.0002)unique.Add(x);
 if(unique.Count(x=>x<100)%2==1)return 100;var candidates=unique.Where(x=>x>=100&&x<=120).ToArray();return candidates.Length>0?candidates.Min():120;
};
for(int j=0;j<nz;j++){
 if(timer.Elapsed.TotalSeconds>40)throw new Exception("Contour sampling time limit exceeded");progress("Sampling section "+j+"/"+nz);
 double v=(field.KnotsV[j]+field.KnotsV[j+1]+field.KnotsV[j+2])/3/field.Domain(1).Max,z=43+5*v,w=ease(v);
 for(int i=0;i<ny;i++){
  double u=(field.KnotsU[i]+field.KnotsU[i+1]+field.KnotsU[i+2])/3/field.Domain(0).Max,y=-43+54*u;
  double a=firstX(current,y,z),b=firstX(reference,y,z),x=a*(1-w)+b*w-.015;
  field.Points.SetPoint(i,j,new Rhino.Geometry.Point3d(x,y,z));back.Points.SetPoint(i,j,new Rhino.Geometry.Point3d(90,y,z));
 }
}
foreach(var s in new[]{field,back}){s.SetDomain(0,new Rhino.Geometry.Interval(0,1));s.SetDomain(1,new Rhino.Geometry.Interval(0,1));}
var skins=new System.Collections.Generic.List<Rhino.Geometry.Brep>{field.ToBrep(),back.ToBrep()};
foreach(int direction in new[]{0,1})foreach(double t in new[]{0.0,1.0})skins.Add(Rhino.Geometry.NurbsSurface.CreateRuledSurface(field.IsoCurve(direction,t),back.IsoCurve(direction,t)).ToBrep());
var cutterPieces=Rhino.Geometry.Brep.JoinBreps(skins,.001);if(cutterPieces==null||cutterPieces.Length!=1||!cutterPieces[0].IsSolid)throw new Exception("Transition cutter failed");
var left=cutterPieces[0];if(left.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)left.Flip();var right=left.DuplicateBrep();right.Transform(Rhino.Geometry.Transform.Mirror(new Rhino.Geometry.Point3d(140,0,0),Rhino.Geometry.Vector3d.XAxis));if(right.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)right.Flip();
progress("Extracting local regions");
Func<double,double,Rhino.Geometry.Brep> box=(low,high)=>new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(100,-50,low),new Rhino.Geometry.Point3d(180,20,high)).ToBrep();
var outside=Rhino.Geometry.Brep.CreateBooleanDifference(current,box(43,70),.001);var upper=Rhino.Geometry.Brep.CreateBooleanIntersection(reference,box(48,70),.001);
var currentBand=Rhino.Geometry.Brep.CreateBooleanIntersection(current,box(43,48),.001);var referenceBand=Rhino.Geometry.Brep.CreateBooleanIntersection(reference,box(43,48),.001);if(currentBand==null||referenceBand==null)throw new Exception("Bridge extraction failed");
using(var cache=new Rhino.FileIO.File3dm()){foreach(var part in currentBand)cache.Objects.AddBrep(part,new Rhino.DocObjects.ObjectAttributes{Name="currentBand"});foreach(var part in referenceBand)cache.Objects.AddBrep(part,new Rhino.DocObjects.ObjectAttributes{Name="referenceBand"});foreach(var part in outside)cache.Objects.AddBrep(part,new Rhino.DocObjects.ObjectAttributes{Name="outside"});foreach(var part in upper)cache.Objects.AddBrep(part,new Rhino.DocObjects.ObjectAttributes{Name="upper"});cache.Objects.AddBrep(left,new Rhino.DocObjects.ObjectAttributes{Name="leftCutter"});cache.Objects.AddBrep(right,new Rhino.DocObjects.ObjectAttributes{Name="rightCutter"});cache.Write(root+"local_step_bridge_work.3dm",8);}
progress("Combining thin bridge sources");var sources=currentBand.Concat(referenceBand).ToArray();var mid=Rhino.Geometry.Brep.CreateBooleanUnion(sources,.001);
if(mid==null||mid.Length==0){foreach(var part in sources)part.Faces.ShrinkFaces();mid=Rhino.Geometry.Brep.CreateBooleanUnion(sources,.005,false);}
if(mid==null||mid.Length==0)mid=Rhino.Geometry.Brep.CreateBooleanUnion(sources.Reverse(),.01,false);
if(mid==null||mid.Length==0)throw new Exception("Bridge source union failed");
progress("Trimming blended boundary");
var trimmed=Rhino.Geometry.Brep.CreateBooleanDifference(mid,new[]{left,right},.001);if(trimmed==null||trimmed.Length==0)throw new Exception("Bridge shaping failed");
var all=new System.Collections.Generic.List<Rhino.Geometry.Brep>();all.AddRange(outside);all.AddRange(upper);all.AddRange(trimmed);
progress("Assembling local replacement");
var joined=Rhino.Geometry.Brep.CreateBooleanUnion(all,.001);if(joined==null||joined.Length!=1)joined=Rhino.Geometry.Brep.CreateBooleanUnion(all,.005,false);
if(joined==null||joined.Length!=1||!joined[0].IsValid||!joined[0].IsSolid)throw new Exception("Transition assembly failed");
var result=joined[0];foreach(var f in result.Faces)if(f.PerFaceColor.IsEmpty)f.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(result,attributes);file.Write(root+"local_step_bridge_candidate.3dm",8);}
progress("READY valid/solid=True faces="+result.Faces.Count);
}catch(Exception error){System.IO.File.WriteAllText(root+"local_bridge_status.txt","FAILED "+error.ToString());}});
Rhino.RhinoApp.WriteLine("Background candidate job started; active document unchanged.");
