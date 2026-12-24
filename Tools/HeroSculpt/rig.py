"""Bodies and parts of the Party Monsters as they are in the game, their bones and some poses (exported from Unity), and a preview in the look of the game."""
import numpy as np, ctypes, os, functools
from PIL import Image
HERE=os.path.dirname(os.path.abspath(__file__))
lib=ctypes.CDLL(os.path.join(HERE,'ras.so'))
H2M=np.array([[1,0,0,0],[0,0,-1,0],[0,1,0,0],[0,0,0,1]],np.float64)   # hero space (x right, y up, z ahead) -> the lying mesh
def lin(c): c=np.asarray(c,np.float64); return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def gam(c): c=np.clip(c,0,1); return np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)
def hexc(h): h=h.lstrip('#'); return np.array([int(h[i:i+2],16)/255 for i in (0,2,4)])

class Part: pass
@functools.lru_cache(None)
def load(name):
    L=open(f'{HERE}/rig/{name}.txt').read().split('\n'); h=L[0].split(); nv,ni,nb=int(h[0]),int(h[1]),int(h[2])
    p=Part(); p.name=name; p.group=h[3]; p.mat=h[4]; p.bones=[]; p.bind=[]
    for l in L[1:nb+1]:
        a=l.split(); p.bones.append(a[0]); p.bind.append(np.array(a[1:17],float).reshape(4,4))
    A=np.array([l.split() for l in L[nb+1:nb+1+nv]],float)
    p.v=A[:,:3]; p.n=A[:,3:6]; p.uv=A[:,6:8]
    if A.shape[1]>8: p.bi=A[:,8::2].astype(int); p.bw=A[:,9::2]
    else: p.bi=np.zeros((nv,4),int); p.bw=np.zeros((nv,4)); p.bw[:,0]=1
    p.bw=p.bw/np.maximum(1e-6,p.bw.sum(1,keepdims=True))
    p.t=np.array(L[nb+1+nv].split(),int).reshape(-1,3)
    p.h=np.stack([p.v[:,0],p.v[:,2],-p.v[:,1]],1)    # the same points in hero space
    p.hn=np.stack([p.n[:,0],p.n[:,2],-p.n[:,1]],1)
    return p
@functools.lru_cache(None)
def pose(name):
    d={}
    for l in open(f'{HERE}/rig/pose_{name}.txt'):
        a=l.split()
        if a[0] not in d: d[a[0]]=np.array(a[1:17],float).reshape(4,4)
    return d
@functools.lru_cache(None)
def atlas(name): return np.asarray(Image.open(f'{HERE}/{name}.png').convert('RGB')).astype(np.float64)/255
def weld(v,n):
    key=np.round(v*5000).astype(np.int64); _,inv=np.unique(key,axis=0,return_inverse=True); inv=inv.ravel()
    s=np.zeros((inv.max()+1,3)); np.add.at(s,inv,n); s=s[inv]; l=np.linalg.norm(s,axis=1,keepdims=True); return np.where(l>1e-4,s/np.maximum(l,1e-9),n)
def normals(v,t):
    f=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]); n=np.zeros_like(v)
    for k in range(3): np.add.at(n,t[:,k],f)
    return n/np.maximum(1e-12,np.linalg.norm(n,axis=1,keepdims=True))

