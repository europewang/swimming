import os
from pathlib import Path
Path(r"D:\myflie\ALL_CODE\swimming\vehicle_models\rhino_bridge_probe.txt").write_text("started\n", encoding="utf-8")
try:
    import Rhino
    import scriptcontext as sc
    Path(r"D:\myflie\ALL_CODE\swimming\vehicle_models\rhino_bridge_probe.txt").write_text(
        "started\ndoc=" + str(sc.doc.Name) + "\nobjects=" + str(len(list(sc.doc.Objects)) ) + "\n", encoding="utf-8")
except Exception as ex:
    Path(r"D:\myflie\ALL_CODE\swimming\vehicle_models\rhino_bridge_probe.txt").write_text("error=" + repr(ex), encoding="utf-8")
