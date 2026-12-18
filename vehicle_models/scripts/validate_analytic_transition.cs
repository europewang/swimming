Rhino.Geometry.Brep shape=null;using(var file=Rhino.FileIO.File3dm.Read(@"D:\myflie\ALL_CODE\swimming\vehicle_models\analytic_blend_candidate.3dm"))foreach(var item in file.Objects)if(item!=null&&item.Geometry is Rhino.Geometry.Brep geometry){shape=geometry.DuplicateBrep();break;}
double maxError=0,maxSlope=0;int railCount=0;
foreach(var edge in shape.Edges){if(edge.GetLength()<200)continue;var midpoint=edge.PointAtNormalizedLength(.5);double t=(midpoint.X-140)/124;double upperZ=55.5+24*t*t-10*Math.Pow(t,4),lowerZ=49.5+30*t*t-14*Math.Pow(t,4);bool isUpper=Math.Abs(midpoint.Z-upperZ)<.01,isLower=Math.Abs(midpoint.Z-lowerZ)<.01;if(!isUpper&&!isLower)continue;railCount++;
 for(int i=0;i<=200;i++){var point=edge.PointAtNormalizedLength(i/200.0);double a=(point.X-140)/124,z=isUpper?55.5+24*a*a-10*Math.Pow(a,4):49.5+30*a*a-14*Math.Pow(a,4);maxError=Math.Max(maxError,Math.Abs(point.Z-z));}
 foreach(bool end in new[]{false,true}){double u=end?edge.Domain.Max:edge.Domain.Min;var point=edge.PointAt(u);if(Math.Abs(point.X-140)>.01)continue;var tangent=edge.TangentAt(u);maxSlope=Math.Max(maxSlope,Math.Abs(tangent.Z/tangent.X));}
 Rhino.RhinoApp.WriteLine("Analytic rail "+edge.EdgeIndex+" upper="+isUpper+" len="+edge.GetLength());
}
Rhino.RhinoApp.WriteLine("ANALYTIC_VALIDATION rails="+railCount+" maxZError_mm="+maxError+" centerAbs_dZ_dX="+maxSlope);
if(railCount!=4||maxError>.01||maxSlope>.001)throw new Exception("Analytic curve validation did not pass");
