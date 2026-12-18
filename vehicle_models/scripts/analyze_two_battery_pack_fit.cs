var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";var objects=new System.Collections.Generic.Dictionary<string,Rhino.Geometry.Brep>();foreach(var pair in new[]{new[]{"shell","57641f81-45b7-4aad-870f-ecdf6838379c"},new[]{"pcb","d0856b13-a1ea-455a-8d2d-4870a61cbacb"},new[]{"motorA","565e7ac4-8c49-4fb8-87e9-46c38ea8faa5"},new[]{"motorB","9c72c415-1024-4f04-8044-b50aab8ff31e"}})objects[pair[0]]=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse(pair[1])).Geometry).DuplicateBrep();
System.Threading.Tasks.Task.Run(()=>{try{
 var log=new System.Collections.Generic.List<string>();Action<string> write=s=>{log.Add(s);System.IO.File.WriteAllLines(root+"battery_fit_analysis.txt",log);};write("RUNNING read-only analysis; battery max68x56x18.5; holder allowance includes walls/clearance");
 var cases=new[]{
  new[]{64.0,142,34,8.5,74,62,23.5},
  new[]{64.0,142,30,8.5,74,62,23.5},
  new[]{76.0,142,22,8.5,62,74,23.5},
  new[]{76.0,142,18,8.5,62,74,23.5},
  new[]{64.0,142,66,6.0,74,24.5,61},
  new[]{64.0,142,62,6.0,74,24.5,61}
 };
 for(int i=0;i<cases.Length;i++){
  var p=cases[i];bool clear=true;write("CASE "+i+" holder="+p[4]+"x"+p[5]+"x"+p[6]+" y="+p[2]+" z="+p[3]);
  foreach(double x in new[]{p[0],p[1]}){
   var bounds=new Rhino.Geometry.BoundingBox(new Rhino.Geometry.Point3d(x,p[2],p[3]),new Rhino.Geometry.Point3d(x+p[4],p[2]+p[5],p[3]+p[6]));var box=bounds.ToBrep();
   foreach(var pair in objects){var bb=pair.Value.GetBoundingBox(true);if(!Rhino.Geometry.BoundingBox.Intersection(bb,bounds).IsValid)continue;
    var overlap=Rhino.Geometry.Brep.CreateBooleanIntersection(pair.Value,box,.001);double volume=overlap==null?0:overlap.Sum(b=>Rhino.Geometry.VolumeMassProperties.Compute(b)?.Volume??0);
    int inside=0;for(int a=0;a<3;a++)for(int b=0;b<3;b++)for(int c=0;c<3;c++){var point=new Rhino.Geometry.Point3d(bounds.Min.X+(bounds.Max.X-bounds.Min.X)*a/2.0,bounds.Min.Y+(bounds.Max.Y-bounds.Min.Y)*b/2.0,bounds.Min.Z+(bounds.Max.Z-bounds.Min.Z)*c/2.0);if(pair.Value.IsPointInside(point,.001,true))inside++;}
    if(volume>.02||inside>0)clear=false;write(" x="+x+" vs "+pair.Key+" overlap_mm3="+volume+" sample_inside="+inside);
   }
  }
  write("RESULT "+i+" "+(clear?"CLEAR":"COLLISION"));
 }
 write("DONE model unchanged; insertion path and flexible clip travel not yet validated");
}catch(Exception e){System.IO.File.AppendAllText(root+"battery_fit_analysis.txt","\nFAILED "+e);}});
Rhino.RhinoApp.WriteLine("Read-only two-battery fit analysis started; no model objects added or modified.");
