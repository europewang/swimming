var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";Rhino.Geometry.Brep shell=null,roofReference=null;
using(var file=Rhino.FileIO.File3dm.Read(root+"before_raised_pcb_deck_20261101_113025.3dm"))foreach(var o in file.Objects)if(o.Geometry is Rhino.Geometry.Brep b&&b.DuplicateBrep().GetBoundingBox(true).Max.Z>90){shell=b.DuplicateBrep();break;}
using(var file=Rhino.FileIO.File3dm.Read(root+"analytic_blend_candidate.3dm"))foreach(var o in file.Objects)if(o.Geometry is Rhino.Geometry.Brep b){roofReference=b.DuplicateBrep();break;}
var pcb=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb")).Geometry).DuplicateBrep();
var actualTube=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("6a7b1ebe-401f-43d1-92f3-3be5f70767a1")).Geometry).DuplicateBrep();
using(var file=Rhino.FileIO.File3dm.Read(root+"before_raised_pcb_deck_20261101_113025.3dm"))foreach(var o in file.Objects)if(o.Attributes.ObjectId==Guid.Parse("d0856b13-a1ea-455a-8d2d-4870a61cbacb")&&o.Geometry is Rhino.Geometry.Brep board){pcb=board.DuplicateBrep();break;}
System.Threading.Tasks.Task.Run(()=>{try{
 Action<string> progress=s=>System.IO.File.WriteAllText(root+"inclined_pcb_status.txt",s);progress("RUNNING inclined 3mm full-contact deck");
 var bb=pcb.GetBoundingBox(true);double angle=Math.Atan(.65),c=Math.Cos(angle),s=Math.Sin(angle);var normal=new Rhino.Geometry.Vector3d(0,-s,c);
 var holeCenters=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();foreach(var e in pcb.Edges){Rhino.Geometry.Circle circle;if(e.TryGetCircle(out circle,.0001)&&Math.Abs(circle.Center.Z-bb.Min.Z)<.001&&!holeCenters.Any(p=>p.DistanceTo(circle.Center)<.01))holeCenters.Add(circle.Center);}if(holeCenters.Count!=4)throw new Exception("PCB mounting hole count not four");
 var plane=new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(bb.Min.X-4,9,39),Rhino.Geometry.Vector3d.XAxis,new Rhino.Geometry.Vector3d(0,c,s));
 var front=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();
 for(int i=0;i<=96;i++){
  double x=bb.Min.X-4+(bb.Max.X-bb.Min.X+8)*i/96.0;
  Rhino.Geometry.Curve[] sectionCurves;Rhino.Geometry.Point3d[] sectionPoints;
  var ray=new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(x,-50,39+.65*(-50-9)),new Rhino.Geometry.Point3d(x,25,39+.65*(25-9)));
  Rhino.Geometry.Intersect.Intersection.CurveBrep(ray,shell,.0005,out sectionCurves,out sectionPoints);
  double start=sectionPoints!=null&&sectionPoints.Length>0?sectionPoints.Min(p=>p.Y)+1.3:-1.5;
  start=Math.Max(-5,Math.Min(12,start));front.Add(new Rhino.Geometry.Point3d(x,start,39+.65*(start-9)));
 }
 var outline=new Rhino.Geometry.PolyCurve();var frontCurve=Rhino.Geometry.Curve.CreateInterpolatedCurve(front,3,Rhino.Geometry.CurveKnotStyle.Uniform);outline.Append(frontCurve);
 int contactSamples=0,contactMisses=0;
 for(int i=0;i<=192;i++){var p=frontCurve.PointAt(frontCurve.Domain.ParameterAt(i/192.0));if(p.X>132.5&&p.X<147.5)continue;contactSamples++;if(!shell.IsPointInside(p-normal*.1,.001,true))contactMisses++;}
 if(contactMisses>0)throw new Exception("Front contact gaps: "+contactMisses+"/"+contactSamples);
 var endR=new Rhino.Geometry.Point3d(bb.Max.X+4,82,39+.65*(82-9));var endL=new Rhino.Geometry.Point3d(bb.Min.X-4,82,39+.65*(82-9));
 outline.Append(new Rhino.Geometry.LineCurve(frontCurve.PointAtEnd,endR));outline.Append(new Rhino.Geometry.LineCurve(endR,endL));outline.Append(new Rhino.Geometry.LineCurve(endL,frontCurve.PointAtStart));
 var slab=Rhino.Geometry.Surface.CreateExtrusion(outline,-normal*3).ToBrep().CapPlanarHoles(.001);if(slab.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)slab.Flip();
 var tubeClearance=new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(140,-23.5,15),Rhino.Geometry.Vector3d.ZAxis),20.31),80).ToBrep(true,true);
 var outsideTube=Rhino.Geometry.Brep.CreateBooleanDifference(slab,tubeClearance,.001);if(outsideTube!=null&&outsideTube.Length==1)slab=outsideTube[0];
 // Trim the high end below the original outer roof so nothing protrudes outside.
 var roofL=roofReference.Faces[375].UnderlyingSurface().ToBrep();var roofR=roofReference.Faces[378].UnderlyingSurface().ToBrep();
 const int nu=21,nv=25;var top=Rhino.Geometry.NurbsSurface.Create(3,false,4,4,nu,nv);var bottom=Rhino.Geometry.NurbsSurface.Create(3,false,4,4,nu,nv);foreach(var f in new[]{top,bottom}){f.KnotsU.CreateUniformKnots(1);f.KnotsV.CreateUniformKnots(1);}
 for(int i=0;i<nu;i++)for(int j=0;j<nv;j++){
  double u=(top.KnotsU[i]+top.KnotsU[i+1]+top.KnotsU[i+2])/3/top.Domain(0).Max,v=(top.KnotsV[j]+top.KnotsV[j+1]+top.KnotsV[j+2])/3/top.Domain(1).Max,x=90+100*u,y=-8+98*v,xx=Math.Abs(x-140)<.00001?139.99999:x;
  double height=110;
  if(y>=8){Rhino.Geometry.Curve[] curves;Rhino.Geometry.Point3d[] points;Rhino.Geometry.Intersect.Intersection.CurveBrep(new Rhino.Geometry.LineCurve(new Rhino.Geometry.Point3d(xx,y,30),new Rhino.Geometry.Point3d(xx,y,110)),xx<140?roofL:roofR,.0001,out curves,out points);if(points==null||points.Length==0)throw new Exception("Roof envelope missing "+x+","+y);height=points.Max(p=>p.Z)-.15;}
  top.Points.SetPoint(i,j,new Rhino.Geometry.Point3d(x,y,height));bottom.Points.SetPoint(i,j,new Rhino.Geometry.Point3d(x,y,0));
 }
 foreach(var f in new[]{top,bottom}){f.SetDomain(0,new Rhino.Geometry.Interval(0,1));f.SetDomain(1,new Rhino.Geometry.Interval(0,1));}
 var skins=new System.Collections.Generic.List<Rhino.Geometry.Brep>{top.ToBrep(),bottom.ToBrep()};foreach(int dir in new[]{0,1})foreach(double t in new[]{0.0,1.0})skins.Add(Rhino.Geometry.NurbsSurface.CreateRuledSurface(top.IsoCurve(dir,t),bottom.IsoCurve(dir,t)).ToBrep());var joined=Rhino.Geometry.Brep.JoinBreps(skins,.001);if(joined==null||joined.Length!=1||!joined[0].IsSolid)throw new Exception("Roof envelope sewing failed");var envelope=joined[0];if(envelope.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)envelope.Flip();
 progress("Trimming high-end to roof and joining low-end to frame");var clipped=Rhino.Geometry.Brep.CreateBooleanIntersection(slab,envelope,.001);if(clipped==null||clipped.Length!=1)throw new Exception("Inclined roof-end trim failed");
 var united=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{shell,clipped[0]},.001,false);if(united==null||united.Length!=1)united=Rhino.Geometry.Brep.CreateBooleanUnion(new[]{clipped[0],shell},.005,false);if(united==null||united.Length!=1)throw new Exception("Inclined deck fusion failed");
 var drills=new System.Collections.Generic.List<Rhino.Geometry.Brep>();foreach(var p in holeCenters){double along=8+p.Y-bb.Min.Y;var center=new Rhino.Geometry.Point3d(p.X,9+along*c,39+along*s);drills.Add(new Rhino.Geometry.Cylinder(new Rhino.Geometry.Circle(new Rhino.Geometry.Plane(center-normal*6,normal),1.6),8).ToBrep(true,true));}
 var drilled=Rhino.Geometry.Brep.CreateBooleanDifference(united,drills,.001,false);if(drilled==null||drilled.Length!=1||!drilled[0].IsValid||!drilled[0].IsSolid)throw new Exception("Inclined mounting holes failed");var result=drilled[0];
 var portPlane=new Rhino.Geometry.Plane(new Rhino.Geometry.Point3d(0,-12,0),Rhino.Geometry.Vector3d.XAxis,Rhino.Geometry.Vector3d.ZAxis);
 var portOutline=Rhino.Geometry.Curve.CreateFilletCornersCurve(new Rhino.Geometry.Rectangle3d(portPlane,new Rhino.Geometry.Interval(133.5,146.5),new Rhino.Geometry.Interval(22.5,31.5)).ToNurbsCurve(),1.5,.001,.01);
 var port=Rhino.Geometry.Surface.CreateExtrusion(portOutline,new Rhino.Geometry.Vector3d(0,32,0)).ToBrep().CapPlanarHoles(.001);if(port.SolidOrientation==Rhino.Geometry.BrepSolidOrientation.Inward)port.Flip();
 var portCut=Rhino.Geometry.Brep.CreateBooleanDifference(result,port,.001);if(portCut==null||portCut.Length!=1||!portCut[0].IsValid||!portCut[0].IsSolid)throw new Exception("Reserved port clearance failed");result=portCut[0];
 var transform=Rhino.Geometry.Transform.Translation(0,9,39)*Rhino.Geometry.Transform.Rotation(angle,Rhino.Geometry.Vector3d.XAxis,Rhino.Geometry.Point3d.Origin)*Rhino.Geometry.Transform.Translation(0,8-bb.Min.Y,-bb.Min.Z);pcb.Transform(transform);
 var overlap=Rhino.Geometry.Brep.CreateBooleanIntersection(result,pcb,.001);double volume=overlap==null?0:overlap.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0);if(volume>.02)throw new Exception("Tilted PCB interference "+volume);
 var tubeOverlap=Rhino.Geometry.Brep.CreateBooleanIntersection(result,actualTube,.001);double tubeVolume=tubeOverlap==null?0:tubeOverlap.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0);if(tubeVolume>.02)throw new Exception("Lower extension intersects tube "+tubeVolume);
 var seen=new System.Collections.Generic.HashSet<int>{0};var queue=new System.Collections.Generic.Queue<int>();queue.Enqueue(0);while(queue.Count>0)foreach(int e in result.Faces[queue.Dequeue()].AdjacentEdges())foreach(int f in result.Edges[e].AdjacentFaces())if(seen.Add(f))queue.Enqueue(f);if(seen.Count!=result.Faces.Count)throw new Exception("Deck disconnected");
 foreach(var f in result.Faces)if(f.PerFaceColor.IsEmpty)f.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);
 foreach(double y in new[]{-5.0,-1.0,5.0,10.0})foreach(double z in new[]{23.5,27.0,30.5})if(result.IsPointInside(new Rhino.Geometry.Point3d(140,y,z),.001,true))throw new Exception("Reserved port obstructed");
 using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(result,new Rhino.DocObjects.ObjectAttributes{Name="shell"});file.Objects.AddBrep(pcb,new Rhino.DocObjects.ObjectAttributes{Name="pcb"});file.Write(root+"inclined_3mm_fullcontact_candidate.3dm",8);}
 progress("READY thickness3mm normal; angle="+(angle*180/Math.PI)+"; conformal extended lower edge; contact samples="+contactSamples+", misses="+contactMisses+"; PCB holes4; roof joined; port clear; interference0; base unchanged");
}catch(Exception e){System.IO.File.WriteAllText(root+"inclined_pcb_status.txt","FAILED "+e);}});
Rhino.RhinoApp.WriteLine("3mm inclined full-contact PCB deck candidate started in background; current file untouched.");
