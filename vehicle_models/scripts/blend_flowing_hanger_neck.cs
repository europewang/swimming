var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";Rhino.Geometry.Brep b=null;
using(var file=Rhino.FileIO.File3dm.Read(root+"flowing_hanger_neck_candidate.3dm"))foreach(var o in file.Objects)if(o.Geometry is Rhino.Geometry.Brep shape){b=shape.DuplicateBrep();break;}
var es=new[]{864,867,868,866,863,865,853,854,861};
Func<double,double> radius=z=>1+2*Math.Max(0,Math.Min(1,(z-9.05)/42.4));
var starts=es.Select(i=>radius(b.Edges[i].PointAtStart.Z)).ToArray();
var ends=es.Select(i=>radius(b.Edges[i].PointAtEnd.Z)).ToArray();
var bs=Rhino.Geometry.Brep.CreateFilletEdges(b,es,starts,ends,Rhino.Geometry.BlendType.Blend,Rhino.Geometry.RailType.RollingBall,.001);
if(bs==null||bs.Length!=1)throw new Exception("Continuous root blend failed");var result=bs[0];
var gaps=Rhino.Geometry.Curve.JoinCurves(result.DuplicateNakedEdgeCurves(true,true),.005);
if(!result.IsSolid){
 if(!gaps.All(c=>c.IsClosed&&c.GetLength()<5&&c.GetBoundingBox(true).Diagonal.Length<2.1))throw new Exception("Unexpected blend end gaps");
 var parts=new System.Collections.Generic.List<Rhino.Geometry.Brep>{result};
 foreach(var c in gaps){var patch=Rhino.Geometry.Brep.CreateEdgeSurface(c.DuplicateSegments());if(patch==null)throw new Exception("Blend corner closure failed");parts.Add(patch);}
 var joined=Rhino.Geometry.Brep.JoinBreps(parts,.005);if(joined==null||joined.Length!=1)throw new Exception("Blend corner sewing failed");result=joined[0];
}
if(!result.IsValid||!result.IsSolid)throw new Exception("Final neck invalid");
foreach(var face in result.Faces)if(face.PerFaceColor.IsEmpty)face.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
using(var f=new Rhino.FileIO.File3dm()){f.Objects.AddBrep(result,new Rhino.DocObjects.ObjectAttributes());f.Write(root+"flowing_hanger_neck_fullblend.3dm",8);}
Rhino.RhinoApp.WriteLine("FLOWING_NECK_BLENDED valid/solid=True faces="+result.Faces.Count);
