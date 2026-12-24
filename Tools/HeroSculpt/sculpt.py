"""Sculpting with distance fields: shapes melt into each other like clay, then the surface is taken down to few big facets, like everything the Party Monsters are made of.
Hero space: x = his right, y = up, z = the way he looks; the hero stands at the origin in the pose he was modelled in (arms out)."""
import numpy as np, fast_simplification as fs
from skimage.measure import marching_cubes
from scipy.spatial import cKDTree
from rig import *
A=lambda *a:np.array(a,np.float32)
def rot(x=0,y=0,z=0):
    """Euler angles as in Unity: z, then x, then y"""
    x,y,z=np.radians([x,y,z]); cx,sx,cy,sy,cz,sz=np.cos(x),np.sin(x),np.cos(y),np.sin(y),np.cos(z),np.sin(z)
    Rx=np.array([[1,0,0],[0,cx,-sx],[0,sx,cx]]);Ry=np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]]);Rz=np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]])
    return (Ry@Rx@Rz).astype(np.float32)
L=lambda p:np.sqrt((p*p).sum(-1))
# ---- shapes
def ell(c,r,R=None):
    c=A(*c);r=A(*(r if np.ndim(r) else (r,r,r)))
    def f(P):
        p=P-c
        if R is not None: p=p@R
        k0=L(p/r);k1=L(p/(r*r)); return np.where(k0<1e-4,-r.min(),k0*(k0-1)/np.maximum(k1,1e-6))
    return f
def cone(a,b,ra,rb):
    """Two balls and what lies between them."""
    a=A(*a);b=A(*b);ba=b-a;l2=float(ba@ba);rr=ra-rb;a2=l2-rr*rr;il2=1/max(l2,1e-9)
    def f(P):
        if a2<=1e-9: return np.minimum(L(P-a)-ra,L(P-b)-rb)
        pa=P-a;y=pa@ba;z=y-l2;q=pa*l2-y[:,None]*ba;x2=(q*q).sum(-1);y2=y*y*l2;z2=z*z*l2;k=np.sign(rr)*rr*rr*x2
        return np.where(np.sign(z)*a2*z2>k,np.sqrt(x2+z2)*il2-rb,np.where(np.sign(y)*a2*y2<k,np.sqrt(x2+y2)*il2-ra,(np.sqrt(x2*a2*il2)+y*rr)*il2-ra))
    return f
def path(pts,rad,k=.0,flat=None):
    n=len(pts); rad=np.interp(np.linspace(0,1,n),np.linspace(0,1,len(rad)),rad); return U(k,*[cone(pts[i],pts[i+1],rad[i],rad[i+1]) for i in range(n-1)])
def curve(pts,n=8):
    """a soft line through the points"""
    P=np.array(pts,float);m=len(P);out=[]
    Q=np.vstack([2*P[0]-P[1],P,2*P[-1]-P[-2]])
    for u in np.linspace(0,m-1-1e-6,n):
        i=int(u);t=u-i;p0,p1,p2,p3=Q[i:i+4]
        out.append(.5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t**3))
    return np.array(out)
def box(c,h,R=None,r=.0):
    c=A(*c);h=A(*h)-r
    def f(P):
        p=P-c
        if R is not None: p=p@R
        q=np.abs(p)-h; return L(np.maximum(q,0))+np.minimum(q.max(-1),0)-r
    return f
def cyl(a,b,ra,rb=None,r=.0):
    """a cylinder or a cone with flat ends"""
    rb=ra if rb is None else rb; a=A(*a);b=A(*b);ax=b-a;h=float(np.linalg.norm(ax));ax=ax/h
    def f(P):
        p=P-a;y=p@ax;x=L(p-y[:,None]*ax);R=ra+(rb-ra)*np.clip(y/h,0,1);s=np.cos(np.arctan2(abs(rb-ra),h)); q=np.stack([(x-R)*s+r,np.abs(y-h/2)-h/2+r],-1)
        return L(np.maximum(q,0))+np.minimum(q.max(-1),0)-r
    return f
def tor(c,R0,r,R=None,sq=1.):
    c=A(*c)
    def f(P):
        p=P-c
        if R is not None: p=p@R
        return np.sqrt((np.sqrt(p[:,0]**2+p[:,2]**2)-R0)**2+(p[:,1]*sq)**2)-r
    return f
