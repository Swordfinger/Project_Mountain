# Offline game animation compiler. Requires the local NB3 skill kits.
# Builds new 3D articulated models and rasterizes poses at native resolution.
import sys,math,json
from pathlib import Path
import numpy as np
base=Path.home()/'.codex/skills'
sys.path[:0]=[str(base/('nb3-pixel-'+k+'-craft')/p) for k,p in [('character','tools'),('paperdoll','kit'),('scene','kit')]]
import figure as f, build_quad_mannequins as q, pvtiny
from math import cos,sin,pi
out=Path(__file__).parent/'build'
out.mkdir(exist_ok=True)
f.FOOT=65.9
f.INK=(38,24,39)
def mat(name,values):
    f.MAT[name]=[tuple(bytes.fromhex(s)) for s in values.split()]
    if name not in f.NAMES:f.NAMES.append(name)
mat('forest','193132 225145 448163 88b17b 15252d')
mat('ocean','202546 2c4270 4d7999 80c9d1 17182f')
mat('iron','343146 52546b 838fa3 ccdce1 26243a')
mat('gold','995333 d88a3e f9bc55 fff1a2 693532')
mat('jade','17565c 1b9595 41d9c7 ccfff0 15334a')
mat('red','6a2438 b23642 e76745 ffa36a 401d33')
mat('hair','311e29 512b2f 774335 b66842 251726')
mat('silver','70617a a492a5 d6cbcc fff2d6 393147')
mat('silk','857089 bba0a4 f7debf fff5da 5c4451')
mat('grape','382447 603f81 9662a3 d99aca 281b3c')
mat('clay','3b2228 603533 8d5337 c38755 271725')
mat('ink','251928 251928 251928 251928 251928')
mat('honey','71372d 9c513b d9905b ffd38c 38202b')
mat('skin','b96249 de8056 f6af76 ffd797 723737')
mat('fur','9f6a54 e0a66c fbe0ab fff7de 613130')
sets=dict(
  wayfarer=('forest','hair','clay','silk','ocean','jade'),
  ember=('red','dark','clay','iron','red','gold'),
  warden=('ocean','iron','iron','iron','dark','jade'),
  scout=('forest','auburn','leather','dark','forest','gold'),
  captain=('red','dark','dark','iron','red','gold'),
  oracle=('grape','silver','grape','silk','grape','jade'),
  herbalist=('forest','auburn','forest','silk','cream','red'),
  smith=('red','dark','leather','cream','clay','gold'),
  courier=('ocean','hair','ocean','silk','red','gold'))
def add(p,x=0,y=0,z=0):return (p[0]+x,p[1]+y,p[2]+z)
class Rig(f.Raster):
    def cap(self,a,b,ra,rb,yaw,part,mat,bias=0.,n=6,**k):
        return super().cap(a,b,ra,rb,yaw,part,mat,bias,n,**k)
