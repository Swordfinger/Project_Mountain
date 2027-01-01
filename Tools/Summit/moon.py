# Moon Court materials and props, game-space texels are 1/32 of a metre.
# This builds the source textures at native resolution, with no external images.
import numpy as np
from scipy.ndimage import gaussian_filter
from bake import out, save, f, rgb
rng=np.random.default_rng(39417)
P=32
w,h=42*P,40*P
Y,X=np.indices((h,w),dtype=np.float32)
x=X-w/2+.5
z=h/2-Y-.5
r=np.hypot(x,z)
def mask(a,c):
    floor[a]=tuple(bytes.fromhex(c))
def gridnoise(n):
    raw=rng.normal(0,1,((h+n-1)//n,(w+n-1)//n)).astype(np.float32)
    return np.repeat(np.repeat(raw,n,axis=0),n,axis=1)[:h,:w]
def pix(a,b):return (a%2==0)&(b%3==0)
row=Y//29
offset=(row%2)*24+((row*7)%13)
col=(X+offset)//52
dx=(X+offset)%52;dy=Y%29
dist=np.minimum(np.minimum(dx,51-dx),np.minimum(dy,28-dy))
corn=np.minimum(dx,51-dx)+np.minimum(dy,28-dy)
grain=gridnoise(2)*.64+gridnoise(4)+gridnoise(10)*.83
cloud=gaussian_filter(gridnoise(33),6)
stone=rng.uniform(-1,1,(50,32,1))[row.astype(int),col.astype(int)]
pits=(grain<-2.1)&(cloud<.44)
base=np.array([68,67,82])+stone*np.array([6,5,4])
base+=np.clip(np.round(grain*.4),-1,1)[:,:,None]*2.3
base+=np.round(cloud*1.55)[:,:,None]*2.2
base+=np.where((r<184)[:,:,None],np.array([4,4,4]),0)
floor=base.copy()
bevel=np.minimum(dist,corn-1)
floor[bevel<1.0]*=.63
floor[(bevel==1)&((dy<4)|(dx<3))]+=9
floor[(bevel==1)&((dy>23)|(dx>47))]-=6
floor[pits]-=4
floor[(grain>2.31)&(dist>3)]+=5
floor[(grain<-2)&(dist<2)]*=.74
# Small chips, joint cracks, variations in each course
for _ in range(485):
    yy=int(rng.integers(1,h//29)*29-2)
    xx=int(rng.integers(1,w-2))
    sign=rng.choice((-1,1)); dr=rng.choice((-1,1))
    for j in range(rng.integers(2,12)):
        a=yy+sign*j; b=xx+dr*(j//2+int(rng.integers(-1,2)))
        if 1<=a<h-1 and 1<=b<w-1:
            floor[a,b]-=12
            floor[a,b-1]+=5
# Edge moss, borders, bronze bindings
gap=np.minimum(625-np.abs(x),545-np.abs(z))
moss=(gap<46+grain*5+cloud*19)&(cloud+grain*.55>-.17)&((dist<3)|(grain>1.7))
floor[moss]=np.array([54,69,64])+grain[moss,None]*4
floor[gap<0]*=.64
for v in [1,12,16]:
    mask(np.abs(gap-v)<1.2,'886345')
t=np.where(abs(x)>abs(z)+80,z,x)
mask((gap<12)&(gap>1)&((abs((t%24)-12)+abs(gap-6))<4),'c79256')
# Orbits inlaid into the floor. Dull metal under the main light, never emissive.
theta=np.arctan2(x,z)
for radius in (181,432):
    drift=np.abs(r-radius)
    floor[drift<7]*=.7
    mask(abs(drift-6)<.82,'a5754b')
    mask(abs(drift-4)<.67,'815542')
    mask((drift<3)&(np.cos(theta*(96 if radius<200 else 180))>.87),'d0a267')
    for j in range(16):
        a=j*np.pi/8
        across=x*np.cos(a)-z*np.sin(a)
        along=x*np.sin(a)+z*np.cos(a)-radius
        k=np.abs(across)+np.abs(along)*.54
        mask(k<10,'493136');mask(k<8,'b57e49');mask(k<6,'493537')
        mask(k<3,'e9bb6d')
        if j%2==0:
            mask((abs(across)<3)&(abs(along)<28)&(abs(along)>21),'a4734d')
# Mountain crest at the center, deliberately lower in contrast than live attacks.
q=np.abs(x)+np.abs(z)*.74
for r0 in (63,67):mask(abs(q-r0)<1.3,'906341')
for s in [-1,1]:
    for a,b,c,d in [(0,50,38,-14),(38,-14,11,-14),(11,-14,1,-26),(1,-26,1,-49),
                    (0,21,17,-5),(14,7,27,23),(27,23,47,-6),(47,-6,42,-6)]:
        u=np.clip(((s*x-a)*(c-a)+(z-b)*(d-b))/((c-a)**2+(d-b)**2),0,1)
        dist2=(s*x-a-u*(c-a))**2+(z-b-u*(d-b))**2
        mask(dist2<3.5,'a3734e')
mask(q<7,'deb675')
# Contact darkening under pillars and display plinths.
for u,v in [(-8,6),(8,6),(-8,-6),(8,-6),(-4.5,-6.5),(-1.5,-6.5),(1.5,-6.5),(4.5,-6.5),(7,-9)]:
    a=np.clip(1-np.hypot(x-u*P,(z-v*P)*(.62 if abs(u)==8 else 1))/62,0,1)
    floor*=1-.63*a[:,:,None]**2
# Fallen amber and rose leaves gather in the margins.
for _ in range(1120):
    cy=int(rng.integers(2,h-4));cx=int(rng.integers(2,w-5))
    if gap[cy,cx]>90 and (r[cy,cx]<192 or rng.random()<.82):continue
    col=rng.choice(['8c5541','c58243','af5962','8a6951','946653'])
    floor[cy:cy+2,cx:cx+3]=tuple(bytes.fromhex(col))
    floor[cy-1,cx+2:cx+4]=tuple(bytes.fromhex(col))
    floor[cy+1,cx-1]=tuple(bytes.fromhex('503439'))
    floor[cy,cx+1]*=1.32
floor=np.clip(floor,0,255).astype(np.uint8)
def opaque(buf):return np.concatenate((buf,np.full((*buf.shape[:2],1),255,np.uint8)),axis=2)
save([opaque(floor)],1,'moonstone')

# Fork-tailed textile, embroidery and a gilt pole.
def banner():
    y,x=np.indices((111,61));u=x-30;v=110-y
    a=np.zeros((111,61,4),np.uint8)
    def paint(m,c):a[m]=(*bytes.fromhex(c),255)
    paint((abs(u)<4)&(v<102),'301d2a')
    paint((u>=-2)&(u<=1)&(v<101),'784737')
    paint((u==-1)&(v<101),'cd8141')
    for k in (4,21,91,96):
        paint((abs(u)<5)&(abs(v-k)<2),'d89c51')
        paint((abs(u)<5)&(v==k+1),'ffee8a')
    paint((abs(u)+2*abs(v-104))<9,'efbf68')
    paint((abs(u)+2*abs(v-104))<5,'fff1b2')
    paint((v>85)&(v<91),'8d5038');paint(v==89,'ffd785')
    hem=29+(abs(u)//3)
    cloth=(v>=hem)&(v<=86)&(abs(u)<=21)
    paint(cloth,'172338')
    paint(cloth&(abs(u)<20)&(v>hem+1),'294568')
    paint(cloth&((u+v//16)%10<4)&(abs(u)<20),'30587b')
    paint(cloth&((abs(u)==18)|(v==hem+3)),'df9d49')
    paint(cloth&((v==82)|(v==80)),'c78546')
    k=abs(u)+abs(v-60)*.68
    paint(k<15,'192b49');paint(k<13,'c48844');paint(k<11,'f7cc74');paint(k<9,'23476b')
    paint((abs(u)<6)&(abs(v+abs(u)*2-66)<2),'f3c463')
    paint((abs(u)<3)&(abs(v-40)<5),'ffcd72')
    return a
save([banner()],1,'pennant')
def stone():
    y,x=np.indices((66,48));x=x-24;v=33-y
    a=np.zeros((66,48,4),np.uint8)
    def paint(m,c):a[m]=(*bytes.fromhex(c),255)
    k=abs(x)*1.72+abs(v)
    paint(k<31,'102036')
    paint(k<28,'176c87')
    paint((k<26)&(x<0),'29c2ca')
    paint((k<25)&(v>-3-abs(x)*.7),'51efeb')
    paint((k<25)&(x<-3)&(v>2),'adecd6')
    paint((k<27)&(abs(x)<3),'c6fff0')
    paint((k<17)&(abs(v)<11),'147896')
    paint((k<13)&(abs(v)<8),'48c9cb')
    paint(((abs(x)<6)&(abs(v)<2))|((abs(x)<2)&(abs(v)<6)),'fffdd2')
    paint((k>28)&(k<33)&(abs(v)<14),'ebbd66')
    return a
save([stone()],1,'spring')

