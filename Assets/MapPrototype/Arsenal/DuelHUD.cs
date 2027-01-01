using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections.Generic;
[DefaultExecutionOrder(280)]
public class DuelHUD:MonoBehaviour {
 public DuelHero h;
 public static bool OverPanel(DuelHero hero,Camera camera,Vector2 screen){
    if(!camera||hero.bag||hero.inv.Locked||hero.wheel!=null&&hero.wheel.open)return true;
    var box=camera.pixelRect;
    var dp=(screen-box.center)/Mathf.Max(.01f,Mathf.Min(box.width/960,box.height/540));
    Vector2 p=new Vector2(480+dp.x,270-dp.y);
    if(new Rect(14,13,273,91).Contains(p)||new Rect(661,13,284,59).Contains(p))return true;
    if(hero.debug&&new Rect(16,120,243,181).Contains(p))return true;
    if(hero.w){
        float w=hero.w.skills.Length*141-5;
        if(new Rect(480-w*.5f,465,w,61).Contains(p))return true;
    }
    return false;
 }
 Canvas canvas;
 RectTransform root;
 Font font;
 readonly List<Image> images=new();
 readonly List<Text> texts=new();
 int ni,nt,select;
 static readonly string[] keyTips={"右键 · 重防   蓄力按住 Q","右键 · 法术盾   F 释放屏障","右键 · 精瞄   松开投掷","右键 · 见切   成功后 Q / G"};
 static readonly string[] hotKeys={"Q","G","F","C"};
 static Color gold=>new Color(1,.81f,.47f);
 static Color panel=>new Color(.078f,.065f,.115f,.9f);
 static Color paper=>new Color(1,.94f,.81f);
 static Color rim=>new Color(.68f,.49f,.28f);
 static Color blue=>new Color(.24f,.57f,.98f);
 static Color red=>new Color(.93f,.27f,.18f);
 static Color green=>new Color(.33f,.84f,.57f);
 WheelOverlay overlay;
 void OnDisable(){if(h)h.wheel?.Close();if(canvas)canvas.gameObject.SetActive(false);}
 void OnEnable(){if(canvas)canvas.gameObject.SetActive(true);}
 void Start(){
    font=Font.CreateDynamicFontFromOSFont(new[]{"PingFang SC","Heiti SC","Microsoft YaHei","Arial"},32);
    canvas=new GameObject("Combat Overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler)).GetComponent<Canvas>();
    canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=120;
    var c=canvas.GetComponent<CanvasScaler>();c.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;c.referenceResolution=new Vector2(960,540);c.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
    root=new GameObject("Lacquer",typeof(RectTransform)).GetComponent<RectTransform>();root.SetParent(canvas.transform,false);root.sizeDelta=new Vector2(960,540);overlay=new WheelOverlay(canvas,font,h);
 }
 T Create<T>() where T:Graphic {
    var t=new GameObject(typeof(T).Name,typeof(RectTransform)).AddComponent<T>();t.transform.SetParent(root,false);t.raycastTarget=false;
    t.rectTransform.pivot=t.rectTransform.anchorMin=t.rectTransform.anchorMax=new Vector2(0,1);return t;
 }
 void Place(Graphic t,float x,float y,float w,float ht,Color c){
    t.enabled=true;t.color=c;t.rectTransform.anchoredPosition=new Vector2(x,-y);t.rectTransform.sizeDelta=new Vector2(w,ht);if(t.transform.GetSiblingIndex()!=ni+nt-1)t.transform.SetSiblingIndex(ni+nt-1);
 }
 void Rect(float x,float y,float w,float ht,Color c,Sprite s=null){
    if(ni==images.Count)images.Add(Create<Image>());
    var t=images[ni++];t.sprite=s;
    t.type=s!=null&&s==h.cast.Panel?Image.Type.Sliced:Image.Type.Simple;
    t.preserveAspect=false;t.rectTransform.localRotation=Quaternion.identity;
    Place(t,x,y,w,ht,c);
 }
 void L(float x,float y,float w,string val,int sz=16,Color? col=null,int align=0){
    if(nt==texts.Count)texts.Add(Create<Text>());
    var t=texts[nt++];t.font=font;t.fontSize=sz;t.text=val;t.alignment=align==0?TextAnchor.MiddleLeft:align==1?TextAnchor.MiddleCenter:TextAnchor.MiddleRight;
    t.verticalOverflow=VerticalWrapMode.Overflow;Place(t,x,y,w,24,col??paper);
 }
 void Card(float x,float y,float w,float ht){
    Rect(x+1,y+3,w,ht,new Color(.045f,.02f,.085f,.47f),h.cast.Panel);
    Rect(x,y,w,ht,Color.white,h.cast.Panel);
 }
 void WeaponIcon(float x,float y,float size,int id,bool available){
    Rect(x,y,size,size,available?Color.white:new Color(.52f,.47f,.53f),h.cast.Icon(id));
    var t=images[ni-1];t.preserveAspect=true;
    t.rectTransform.localRotation=Quaternion.Euler(0,0,-30);
    // These pooled rects are anchored at the top left, not at their visual centre.
    var half=new Vector3(size*.5f,-size*.5f,0);
    t.rectTransform.anchoredPosition+=(Vector2)(half-t.rectTransform.localRotation*half);
 }
 void Bar(float x,float y,float width,float pc,Color c,float ht=7){
    Rect(x,y,width,ht,new Color(.24f,.16f,.16f));Rect(x,y,width*Mathf.Clamp01(pc),ht,c);
 }
 Vector2 At(Vector3 p){var v=Camera.main.WorldToScreenPoint(p);return new Vector2(480+(v.x-Screen.width/2)/canvas.scaleFactor,270-(v.y-Screen.height/2)/canvas.scaleFactor);}
 void Sight(){
    var pose=h.pose;
    if(!h.v.precision||!pose.SightTarget&&!pose.SightBlocked)return;
    Vector2 p=At(pose.SightEnd);
    if(p.x<16||p.x>944||p.y<16||p.y>524)return;
    float x=Mathf.Round(p.x),y=Mathf.Round(p.y);
    Color c=pose.SightBlocked?new Color(1,.52f,.34f):pose.SightWeak?new Color(.48f,1,.74f):gold;
    float gap=pose.SightWeak?8:11;
    // Ink the four corners before their bright faces. The centre marks contact.
    for(int b=1;b>=0;b--){
        Color tone=b==1?panel:c;
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
            float cx=x+gap*i,cy=y+gap*j;
            Rect(cx-(i>0?5:1)-b,cy-1-b,6+2*b,2+2*b,tone);
            Rect(cx-1-b,cy-(j>0?5:1)-b,2+2*b,6+2*b,tone);
        }
        Rect(x-1-b,y-1-b,2+2*b,2+2*b,tone);
    }
 }
 void Update(){
    if(!h.bag){opened=false;return;}
    var k=Keyboard.current;if(k==null)return;
    if(k.bKey.wasPressedThisFrame||k.iKey.wasPressedThisFrame){if(opened){Close();}return;}
    opened=true;
    if(k.escapeKey.wasPressedThisFrame){Close();return;}
    if(k.leftArrowKey.wasPressedThisFrame)select=(select+3)%4;
    if(k.rightArrowKey.wasPressedThisFrame)select=(select+1)%4;
    bool use=k.eKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame;
    if(Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame){
        var p=Mouse.current.position.ReadValue();float x=480+(p.x-Screen.width/2)/canvas.scaleFactor,y=270-(p.y-Screen.height/2)/canvas.scaleFactor;
        if(x>=212&&x<748&&y>=180&&y<306)select=(int)((x-212)/134);
        if(x>=340&&x<=620&&y>=348&&y<=401)use=true;
    }
    if(use&&h.inv.bag.Contains(select+5))h.Equip(h.arm==select?-1:select);
 }
 bool opened;
 void Close(){opened=false;h.bag=false;h.inv.Show(ValeJourney.Page.World);}
 void LateUpdate(){
    overlay.Refresh();
    if(root.gameObject.activeSelf==h.wheel.open)root.gameObject.SetActive(!h.wheel.open);
    if(h.wheel.open)return;
    ni=nt=0;var v=h.v;var w=h.w;var r=h.rules;
    if(h.bag){
        Rect(-500,-350,2000,1400,new Color(.04f,.01f,.07f,.6f));Card(182,100,596,342);
        L(207,121,550,"行囊   /   兵器          "+h.inv.bag.Count+" 件      ·      左右选择     E 穿脱     B 返回",19,gold);
        for(int i=0;i<4;i++){
            int x=212+i*134;Rect(x,173,126,129,i==select?rim:panel);bool has=h.inv.bag.Contains(i+5);
            WeaponIcon(x+27,184,72,i,has);
            L(x,261,126,has?r.arms[i].item.title+(h.arm==i?"  ◆":""):"未拾取",18,has?gold:paper,1);
        }
        L(200,312,560,r.arms[select].item.description,17,paper,1);Rect(340,350,280,49,rim);
        L(340,362,280,!h.inv.bag.Contains(select+5)?"前往展台拾取":h.arm==select?"卸下":"装备",20,paper,1);
    }else{
        foreach(var e in h.enemies){
            Vector2 a=At(e.transform.position+Camera.main.transform.up*((e.type<2?1.85f:2.19f)*e.data.body));
            a.y-=14;
            if(a.x<20||a.x>940||a.y<12||a.y>480||(a.y<120&&a.x<330)||(a.y<89&&a.x>618))continue;
            float distance=(e.transform.position-h.transform.position).sqrMagnitude;
            bool active=e.wind>0||e.stun>0||e.number>0||e.hp<e.data.hp||distance<53;
            if(e.Alive&&active){
                bool tell=e.wind>0;
                var label=tell?e.type==6?"术式蓄势":"蓄势":e.stun>0?"架势崩溃":e.VisibleVital?(e.Aligned?"可击破":"破绽 · "+e.Direction):e.data.title;
                Rect(a.x-43,a.y-18,86,33,panel);
                L(a.x-45,a.y-22,90,label,14,tell?gold:e.VisibleVital&&e.Aligned?green:paper,1);
                Bar(a.x-39,a.y+3,78,e.DamageTrail/e.data.hp,gold,5);
                Rect(a.x-39,a.y+3,78*e.hp/e.data.hp,5,red);
                Bar(a.x-39,a.y+10,78,tell?1-e.wind/e.data.wind:e.poise/e.data.posture,tell?red:gold,3);
            }
            if(e.number>0){
                float u=Mathf.Clamp01(1-e.number/.72f);
                var tone=e.SequenceVital?gold:paper;tone.a=Mathf.Clamp01((1-u)*3.5f);
                int size=(e.SequenceVital?24:19)+Mathf.RoundToInt(6*Mathf.Sin(Mathf.PI*Mathf.Clamp01(u*3)));
                float y=Mathf.Max(5,a.y-48-38*u*(2-u));
                string label=(e.SequenceVital?"破绽  ":"")+"−"+e.SequenceDamage;
                L(a.x-109,y+1,220,label,size,new Color(.15f,.055f,.02f,tone.a),1);
                L(a.x-110,y,220,label,size,tone,1);
                if(e.SequenceHits>1)L(a.x-75,y-20,150,e.SequenceHits+" 连击",14,gold,1);
            }
        }
        Sight();
        for(int i=0;i<4;i++)if(h.drops[i].activeSelf){
            var a=At(h.racks[i].position);if(a.y<425&&a.y>90){Rect(a.x-38,a.y,76,25,panel);L(a.x-38,a.y,76,(i+1)+"  "+r.arms[i].item.title,15,gold,1);}
        }
        Card(14,13,273,91);
        if(w)WeaponIcon(29,19,58,h.arm,true);
        else Rect(19,12,74,74,Color.white,h.cast.Portrait());
        L(19,74,73,w?w.item.title:"未装备",15,gold,1);
        void Gauge(int y,string name,float value,float max,Color color){
            L(87,y,34,name,14,color);Bar(117,y+8,113,value/max,color,9);
            for(int j=1;j<5;j++)Rect(117+113*j/5f,y+8,1,9,new Color(.09f,.04f,.08f,.48f));
            L(230,y,44,Mathf.CeilToInt(value).ToString(),15,paper,2);
        }
        Gauge(19,"HP",v.hp,r.hp,red);Gauge(42,"ST",v.st,r.st,green);Gauge(65,"MP",v.mp,r.mp,blue);Bar(117,90,113,v.posture/r.posture,gold,3);
        Card(661,13,284,59);L(669,17,266,"R 轮盘   1–4 切换   B 行囊   Esc 菜单",15,paper,1);
        L(669,40,266,w?keyTips[h.arm]:"走近武器展台，按 E 拾取",15,gold,1);
        if(h.motor.DodgeRemaining>0&&v.hp>0&&!h.debug){
            Card(15,109,164,36);
            L(24,111,147,"闪避    "+h.motor.DodgeRemaining.ToString("0.00")+" s",14,paper,1);
            Bar(29,135,136,1-h.motor.DodgeRemaining/Mathf.Max(.01f,h.motor.cooldown),green,3);
        }
        if(w)for(int i=0;i<w.skills.Length;i++){
            float x=480-(w.skills.Length*141-5)*.5f+i*141;
            var a=w.skills[i];var cd=h.cooldown[h.arm*4+i];
            string reason=h.Reason(i);
            bool ready=reason=="";
            bool counter=v.counter>0&&((h.arm==0&&i==3)||(h.arm==3&&(i==0||i==1)));
            bool active=h.act==a;
            Card(x,465,136,61);
            Rect(x+8,473,33,33,ready||active?Color.white:new Color(.57f,.49f,.53f),h.fx.palette.Icon(a));
            if(active)Rect(x+10,468,116,2,gold);
            else if(counter&&ready)Bar(x+9,468,118,v.counter/w.counter,green,3);
            if(cd>0){
                float progress=Mathf.Clamp01(1-cd/Mathf.Max(.001f,a.cd));
                Bar(x+46,517,79,progress,blue,2);
            }
            L(x+9,498,31,hotKeys[i],15,ready?gold:paper,1);
            L(x+46,471,87,a.title,15,ready||active?gold:paper);
            bool empty=v.mp<a.mp||v.st<a.st;
            string sub=cd>0?Mathf.Max(.1f,cd).ToString("0.0")+" s":counter&&ready?"反击就绪":empty?v.mp<a.mp?"法力不足":"耐力不足":(h.arm==0&&i==3||h.arm==3&&i==1)&&v.counter<=0?"反击限定":a.mp+" MP";
            L(x+46,492,84,sub,14,cd>0||empty?new Color(1,.55f,.34f):counter&&ready?green:blue);
        }
        string hint=v.hp<=0?h.Hint:v.counter>0?(h.arm==3?"见切成功   Q / G   ":"格挡成功   C   ")+v.counter.ToString("0.00")+" s":h.message>0?h.note:h.Hint;
        if(v.precision){
            hint=v.st<w.alternate.st?"耐力不足":h.pose.SightBlocked?"精瞄   ·   前方有掩体":
                h.pose.SightWeak?"精瞄   ·   破绽已对准":h.pose.SightTarget?"精瞄   ·   "+h.pose.SightTarget.data.title:"精瞄   ·   松开右键投掷";
        }
        if(hint==""&&w&&h.act==null&&!v.guard){
            float best=49;
            foreach(var e in h.enemies){
                float dist=(e.transform.position-h.transform.position).sqrMagnitude;
                if(!e.VisibleVital||dist>=best)continue;
                best=dist;hint=e.Aligned?"绿弧已对准   ·   攻击击破":"绕到目标"+e.Direction+"侧   ·   从金色弧线一侧攻击";
            }
        }
        if(h.act!=null&&h.hold>0&&h.emitted==0){
            float charge=Mathf.Clamp01(h.hold/r.chargeCap);
            Card(334,413,292,44);
            L(345,415,270,"蓄力重劈    "+Mathf.RoundToInt(charge*100)+"%    ·    松开 Q",15,gold,1);
            Bar(352,441,256,charge,new Color(1,.66f,.22f),6);
        }else{
            if(h.Evading)hint="闪避";
            else if(v.Perfect(w))hint="见切窗口";
            else if(hint=="")hint=w?h.act!=null?h.Phase+"    "+(h.stabbing?"近身刺击":h.act.title):v.guard?h.Phase:"":"WASD 移动    ·    E 拾取    ·    青石恢复";
            if(hint!=""){
                int y=w?422:477;
                int width=Mathf.Clamp(58+hint.Length*16,152,480);
                Card(480-width*.5f,y,width,34);
                L(485-width*.5f,y+5,width-10,hint,15,gold,1);
            }
        }
        if(h.debug){
            Card(16,120,243,181);bool weak=false;foreach(var e in h.enemies)weak|=e.Weak;
            L(31,135,218,h.Phase+"   连段 "+(h.chain+1));L(31,160,218,"格挡 "+v.guard+"   无敌 "+v.immune.ToString("0.00"));
            L(31,185,218,"见切 "+v.Perfect(w)+"   破绽 "+weak);
            L(31,210,218,"ST "+(int)v.st+"   MP "+(int)v.mp+"   HP "+(int)v.hp);
            L(31,235,218,v.last,17,gold);L(31,260,218,"弹道峰值 "+h.shots.peak+"   命中 "+h.shots.impacts);
        }
    }
    for(int i=ni;i<images.Count;i++)images[i].enabled=false;for(int i=nt;i<texts.Count;i++)texts[i].enabled=false;
 }
}
