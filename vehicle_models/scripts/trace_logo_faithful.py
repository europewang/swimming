import cv2,json,numpy as np
from scipy.interpolate import splprep,splev
im=cv2.imread(r'C:\Users\admin\AppData\Local\Temp\codex-clipboard-b8672cca-52d4-4415-a864-b9acba338076.png')
b,g,r=cv2.split(im)
blue=((b.astype(float)>r.astype(float)+45)&(g.astype(float)>r.astype(float)+40)&(r<110)).astype('uint8')*255
dark=((r<100)&(g<120)&(b<140)).astype('uint8')*255
def fit(c):
 p=c[:,0,:].astype(float)
 p=np.vstack((p,p[0]))
 tck,u=splprep(p.T,s=len(p)*.45**2,per=True)
 count=max(12,int(cv2.arcLength(c,True)/2))
 return np.array(splev(np.linspace(0,1,count,endpoint=False),tck)).T.tolist()
out=[]
for label,mask in [('dark',dark),('blue',blue)]:
 cs,h=cv2.findContours(mask,cv2.RETR_CCOMP,cv2.CHAIN_APPROX_NONE)
 for i,c in enumerate(cs):
  if h[0][i][3]!=-1 or cv2.contourArea(c)<20:continue
  loops=[fit(c)];j=h[0][i][2]
  while j!=-1:
   loops.append(fit(cs[j]));j=h[0][j][0]
  out.append({'color':label,'loops':loops})
with open(r'D:\myflie\ALL_CODE\swimming\vehicle_models\logo_contours.json','w') as f:json.dump(out,f)
print('Original-contour bounded smoothing: 0.45 pixel RMS; groups',len(out))
