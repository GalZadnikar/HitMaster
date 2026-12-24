// A small software rasterizer with the look of HitMaster/League: three tones, a lamp from the camera, an edge light and an ink hull.
#include <math.h>
#include <stdlib.h>
#include <string.h>
typedef struct {float x,y,z;} V;
static V v(float x,float y,float z){V a={x,y,z};return a;}
static float dot(V a,V b){return a.x*b.x+a.y*b.y+a.z*b.z;}
static V norm(V a){float l=sqrtf(dot(a,a));if(l<1e-9f)return v(0,1,0);return v(a.x/l,a.y/l,a.z/l);}
static float sat(float x){return x<0?0:x>1?1:x;}
static float sstep(float a,float b,float x){float t=sat((x-a)/(b-a));return t*t*(3-2*t);}
// tri: n*9 positions, nor: n*9 normals, hull: n*9 smooth normals, col: n*3 linear colours, flag per tri: 1 = inked, 2 = unlit (glow)
void render(int n,const float*tri,const float*nor,const float*hull,const float*col,const unsigned char*flag,
  const float*cam,const float*right,const float*up,const float*fwd,float fov,int W,int H,const float*light,float heroLight,float lampOn,float inkW,float*rgb,float*zb){
 V C=v(cam[0],cam[1],cam[2]),R=v(right[0],right[1],right[2]),U=v(up[0],up[1],up[2]),F=v(fwd[0],fwd[1],fwd[2]);
 float f=1.f/tanf(fov*.5f*3.14159265f/180);float asp=(float)W/H;
 V key=norm(v(light[0],light[1],light[2]));
 V lampd=norm(v(-.35f*R.x+.45f*U.x-.85f*F.x,-.35f*R.y+.45f*U.y-.85f*F.y,-.35f*R.z+.45f*U.z-.85f*F.z));
 for(int i=0;i<W*H;i++)zb[i]=1e9f;
 for(int pass=0;pass<2;pass++)for(int t=0;t<n;t++){
  if(pass==0&&!(flag[t]&1))continue;
  float sx[3],sy[3],sz[3];V vp[3],vn[3];int bad=0;
  for(int k=0;k<3;k++){
   const float*p=tri+t*9+k*3,*q=nor+t*9+k*3;V w=v(p[0]-C.x,p[1]-C.y,p[2]-C.z);
   float x=dot(w,R),y=dot(w,U),z=dot(w,F);
   if(pass==0){const float*h=hull+t*9+k*3;V hn=v(h[0],h[1],h[2]);float a=dot(hn,R),b=dot(hn,U);float l=sqrtf(a*a+b*b);if(l<1e-4f)l=1e-4f;
     float height=2*z/f;float wd=.022f*inkW;float lo=height*.0021f*inkW,hi=height*.0028f*inkW;wd=wd<lo?lo:wd>hi?hi:wd;
     float s=sat(l*3)*wd;x+=a/l*s;y+=b/l*s;z+=wd*.9f;}
   if(z<.05f)bad=1;
   sx[k]=(x*f/z/asp*.5f+.5f)*W;sy[k]=(.5f-y*f/z*.5f)*H;sz[k]=z;vp[k]=v(p[0],p[1],p[2]);vn[k]=v(q[0],q[1],q[2]);
  }
  if(bad)continue;
  float area=(sx[1]-sx[0])*(sy[2]-sy[0])-(sx[2]-sx[0])*(sy[1]-sy[0]);
  // left-handed, clockwise front faces: on a y-down screen a front face has positive area
  int front=area>0;
  if(pass==0?front:!front)continue;
  float ia=1.f/area;
  int x0=(int)floorf(fminf(sx[0],fminf(sx[1],sx[2]))),x1=(int)ceilf(fmaxf(sx[0],fmaxf(sx[1],sx[2])));
  int y0=(int)floorf(fminf(sy[0],fminf(sy[1],sy[2]))),y1=(int)ceilf(fmaxf(sy[0],fmaxf(sy[1],sy[2])));
  if(x0<0)x0=0;if(y0<0)y0=0;if(x1>=W)x1=W-1;if(y1>=H)y1=H-1;
  for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
   float px=x+.5f,py=y+.5f;
   float a=((sx[1]-px)*(sy[2]-py)-(sx[2]-px)*(sy[1]-py))*ia,b=((sx[2]-px)*(sy[0]-py)-(sx[0]-px)*(sy[2]-py))*ia,c=1-a-b;
   if(a<0||b<0||c<0)continue;
   float iz=a/sz[0]+b/sz[1]+c/sz[2],z=1/iz;int i=y*W+x;
   if(z>=zb[i])continue;
   zb[i]=z;
   if(pass==0){rgb[i*3]=.0052f;rgb[i*3+1]=.0039f;rgb[i*3+2]=.022f;continue;}
   float wa=a/sz[0]*z,wb=b/sz[1]*z,wc=c/sz[2]*z;
   const float*al=col+t*3;
   if(flag[t]&2){for(int k=0;k<3;k++)rgb[i*3+k]=al[k];continue;}
   V nn=norm(v(vn[0].x*wa+vn[1].x*wb+vn[2].x*wc,vn[0].y*wa+vn[1].y*wb+vn[2].y*wc,vn[0].z*wa+vn[1].z*wb+vn[2].z*wc));
   V pos=v(vp[0].x*wa+vp[1].x*wb+vp[2].x*wc,vp[0].y*wa+vp[1].y*wb+vp[2].y*wc,vp[0].z*wa+vp[1].z*wb+vp[2].z*wc);
   V vw=norm(v(C.x-pos.x,C.y-pos.y,C.z-pos.z));
   float k1=dot(nn,key),lm=dot(nn,lampd)*lampOn;
   float lit=fmaxf(sstep(.01f,.1f,k1),sstep(.42f,.5f,lm)),hot=fmaxf(sstep(.68f,.76f,k1),sstep(.72f,.79f,lm)*.8f);
   float dk[3]={.43f+.15f*lampOn,.34f+.15f*lampOn,.58f+.12f*lampOn},lt[3]={.94f,.88f,1.04f},hh[3]={.48f,.43f,.32f},rimc[3]={.5225f,.8276f,1.f};
   float rim=1-sat(dot(nn,vw)),edge=sstep(.58f,.78f,rim)*sstep(-.5f,.4f,k1);
   for(int k=0;k<3;k++){float s=dk[k]+(lt[k]-dk[k])*lit+hh[k]*hot;rgb[i*3+k]=(al[k]*s+rimc[k]*edge*.22f)*(1+heroLight);}
  }
 }
}
