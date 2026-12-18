// A single even quartic controls each complete contact curve: t=(X-140)/124.
// The center slope is exactly zero, with no mirrored absolute-value kink.
Func<double,double,double,Rhino.Geometry.Brep> curtain=(z0,a,b)=>{
 double k=170.0/124,k2=k*k,k4=k2*k2;var power=new[]{z0+a*k2+b*k4,-4*a*k2-8*b*k4,4*a*k2+24*b*k4,-32*b*k4,16*b*k4};
 Func<int,int,double> choose=(n,r)=>{double result=1;for(int i=1;i<=r;i++)result=result*(n-i+1)/i;return result;};
 var points=new System.Collections.Generic.List<Rhino.Geometry.Point3d>();for(int j=0;j<=4;j++){double z=0;for(int i=0;i<=j;i++)z+=power[i]*choose(j,i)/choose(4,i);points.Add(new Rhino.Geometry.Point3d(-30+85*j,-100,z));}
 return Rhino.Geometry.Surface.CreateExtrusion(new Rhino.Geometry.BezierCurve(points).ToNurbsCurve(),new Rhino.Geometry.Vector3d(0,300,0)).ToBrep();
};
var upperCurtain=curtain(55.5,24,-10);var lowerCurtain=curtain(49.5,30,-14);
