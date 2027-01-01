using UnityEngine;
using UnityEditor;
using static ArtKind;

public class TuneArms {
 public static DuelRules Rules=>AssetDatabase.LoadAssetAtPath<DuelRules>(ArmoryArt.D+"Data/Rules.asset");
 static Strike A(string n,ArtKind k,int dmg,float cost,float wind,float reach,float cd,float arc=96,float step=0,float knock=0,int count=1,float interval=.1f,float spread=0,float live=.16f,float recovery=.35f,float st=0,float move=.18f,float speed=19,float weak=1){
    return new Strike{title=n,kind=k,damage=dmg,mp=cost,wind=wind,live=live,end=recovery,st=st,step=step,arc=arc,reach=reach,knock=knock,count=count,delay=interval,spread=spread,posture=dmg*.58f,cd=cd,move=move,speed=speed,weak=weak};
 }
 public static string Set(int i){
    var r=Rules;var w=r.arms[i];var a=w.attacks=new Strike[3];var v=new DuelVitals(r);
    switch(i){
    case 0:
        w.tint=new Color(1,.49f,.09f);w.turn=245;w.item.description="正面重防 · 格挡成功后按 C 反击";
        a[0]=A("重型横斩",Cut,100,0,.58f,3,0,126,live:.24f,recovery:.78f,st:22);
        a[1]=A("反向重斩",Cut,115,0,.55f,3.3f,0,165,live:.25f,recovery:.8f,st:22);
        a[2]=A("双手重劈",Slam,155,0,.72f,3.6f,0,85,.5f,1.1f,live:.23f,recovery:.65f,st:22);
        w.skills=new[]{A("蓄力重劈",Slam,185,8,.74f,4,3,98,.42f,1.2f,recovery:.7f),A("裂地斩",Crack,135,12,.56f,9,4,72,0,1.6f,7,.075f,live:.53f),
            A("断岳横扫",Spin,153,10,.44f,4.3f,3.5f,360,0,1,live:.4f),A("磐石反击",Lift,201,8,.11f,3.6f,2,140,.6f,1.7f)};
        break;
    case 1:
        w.tint=new Color(.23f,.72f,1);w.item.description="移动施法 · 右键维持高耗法盾";
        for(int j=0;j<3;j++)a[j]=A(new[]{"紫焰","双星","星核"}[j],Bolt,new[]{40,26,73}[j],2,.24f,17,0,count:j==1?2:1,live:.23f,recovery:.38f,move:.72f,speed:14);
        w.skills=new[]{A("霜棘领域",Frost,108,18,.36f,3.6f,4,360),A("奥术贯流",Beam,139,25,.48f,16,5,8),A("逆流屏障",Pulse,83,15,.12f,4.4f,3,360,0,3)};
        break;
    case 2:
        w.tint=new Color(1,.36f,.25f);w.roll=2.9f;w.rollLock=.62f;w.item.description="右键松开精准投掷 · 金红破绽五倍";
        for(int j=0;j<3;j++)a[j]=A(new[]{"右投","左投","双掷"}[j],Knife,15,0,.065f,15,0,count:j==2?2:1,interval:.065f,live:.102f,recovery:.133f,st:4,move:.83f,speed:27);
        w.alternate=A("精准投掷",Pierce,32,0,.055f,22,0,st:7,speed:36,recovery:.21f);
        w.skills=new[]{A("贯隙",Pierce,44,6,.17f,22,2,speed:38,weak:1.6f),A("后撤投掷",Back,38,8,.06f,16,2,step:-2.55f,speed:28),A("瞬雨",Rain,19,15,.14f,17,4,count:7,interval:.086f,live:.63f,move:.6f,speed:30),A("旋身连投",Fan,30,10,.14f,13,3,360,count:12,interval:.026f,spread:30,live:.34f,speed:26)};
        break;
    case 3:
        w.tint=new Color(.42f,.84f,1);w.facing=48;w.blockCost=.93f;w.roll=1.35f;w.rollLock=1.02f;w.item.description="精准防御 · 见切后 Q 居合或 G 逆刃";
        for(int j=0;j<3;j++)a[j]=A(new[]{"拔刀横斩","回身斜斩","踏步终结"}[j],Cut,45+10*j,0,.21f,2.65f,0,124,j==2?.84f:0,live:.14f,recovery:.4f,st:12,move:.35f);
        w.skills=new[]{A("居合",Draw,135,10,.45f,4.1f,2.6f,142,.87f),A("逆刃",Cross,91,8,.07f,3.15f,2,118,.3f,0,2,.13f,live:.28f),
            A("残月",Moon,49,22,.2f,13,4.6f,156,.25f,0,4,.135f,live:.54f,speed:15),A("无影返",Slip,121,12,.16f,3.35f,3.1f,170,.66f)};
        break;
    }
    w.item.attack=a[0].damage;for(int j=0;j<w.skills.Length;j++)w.skills[j].icon=new[]{w.item.icon,r.rune,r.moon,r.flake}[j];
    foreach(var b in a)if(!v.Spend(b.st,b.mp))throw new System.Exception("combo cost");
    string log=w.item.title+" time="+a[0].Total+" combo ST/MP="+v.st+"/"+v.mp+" skills=";
    foreach(var b in w.skills)log+=b.title+"("+b.mp+") ";
    v.Reset();v.Raise(w);v.Advance(.09f,w,false);log+=v.Resolve(w,1,20,30,true,false)+" HP/ST/MP="+v.hp+"/"+v.st+"/"+v.mp;
    EditorUtility.SetDirty(w);EditorUtility.SetDirty(w.item);AssetDatabase.SaveAssetIfDirty(w);AssetDatabase.SaveAssetIfDirty(w.item);return log;
 }
}
