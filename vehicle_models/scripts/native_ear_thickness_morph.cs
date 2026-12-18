var d=__rhino_doc__;var root=@"D:\myflie\ALL_CODE\swimming\vehicle_models\";var id=Guid.Parse("57641f81-45b7-4aad-870f-ecdf6838379c");
var source=((Rhino.Geometry.Brep)d.Objects.FindId(id).Geometry).DuplicateBrep();var attributes=d.Objects.FindId(id).Attributes.Duplicate();
using(var backup=Rhino.FileIO.File3dm.Read(root+"before_native_ear_thickness_20261101_103513.3dm"))foreach(var item in backup.Objects)if(item.Geometry is Rhino.Geometry.Brep original&&original.DuplicateBrep().GetBoundingBox(true).Max.Z>90){source=original.DuplicateBrep();break;}
var assembly=System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(new System.Reflection.AssemblyName("EarMorph"+Guid.NewGuid().ToString("N")),System.Reflection.Emit.AssemblyBuilderAccess.Run);
var module=assembly.DefineDynamicModule("Main");var builder=module.DefineType("NativeEarMorph",System.Reflection.TypeAttributes.Public,typeof(Rhino.Geometry.SpaceMorph));
var delegateType=typeof(Func<Rhino.Geometry.Point3d,Rhino.Geometry.Point3d>);var handler=builder.DefineField("Handler",delegateType,System.Reflection.FieldAttributes.Public);
builder.DefineDefaultConstructor(System.Reflection.MethodAttributes.Public);
var method=builder.DefineMethod("MorphPoint",System.Reflection.MethodAttributes.Public|System.Reflection.MethodAttributes.Virtual,typeof(Rhino.Geometry.Point3d),new[]{typeof(Rhino.Geometry.Point3d)});
var il=method.GetILGenerator();il.Emit(System.Reflection.Emit.OpCodes.Ldarg_0);il.Emit(System.Reflection.Emit.OpCodes.Ldfld,handler);il.Emit(System.Reflection.Emit.OpCodes.Ldarg_1);il.Emit(System.Reflection.Emit.OpCodes.Callvirt,delegateType.GetMethod("Invoke"));il.Emit(System.Reflection.Emit.OpCodes.Ret);
builder.DefineMethodOverride(method,typeof(Rhino.Geometry.SpaceMorph).GetMethod("MorphPoint"));var type=builder.CreateType();var morph=(Rhino.Geometry.SpaceMorph)Activator.CreateInstance(type);
Func<double,double> ease=t=>{t=Math.Max(0,Math.Min(1,t));return t*t*t*(10-15*t+6*t*t);};
Func<Rhino.Geometry.Point3d,Rhino.Geometry.Point3d> map=p=>{
 if(p.Y<=-42||p.Y>=8||p.Z<=1||p.Z>=60)return p;
 double x=Math.Min(p.X,280-p.X);if(x<=100||x>=119.7)return p;
 double oldWidth=7.5*ease((p.Y+20)/28),newWidth=7.5*ease((p.Y+42)/50);
 double weight=ease((x-100)/6)*ease((119.7-x)/5)*ease((p.Z-1)/3)*ease((60-p.Z)/6);
 double offset=Math.Max(0,newWidth-oldWidth)*weight;p.X+=p.X<140?-offset:offset;return p;
};
type.GetField("Handler").SetValue(morph,map);morph.Tolerance=.002;morph.PreserveStructure=false;morph.QuickPreview=false;
System.Threading.Tasks.Task.Run(()=>{try{
 System.IO.File.WriteAllText(root+"native_ear_status.txt","RUNNING global quintic ear-and-root transition");
 var candidate=source.DuplicateBrep();if(!morph.Morph(candidate))throw new Exception("Native morph failed");
 if(!candidate.IsValid||!candidate.IsSolid)throw new Exception("Morphed shell invalid or open");
 foreach(var face in candidate.Faces){var bb=face.DuplicateFace(false).GetBoundingBox(true);if(bb.Min.X>100&&bb.Max.X<180&&bb.Min.Y<0&&bb.Max.Z<60)face.PerFaceColor=System.Drawing.Color.FromArgb(205,218,224);}
 using(var file=new Rhino.FileIO.File3dm()){file.Objects.AddBrep(candidate,attributes);file.Write(root+"mathematical_ear_redesign_candidate.3dm",8);}
 System.IO.File.WriteAllText(root+"native_ear_status.txt","READY valid/solid=True faces="+candidate.Faces.Count);
}catch(Exception error){System.IO.File.WriteAllText(root+"native_ear_status.txt","FAILED "+error);}});
Rhino.RhinoApp.WriteLine("Native background morph started; current document untouched. Source faces="+source.Faces.Count);