def half(n,d):
    n=A(*n);n=n/np.linalg.norm(n); return lambda P:P@n-d       # solid where n.p < d
def slab(axis,lo,hi): return lambda P:np.maximum(lo-P[:,axis],P[:,axis]-hi)
def fn(g): return lambda P:g(P[:,0],P[:,1],P[:,2])
# ---- putting them together
def smin(a,b,k):
    if k<=0: return np.minimum(a,b)
    h=np.maximum(k-np.abs(a-b),0)/k; return np.minimum(a,b)-h*h*k*.25
def U(k,*f):
    def g(P):
        d=f[0](P)
        for h in f[1:]: d=smin(d,h(P),k)
        return d
    return g
def S(a,b,k=0): return lambda P:-smin(-a(P),b(P),k)
def I(a,b,k=0): return lambda P:-smin(-a(P),-b(P),k)
def off(f,d): return lambda P:f(P)-d
def shell(f,t): return lambda P:np.abs(f(P))-t
def mir(f): return lambda P:f(P*A(0,1,1)+np.abs(P)*A(1,0,0))
def both(f): return lambda P:np.minimum(f(P),f(P*A(-1,1,1)))
def flip(f): return lambda P:f(P*A(-1,1,1))
def at(f,c=(0,0,0),R=None,s=1.):
    """moved, turned and scaled"""
    c=A(*c); return (lambda P:f((P-c)/s)*s) if R is None else (lambda P:f(((P-c)@R)/s)*s)
def squash(f,sx=1,sy=1,sz=1,c=(0,0,0)):
    c=A(*c);q=A(sx,sy,sz); return lambda P:f((P-c)/q+c)*min(sx,sy,sz)
def bump(f,amp,freq,seed=0):
    rn=np.random.default_rng(seed);K=rn.normal(size=(6,3)).astype(np.float32);K=K/np.linalg.norm(K,axis=1,keepdims=True)*freq*rn.uniform(.7,1.3,(6,1)).astype(np.float32);ph=rn.uniform(0,6.28,6).astype(np.float32)
    return lambda P:f(P)+amp*np.sin(P@K.T+ph).mean(-1)
_bodies={}
def body(name,verts=None,key=None):
    """the skin of a monster as a distance (claws left out)"""
    k=(name,key)
    if k not in _bodies:
        p=load(name);v=(p.h if verts is None else verts).astype(np.float64);claw=claws_of(p);t=p.t[~claw]
        a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]];n=np.cross(b-a,c-a);ar=np.linalg.norm(n,axis=1);n=n/np.maximum(ar[:,None],1e-12)
        rn=np.random.default_rng(1);m=70000;i=rn.choice(len(t),m,p=ar/ar.sum());u=rn.random((m,2));u=np.where(u.sum(1,keepdims=True)>1,1-u,u)
        q=a[i]+(b[i]-a[i])*u[:,:1]+(c[i]-a[i])*u[:,1:]; vn=normals(v,t); vv=np.unique(t)
        _bodies[k]=(cKDTree(np.vstack([q,v[vv]])),np.vstack([n[i],vn[vv]]).astype(np.float32),np.vstack([q,v[vv]]).astype(np.float32))
    T,N,Q=_bodies[k]
    def f(P):
        d,i=T.query(P,k=3,workers=2); o=P-Q[i[:,0]]; s=(o*N[i[:,0]]).sum(-1)+(P-Q[i[:,1]]).__mul__(N[i[:,1]]).sum(-1)*.5+(P-Q[i[:,2]]).__mul__(N[i[:,2]]).sum(-1)*.5
        near=np.abs((o*N[i[:,0]]).sum(-1)); d0=np.where(d[:,0]<.03,np.maximum(near,d[:,0]*.75),d[:,0]); return (np.sign(s)*d0).astype(np.float32)
    return f
def claws_of(p):
    """which triangles are claws (white in the atlas)"""
    uv=p.uv[p.t].mean(1);T=atlas('atlas01');s=T.shape[0];c=T[np.clip(((1-uv[:,1])*s).astype(int),0,s-1),np.clip((uv[:,0]*s).astype(int),0,s-1)]; return (c.max(1)-c.min(1)<.12)&(c.max(1)>.5)
