var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";Rhino.Geometry.Brep original=null;
using(var file=Rhino.FileIO.File3dm.Read(root+"before_thickness_transition_blend_20261031_232220.3dm"))foreach(var o in file.Objects)if(o!=null&&o.Geometry is Rhino.Geometry.Brep b&&b.DuplicateBrep().GetBoundingBox(true).Max.Z>90){original=b.DuplicateBrep();break;}
var pieces=new System.Collections.Generic.List<Rhino.Geometry.Brep>();var remove=new[]{173,174,175,176,189,355,356,357,358,371};foreach(var f in original.Faces)if(!remove.Contains(f.FaceIndex))pieces.Add(f.DuplicateFace(false));
foreach(bool right in new[]{false,true}){
 int roof=right?355:173,body=right?371:189;var upperEdge=original.Edges[right?987:498];
 var lowerEdges=new[]{original.Edges[right?991:505].DuplicateCurve(),original.Edges[right?992:506].DuplicateCurve()};
 var lowerJoined=Rhino.Geometry.Curve.JoinCurves(lowerEdges,.01);if(lowerJoined.Length!=1)throw new Exception("Lower rail does not join");
 var retained=new Rhino.Geometry.Brep[2];var railLists=new System.Collections.Generic.List<Rhino.Geometry.BrepEdge>[2];
 for(int side=0;side<2;side++){
  if(side==1){retained[1]=original.Faces[body].DuplicateFace(false);railLists[1]=retained[1].Edges.Where(e=>{var p=e.PointAtNormalizedLength(.5);return lowerEdges.Min(c=>{double t;c.ClosestPoint(p,out t);return p.DistanceTo(c.PointAt(t));})<.01&&e.GetLength()>10;}).ToList();continue;}
  var face=original.Faces[side==0?roof:body];Rhino.Geometry.Curve old=side==0?upperEdge.DuplicateCurve():lowerJoined[0];
  var points=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();for(int i=0;i<=240;i++){var p=old.PointAtNormalizedLength(i/240.0);double dx=Math.Abs(p.X-140);p.Z+=(side==0?5:-3)-.0496*dx*Math.Exp(-dx*dx/225);points.Add(p);}
  var shifted=Rhino.Geometry.Curve.CreateInterpolatedCurve(points,3);var pulled=Rhino.Geometry.Curve.PullToBrepFace(shifted,face,.001);
  if(pulled==null||pulled.Length==0)throw new Exception("Rail projection failed");var rails=Rhino.Geometry.Curve.JoinCurves(pulled,.01);
  var split=face.DuplicateFace(false).Faces[0].Split(rails,.002);if(split==null||split.Faces.Count<2)throw new Exception("Wider face trim failed side "+side);
  var selected=split.Faces.OrderByDescending(f=>Rhino.Geometry.AreaMassProperties.Compute(f).Area).First();selected.PerFaceColor=face.PerFaceColor;retained[side]=selected.DuplicateFace(false);
  railLists[side]=new System.Collections.Generic.List<Rhino.Geometry.BrepEdge>();foreach(var edge in retained[side].Edges){var p=edge.PointAtNormalizedLength(.5);double dist=rails.Min(c=>{double t;c.ClosestPoint(p,out t);return p.DistanceTo(c.PointAt(t));});if(dist<.02&&edge.GetLength()>10)railLists[side].Add(edge);}
  Rhino.RhinoApp.WriteLine("WIDE "+right+" side "+side+" railFragments="+rails.Length+" retainedArea="+Rhino.Geometry.AreaMassProperties.Compute(retained[side]).Area+" blendEdges="+railLists[side].Count);
 }
 pieces.AddRange(retained);
 foreach(var b in railLists[1]){var pb=b.PointAtNormalizedLength(.5);var a=railLists[0].OrderBy(e=>e.PointAtNormalizedLength(.5).DistanceTo(pb)).First();double start,end;a.ClosestPoint(b.PointAtStart,out start);a.ClosestPoint(b.PointAtEnd,out end);var domain=new Rhino.Geometry.Interval(Math.Min(start,end),Math.Max(start,end));bool reverse=a.PointAt(domain.Min).DistanceTo(b.PointAtEnd)<a.PointAt(domain.Min).DistanceTo(b.PointAtStart);var blend=Rhino.Geometry.Brep.CreateBlendSurface(a.Brep.Faces[0],a,domain,false,Rhino.Geometry.BlendContinuity.Curvature,b.Brep.Faces[0],b,b.Domain,reverse,Rhino.Geometry.BlendContinuity.Curvature);if(blend==null||blend.Length==0)throw new Exception("Wide curvature blend failed");foreach(var patch in blend){foreach(var f in patch.Faces)f.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);pieces.Add(patch);}}
}
// Constrain the two mirrored blend boundaries to the actual symmetry plane.
for(int pi=pieces.Count-1;pi>=0;pi--){var piece=pieces[pi];if(piece.Faces.Count!=1)continue;var box=piece.GetBoundingBox(true);if(box.Min.Z<48||box.Max.Z<55)continue;var ns=piece.Faces[0].UnderlyingSurface().ToNurbsSurface();bool changed=false;
 foreach(int dir in new[]{0,1})foreach(bool last in new[]{false,true}){int count=dir==0?ns.Points.CountU:ns.Points.CountV,across=dir==0?ns.Points.CountV:ns.Points.CountU;int edge=last?count-1:0,neighbor=last?count-2:1;var boundary=new Rhino.Geometry.Point3d[across];double max=0;for(int k=0;k<across;k++){boundary[k]=ns.Points.GetControlPoint(dir==0?edge:k,dir==0?k:edge).Location;max=Math.Max(max,Math.Abs(boundary[k].X-140));}if(max>.3)continue;
 int degree=across-1;var derivatives=new Rhino.Geometry.Vector3d[degree];for(int k=0;k<degree;k++){derivatives[k]=degree*(boundary[k+1]-boundary[k]);derivatives[k].X=0;}
 var delta0=ns.Points.GetControlPoint(dir==0?neighbor:0,dir==0?0:neighbor).Location-boundary[0];var delta1=ns.Points.GetControlPoint(dir==0?neighbor:degree,dir==0?degree:neighbor).Location-boundary[degree];
 double b0=derivatives[0].SquareLength<1e-12?0:(delta0*derivatives[0])/derivatives[0].SquareLength;double b1=derivatives[degree-1].SquareLength<1e-12?0:(delta1*derivatives[degree-1])/derivatives[degree-1].SquareLength;
 for(int k=0;k<across;k++){var p=boundary[k];p.X=140;ns.Points.SetPoint(dir==0?edge:k,dir==0?k:edge,p);var old=ns.Points.GetControlPoint(dir==0?neighbor:k,dir==0?k:neighbor).Location;var offset=Rhino.Geometry.Vector3d.Zero;if(k<degree)offset+=(degree-k)/(double)degree*b0*derivatives[k];if(k>0)offset+=k/(double)degree*b1*derivatives[k-1];old.Y=p.Y+offset.Y;old.Z=p.Z+offset.Z;ns.Points.SetPoint(dir==0?neighbor:k,dir==0?k:neighbor,old);}changed=true;
 }if(changed){pieces[pi]=ns.ToBrep();foreach(var f in pieces[pi].Faces)f.PerFaceColor=piece.Faces[0].PerFaceColor;}}
var joined=Rhino.Geometry.Brep.JoinBreps(pieces,.01);if(joined==null||joined.Length!=1)throw new Exception("Wide blend join failed count="+(joined==null?-1:joined.Length));var result=joined[0];if(!result.IsValid)result.Repair(.01);if(!result.IsSolid)result.JoinNakedEdges(.01);
using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(result,new Rhino.DocObjects.ObjectAttributes());file.Write(root+"wide_blend_candidate.3dm",8);}
if(!result.IsValid||!result.IsSolid)throw new Exception("Wide blend open gaps="+string.Join(";",result.DuplicateNakedEdgeCurves(true,true).Select(c=>c.GetBoundingBox(true).ToString())));
Rhino.RhinoApp.WriteLine("WIDE_BLEND_VALID faces="+result.Faces.Count+" volume="+Rhino.Geometry.VolumeMassProperties.Compute(result).Volume);