def person(role,d,mode,i,style=0):
    coat,hair,pants,shirt,trim,gem=sets[role]
    armor=style%3
    if style>=3:coat='grape'
    if armor==1:pants='leather';shirt='honey';trim='red'
    elif armor==2:pants='iron';shirt='iron';trim='ocean'
    plate=role in ('captain','warden') or armor==2
    robe=role in ('oracle','herbalist')
    phase=i*pi/4; y=d*pi/4
    left=mode=='tossL'
    if mode=='walk': J=f.step(i,d in (0,4))
    elif mode=='run':
        a=sin(phase); J=f.joints(hip=(0,18+2*abs(a),0),lean=21,feet=[(s*3,3+6*max(0,-s*cos(phase)),s*11*a) for s in [1,-1]],swing=[(-s*a*42,49) for s in [1,-1]])
    else:
        t=i/7; sw=sin(pi*t)
        height=19.5;lean=0;spread=5.8;dz=1.6;hands=None
        if mode=='idle':
            height+=int(i in (2,3,4))
            if role=='wayfarer':hands=[(12,25,6+sin(phase)),(-10,21.5,5)]
        if mode=='roll':lean=14+42*sw;height=18-6*sw;dz=4+6*sw;hands=[(s*6,23,9) for s in [1,-1]]
        if mode=='hurt':lean=-20*sw;height=20-2*sw;dz=4
        if mode in ('guard','attack','heavy','cast'):
            u=[0,.18,.32,.55,.78,1,.55,0][i];weight=sin(t*pi)
            height=19-2.4*weight;spread=4.6;dz=3+4*weight;lean=2+weight*14
            if mode=='guard':hands=[(5,34,10),(-5,33,10)]
            elif mode=='cast':hands=[(7,32+6*sw,6+8*u),(-8,28+5*sw,5)]
            elif mode=='heavy':
                shoulderZ=6+9*u
                hands=[(s*3,34+9*sin(t*pi*2.05)-5*sw,shoulderZ) for s in [1,-1]]
            else:hands=[(8-9*u,29+8*sw,3+14*u),(-8,23+7*sw,3-6*sw)]
        if mode in ('toss','tossL','thrust','draw','sweep','counter','down','greet','backhand'):
            # Anticipation, weight transfer, contact and follow-through each use
            # distinct foot, wrist and centre of mass positions in rig space.
            force=[0,.34,.68,.92,1,.83,.4,0][i]
            hit=[0,0,.05,.56,1,.88,.41,0][i]
            dz=3+5*force
            if mode in ('toss','tossL'):
                s=-1 if left else 1
                lean=-7*force+26*hit
                height=19.5-2*force
                arm=(s*(10-6*hit),27+16*force-14*hit,5-11*force+27*hit)
                balance=(-s*12,24+6*force,5+5*force-15*hit)
                hands=[balance,arm] if left else [arm,balance]
                dz*=s
            if mode=='thrust':
                height=19-3*force;lean=21*hit;dz=3+7*hit
                hands=[(10-6*hit,25+5*force,4-4*force+24*hit),(-11,26+5*force,5-11*hit)]
            if mode=='draw':
                height=19-5*force;lean=5+19*force-17*hit
                hands=[(11-17*force+22*hit,24+6*hit,5+5*force+6*hit),(-9,22,3-7*hit)]
            if mode=='sweep':
                height=19-3*force;lean=4+8*force
                cx=4+10*force-24*hit
                hands=[(cx,30+4*force,8+8*sw),(cx-5,28+3*force,6+7*sw)]
            if mode=='backhand':
                height=19.4-2*force;lean=4+11*force
                hands=[(8-17*force+24*hit,28+9*force-9*hit,6+10*force),(-10+6*force,23+6*sw,2-5*sw)]
            if mode=='counter':
                height=19-3*force;lean=8*force-13*hit
                hands=[(8-5*force,26+8*force,6+9*force-4*hit),(-8+4*force,22+7*force,5+6*force)]
            if mode=='down':
                height=19-9*t;lean=-16*sw+40*t*t;dz=5+3*t
                hands=[(12,24-14*t,6+8*t),(-9,23-13*t,6+8*t)]
            if mode=='greet':
                if role=='herbalist':
                    lean=26*sw;hands=[(4,22,9),(-3,23,9)]
                elif role=='smith':
                    lean=9*sw;hands=[(11-12*sw,24+10*sw,5+4*sw),(-10,22,2)]
                else:
                    hands=[(12+sw*(4+5*sin(3*phase)),24+23*sw,5),(-10,20,1)]
        J=f.joints(hip=(0,height,0),lean=lean,feet=[(s*spread,3.1,s*dz) for s in [1,-1]],hands=hands)
    r=Rig(80); h=J['head']; a=J['hip']; n=J['neck']; c=J['chest']
    def ball(p,rv,m,g,b=.2,**k):r.ell(p,rv,y,g,m,b,**k)
    def rod(p,p2,w,w2,m,g,b=.25):r.cap(p,p2,w,w2,y,g,m,b,n=5)
    f.body(r,J,d*45)
    ball(add(h,0,-.3,1.25),(9.5,9.44,9.52),'skin',1,.9)
    f.trousers(r,J,y,pants);f.shoes(r,J,y,'clay',.58)
    if robe:f.skirt(r,J,y,trim,1.08)
    for j,(hip,k,ankle,toe) in enumerate(J['leg']):
        ball(f.part_of(k,ankle,.37),(3.9,1.3,3.8),'leather',107+j,.64)
        ball(f.part_of(k,ankle,.4),(4,.52,4),'gold',107+j,.68)
        ball(add(toe,0,0,.5),(3.51,2.5,3.9),'leather',107+j,.48)
        ball(add(ankle,0,2.8,2.2),(3.2,.71,1.75),'honey',107+j,.87)
        if plate:ball(add(k,z=2.4),(3.6,3.6,2.8),'iron',107+j,.5)
    f.sweater(r,J,y,shirt,'clay',.52)
    if armor or role in ('captain','warden','ember'):
        metal='iron' if plate else 'leather'
        for k in range(3):
            ball(add(c,0,-2.7*k,.5),(9.2-k*.3,4,7.65),metal,61+k,.55+.12*k)
            ball(add(c,0,-2.7*k-1,1),(9.2-k*.3,1.1,7.45),'gold',61+k,.67+.13*k)
            ball(add(c,0,-2.7*k-1,-7),(8.9-k*.3,1.12,1.7),'gold',61+k,.74+.13*k)
        for side in (-1,1):
            ball(add(n,side*9,-5,-.4),(5.8,5,6.5),metal,66,1.4)
            ball(add(n,side*9,-5.8,-.3),(5.95,.88,6.65),'gold',66,1.55)
            ball(add(n,side*9,-5.8,6.15),(1.87,1.68,.87),gem,66,1.57)
    # Split travelling mantle. Its hem trails behind the hips in motion.
    wave=sin(phase)*1.2
    def hem(u):
        flow=11 if mode in ('run','roll') else 5 if mode=='walk' else 2
        return add(f.part_of(n,a,u),wave*u,-u*9,-5-flow*u)
    for k in range(24):
        u=k/23
        ball(hem(u),(9+u*4,2.2,3),('gold' if k in (20,23) else coat),34,.04)
    # Raised gold mountain insignia, piping and folds along the moving cloth
    for s in [-1,1]:
        for k in range(18):
            u=k/21
            ball(add(hem(u),s*(6.9+u*4),0,-1.86),(.76,1.2,.4),'gold',34,.22)
        rod(add(hem(.52),s*5,0,-3),add(hem(.33),0,0,-3),.83,.77,'gold',34,.27)
        rod(add(hem(.54),s*5,0,-3),add(hem(.64),0,0,-3),.72,.83,'gold',34,.31)
        rod(add(hem(.8),s*6.5,0,-3),add(hem(.72),s*4,0,-3),.7,.74,'gold',34,.31)
    rod(add(hem(.74),0,0,-3),add(hem(.5),0,0,-3),.88,.79,'gold',34,.35)
    ball(add(hem(.47),0,0,-3),(1.6,2.4,.84),gem,34,.45)
    for s in [1,-1]:
        rod(add(c,6*s,5,3),add(a,5*s,0,4),3.3,3.1,pants,25,.6)
        rod(add(c,5*s,5,5),add(a,3*s,0,6),.84,1.1,'gold',25,.76)
    # Tabard, belt, pouch, shoulder brooch.
    ball(add(a,0,-3,6),(4.9,7,2),trim,27,.76)
    for s in [1,-1]:rod(add(a,3*s,-3,8),add(a,0,-8,8),.83,.9,'gold',27,.75)
    ball(add(a,0,3,0),(9.7,2.4,8.4),'clay',31,.7)
    ball(add(a,0,3,8),(2.8,2.1,1),'gold',31,.8)
    ball(add(a,0,3,9),(1.5,1.25,1),gem,31,.95)
    ball(add(a,-7,0,5),(3.7,3.2,2.2),'leather',33,.72)
    ball(add(a,-7,0,7.4),(1,1,.85),'gold',33,.8)
    for j,(shoulder,elbow,wrist) in enumerate(J['arm']):
        ball(shoulder,(5 if plate else 4.5,4,5),('iron' if plate else coat),36+j,.75)
        ball(add(shoulder,y=-2.2),(4.7,1,4.95),'gold',36+j,.76)
        rod(f.part_of(elbow,wrist,.44),wrist,3.55,3.25,'iron' if plate else 'clay',44+j,.56)
        ball(f.part_of(elbow,wrist,.55),(3.49,1.24,3.54),'gold',44+j,.76)
        ball(add(wrist,y=-1),(2.8,2.8,2.9),'leather',44+j,.83)
    ball(add(n,y=-1.5),(9.65,3.4,8.6),coat,52,.75)
    for s in (-1,1):rod(add(n,7*s,-1,5),add(c,0,0,7),1.25,.88,'gold',52,.97)
    ball(add(c,0,0,7.6),(1.65,2.6,1.2),gem,53,1.2)
    ball(add(n,6,-2,6),(2.45,2.45,1.1),'gold',53,1.21)
    # Hair tufts, bangs, two locks at the ears, ponytail and ties.
    ball(add(h,0,1,-1),(11.24,10.6,10.6),hair,101,.68,keep=lambda x,y,z:(z<.21)|(y>.48)|(abs(x)>.83))
    for s in (-1,1):
        ball(add(h,s*8,-2,-2),(3.4,6.7,6.1),hair,101,.78)
    if role in ('wayfarer','courier','oracle','herbalist'):
        # Split windswept crown. Light and dark locks follow the skull.
        for j in range(-2,3):
            x=j*3.48;u=abs(j)
            rod(add(h,x*.75,9-u*.93,-1),add(h,x*1.42-2,10-u*1.9,-6),3.29,.63,hair,70+j,.85)
            rod(add(h,x,7-u,-5),add(h,x*1.25-2,1-u,-11+u),3.12,.7,hair,75+j,.96)
        for s in [-1,1]:
            rod(add(h,s*5,6,3),add(h,s*13,5.6,4),3.6,.84,hair,78,.91)
            rod(add(h,s*5,6,5),add(h,s*9,4.5,7),.73,.9,'honey' if hair!='silver' else 'silk',78,1)
            rod(add(h,0,9,2),add(h,s*7,8.5,6),2.6,.61,hair,79,1.12)
        if role=='wayfarer':
            rod(add(h,2,9,2),add(h,5.8,13,1),2,.6,hair,80,1.4)
            rod(add(h,-1,11,0),add(h,-5,13,1),1.58,.78,hair,81,1.52)
    for s in [-1,1]:
        for k in range(3):
            rod(add(h,7*s,4-k*3,1),add(h,(13.4-k*.3)*s,2-k*3,2.5),2.7,.85,hair,101,.87)
        rod(add(h,7*s,3,6),add(h,8*s,-4,6.7),2.45,.64,hair,101,.98)
    for j in (-2,-1,0,1,2):
        x=j*3.3
        rod(add(h,x-1,7.6,6.2),add(h,x+1.6,2+abs(j%2)*2,10.4-abs(j)),2.84,.83,hair,86+j,1.3)
    if role not in ('warden','smith','scout'):
        ball(add(h,1,2,-9),(4.8,4,4),'gold',56,1.35)
        rod(add(h,1,3,-11),add(h,6+wave,-6,-15),4.3,2.6,hair,56,1)
    if role=='scout':
        ball(h,(11.8,11,11.5),coat,57,1.8,keep=lambda x,y,z:(z<.35)|(y>.44))
        ball(add(h,0,-4,6),(9.4,3,4.85),'dark',57,1.4)
    if role in ('captain','warden','ember'):
        ball(add(h,0,1,0),(11.1,10.1,10.65),'iron' if plate else 'dark',57,1.55,keep=lambda x,y,z:(z<0)|(y>.28))
        ball(add(h,0,4,0),(11.44,1.5,11.6),'gold' if plate else 'red',57,1.73)
        if plate:
            for s in [1,-1]:rod(add(h,s*7,4,3),add(h,s*13,10,2),2.7,.64,'gold',57,1.68)
        if role=='captain':
            rod(add(h,0,9,-1),add(h,0,4,-15),4.65,2.9,'red',57,2)
            for side in (-1,1):rod(add(h,side*8,6,4),add(h,side*14,11,5),3,.78,'gold',57,2.7)
        if role=='warden':
            ball(add(h,0,-4,6.8),(10,4.7,5),'iron',57,2.1)
            for j in range(-2,3):rod(add(h,2*j,-2,11),add(h,2*j,-6,11),.56,.6,'dark',57,2.6)
        if role=='ember':
            ball(add(h,0,8,0),(11,2.72,9),'red',57,1.94)
            rod(add(h,0,8,-8),add(h,-4+wave,5,-20),2.6,1.1,'red',57,1.7)
    if role in ('oracle','courier'):
        rod(add(h,0,5,10),add(h,7,6,7),.85,.85,'gold',57,1.73)
        ball(add(h,0,5,10),(1.36,2.3,1.3),gem,57,1.85)
    if role=='herbalist':
        ball(add(h,0,6,0),(16.5,2,15.8),'mustard',58,1.93)
        ball(add(h,0,6.8,0),(14.5,2,14.9),'honey',58,2.04)
        ball(add(h,0,8,0),(12.1,1.8,13.1),'mustard',58,2.24)
        ball(add(h,0,10,0),(9.6,4.8,10.4),'mustard',58,2.34)
        ball(add(h,0,9,0),(10.1,1.15,10.9),'red',58,2.36)
        ball(add(h,-8,6,8),(3,2.4,2.85),'red',58,2.2)
    if role=='smith':
        ball(add(h,0,6,0),(12.4,3,12.1),'red',59,1.98)
        ball(add(h,0,9,-2),(10.8,4.4,8.7),'dark',59,1.9)
        ball(add(h,0,-6,5),(7,4,4.7),'dark',59,1.25)
    if role in ('courier','oracle'):
        rod(add(h,-7,4,3),add(h,-14,10,0),2.8,.88,'cream',60,1.6)
        ball(add(h,-8,4,6),(2.7,2.7,2.6),gem,60,1.8)
    # Keep broad cloth folds, leather glints, and a single key on the face.
    yy,xx=np.indices(r.part.shape)
    cloth=(r.part==34)&(r.mat==f.NAMES.index(coat))
    r.tone[cloth]=(.41+.32*np.cos(.78*(xx-yy*.058))+.11*np.sin(.47*xx))[cloth]
    r.tone[r.part==1]+=.24
    strands=(r.mat==f.NAMES.index(hair))&(r.part>=56)
    r.tone[strands]+=(np.sin(xx*1.5-yy*.94)*.21)[strands]
    if role=='wayfarer':
        for side in (-1,1):
            rod(add(h,2*side,9,6.5),add(h,6*side,7.5,8.1),.84,.6,'honey',88,1.95)
    rgba,parts,_=r.draw(d in (0,4))
    # Inked brows, warm irises, catchlight and a blink timed to breathing.
    hx,hy=f.spot(h,d*45);hx+=8
    def mark(x,y,col,check=False):
        X=hx+x;Y=hy+y
        if 0<=X<80 and 0<=Y<80 and parts[Y,X] and (not check or parts[Y,X]==1):
            rgba[Y,X]=(*bytes.fromhex(col),255)
    eyes={0:[-5,3],1:[0,6],2:[6],6:[-8],7:[-8,-2]}
    if d in eyes:
        for j,x in enumerate(eyes[d]):
            for dx in [-1,0,1,2]:
                mark(x+dx,1 if (dx<1)==(j==0) else 2,'462333')
                mark(x+dx,3,'2d1927')
            if not ((mode=='idle' and i==7) or (mode=='down' and i>3) or (mode=='hurt' and i in (3,4))):
                for dx in (0,1):
                    mark(x+dx,4,'381a22');mark(x+dx,5,'9c4328' if dx else '47212b')
                mark(x+1,4,'fff6d2')
            if role!='scout':
                for dx in (-1,0):mark(x+dx,6,'da7254',True)
        mouth={0:0,1:4,2:8,6:-8,7:-4}[d]
        for x in [mouth-1,mouth]:mark(x,7,'8d3d38',True)
        mark(mouth,5,'ffe3ac',True)
    wrist=J['arm'][int(left)][2]; wx,wy=f.spot(wrist,d*45)
    return rgba,[wx-32,66-wy]