# ---- from the field to a mesh
class Mesh:
    def __init__(m,V,T,col='ffffff',ang=34,N=None):
        m.V=np.asarray(V,np.float64);m.T=np.asarray(T,int);m.col=np.array([col]*len(m.T),object) if isinstance(col,str) else np.asarray(col,object);m.ang=ang;m.N=N
    def paint(m,g,col):
        """another colour where g(x,y,z) > 0, with a clean edge through the facets"""
        V=[tuple(p) for p in m.V];T=[];C=[];d=np.asarray(g(m.V[:,0],m.V[:,1],m.V[:,2]),float);seen={}
        V=list(m.V);dl=list(d)
        def mid(i,j):
            k=(min(i,j),max(i,j))
            if k not in seen:
                t=dl[k[0]]/(dl[k[0]]-dl[k[1]]);V.append(V[k[0]]+(V[k[1]]-V[k[0]])*t);dl.append(0.);seen[k]=len(V)-1
            return seen[k]
        for tr,c in zip(m.T,m.col):
            s=[dl[i]>1e-7 for i in tr]
            if all(s): T.append(tr);C.append(col);continue
            if not any(s): T.append(tr);C.append(c);continue
            odd=[i for i in range(3) if s.count(s[i])==1][0];a,b,e=tr[odd],tr[(odd+1)%3],tr[(odd+2)%3];ab,ae=mid(a,b),mid(a,e)
            T.append((a,ab,ae));C.append(col if s[odd] else c)
            for q in ((ab,b,e),(ab,e,ae)): T.append(q);C.append(c if s[odd] else col)
        return Mesh(np.array(V),np.array(T),np.array(C,object),m.ang)
    def cut(m,g,level=0.):
        """new corners where g(x,y,z) = level, colours stay"""
        V=list(m.V);d=list(np.asarray(g(m.V[:,0],m.V[:,1],m.V[:,2]),float)-level);T=[];C=[];seen={}
        def mid(i,j):
            k=(min(i,j),max(i,j))
            if k not in seen:
                t=d[k[0]]/(d[k[0]]-d[k[1]]);V.append(V[k[0]]+(V[k[1]]-V[k[0]])*t);d.append(0.);seen[k]=len(V)-1
            return seen[k]
        for tr,c in zip(m.T,m.col):
            s=[d[i]>1e-7 for i in tr]
            if all(s) or not any(d[i]>1e-7 for i in tr) or not any(d[i]<-1e-7 for i in tr): T.append(tr);C.append(c);continue
            odd=[i for i in range(3) if s.count(s[i])==1][0];a,b,e=tr[odd],tr[(odd+1)%3],tr[(odd+2)%3]
            if abs(d[b])<=1e-7 or abs(d[e])<=1e-7:
                # the line runs through a corner
                z,o=(b,e) if abs(d[b])<=1e-7 else (e,b);q=mid(a,o)
                T+=[(a,b,q),(q,b,e)] if z==b else [(a,q,e),(q,b,e)];C+=[c,c];continue
            ab,ae=mid(a,b),mid(a,e);T+=[(a,ab,ae),(ab,b,e),(ab,e,ae)];C+=[c]*3
        return Mesh(np.array(V),np.array(T),np.array(C,object),m.ang)
    def band(m,g,lo,hi,col):
        """a stripe where lo < g < hi, with clean edges"""
        q=m
        for l in (lo,hi):
            if l is not None: q=q.cut(g,l)
        c=q.V[q.T].mean(1);v=np.asarray(g(c[:,0],c[:,1],c[:,2]),float);on=np.ones(len(v),bool)
        if lo is not None: on&=v>lo
        if hi is not None: on&=v<hi
        q.col=q.col.copy();q.col[on]=col;return q
    def split(m):
        """hard edges where two facets meet at more than 'ang' degrees or in another colour: every corner gets its own normal"""
        V,T=m.V,m.T;f=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]);ar=np.linalg.norm(f,axis=1);keep=ar>1e-10;T=T[keep];f=f[keep];C=m.col[keep];ar=ar[keep];fn_=f/ar[:,None]
        key=np.round(V*20000).astype(np.int64);_,vid=np.unique(key,axis=0,return_inverse=True);vid=vid.ravel();cs=np.cos(np.radians(m.ang))
        inc={}
        for i,t in enumerate(T):
            for k in range(3): inc.setdefault(vid[t[k]],[]).append((i,k))
        outV=[];outN=[];outT=np.zeros((len(T),3),int)
        for v_,l in inc.items():
            idx=np.array([i for i,_ in l]);n=fn_[idx];w=f[idx];same=(n@n.T>cs)
            # faces that belong together
            grp=-np.ones(len(l),int);g=0
            for a in range(len(l)):
                if grp[a]>=0: continue
                st=[a];grp[a]=g
                while st:
                    b=st.pop()
                    for c in np.nonzero(same[b]&(grp<0))[0]:
                        if C[idx[c]]==C[idx[b]]: grp[c]=g;st.append(c)
                g+=1
            for h in range(g):
                s=np.nonzero(grp==h)[0];nn=w[s].sum(0);nn=nn/max(1e-12,np.linalg.norm(nn));outV.append(V[T[idx[s[0]]][l[s[0]][1]]]);outN.append(nn)
                for q in s: outT[l[q][0],l[q][1]]=len(outV)-1
        return np.array(outV),np.array(outN),outT,C
    def moved(m,c=(0,0,0),R=None,s=1.):
        V=m.V*s
        if R is not None: V=V@R.T
        T=m.T
        return Mesh(V+np.array(c),T,m.col,m.ang)
    def mirrored(m): return Mesh(m.V*[-1,1,1],m.T[:,::-1],m.col,m.ang)
