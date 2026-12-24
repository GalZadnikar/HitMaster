from sculpt import *
# dark quills with white tips, like a hedgehog's: white ones with dark tips look like feathers
BODY='8d5a33';DARK='3a2015';WHITE='fff0d8'
def quills(cols=(DARK,DARK,WHITE),cuts=(.3,.55)):
    """the same coat of quills as he always had: twelve on the head, sixteen on the back"""
    hd=[];c=np.array([0,1.4,-.02])
    for row,(back,n,wide,L_) in enumerate(((8,3,30,.36),(42,5,62,.46),(82,4,48,.42))):
        for i in range(n):
            a=np.radians(-wide+2*wide*i/(n-1));b=np.radians(back);d=np.array([np.sin(a),np.cos(a)*np.cos(b),-np.cos(a)*np.sin(b)])
            hd.append(thorn(c+d*[.215,.165,.22],d+[0,.16,-.28],L_*(1 if i%2==row%2 else .86),.068,cols,cuts,sides=6,twist=.5*(i%2)))
    bk=[]
    for row,(y,n,L_) in enumerate(((.98,5,.5),(.8,6,.52),(.62,5,.42))):
        for i in range(n):
            g=180-68+136*i/(n-1);p=around('MainBody06',g,y);e=.04;q=around('MainBody06',g,y+e)-around('MainBody06',g,y-e);w=around('MainBody06',g+3,y)-around('MainBody06',g-3,y);nn=np.cross(q,w);nn/=np.linalg.norm(nn)
            if nn@[p[0],0,p[2]]<0: nn=-nn
            bk.append(thorn(p-nn*.02,nn+[0,.5,0],L_*(1 if i%2==row%2 else .85),.08,cols,cuts,sides=6,twist=.5*(i%2)))
    return join(*hd),join(*bk)
def quill():
    h=Hero('MainBody06',BODY,feet=.45);h.wear('Eye02','Mouth01','Bodypart10');a,b=quills();h.on('head','Hedge',a);h.on('spine_03','Coat',b);return h
if __name__=='__main__':
    h=quill();sheet(h,'Quill_Idle01_0',['front','q','back','match','head','q2'],cols=3,w=440,ht=460);print(sum(len(p[2].T) for p in h.pieces))
