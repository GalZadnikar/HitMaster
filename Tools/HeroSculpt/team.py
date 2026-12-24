import sys,importlib
from sculpt import *
def team(names,path,w=430,ht=560,views=('front','back'),poses=None):
    ims=[]
    for n in names:
        m=importlib.import_module(n);h=getattr(m,n)();p={'quill':'Quill','rollo':'Rollo','buzzy':'Buzzy','volt':'Volt','nikola':'Volt'}[n]+'_Idle01_0';sc=h.scene(p)
        for v in views:
            eye={'front':(-1.5,1.75,7.4),'back':(1.8,2.6,-7.0)}[v];look=(0,1.05 if n!='buzzy' else 1.3,0);ims.append(sc.shot(eye,look,20,w,ht,ss=2))
    W=Image.new('RGB',(w*len(names),ht*len(views)))
    for i,im in enumerate(ims): W.paste(im,((i//len(views))*w,(i%len(views))*ht))
    W.save(path)
if __name__=='__main__': team(['quill','rollo','buzzy','volt','nikola'],'team.png')
