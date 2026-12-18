import Rhino,clr
for m in clr.GetClrType(Rhino.DocObjects.Tables.ObjectTable).GetMethods():
 if m.Name in ['Undelete','FindId','Find']:print(str(m))
for p in clr.GetClrType(Rhino.DocObjects.ObjectEnumeratorSettings).GetProperties():print(str(p))
