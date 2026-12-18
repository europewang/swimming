var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";Rhino.Geometry.Brep original=null;
using(var file=Rhino.FileIO.File3dm.Read(root+"before_thickness_transition_blend_20261031_232220.3dm"))foreach(var o in file.Objects)if(o!=null&&o.Geometry is Rhino.Geometry.Brep b&&b.DuplicateBrep().GetBoundingBox(true).Max.Z>90){original=b.DuplicateBrep();break;}
// A single even quartic controls each complete contact curve: t=(X-140)/124.
// The center slope is exactly zero, with no mirrored absolute-value kink.
Func<double,double,double,Rhino.Geometry.Brep> curtain=(z0,a,b)=>{
 double k=170.0/124,k2=k*k,k4=k2*k2;var power=new[]{z0+a*k2+b*k4,-4*a*k2-8*b*k4,4*a*k2+24*b*k4,-32*b*k4,16*b*k4};
 Func<int,int,double> choose=(n,r)=>{double result=1;for(int i=1;i<=r;i++)result=result*(n-i+1)/i;return result;};
 var points=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();for(int j=0;j<=4;j++){double z=0;for(int i=0;i<=j;i++)z+=power[i]*choose(j,i)/choose(4,i);points.Add(new Rhino.Geometry.Point3d(-30+85*j,-100,z));}
 return Rhino.Geometry.Surface.CreateExtrusion(new Rhino.Geometry.BezierCurve(points).ToNurbsCurve(),new Rhino.Geometry.Vector3d(0,300,0)).ToBrep();
};
var upperCurtain=curtain(55.5,24,-10);var lowerCurtain=curtain(49.5,30,-14);


var pieces=new System.Collections.Generic.List<Rhino.Geometry.Brep>();var remove=new[]{173,174,175,176,189,355,356,357,358,371};foreach(var f in original.Faces)if(!remove.Contains(f.FaceIndex))pieces.Add(f.DuplicateFace(false));
foreach(bool right in new[]{false,true}){
 int roof=right?355:173,body=right?371:189;var upperEdge=original.Edges[right?987:498];
 var lowerEdges=new[]{original.Edges[right?991:505].DuplicateCurve(),original.Edges[right?992:506].DuplicateCurve()};
 var lowerJoined=Rhino.Geometry.Curve.JoinCurves(lowerEdges,.01);if(lowerJoined.Length!=1)throw new Exception("Lower rail does not join");
 var retained=new Rhino.Geometry.Brep[2];var railLists=new System.Collections.Generic.List<Rhino.Geometry.BrepEdge>[2];
 for(int side=0;side<2;side++){
  var face=original.Faces[side==0?roof:body];Rhino.Geometry.Curve old=side==0?upperEdge.DuplicateCurve():lowerJoined[0];
  Rhino.Geometry.Curve[] intersections;Rhino.Geometry.Point3d[] hitPoints;Rhino.Geometry.Intersect.Intersection.BrepBrep(face.DuplicateFace(false),side==0?upperCurtain:lowerCurtain,.0001,out intersections,out hitPoints);if(intersections==null||intersections.Length==0)throw new Exception("Analytic contact intersection failed");var rails=Rhino.Geometry.Curve.JoinCurves(intersections,.001);
  var split=face.DuplicateFace(false).Faces[0].Split(rails,.002);if(split==null||split.Faces.Count<2)throw new Exception("Wider face trim failed side "+side);
  var selected=split.Faces.OrderByDescending(f=>Rhino.Geometry.AreaMassProperties.Compute(f).Area).First();selected.PerFaceColor=face.PerFaceColor;retained[side]=selected.DuplicateFace(false);
  railLists[side]=new System.Collections.Generic.List<Rhino.Geometry.BrepEdge>();foreach(var edge in retained[side].Edges){var p=edge.PointAtNormalizedLength(.5);double dist=rails.Min(c=>{double t;c.ClosestPoint(p,out t);return p.DistanceTo(c.PointAt(t));});if(dist<.02&&edge.GetLength()>10)railLists[side].Add(edge);}
  Rhino.RhinoApp.WriteLine("WIDE "+right+" side "+side+" railFragments="+rails.Length+" retainedArea="+Rhino.Geometry.AreaMassProperties.Compute(retained[side]).Area+" blendEdges="+railLists[side].Count);
 }
 pieces.AddRange(retained);
 foreach(var b in railLists[1]){var pb=b.PointAtNormalizedLength(.5);var a=railLists[0].OrderBy(e=>e.PointAtNormalizedLength(.5).DistanceTo(pb)).First();double start,end;a.ClosestPoint(b.PointAtStart,out start);a.ClosestPoint(b.PointAtEnd,out end);var domain=new Rhino.Geometry.Interval(Math.Min(start,end),Math.Max(start,end));bool reverse=a.PointAt(domain.Min).DistanceTo(b.PointAtEnd)<a.PointAt(domain.Min).DistanceTo(b.PointAtStart);var blend=Rhino.Geometry.Brep.CreateBlendSurface(a.Brep.Faces[0],a,domain,false,Rhino.Geometry.BlendContinuity.Curvature,b.Brep.Faces[0],b,b.Domain,reverse,Rhino.Geometry.BlendContinuity.Curvature);if(blend==null||blend.Length==0)throw new Exception("Wide curvature blend failed");foreach(var patch in blend){foreach(var f in patch.Faces)f.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);pieces.Add(patch);}}
}
var joined=Rhino.Geometry.Brep.JoinBreps(pieces,.01);if(joined==null||joined.Length!=1)throw new Exception("Wide blend join failed count="+(joined==null?-1:joined.Length));var result=joined[0];if(!result.IsValid)result.Repair(.01);if(!result.IsSolid)result.JoinNakedEdges(.01);
using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(result,new Rhino.DocObjects.ObjectAttributes());file.Write(root+"analytic_blend_candidate.3dm",8);}
if(!result.IsValid||!result.IsSolid)throw new Exception("Wide blend open gaps="+string.Join(";",result.DuplicateNakedEdgeCurves(true,true).Select(c=>c.GetBoundingBox(true).ToString())));
Rhino.RhinoApp.WriteLine("WIDE_BLEND_VALID faces="+result.Faces.Count+" volume="+Rhino.Geometry.VolumeMassProperties.Compute(result).Volume);


