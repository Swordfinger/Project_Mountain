# Sheath closed/open, plus a compact balanced kunai projectile with a braided silk tail.
from bake import save,metal,f
import numpy as np
def sleeve(closed):
    y,x=np.indices((96,48))
    y=75-y;x=x-24
    a=metal(3) if closed else np.zeros((96,48,4),np.uint8)
    dx=x-(np.maximum(y-16,0)**2//125)
    def put(mask,c):a[mask]=(*bytes.fromhex(c),255)
    def belt(m):return np.isin(y,m)
    edge=(abs(dx)<=4)&(y>=8)&(y<=46)
    put(edge,'221a2d')
    face=(abs(dx)<=3)&(y>=9)&(y<=45)
    put(face,'37283c');put(face&(dx>=1),'554063')
    put(face&(dx==2),'8b6686');put(face&(dx==-1),'291c32')
    put(face&belt([9,10,11,13,24,25,42,43,44,45]),'b55b31')
    put(face&belt([9,11,24,42,44]),'f8c469')
    put(face&((y>=14)&(y<=21)),'7d2130')
    put(face&((y>=14)&(y<=21))&((dx+y)%5==0),'ec563e')
    put(face&(abs(dx)+abs(y-32)<=3),'e6ad51')
    put(face&(abs(dx)+abs(y-32)<=1),'6ffbdf')
    put((abs(x-6)<2)&(y>=10)&(y<=18),'c62938')
    put((abs(x-6)<2)&(y==10),'ffc653')
    put((abs(x-7)<3)&(y<=9)&(y>=4),'8d2538')
    put((x==7)&(y>=4)&(y<=9),'f45942')
    return a
def knife(i):
    y,x=np.indices((48,32));y=26-y;x=x-16
    a=np.zeros((48,32,4),np.uint8)
    def put(mask,c):a[mask]=(*bytes.fromhex(c),255)
    silk=np.rint(2.2*np.sin(y/2+i*1.6)).astype(int)
    put((y<=-6)&(y>=-18)&(abs(x-silk)<2),'aa2232')
    put((y<=-6)&(y>=-16)&(x==silk),'ff6746')
    put((abs(x)<2)&(y<7)&(y>-10),'58313d')
    b=abs(x);r=(y>0)&(b<=np.minimum(4.2,(18-y)*.31))
    put(r,'683452');put(r&(x>=0),'b9d8ff');put(r&(x==0),'617c99')
    put(r&(x>=np.minimum(3,(16-y)*.3)),'fffdea')
    put((y==1)&(b<6),'894026')
    put((y==2)&(b<6),'ffc153')
    put(abs(y-3)+b<3,'ff6d24');put(abs(y-3)+b<2,'fff1b3')
    mask=a[:,:,3]>0
    put(~mask&(np.roll(mask,1,0)|np.roll(mask,-1,0)|np.roll(mask,1,1)|np.roll(mask,-1,1)),'331627')
    return a
save([sleeve(True),sleeve(False)],2,'saya')
save([knife(i) for i in range(4)],4,'darts')
# A quiet, scalable lacquer HUD border. The middle stretches and corners remain pixel-snapped.
def panel():
    x,y=np.indices((48,48));a=np.zeros((48,48,4),np.uint8)
    v=np.minimum(x,47-x);u=np.minimum(y,47-y)
    edge=np.minimum(np.minimum(v,u),v+u-5)
    def put(m,c,aa=255):a[m]=(*bytes.fromhex(c),aa)
    put(edge>=0,'140f1c',245);put(edge>=1,'7b4d34')
    put(edge>=2,'e6ae64');put(edge>=3,'382328')
    put(edge>=4,'201b28',241)
    put((edge==4)&(x<6),'553838')
    put((v+u==13)&(edge>3),'a1693d')
    put((u+v==7)&(edge>=2),'ffe6a8')
    put((abs(v-6)+abs(u-6))<3,'c2864a')
    put((abs(v-6)+abs(u-6))<2,'ffde89')
    return a
save([panel()],1,'panel')