def join(*ms):
    V=[];T=[];C=[];n=0
    for m in ms: V.append(m.V);T.append(m.T+n);C.append(m.col);n+=len(m.V)
    return Mesh(np.vstack(V),np.vstack(T),np.concatenate(C),ms[0].ang)
def carve(f,lo,hi,col='ffffff',tris=400,h=.014,ang=34,agg=5):
    lo=np.array(lo,float);hi=np.array(hi,float);n=np.maximum(4,np.ceil((hi-lo)/h).astype(int)+1);ax=[lo[i]+np.arange(n[i])*h for i in range(3)]
    G=np.stack(np.meshgrid(*ax,indexing='ij'),-1).reshape(-1,3).astype(np.float32)
    d=np.concatenate([f(G[i:i+200000]) for i in range(0,len(G),200000)]).reshape(n).astype(np.float32)
    d=np.where(np.abs(d)<h*2e-3,h*2e-3,d)      # never exactly on a grid point: that makes flat triangles which cannot be simplified
    # closed at the borders of the box
    for a in range(3):
        for e in (0,-1):
            sl=[slice(None)]*3;sl[a]=e;d[tuple(sl)]=np.maximum(d[tuple(sl)],h*.5)
    V,T,_,_=marching_cubes(d,0,spacing=(h,h,h));V=V+lo
    for a in (agg,7,9,11):
        if len(T)>tris*1.1: V,T=fs.simplify(V.astype(np.float32),T.astype(np.int64),target_count=tris,agg=a)
    V=V.astype(np.float64);vol=np.einsum('ij,ij->i',V[T[:,0]],np.cross(V[T[:,1]],V[T[:,2]])).sum()
    if vol<0: T=T[:,::-1]
    return Mesh(V,T,col,ang)
def flatshape(pts,thick,bev,col,side=None,ang=30):
    """a flat plate with a slanted edge; pts = outline (x,y), it looks along +z"""
    p=np.array(pts,float).reshape(-1,2);n=len(p)
    if (p[:,0]*np.roll(p[:,1],-1)-p[:,1]*np.roll(p[:,0],-1)).sum()<0: p=p[::-1]
    # the inner outline: every corner moves inwards along the middle of its two edges
    e=np.roll(p,-1,0)-p;e/=np.linalg.norm(e,axis=1,keepdims=True);nr=np.stack([-e[:,1],e[:,0]],1);m=nr+np.roll(nr,1,0);m/=np.maximum(.35,(m*nr).sum(1,keepdims=True));q=p+m*bev
    import cv2
    from scipy.spatial import Delaunay
    h=thick/2;V=[];T=[];C=[]
    tri=ear(q)
    for s in (1,-1):
        b=len(V);V+=[(x,y,h*s) for x,y in q]
        for a,b_,c in tri: T.append((b+a,b+b_,b+c) if s>0 else (b+a,b+c,b+b_));C.append(col)
    r1=len(V);V+=[(x,y,h-bev*.8) for x,y in p];r2=len(V);V+=[(x,y,-h+bev*.8) for x,y in p]
    for i in range(n):
        j=(i+1)%n
        for a,b in ((0,r1),(r1,r2),(r2,n)):
            T+=[(a+i,b+i,b+j),(a+i,b+j,a+j)];C+=[side or col]*2
    m=Mesh(np.array(V),np.array(T),np.array(C,object),ang);V_=m.V;vol=np.einsum('ij,ij->i',V_[m.T[:,0]],np.cross(V_[m.T[:,1]],V_[m.T[:,2]])).sum()
    if vol<0: m.T=m.T[:,::-1]
    return m