class Scene:
    """Triangles that are ready to be drawn, in hero space after posing."""
    def __init__(s): s.T=[];s.N=[];s.H=[];s.C=[];s.F=[]
    def add(s,v,n,t,col,flag=1,hull=None):
        """v,n per vertex; col = per triangle linear colours"""
        hull=weld(v,n) if hull is None else hull
        s.T.append(v[t].reshape(-1,9)); s.N.append(n[t].reshape(-1,9)); s.H.append(hull[t].reshape(-1,9)); s.C.append(np.broadcast_to(col,(len(t),3))); s.F.append(np.array(np.broadcast_to(np.asarray(flag,np.uint8),(len(t),))))
    def shot(s,eye,look,fov,w,h,ss=2,bg='3b4273',light=(-.32,.77,.56),heroLight=.36,lamp=1.,ink=1.):
        T,N,H,C=[np.ascontiguousarray(np.concatenate(x),np.float32) for x in (s.T,s.N,s.H,s.C)]; F=np.ascontiguousarray(np.concatenate(s.F),np.uint8)
        W2,H2=w*ss,h*ss
        eye=np.array(eye,float); f=np.array(look,float)-eye; f/=np.linalg.norm(f); r=np.cross([0,1,0],f); r/=np.linalg.norm(r); u=np.cross(f,r)
        rgb=np.empty((H2,W2,3),np.float32); rgb[:]=lin(hexc(bg)); zb=np.empty((H2,W2),np.float32)
        P=lambda a:np.ascontiguousarray(a,np.float32).ctypes.data_as(ctypes.POINTER(ctypes.c_float))
        l=np.array(light,float); l=l/np.linalg.norm(l)+np.array([.25,.42,.18])
        keep=[np.ascontiguousarray(a,np.float32) for a in (eye,r,u,f,l)]
        lib.render(len(T),P(T),P(N),P(H),P(C),F.ctypes.data_as(ctypes.POINTER(ctypes.c_ubyte)),*[k.ctypes.data_as(ctypes.POINTER(ctypes.c_float)) for k in keep[:4]],ctypes.c_float(fov),W2,H2,keep[4].ctypes.data_as(ctypes.POINTER(ctypes.c_float)),ctypes.c_float(heroLight),ctypes.c_float(lamp),ctypes.c_float(ink),rgb.ctypes.data_as(ctypes.POINTER(ctypes.c_float)),zb.ctypes.data_as(ctypes.POINTER(ctypes.c_float)))
        im=rgb.reshape(h,ss,w,ss,3).mean((1,3)); return Image.fromarray((gam(im)*255+.5).astype(np.uint8))

def skin(v_mesh,n_mesh,bi,bw,mats):
    """linear blend skinning; mats = list of 4x4 per bone index"""
    M=np.stack(mats)[bi]; S=(M*bw[...,None,None]).sum(1)
    v=np.einsum('nij,nj->ni',S[:,:3,:3],v_mesh)+S[:,:3,3]; n=np.einsum('nij,nj->ni',S[:,:3,:3],n_mesh); return v,n/np.maximum(1e-9,np.linalg.norm(n,axis=1,keepdims=True))
def mats(part,ps):
    out=[]
    for b,B in zip(part.bones,part.bind): out.append((ps[b] if ps is not None and b in ps else np.linalg.inv(B)@np.eye(4) if ps is not None else None)@B if ps is not None else np.linalg.inv(H2M))
    return out
def body_scene(sc,part,ps,color=None,claws='f2f4fa',feet=.35,verts=None,tex=None,keep=None):
    """The body in one colour (hex) or from an atlas picture. 'verts' = changed points in hero space."""
    p=load(part) if isinstance(part,str) else part
    v=p.v if verts is None else np.stack([verts[:,0],-verts[:,2],verts[:,1]],1)
    n=p.n if verts is None else normals(v,p.t)
    V,Nn=skin(v,n,p.bi,p.bw,mats(p,ps))
    uv=p.uv[p.t].mean(1); A=atlas(tex or 'atlas01'); s=A.shape[0]
    c=A[np.clip(((1-uv[:,1])*s).astype(int),0,s-1),np.clip((uv[:,0]*s).astype(int),0,s-1)]
    if color is not None and tex is None:
        mx,mn=c.max(1),c.min(1); white=(mx-mn<.12)&(mx>.5); base=np.median(c[~white],axis=0); k=(c.max(1)/base.max())[:,None]
        col=np.where(white[:,None],hexc(claws),hexc(color)*np.where(k<.8,feet if feet else k,1)); c=col
    if keep is None: keep=np.ones(len(p.t),bool)
    sc.add(V,Nn,p.t[keep],lin(c)[keep],hull=weld(V,Nn))
def part_scene(sc,name,ps,tex=None,color=None):
    p=load(name); V,Nn=skin(p.v,p.n,p.bi,p.bw,mats(p,ps)); uv=p.uv[p.t].mean(1); A=atlas(tex or 'atlas01'); s=A.shape[0]
    c=A[np.clip(((1-uv[:,1])*s).astype(int),0,s-1),np.clip((uv[:,0]*s).astype(int),0,s-1)]
    sc.add(V,Nn,p.t,lin(c if color is None else np.broadcast_to(hexc(color),c.shape)))
