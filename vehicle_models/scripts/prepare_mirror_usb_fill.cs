var d=__rhino_doc__;var source=((Rhino.Geometry.Brep)d.Objects.FindId(Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c")).Geometry).DuplicateBrep();
var pieces=new System.Collections.Generic.List<Rhino.Geometry.Brep>();int removed=0,patches=0;
foreach(var f in source.Faces){var q=f.DuplicateFace(false).GetBoundingBox(true);bool wall=q.Min.X>-10&&q.Max.X<10&&q.Min.Y>50&&q.Max.Y<60&&q.Min.Z>46&&q.Max.Z<51;if(wall){removed++;continue;}pieces.Add(f.DuplicateFace(false));
 foreach(var l in f.Loops){var box=l.To3dCurve().GetBoundingBox(true);if(l.LoopType!=Rhino.Geometry.BrepLoopType.Inner||box.Max.X>=10||box.Min.Y<=49||box.Max.Y>=61||box.Min.Z<=45||box.Max.Z>=52)continue;
 var full=f.UnderlyingSurface().ToBrep();var split=full.Faces[0].Split(new[]{l.To3dCurve()},.001);if(split==null)throw new Exception("USB patch surface split failed");bool found=false;
 foreach(var fragment in split.Faces){var bb=fragment.DuplicateFace(false).GetBoundingBox(true);var area=Rhino.Geometry.AreaMassProperties.Compute(fragment).Area;if(area<100&&bb.Max.X<10&&bb.Min.X>-10&&bb.Min.Y>49&&bb.Max.Y<61&&bb.Min.Z>45&&bb.Max.Z<52){fragment.PerFaceColor=f.PerFaceColor;pieces.Add(fragment.DuplicateFace(false));patches++;found=true;}}
 if(!found)throw new Exception("USB surface cap not found");
 }}
var joined=Rhino.Geometry.Brep.JoinBreps(pieces,.01);if(joined==null||joined.Length!=1)throw new Exception("USB fill join failed");var b=joined[0];if(!b.IsValid)b.Repair(.01);if(!b.IsValid||!b.IsSolid)throw new Exception("USB fill invalid or open naked="+b.DuplicateNakedEdgeCurves(true,true).Length);
using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(b,new Rhino.DocObjects.ObjectAttributes());file.Write(@"D:\myflie\ALL_CODE\swimming\vehicle_models\mirror_source_usb_filled.3dm",8);}Rhino.RhinoApp.WriteLine("USB_FILLED removedWalls="+removed+" patches="+patches+" solid="+b.IsSolid);