def ear(p):
    """triangles of a polygon (counter-clockwise)"""
    idx=list(range(len(p)));T=[];cr=lambda a,b,c:(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]);g=0
    while len(idx)>3 and g<9999:
        g+=1;best=None
        for k in range(len(idx)):
            a,b,c=idx[k-1],idx[k],idx[(k+1)%len(idx)]
            if cr(p[a],p[b],p[c])<=1e-12: continue
            if any(cr(p[a],p[b],p[q])>=-1e-12 and cr(p[b],p[c],p[q])>=-1e-12 and cr(p[c],p[a],p[q])>=-1e-12 for q in idx if q not in (a,b,c)): continue
            best=k;break
        if best is None: best=0
        T.append((idx[best-1],idx[best],idx[(best+1)%len(idx)]));idx.pop(best)
    T.append(tuple(idx));return T
# ---- the black line around things
def bare(*ms):
    """no line of its own: for what lies on a face (an eye, a mouth, a cheek). Its line would float next to it."""
    m=join(*ms);m.col=np.array([str(c).rstrip('-~')+'-' for c in m.col],object);return m
def rim(*ms):
    """a line only where it is the edge of the whole body, none along its own edges: for stripes and collars"""
    m=join(*ms);m.col=np.array([str(c).rstrip('-~')+'~' for c in m.col],object);return m
def outline(V,N,T,C,flag=1):
    """what 'bare' and 'rim' mean for a mesh: ink on or off for every triangle, and the way the line goes for every point"""
    ink=np.array([0 if str(c)[-1]=='-' else flag for c in C],np.uint8);o=weld(V,N);r=np.zeros(len(V),bool)
    for t,c in zip(T,C):
        if str(c)[-1]=='~': r[t]=True
    if r.any(): q=V[r]*[1,0,1];o[r]=q/np.maximum(1e-6,np.linalg.norm(q,axis=1,keepdims=True))
    return ink,o
# ---- a hero
class Hero:
    def __init__(h,part,color=None,tex=None,claws='f2f4fa',feet=.35,verts=None): h.part=part;h.color=color;h.tex=tex;h.claws=claws;h.feet=feet;h.verts=verts;h.pieces=[];h.parts=[];h.held=None;h.keep=None
    def on(h,bone,name,*ms,flag=1): h.pieces.append((bone,name,join(*ms),flag));return h
    def cloth(h,name,*ms,flag=1): h.pieces.append(('',name,join(*ms),flag));return h
    def under(h,g):
        """takes away the skin where g(points) < 0 for all three corners: it lies under clothes and must not show through"""
        p=load(h.part);v=(p.h if h.verts is None else h.verts).astype(np.float32);d=g(v)<0;gone=d[p.t].all(1)&~claws_of(p);h.keep=~gone if h.keep is None else h.keep&~gone;return h
    def wear(h,*names): h.parts+=names;return h
    def scene(h,ps):
        ps=pose(ps);sc=Scene();body_scene(sc,h.part,ps,h.color,h.claws,h.feet,h.verts,h.tex,h.keep);p=load(h.part);M=mats(p,ps)
        for n in h.parts: part_scene(sc,n,ps)
        for bone,name,m,flag in h.pieces:
            V,N,T,C=m.split();v=V@H2M[:3,:3].T;n=N@H2M[:3,:3].T;ink,o=outline(V,N,T,C,flag);o=o@H2M[:3,:3].T;v0=v
            if bone:
                B=M[p.bones.index(bone)];v=v@B[:3,:3].T+B[:3,3];n=n@B[:3,:3].T;n/=np.linalg.norm(n,axis=1,keepdims=True);o=o@B[:3,:3].T
            else:
                bi,bw=weights(p,V,h.verts);v,n=skin(v,n,bi,bw,M);_,o=skin(v0,o,bi,bw,M)
            cl=np.array([lin(hexc(c)) for c in C]);sc.add(v,n,T,cl,ink,hull=o)
        if h.held: h.held(sc,ps)
        return sc
