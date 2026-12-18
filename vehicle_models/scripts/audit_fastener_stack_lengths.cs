var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";
var objects=d.Objects.GetObjectList(Rhino.DocObjects.ObjectType.Brep).Where(o=>!o.IsHidden&&!o.IsDeleted).Select(o=>Tuple.Create(o.Attributes.Name,((Rhino.Geometry.Brep)o.Geometry).DuplicateBrep())).ToArray();
System.Threading.Tasks.Task.Run(()=>{try{
 var lines=new System.Collections.Generic.List<string>();
 Func<Rhino.Geometry.Brep,Rhino.Geometry.Point3d,Rhino.Geometry.Vector3d,double,double,string> trace=(b,p,v,t0,t1)=>{
  Rhino.Geometry.Curve[] cc;Rhino.Geometry.Point3d[] pp;Rhino.Geometry.Intersect.Intersection.CurveBrep(new Rhino.Geometry.LineCurve(p+v*t0,p+v*t1),b,.0001,out cc,out pp);
  var ts=new System.Collections.Generic.List<double>{t0,t1};if(pp!=null)ts.AddRange(pp.Select(q=>(q-p)*v));var values=ts.OrderBy(t=>t).Aggregate(new System.Collections.Generic.List<double>(),(list,t)=>{if(list.Count==0||Math.Abs(list.Last()-t)>.0005)list.Add(t);return list;});
  var result=new System.Collections.Generic.List<string>();for(int i=0;i<values.Count-1;i++){double a=values[i],z=values[i+1];if(z-a>.0005&&b.IsPointInside(p+v*((a+z)*.5),.0001,true))result.Add(a.ToString("F4")+".."+z.ToString("F4"));}return string.Join(";",result);
 };
 var shell=objects.First(o=>o.Item1.StartsWith("integral_")).Item2;var plate=objects.First(o=>o.Item1.StartsWith("base_")).Item2;var pcb=objects.First(o=>o.Item1.StartsWith("PCB")).Item2;
 var stations=new System.Collections.Generic.List<Tuple<string,double,double>>();
 foreach(double x in new[]{0.0,280})foreach(double y in new[]{40.0,70})stations.Add(Tuple.Create("end",x,y));
 foreach(double x in new[]{24.0,256})foreach(double y in new[]{25.0,85})stations.Add(Tuple.Create("end",x,y));
 foreach(double x in new[]{100.0,120,140,160,180})foreach(double y in new[]{9.0,101})stations.Add(Tuple.Create("side",x,y));
 foreach(double x in new[]{100.0,140,180})stations.Add(Tuple.Create("battery_tray",x,59.5));
 foreach(var s in stations){var p=new Rhino.Geometry.Point3d(s.Item2,s.Item3,0);lines.Add("NUT "+s.Item1+" x="+s.Item2+" y="+s.Item3+" shellRadial="+trace(shell,p+new Rhino.Geometry.Vector3d(2.4,0,0),Rhino.Geometry.Vector3d.ZAxis,0,25)+" base="+trace(plate,p+new Rhino.Geometry.Vector3d(2.4,0,0),Rhino.Geometry.Vector3d.ZAxis,-3,3)+" centerSolid="+trace(shell,p,Rhino.Geometry.Vector3d.ZAxis,0,12));}
 foreach(var item in objects.Where(o=>o.Item1.Contains("支架"))){var b=item.Item2;var centers=new System.Collections.Generic.HashSet<string>();foreach(var f in b.Faces){Rhino.Geometry.Cylinder cy;if(!f.TryGetCylinder(out cy,.0001)||Math.Abs(cy.Radius-1.6)>.001)continue;var axis=cy.Axis;axis.Unitize();var p=cy.Center+axis*((f.GetBoundingBox(true).Center-cy.Center)*axis);string key=p.X.ToString("F2")+","+p.Y.ToString("F2")+","+p.Z.ToString("F2");if(!centers.Add(key))continue;lines.Add("MOTOR_BRACKET "+item.Item1+" center="+p+" axis="+axis);}}
 foreach(var f in pcb.Faces){Rhino.Geometry.Cylinder cy;if(!f.TryGetCylinder(out cy,.0001)||Math.Abs(cy.Radius-1.6)>.001)continue;var axis=cy.Axis;axis.Unitize();var p=cy.Center+axis*((f.GetBoundingBox(true).Center-cy.Center)*axis);lines.Add("PCB center="+p+" axis="+axis+" PCBoff="+trace(pcb,p+new Rhino.Geometry.Vector3d(2.4,0,0),axis,-30,5)+" SHELLoff="+trace(shell,p+new Rhino.Geometry.Vector3d(2.4,0,0),axis,-30,5)+" SHELLcenter="+trace(shell,p,axis,-30,5));}
 var tube=objects.First(o=>o.Item1.StartsWith("钢管")).Item2;
 foreach(double z in new[]{14.0,40}){var p=new Rhino.Geometry.Point3d(0,-20.5,z);lines.Add("M4_EARS z="+z+" xIntervals="+trace(shell,p,Rhino.Geometry.Vector3d.XAxis,100,180)+" tube="+trace(tube,p,Rhino.Geometry.Vector3d.XAxis,100,180));}
 var pad=objects.First(o=>o.Item1.Contains("摄像机")||o.Item1.Contains("相机")).Item2;
 foreach(double z in new[]{-225.0,-191}){var p=new Rhino.Geometry.Point3d(142,-0,z);lines.Add("CAMERA z="+z+" tubeY="+trace(tube,p,Rhino.Geometry.Vector3d.YAxis,-50,5)+" padY="+trace(pad,p,Rhino.Geometry.Vector3d.YAxis,-50,5));}
 // Unique base axes, independent of cylindrical-face splits.
 var baseAxes=new System.Collections.Generic.HashSet<string>();foreach(var f in plate.Faces){Rhino.Geometry.Cylinder cy;if(f.TryGetCylinder(out cy,.0001)&&Math.Abs(cy.Radius-1.6)<.001)baseAxes.Add(cy.Center.X.ToString("F3")+","+cy.Center.Y.ToString("F3"));}lines.Add("BASE_UNIQUE_M3_AXES="+baseAxes.Count+" "+string.Join(" | ",baseAxes.OrderBy(s=>s)));
 System.IO.File.WriteAllLines(root+"fastener_stack_audit.txt",lines);System.IO.File.WriteAllText(root+"fastener_audit_status.txt","READY");
}catch(Exception e){System.IO.File.WriteAllText(root+"fastener_audit_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("Fastener stack audit running on cloned geometry; model unchanged.");
