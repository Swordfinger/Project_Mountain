# Standalone, offline asset inspector for the local Unity prototype.
# python3 Tools/Summit/BundleGallery.py
from pathlib import Path
import json, base64, re, struct, sys
here=Path(__file__).resolve().parent
root=here.parents[1]
dest=root/'Screenshots/Arsenal'
res=root/'Assets/MapPrototype/Arsenal/Resources'
roster=res/'Summit'
mountain=res/'MountainFX'
clips={
'sword-slash':('剑气弧光',0,'slash'),
'sun-cut':('巨剑金弧',0,'cleave'),
'foe-cut':('敌方挥斩',0,'slash'),
'heavy-cleave':('蓄力重劈',0,'cleave'),
'double-slash':('逆刃双斩',0,'slash'),
'uppercut':('挑斩',0,'cleave'),
'spin-slash':('环身横扫',0,'cleave'),
'thrust':('飞刀贯隙',0,'throw'),
'dagger-flurry':('飞刀瞬雨',0,'throw'),
'scythe-reap':('无影返',0,'drawsteel'),
'heavy-landing':('踏地尘烟',2,'step'),
'hit-spark':('命中火星',2,'hit'),
'crit-hit':('重击爆点',2,'critical'),
'parry':('见切',2,'break'),
'shield-block':('格挡冲击',2,'guard'),
'arcane-orb':('奥术星核',1,'bolt'),
'arcane-beam':('奥术贯流',1,'ray'),
'spell-charge':('法杖蓄势',1,'ready'),
'mana-burst':('逆流屏障',1,'cast'),
'rune-circle':('地面法阵',1,'ready'),
'blink-out':('移形',2,'dodge'),
'frost-nova':('霜棘领域',1,'ice'),
'snowflake-burst':('冰晶碎裂',1,'ice'),
'earth-spike':('裂地斩',0,'stone'),
'energy-disc':('残月剑气',0,'slash'),
'foe-disc':('术士飞弹',1,'bolt'),
'bullet-tracer':('飞刀尾迹',0,'throw'),
'divine-shield':('法术盾',1,'guard'),
'heal-aoe':('青石恢复',1,'cast'),
'poof':('消散',2,'fall'),
'collect-burst':('拾取星光',2,'equip'),
'loot-beam':('宝箱光柱',2,'chest'),
'ripples':('水纹',2,'shimmer'),
'stunned':('架势崩溃',2,'break'),
'slowed':('冰霜减速',2,'ice'),
'sundering':('重劈震纹',0,'stone'),
'steel-chip':('钢刃迸屑',2,'hit'),
'frost-splinter':('碎冰',1,'ice'),
'edge-glint':('刀锋流光',0,'drawsteel'),
'tide-cut':('太刀霜弧',0,'drawsteel'),
'evade-wisp':('擦身闪避',2,'graze'),
'break-flash':('破绽击破',2,'critical'),
'blade-charge':('巨剑蓄光',0,'shimmer')
}
def data(fn,mime='image/png'):
    return 'data:'+mime+';base64,'+base64.b64encode(fn.read_bytes()).decode('ascii')
def sheet(row,fn):
    w,h=struct.unpack('>II',fn.read_bytes()[16:24])
    if 'cell' in row:
        assert w==row['cols']*row['cell'] and w*h==row['cell']**2*len(row['modes'])*row['views']*8
    else:
        assert w==row['cols']*row['w'] and w*h>=row['w']*row['h']*row['n']
    row['src']=data(fn)
cast=json.loads((roster/'cast.json').read_text())['actors']
for actor in cast:
    actor.pop('hands')
    sheet(actor,roster/(actor["id"]+'.png'))
fx=json.loads((mountain/'catalog.json').read_text())['clips']
for f in fx:
    f['name'],f['cat'],f['sound']=clips[f['id']]
    sheet(f,mountain/(f["id"]+'.png'))
audio={f.stem[:-2]:data(f,'audio/wav') for f in sorted((res/'DuelSounds').glob('*_1.wav'))}
assert all(f['sound'] in audio for f in fx)
poster=dest/'Summit-Crescent.jpg'
payload=dict(cast=cast,fx=fx,audio=audio,poster=data(poster,'image/jpeg'))
src=(here/'Gallery.html').read_text()
assert src.count('__ART_DATA__')==1
output=dest/'Summit-Viewer.html'
output.write_text(src.replace('__ART_DATA__',json.dumps(payload,ensure_ascii=False,separators=(',',':'))))
print(len(cast),'sheets',len(fx),'effects',len(audio),'sounds',output,output.stat().st_size,'bytes')