_wt={}
def weights(p,V,verts=None):
    """the bones that move a point near the skin: from the skin next to it"""
    src=p.h if verts is None else verts;ok=~np.isin(np.arange(len(p.h)),np.unique(p.t[claws_of(p)]));idx=np.nonzero(ok)[0];T=cKDTree(src[idx]);d,i=T.query(V,k=6);w=1/np.maximum(d,1e-3)**2;w/=w.sum(1,keepdims=True)
    nb=len(p.bones);D=np.zeros((len(V),nb))
    for k in range(6):
        for q in range(4): np.add.at(D,(np.arange(len(V)),p.bi[idx[i[:,k]],q]),w[:,k]*p.bw[idx[i[:,k]],q])
    o=np.argsort(-D,1)[:,:4];W=np.take_along_axis(D,o,1);return o,W/W.sum(1,keepdims=True)
VIEWS={'hfront':((.0,1.45,6.6),(0,1.2,0)),'hq':((-1.9,1.7,6.2),(0,1.2,0)),'hq2':((2.8,1.8,5.6),(0,1.2,0)),'hback':((2.,2.4,-5.8),(0,1.15,0)),'hhead':((-.5,2.0,3.4),(0,1.75,0)),'front':((.0,1.15,6),(0,.95,0)),'q':((-1.7,1.5,5.6),(0,.95,0)),'q2':((2.6,1.6,5),(0,.95,0)),'side':((6,1.2,0),(0,.95,0)),'back':((1.8,2.2,-5.4),(0,.95,0)),'match':((.0,6.6,-4.2),(0,.8,0)),'foe':((.0,7.4,5.6),(0,.8,0)),'head':((-.5,1.7,3.2),(0,1.4,0)),'card':((-1.9,1.45,5.3),(0,1.0,0))}
def sheet(h,ps,views,w=340,ht=400,fov=23,path='o.png',cols=None,ss=2):
    sc=h.scene(ps) if isinstance(h,Hero) else h
    ims=[]
    for v in views:
        e,l=VIEWS[v];ims.append(sc.shot(e,l,fov if 'head' not in v else 15,w,ht,ss=ss))
    cols=cols or len(ims);rows=(len(ims)+cols-1)//cols;W=Image.new('RGB',(w*cols,ht*rows))
    for i,im in enumerate(ims): W.paste(im,((i%cols)*w,(i//cols)*ht))
    if path: W.save(path)
    return W
def surf(part,x,y,verts=None,back=False):
    """how far ahead the skin lies at (x,y)"""
    p=load(part);v=p.h if verts is None else verts;t=p.t[~claws_of(p)];a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]
    d=(b[:,1]-c[:,1])*(a[:,0]-c[:,0])+(c[:,0]-b[:,0])*(a[:,1]-c[:,1]);d=np.where(np.abs(d)<1e-12,1e-12,d)
    u=((b[:,1]-c[:,1])*(x-c[:,0])+(c[:,0]-b[:,0])*(y-c[:,1]))/d;w=((c[:,1]-a[:,1])*(x-c[:,0])+(a[:,0]-c[:,0])*(y-c[:,1]))/d;q=1-u-w
    ok=(u>=-1e-6)&(w>=-1e-6)&(q>=-1e-6)
    if not ok.any(): return None
    z=(u*a[:,2]+w*b[:,2]+q*c[:,2])[ok];return float(z.min() if back else z.max())

def spike(base,dir_,L_,r,cols,cuts=(.24,.7),sides=6,bend=0.,twist=0.):
    """a quill: thin foot, thick below the middle, sharp tip, painted in bands"""
    d=np.array(dir_,float);d/=np.linalg.norm(d);u=np.cross(d,[0,1,0] if abs(d[1])<.9 else [1,0,0]);u/=np.linalg.norm(u);w=np.cross(d,u);b=np.array(base,float)
    ts=[0,.02,cuts[0],cuts[0]+1e-4,.5,cuts[1],cuts[1]+1e-4,1.];rs=[.0,.62,.9,.9,1.,.62,.62,0.];bands=[0,0,0,1,1,1,2]
    V=[];T=[];C=[];rings=[]
    for t,q in zip(ts,rs):
        c=b+d*L_*t+np.array([0,-1,0])*bend*L_*t*t
        if q==0: V.append(c);rings.append([len(V)-1]*sides)
        else:
            ring=[]
            for k in range(sides):
                a=2*np.pi*(k+twist)/sides;V.append(c+(u*np.cos(a)+w*np.sin(a))*r*q);ring.append(len(V)-1)
            rings.append(ring)
    for i in range(len(rings)-1):
        for k in range(sides):
            a,b_,c,e=rings[i][k],rings[i][(k+1)%sides],rings[i+1][k],rings[i+1][(k+1)%sides];col=cols[bands[i]]
            for tr in ((a,b_,e),(a,e,c)):
                if len(set(tr))==3: T.append(tr);C.append(col)
    m=Mesh(np.array(V),np.array(T),np.array(C,object),28);v=m.V;vol=np.einsum('ij,ij->i',v[m.T[:,0]]-v[0],np.cross(v[m.T[:,1]]-v[0],v[m.T[:,2]]-v[0])).sum()
    if vol<0: m.T=m.T[:,::-1]
    return m

# ---- turned shapes with few, clean facets
def frame(d):
    d=np.array(d,float);d/=np.linalg.norm(d);u=np.cross(d,[0,0,1.] if abs(d[2])<.9 else [1.,0,0]);u/=np.linalg.norm(u);return np.stack([u,d,np.cross(u,d)],1)
def lathe(prof,n,col,c=(0,0,0),d=(0,1,0),ang=34,twist=0.,oval=1.):
    """prof = [(radius, height[, colour from here on])] from the bottom to the top"""
    F=frame(d);c=np.array(c,float);V=[];T=[];C=[];R=[];cc=col;band=[]
    for q in prof:
        r,y=q[0],q[1]
        if len(q)>2: cc=q[2]
        if r<=1e-6: V.append(c+F@np.array([0,y,0]));R.append([len(V)-1]*n)
        else:
            k=[]
            for i in range(n):
                a=2*np.pi*(i+twist)/n;V.append(c+F@np.array([np.cos(a)*r,y,np.sin(a)*r*oval]));k.append(len(V)-1)
            R.append(k)
        band.append(cc)
    for j in range(len(R)-1):
        for i in range(n):
            a,b,e,f=R[j][i],R[j][(i+1)%n],R[j+1][i],R[j+1][(i+1)%n]
            for t in ((a,b,f),(a,f,e)):
                if len(set(t))==3: T.append(t);C.append(band[j])
    return outward(Mesh(np.array(V),np.array(T),np.array(C,object),ang))
def outward(m):
    v=m.V-m.V.mean(0);vol=np.einsum('ij,ij->i',v[m.T[:,0]],np.cross(v[m.T[:,1]],v[m.T[:,2]])).sum()
    if vol<0: m.T=m.T[:,::-1]
    return m
def ring(c,R0,r,col,d=(0,1,0),n=12,k=6,sq=1.,ang=50):
    F=frame(d);c=np.array(c,float);V=[];T=[]
    for i in range(n):
        a=2*np.pi*i/n
        for j in range(k):
            b=2*np.pi*(j+.5)/k;q=R0+r*np.cos(b);V.append(c+F@np.array([np.cos(a)*q,np.sin(b)*r*sq,np.sin(a)*q]))
    for i in range(n):
        for j in range(k):
            a,b,e,f=i*k+j,((i+1)%n)*k+j,i*k+(j+1)%k,((i+1)%n)*k+(j+1)%k;T+=[(a,b,f),(a,f,e)]
    return outward(Mesh(np.array(V),np.array(T),col,ang))
def ball(c,r,col,n=8,m=5,d=(0,1,0),ang=50):
    r=np.array(r if np.ndim(r) else (r,r,r),float);t=np.linspace(-np.pi/2,np.pi/2,m+1);q=lathe([(max(0,np.cos(a)) if abs(abs(a)-np.pi/2)>1e-6 else 0,np.sin(a)) for a in t],n,col,(0,0,0),d,ang);q.V=q.V*r+np.array(c);return q
def rope(pts,r,col,k=5,ang=60):
    """a thin tube through the points"""
    P=np.array(pts,float);n=len(P);V=[];T=[];up=np.array([0,1.,0])
    for i in range(n):
        d=P[min(i+1,n-1)]-P[max(i-1,0)];d/=np.linalg.norm(d)
        if abs(d@up)>.95: up=np.array([1.,0,0])
        u=np.cross(up,d);u/=np.linalg.norm(u);w=np.cross(d,u);up=w
        for j in range(k): a=2*np.pi*j/k;V.append(P[i]+(u*np.cos(a)+w*np.sin(a))*r)
    for i in range(n-1):
        for j in range(k): a,b,e,f=i*k+j,i*k+(j+1)%k,(i+1)*k+j,(i+1)*k+(j+1)%k;T+=[(a,b,f),(a,f,e)]
    for i,o in ((0,1),(n-1,-1)):
        V.append(P[i]);c=len(V)-1
        for j in range(k): a,b=i*k+j,i*k+(j+1)%k;T.append((c,b,a) if o>0 else (c,a,b))
    return outward(Mesh(np.array(V),np.array(T),col,ang))
def onfront(m,part,d,verts=None,flat=None):
    """moves a small piece from the plane z=0 onto the front of the body; with 'flat' as a whole, turned like the skin there"""
    V=m.V.copy()
    if flat is None:
        for i,(x,y,z) in enumerate(m.V): V[i,2]=(surf(part,x,y,verts) or 0)+d+z
    else:
        x,y=flat;e=.03;z0=surf(part,x,y,verts);n=np.array([-(surf(part,x+e,y,verts)-surf(part,x-e,y,verts))/(2*e),-(surf(part,x,y+e,verts)-surf(part,x,y-e,verts))/(2*e),1.]);n/=np.linalg.norm(n)
        u=np.cross([0,1,0],n);u/=np.linalg.norm(u);w=np.cross(n,u);V=np.array([x,y,z0])+(m.V[:,:1]-x)*u+(m.V[:,1:2]-y)*w+(m.V[:,2:3]+d)*n
    return Mesh(V,m.T,m.col,m.ang)

def around(part,angle,y,verts=None):
    """the point of the skin at an angle around the body (0 = front, 90 = his right) and a height"""
    p=load(part);v=p.h if verts is None else verts;b=np.array(p.bones);dom=b[p.bi[np.arange(len(v)),p.bw.argmax(1)]];limb=np.array([any(k in d for k in ('arm','hand','thigh','calf','foot','ball','clavicle')) for d in dom])
    t=p.t[~claws_of(p)];t=t[~limb[t].all(1)];a=np.radians(angle);d=np.array([np.sin(a),0,np.cos(a)]);o=np.array([0,y,0.])
    A_,e1,e2=v[t[:,0]],v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]];h=np.cross(d,e2);det=(e1*h).sum(1);det=np.where(np.abs(det)<1e-12,1e-12,det);s=o-A_;u=(s*h).sum(1)/det;q=np.cross(s,e1);w=(q@d)/det;k=(e2*q).sum(1)/det
    ok=(u>=-1e-4)&(w>=-1e-4)&(u+w<=1.0001)&(k>0);return o+d*(k[ok].max() if ok.any() else .3)

def thorn(base,way,L_,r,cols,cuts=(.3,.72),sides=6,twist=0.):
    """a spine: thickest at the foot, sharp at the tip, painted in bands"""
    d=np.array(way,float);d/=np.linalg.norm(d);R=lambda t:np.interp(t,[0,.34,.7,1.],[1.,.84,.46,0.])*r
    p=[(0,-.06),(r*.6,-.06),(r,0.)];p+=[(R(cuts[0]),cuts[0]*L_,cols[1]),(R((cuts[0]+cuts[1])/2),(cuts[0]+cuts[1])/2*L_),(R(cuts[1]),cuts[1]*L_,cols[2]),(0,L_)]
    return lathe(p,sides,cols[0],base,d,28,twist)