def save(cells,cols,name,scale=1):
    while len(cells)%cols: cells.append(np.zeros_like(cells[0]))
    arr=np.concatenate([np.concatenate(cells[j:j+cols],axis=1) for j in range(0,len(cells),cols)],axis=0)
    f.write(np.repeat(np.repeat(arr,scale,axis=0),scale,axis=1),str(out/(name+'.png')))
if __name__=='__main__' and 'pilot' in sys.argv:
    save([person('wayfarer',d,'idle',1)[0] for d in range(5)]+[person(k,1,'idle',2)[0] for k in list(sets)[1:]]+[person('wayfarer',d,'heavy',4)[0] for d in (0,2)],5,'pilot',4)
pets={'cat_chibi':'753c3c c45a32 f89143 ffc16b','dog_shiba':'693539 aa5132 e07b39 f7b865','fox_spirit':'384676 5a89ae 86d8db e3ffff','teacup_piggy':'9b4b54 d87873 ffaaa0 ffd3ba'}
def rgb(s):return np.array([list(bytes.fromhex(k))+[255] for k in s.split()],np.uint8)
class Fur(q.QuadPixelZCanvas):
    def finalize_pixel_art(self,d,h,yaw):
        p=self.pbuf;z=self.zbuf; y,x=np.indices(p.shape)
        dy,dx=np.gradient(z)
        v=np.clip(np.floor(2.1-1.1*dy-.8*dx),0,3).astype(int)
        c=rgb(pets[self.kind])[v]
        light=(p==2)|((p>=9)&(p<=12)&(y>50))|((p==6)&(dy<-.4))
        if self.kind=='teacup_piggy':light=p==6
        if self.kind=='cat_chibi':
            light|=(p==6)|(p==7)
            c[(p==8)|((p==13)&(y%6<=2))|(p==3)]=rgb('332437 463149 604150 814b4b')[v[(p==8)|((p==13)&(y%6<=2))|(p==3)]]
        if self.kind=='fox_spirit':light|=(p==13)&(y<33)
        c[light]=rgb('986169 d79d81 ffe0ac fff6de')[v[light]]
        c[p==5]=rgb('521931 99253d e63b35 fdd05a')[v[p==5]]
        self.cbuf[p>0]=c[p>0]
        frame=np.array(super().finalize_pixel_art(d,h,yaw))
        if d in (6,7):
            x0,y0,_=self.project(*q.local_to_world(*h,yaw))
            x0,y0=round(x0-.5),round(y0-.5)
            face=(p==q.PID_HEAD)|(p==q.PID_MUZZLE)
            for dx,dy in ([(-6,-1)] if d==6 else [(-1,0),(-7,-1)]):
                x,y=x0+dx,y0+dy
                if face[y:y+2,x:x+2].all():frame[y:y+2,x:x+2]=q.COL_OUTLINE
            x,y=(x0-7,y0) if d==6 else (x0-3,y0+1)
            if face[y,x]:frame[y,x]=q.COL_OUTLINE
        return frame
