import Rhino
import System
docs=list(Rhino.RhinoDoc.OpenDocuments())
System.IO.File.WriteAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\rhino_legacy_probe.txt', '\n'.join(str(d.RuntimeSerialNumber)+':'+str(d.Objects.Count) for d in docs))
print('MCP legacy execution verified')
