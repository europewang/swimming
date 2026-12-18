var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";Rhino.Geometry.Brep b=null;
using(var file=Rhino.FileIO.File3dm.Read(root+"curve_level_hanger_candidate.3dm"))foreach(var o in file.Objects)if(o.Geometry is Rhino.Geometry.Brep shape){b=shape.DuplicateBrep();break;}
var es=new[]{864,867,868,866,863,865,853,854,861};
Func<double,double> radius=z=>.7+.8*Math.Max(0,Math.Min(1,(z-9.05)/42.4));
var starts=es.Select(i=>radius(b.Edges[i].PointAtStart.Z)).ToArray();
var ends=es.Select(i=>radius(b.Edges[i].PointAtEnd.Z)).ToArray();
var results=Rhino.Geometry.Brep.CreateFilletEdges(b,es,starts,ends,Rhino.Geometry.BlendType.Blend,Rhino.Geometry.RailType.RollingBall,.001);
if(results==null||results.Length!=1||!results[0].IsValid||!results[0].IsSolid)throw new Exception("Curve-level transition failed");
foreach(var face in results[0].Faces)if(face.PerFaceColor.IsEmpty)face.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(results[0],new Rhino.DocObjects.ObjectAttributes());file.Write(root+"curve_level_hanger_blended.3dm",8);}
