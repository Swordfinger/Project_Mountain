using UnityEngine;
using UnityEngine.UI;
public sealed class WheelOverlay {
    readonly GameObject root;
    readonly WheelFace dial;
    readonly DuelHero h;
    readonly Image[] icon;
    readonly Text[] title;
    readonly Text name,summary,damage,cost,status,footer,banner;
    readonly Image center;
    
    int old=-1,version,arm=-1;
    static Color gold=>new Color32(255,214,135,255);
    static Color pale=>new Color32(255,242,211,255);
    static Color green=>new Color32(121,237,188,255);
    static Color red=>new Color32(255,153,110,255);
    public WheelOverlay(Canvas canvas,Font font,DuelHero hero){
        h=hero;
        root=new GameObject("Equipment compass",typeof(RectTransform));
        var parent=(RectTransform)root.transform;parent.SetParent(canvas.transform,false);
        parent.sizeDelta=new Vector2(960,540);
        T New<T>(string id,float width,float height,float y=0) where T:Graphic{
            var g=new GameObject(id,typeof(RectTransform)).AddComponent<T>();
            g.transform.SetParent(parent,false);g.rectTransform.sizeDelta=new Vector2(width,height);g.rectTransform.anchoredPosition=new Vector2(0,y);
            g.raycastTarget=false;return g;
        }
        Text Label(int size,float y,float width=220){
            var t=New<Text>("Inscription",width,28,y);t.font=font;t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;
            t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;t.color=pale;return t;
        }
        New<Image>("Dusk",5000,5000).color=new Color(.018f,.018f,.04f,.69f);
        dial=New<WheelFace>("Bronze dial",460,460);dial.hero=h;
        int count=h.rules.arms.Length;
        icon=new Image[count];title=new Text[count];
        for(int i=0;i<count;i++){
            icon[i]=New<Image>("Weapon",76,76);
            icon[i].rectTransform.localRotation=Quaternion.Euler(0,0,-36);
            title[i]=Label(14,0,130);
        }
        center=New<Image>("Selected weapon",54,54,60);
        center.rectTransform.localRotation=Quaternion.Euler(0,0,-36);
        name=Label(20,21);name.color=gold;summary=Label(13,-5);
        damage=Label(13,-27);cost=Label(13,-46);status=Label(14,-68);
        banner=Label(17,246,450);banner.color=gold;
        footer=Label(15,-246,760);footer.text="移动鼠标选择     ·     左键装备     ·     右键 / Esc 取消     ·     R 收起";
        root.SetActive(false);
    }
    public void Refresh(){
        var w=h.wheel;
        if(!w.open){if(root.activeSelf)root.SetActive(false);old=-2;return;}
        if(!root.activeSelf)root.SetActive(true);
        bool refresh=old!=w.selected||version!=h.inv.revision||arm!=h.arm;
        if(refresh){
            old=w.selected;version=h.inv.revision;arm=h.arm;dial.SetVerticesDirty();
            banner.text="◆   装备轮盘   ·   "+(h.w?"当前使用 "+h.w.item.title:"空手")+"   ◆";
        }
        for(int i=0;i<w.count;i++){
            bool focus=i==w.selected;
            if(refresh){
                var item=h.rules.arms[i].item;
                bool owned=w.Owned(i);
                var p=WheelFace.At(i*360f/w.count,focus?159:155);
                icon[i].rectTransform.anchoredPosition=p+Vector2.up*13;
                title[i].rectTransform.anchoredPosition=p-Vector2.up*33;
                title[i].text=item.title+(i==h.arm?" · 已装备":owned?"":" · 未拾取");
                title[i].color=i==h.arm?green:owned?pale:new Color(.76f,.69f,.64f);
                icon[i].preserveAspect=true;icon[i].sprite=h.cast.Icon(i);icon[i].color=owned?Color.white:new Color(.49f,.48f,.46f,.76f);
            }
            icon[i].rectTransform.sizeDelta=Vector2.one*(focus?79:72)*(.84f+.16f*w.shown);
        }
        int index=w.selected;
        center.enabled=index>=0;
        if(index<0){
            name.text="选择武器";summary.text="向外移动鼠标";
            damage.text="";cost.text="";status.text=w.notice;status.color=red;return;
        }
        if(refresh){
            var weapon=h.rules.arms[index];var a=weapon.attacks[0];
            center.preserveAspect=true;center.sprite=h.cast.Icon(index);name.text=weapon.item.title;
            summary.text=index switch{0=>"重型近战 · 正面格挡",1=>"远程施法 · 法术盾",2=>"快速投掷 · 破绽",3=>"近身连斩 · 见切",_=>""};
            damage.text="首击 "+a.damage+"   ·   "+(h.WindFor(a,index)+a.live+h.Recovery(a,index)).ToString("0.00")+" 秒";
            cost.text="普攻消耗 "+(a.mp>0?a.mp+" MP":a.st+" ST");
        }
        bool available=w.Owned(index);
        status.text=w.notice!=""?w.notice:w.center?"移出中心确认":!available?"到展台按 E 拾取":index==h.arm?"已装备":"左键装备";
        status.color=w.notice!=""||!available?red:w.center?gold:green;
    }
}
