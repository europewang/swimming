import Rhino,System
m=Rhino.DocObjects.Material()
m.ToPhysicallyBased()
p=m.PhysicallyBased
System.IO.File.WriteAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\pbr_api.txt','\n'.join(str(x) for x in p.GetType().GetMethods()))
print(str(p.GetType()))