q.COL_OUTLINE=(47,28,43,255)
q.QuadPixelZCanvas=Fur
def animal(role,m,i,d):
    sp=q.SPECIES_PRESETS[role]
    Fur.kind=role
    if m=='greet':
        sp=dict(sp)
        u=sin(pi*i/7)
        v=sin(2*pi*i/7)
        m='idle'
        if role=='cat_chibi':
            sp['head_y']+=2.5*u;sp['head_z']+=1.1*u
            sp['ear_x_tip']+=2*u;sp['tail_wag_amp']*=1.65
        elif role=='dog_shiba':
            sp['head_y']-=3.8*u;sp['chest_y']-=3.7*u
            sp['rump_y']+=1.5*u;sp['tail_wag_amp']*=1.95
        elif role=='fox_spirit':
            sp['chest_y']+=2*u;sp['head_y']+=2*u
            sp['ear_y_tip']+=2*u;sp['tail_wag_amp']*=1.36
        else:
            sp['head_y']-=5.2*u;sp['chest_y']-=1.7*u
            sp['head_z']+=v;sp['ear_x_tip']+=2*v
    return q.build_quad_frame(sp,m,i,d,d*45)
def bake(role):
    cat=role in pets
    style=int(role[-1]) if role.startswith('kit') else 0
    modes=['idle','walk']
    if role=='wayfarer':modes+=['run','roll','hurt','guard','attack','heavy','cast','toss','tossL','thrust','draw','sweep','counter','down','backhand']
    elif style:modes+=['run','roll','hurt','guard','attack']
    elif role in list(sets)[1:6]:modes+=['attack','hurt']
    else:modes+=['greet']
    cells=[];hands=[];Fur.kind=role
    for m in modes:
        for d in range(8):
            for i in range(8):
                if cat:a=animal(role,m,i,d)
                else:
                    a,(x,y)=person('wayfarer' if style else role,d,m,i,style)
                    hands.append(dict(x=x,y=y))
                cells.append(a)
                if d==2 and m=='walk' and (cat or role=='wayfarer'):save([a],1,role+'-qc'+str(i))
    clipped=sum(bool(np.any(a[[0,-1],:,3]) or np.any(a[:,[0,-1],3])) for a in cells)
    print(role,len(cells),'clipped:',clipped,flush=True)
    cols=32 if role=='wayfarer' else 16
    if clipped: print('Check edge pixels:',role,[(modes[k//64],k//8%8,k%8) for k,a in enumerate(cells) if np.any(a[[0,-1],:,3]) or np.any(a[:,[0,-1],3])][:9],flush=True)
    save(cells,cols,role)
    return dict(id=role,cols=cols,views=8,modes=modes,cell=64 if cat else 80,foot=51 if cat else 66,hands=hands)
if __name__=='__main__' and 'studio' in sys.argv:
    cells=[person('wayfarer',d,act,idx)[0] for act,idx in [('idle',2),('toss',2),('tossL',4),('thrust',4),('draw',2),('sweep',4),('down',7)] for d in range(8)]
    save(cells,8,'compass',2)
    save([animal(k,'greet',3,d) for k in pets for d in range(8)],8,'greetings',2)
if __name__=='__main__' and 'pets' in sys.argv:
    pics=[]
    for k in pets:
        Fur.kind=k
        for d in range(5):pics.append(q.build_quad_frame(q.SPECIES_PRESETS[k],'idle',1,d,d*45))
    save(pics,5,'pets',3)
if __name__=='__main__' and 'all' in sys.argv:
    from multiprocessing import Pool
    with Pool(4) as pool: actors=pool.map(bake,list(sets)+list(pets)+['kit'+str(i) for i in range(1,6)])
    (out/'cast.json').write_text(json.dumps(dict(actors=actors)))
    save([person('wayfarer',d,'idle',2,i)[0] for d in (1,3) for i in range(6)],6,'wardrobe',3)
    save(pvtiny.butterfly('#ffe58d','#ff8148'),3,'moth')
if __name__=='__main__' and 'chief' in sys.argv:bake('captain')
def metal(i):
    # Draw in grip-space, +Y towards the tip.
    y,x=np.indices((96,48)); y=75-y;x=x-24
    a=np.zeros((96,48,4),np.uint8)
    def put(mask,c):a[mask]=(*pvtiny.hx(c),255)
    def gem(u,v,w,h,p):
        k=np.abs(x-u)/w+np.abs(y-v)/h
        for z,c in zip([1,.77,.54,.24],p):put(k<=z,c)
    gold=['70303a','c56b28','ffbf49','fff9b1']
    ice=['1b2463','3263ed','29eafa','f5ffec']
    red=['651832','bd2048','ff6448','fff194']
    ink='2b192d'; h=[15,11,6,12][i]; length=[58,38,19,43][i]
    b=np.abs(x)
    put((y>=-h)&(y<=(length if i==1 else 7))&(b<=2),'5b2b32')
    put((y>=-h)&(y<=6)&(b<2)&((x+y)%4<2),'bf6741' if i!=3 else '7194b4')
    gem(0,-h,3,4,gold)
    if i!=1:
        u=x-(np.maximum(y-16,0)**2//125 if i==3 else 0)
        w=[6.3,0,3.5,2.65][i]
        width=np.minimum(w,np.maximum(0,(length-y)*.46))+.5
        blade=(y>=6)&(y<=length)&(np.abs(u)<width)
        put(blade,'514467');put(blade&(u>=0),'8e9ebd')
        put(blade&(u>=width-2),'cdfbff');put(blade&(u>=width-1),'fffff4')
        put(blade&(u<-width+1.6),'d3f4ff')
        put(blade&((y-u)%19<=2)&(u>0),'faffec')
        if i==0:
            put(blade&(b<=2)&(y<43),'33335a')
            for j in range(3):gem(0,20+8*j,2,4,gold)
            gem(0,11,5,11,gold)
        if i==3:put(blade&(u==-1),'50f3ff')
        width=[12,0,6,7][i]
        put((b<=width)&(np.abs(y-6-b*b//26)<=2),'894135')
        put((b<=width)&(np.abs(y-7-b*b//26)<=1),'ffbe42')
        put((b<=width)&(y==8+b*b//26),'fff6cc')
        for side in [-1,1]:gem(side*width,7+width*width//26,2,4,gold)
        gem(0,6,5,6,gold);gem(0,6,3,4,ice if i==3 else red)
        if i==2:
            put((y<0)&(y>=-10)&(abs(x+y+6)<2),'bd2544')
            gem(-3,-2,2,2,gold)
    else:
        put((y>=3)&(y<=30)&(x==1),'ffd380')
        for v in [3,5,18,22,25]:put((y==v)&(b<3),'ffe797')
        for side in [1,-1]:
            r=np.hypot(x,y-37)
            put((r>=8)&(r<11)&(y<41),'db7934')
            put((r>=9)&(r<10)&(y<41),'fff691')
            gem(side*10,40,2,6,gold)
            gem(side*6,28,2,5,ice)
        gem(0,27,5,6,gold);gem(0,38,7,11,ice)
        gem(0,38,4,7,['3573f9','379afd','64efff','fffded'])
        gem(0,51,2,3,gold)
    mask=a[:,:,3]>0
    put(~mask&(np.roll(mask,1,0)|np.roll(mask,-1,0)|np.roll(mask,1,1)|np.roll(mask,-1,1)),ink)
    return a
if __name__=='__main__' and ('metal' in sys.argv or 'all' in sys.argv):
    gear=[metal(i) for i in range(4)]
    save(gear,4,'arms')
    save(gear,4,'arsenal',4)



