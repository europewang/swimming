var d=__rhino_doc__;
var shell=d.Objects.GetObjectList(Rhino.DocObjects.ObjectType.Brep).First(o=>!o.IsHidden&&o.Attributes.Name.StartsWith("integral_"));
var b=(Rhino.Geometry.Brep)shell.Geometry;
var target=new Rhino.Geometry.Mesh();
foreach(int fi in new[]{376,377}) foreach(var m in Rhino.Geometry.Mesh.CreateFromBrep(b.Faces[fi].DuplicateFace(false),Rhino.Geometry.MeshingParameters.QualityRenderMesh)) target.Append(m);
var json=System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(@"D:\myflie\ALL_CODE\swimming\vehicle_models\logo_contours.json"));
var all=json.RootElement.EnumerateArray().ToArray();
var pts=all.SelectMany(a=>a.GetProperty("loops").EnumerateArray()).SelectMany(l=>l.EnumerateArray()).ToArray();
double xmin=pts.Min(p=>p[0].GetDouble()), xmax=pts.Max(p=>p[0].GetDouble()), ymin=pts.Min(p=>p[1].GetDouble()), ymax=pts.Max(p=>p[1].GetDouble());
double scale=230/(xmax-xmin);
int layer=d.Layers.FindName("StrokeLock_Exact_Relief")?.Index ?? d.Layers.Add("StrokeLock_Exact_Relief",System.Drawing.Color.Black);
var ids=new List<Guid>();
foreach(var item in all){
 var loops=new List<Rhino.Geometry.Curve>();
 foreach(var l in item.GetProperty("loops").EnumerateArray()){
  var pp=l.EnumerateArray().Select(p=>new Rhino.Geometry.Point3d(25+(p[0].GetDouble()-xmin)*scale,55+((ymin+ymax)/2-p[1].GetDouble())*scale,0)).ToList();pp.Add(pp[0]);
  loops.Add(new Rhino.Geometry.PolylineCurve(pp));
 }
 var flat=Rhino.Geometry.Brep.CreatePlanarBreps(loops,.001);
 foreach(var f in flat){
  var mp=new Rhino.Geometry.MeshingParameters{MaximumEdgeLength=1,MinimumEdgeLength=.05,RefineGrid=true,GridMinCount=16};
  var mesh=new Rhino.Geometry.Mesh();foreach(var mm in Rhino.Geometry.Mesh.CreateFromBrep(f,mp))mesh.Append(mm);
  mesh.Faces.ConvertQuadsToTriangles();mesh.Vertices.CombineIdentical(true,true);
  var bounds=mesh.GetNakedEdges();
  Func<double,double,double> height=(x,y)=>{
   var ray=new Rhino.Geometry.Ray3d(new Rhino.Geometry.Point3d(x,y,150),-Rhino.Geometry.Vector3d.ZAxis);
   double t=Rhino.Geometry.Intersect.Intersection.MeshRay(target,ray);
   if(t<0)throw new Exception("Logo outside silver top at "+x+","+y);return 150-t;
  };
  var solid=new Rhino.Geometry.Mesh();int n=mesh.Vertices.Count;
  for(int side=0;side<2;side++)foreach(var v in mesh.Vertices)solid.Vertices.Add(v.X,v.Y,height(v.X,v.Y)+(side==0?-.25:1.5));
  foreach(var face in mesh.Faces){solid.Faces.AddFace(face.C,face.B,face.A);solid.Faces.AddFace(face.A+n,face.B+n,face.C+n);}
  foreach(var line in bounds)for(int k=0;k<line.Count-1;k++){
   var p=line[k];var q=line[k+1];int i=solid.Vertices.Count;
   double zp=height(p.X,p.Y),zq=height(q.X,q.Y);
   solid.Vertices.Add(p.X,p.Y,zp-.25);solid.Vertices.Add(q.X,q.Y,zq-.25);solid.Vertices.Add(q.X,q.Y,zq+1.5);solid.Vertices.Add(p.X,p.Y,zp+1.5);solid.Faces.AddFace(i,i+1,i+2,i+3);
  }
  solid.Vertices.CombineIdentical(true,true);solid.Weld(Math.PI);solid.UnifyNormals();solid.Normals.ComputeNormals();solid.Compact();
  if(!solid.IsValid||!solid.IsClosed)throw new Exception("Invalid relief mesh");
  var at=new Rhino.DocObjects.ObjectAttributes{LayerIndex=layer,Name="StrokeLock_exact_"+item.GetProperty("color").GetString(),ColorSource=Rhino.DocObjects.ObjectColorSource.ColorFromObject,ObjectColor=item.GetProperty("color").GetString()=="blue"?System.Drawing.Color.FromArgb(0,170,225):System.Drawing.Color.FromArgb(8,31,45)};
  ids.Add(d.Objects.AddMesh(solid,at));
 }
}
d.Views.Redraw();
var view=d.Views.ActiveView;view.ActiveViewport.SetCameraLocations(new Rhino.Geometry.Point3d(140,55,45),new Rhino.Geometry.Point3d(100,300,360));view.ActiveViewport.ZoomBoundingBox(new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(-25,-30,0),new Rhino.Geometry.Point3d(305,115,100)));view.Redraw();
using(var bitmap=new Rhino.Display.ViewCapture{Width=1400,Height=850,ScaleScreenItems=true}.CaptureToBitmap(view))bitmap.Save(@"D:\myflie\ALL_CODE\swimming\vehicle_models\exact_logo_relief_preview.png");
Rhino.RhinoApp.WriteLine("Exact relief parts="+ids.Count+" width=230 height="+(ymax-ymin)*scale+" all closed meshes; vertical relief=1.5mm overlap=.25mm");
