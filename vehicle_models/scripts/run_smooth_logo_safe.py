import System,traceback
try:
    path=r'D:\myflie\ALL_CODE\swimming\vehicle_models\scripts\smooth_logo_relief.py'
    exec(compile(System.IO.File.ReadAllText(path),path,'exec'))
    status='SUCCESS'
except:
    status=traceback.format_exc()
System.IO.File.WriteAllText(r'D:\myflie\ALL_CODE\swimming\vehicle_models\smooth_logo_status.txt',status)
print(status)
